using System;
using System.Linq;
using Gdi=System.Drawing;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed class BowlChewSequence
{
    internal const int CommitAt=1880, EndAt=2230;
    internal bool Attempted {get;private set;}
    internal static int FrameAt(long age)=>Math.Clamp((int)(Math.Clamp(age,0,EndAt)/340),0,5);
    internal bool Commit(long age,Func<bool> consume)
    {
        if(Attempted||age<CommitAt)return false;
        Attempted=true;      // Even an unsuccessful write is only tried once in this visit.
        return consume();
    }
}

internal sealed partial class PetWindow
{
    private const string BowlEatAtlas="Doulong-Eat-Frames.png";
    internal const int BowlHungryAt=55;
    private enum BowlVisitPhase { None, Travel, Chew }
    private BowlVisitPhase _bowlVisit;
    private bool BowlEatingActive=>_bowlVisit!=BowlVisitPhase.None;
    private Frame?[][]? _bowlEatArt;
    private string? _bowlWalkFrom,_bowlWalkInto,_bowlDestination;
    private Gdi.Rectangle _bowlVisitBounds;
    private long _bowlVisitAt,_bowlNextAt=Environment.TickCount64+1400,_bowlChewAt,_bowlRevision;
    private int _bowlSourceWidth,_bowlSourceHeight,_bowlChewFrame;
    private bool _bowlFaceRight;
    private BowlChewSequence? _bowlChew;

    private bool BowlVisitBlocked()=>FoodBowlBeingDragged||NestActive||ActivityAway||_farmVisitPending||_pondVisitPending||_chatterRun is not null||
        _thinkingToken!=0||_submitGate.IsBusy||_playingBody||_dragging||_state is "dizzy" or "think"||
        _menu.IsOpen||_petClicks.IsPressed||_play!=Game.None||
        _chatPanel?.IsVisible==true||_notebook?.IsVisible==true||_sizeDialog?.IsVisible==true||
        _chanceDialog?.IsVisible==true||_manualScreenPanel?.IsVisible==true||Forms.Control.MouseButtons!=Forms.MouseButtons.None;

    internal static (int X,bool FaceRight) BowlApproach(Gdi.Rectangle work,Gdi.Rectangle bowl,int petWidth,int fromX)
    {
        int max=Math.Max(work.Left,work.Right-petWidth);
        int margin=Math.Clamp(petWidth/9,4,22);
        int left=bowl.Left-petWidth+margin,right=bowl.Right-margin;
        bool leftFits=left>=work.Left&&left<=max,rightFits=right>=work.Left&&right<=max;
        int l=Math.Clamp(left,work.Left,max),r=Math.Clamp(right,work.Left,max);
        bool faceRight=leftFits!=rightFits?leftFits:Math.Abs(fromX-l)<=Math.Abs(fromX-r);
        return faceRight?(l,true):(r,false);
    }

    private bool TryStartBowlVisit(long now)
    {
        if(now<_bowlNextAt)return false;
        _bowlNextAt=now+1400;
        if(BowlVisitBlocked()||DoulongNeeds().Fullness>BowlHungryAt||!HasServedFood||
            !TryGetFoodBowlTarget(out var bowl)||bowl.Width<2||bowl.Height<2||
            !TryGetPetRect(out var rect))return false;
        var from=Forms.Screen.FromRectangle(rect);
        var destination=Forms.Screen.FromRectangle(bowl);
        if(GetLane(from,rect.Width,rect.Height) is null||
            GetLane(destination,rect.Width,rect.Height) is not int dstLane||!BowlOnLane(bowl,dstLane,rect.Height)||
            (from.DeviceName!=destination.DeviceName&&NestNextScreen(from,destination,rect.Width,rect.Height) is null))return false;
        if(_bowlEatArt is null){
            var left=ReadBodyStrip(BowlEatAtlas,maxHeight:187);
            var right=ReadBodyStrip(BowlEatAtlas,true,maxHeight:187);
            if(left.Any(f=>f is null)||right.Any(f=>f is null)){_bowlNextAt=now+30000;return false;}
            _bowlEatArt=new[]{left,right};
        }
        EndRoam(now);
        _bowlVisit=BowlVisitPhase.Travel;_bowlVisitAt=now;_bowlVisitBounds=bowl;_bowlRevision=FoodBowlRevision;
        _bowlDestination=destination.DeviceName;_bowlWalkFrom=from.DeviceName;_bowlWalkInto=null;
        _bowlSourceWidth=rect.Width;_bowlSourceHeight=rect.Height;
        return true;
    }

    private static bool BowlOnLane(Gdi.Rectangle bowl,int y,int height)=>
        Math.Abs(bowl.Bottom-y-height)<=Math.Max(34,height/3);

    private bool UpdateBowlEating(long now)
    {
        if(!BowlEatingActive&&!TryStartBowlVisit(now))return false;
        if(BowlVisitBlocked()||now-_bowlVisitAt>120000||!TryGetPetRect(out var rect)||
            (_bowlVisit==BowlVisitPhase.Chew&&(rect.Width!=_bowlSourceWidth||rect.Height!=_bowlSourceHeight))){
            AbortBowlEating(now);
            return false;
        }
        if(_bowlChew?.Attempted!=true&&(!HasServedFood||DoulongNeeds().Fullness>BowlHungryAt||
            !TryGetFoodBowlTarget(out var bowl)||bowl!=_bowlVisitBounds||FoodBowlRevision!=_bowlRevision)){
            AbortBowlEating(now);return false;
        }

        if(_bowlVisit==BowlVisitPhase.Chew){
            var age=now-_bowlChewAt;
            PaintBowlChew(BowlChewSequence.FrameAt(age));
            if(_bowlChew?.Attempted==false&&age>=BowlChewSequence.CommitAt){
                if(!_bowlChew.Commit(age,TryConsumeBowlFood)){AbortBowlEating(now);return false;}
            }
            if(age<BowlChewSequence.EndAt)return true;
            AbortBowlEating(now);return false;
        }

        var screens=Forms.Screen.AllScreens;
        var source=screens.FirstOrDefault(s=>s.DeviceName==_bowlWalkFrom);
        var target=screens.FirstOrDefault(s=>s.DeviceName==_bowlDestination);
        if(source is null||target is null||GetLane(source,rect.Width,rect.Height) is not int lane){
            AbortBowlEating(now);return false;
        }
        if(rect.Y!=lane){
            MoveNative(rect.X,RoamGeometry.Step(rect.Y,lane,6));
            return true;
        }
        bool onTarget=source.DeviceName==target.DeviceName;
        int goal;
        Forms.Screen? across=null;
        if(onTarget){
            if(!BowlOnLane(_bowlVisitBounds,lane,rect.Height)){AbortBowlEating(now);return false;}
            (goal,_bowlFaceRight)=BowlApproach(target.WorkingArea,_bowlVisitBounds,rect.Width,rect.X);
        }else{
            across=_bowlWalkInto is null?NestNextScreen(source,target,rect.Width,rect.Height):
                screens.FirstOrDefault(s=>s.DeviceName==_bowlWalkInto);
            if(across is null||GetLane(across,rect.Width,rect.Height) is not int acrossLane){AbortBowlEating(now);return false;}
            int direction=across.Bounds.Left<source.Bounds.Left?-1:1;
            if(!NestCanWalk(AsWorkArea(source.WorkingArea),AsWorkArea(across.WorkingArea),lane,acrossLane,direction)){
                AbortBowlEating(now);return false;
            }
            _bowlWalkInto=across.DeviceName;
            goal=TaskbarLane.TransferEdgeX(AsWorkArea(across.WorkingArea),rect.Width,direction,entering:true);
        }
        int next=RoamGeometry.Step(rect.X,goal,6);
        if(rect.X!=goal){
            string walking=goal<rect.X?"left":"right";
            if(_state!=walking)SetState(walking,now);
            else if(now>=_frameUntil){_index=(_index+1)%_strips[_state].Length;ShowFrame(now);}
            MoveNative(next,lane);
        }
        if(next==goal){
            if(onTarget){
                _bowlVisit=BowlVisitPhase.Chew;_bowlChewAt=now;
                _bowlSourceWidth=rect.Width;_bowlSourceHeight=rect.Height;
                _bowlChewFrame=-1;_bowlChew=new BowlChewSequence();PaintBowlChew(0);
            }else{
                _bowlWalkFrom=across!.DeviceName;_bowlWalkInto=null;
            }
        }
        return true;
    }

    private void PaintBowlChew(int frame)
    {
        if(_bowlChewFrame==frame)return;
        _bowlChewFrame=frame;
        if(_bowlEatArt?[_bowlFaceRight?1:0][frame] is Frame pose)SetRenderedFrame(pose);
    }

    private void AbortBowlEating(long now)
    {
        if(!BowlEatingActive)return;
        _bowlVisit=BowlVisitPhase.None;_bowlWalkFrom=_bowlWalkInto=_bowlDestination=null;
        _bowlNextAt=now+7000;_bowlChew=null;_bowlChewFrame=-1;
        if(!ActivityAway&&!NestActive&&_play==Game.None&&!_playingBody&&_thinkingToken==0&&!_dragging&&_state!="dizzy"){
            _careDraw=-1;SetState("idle",now);_nextRoam=now+3200;
        }
    }
}
