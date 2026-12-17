using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private const string InviteAtlas="Doulong-Yarn-Invite-Frames.png";
    private readonly YarnInvitationGate _yarnInvite=new();
    private Frame?[]? _inviteArt,_inviteRight,_walkLeft,_walkRight;
    private bool _inviteMoving,_inviteFacingRight;
    private long _inviteMoveAt,_inviteTick;
    private int _inviteFrame=-1;
    private readonly long _inviteBootDelay=Environment.TickCount64+8000;
    private readonly Canvas _inviteLayer=new(){IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    private readonly Ellipse _inviteRing=new(){IsHitTestVisible=false};
    // Coordinates in the actual normalized body PNG; translate along with the feet.
    private const double YarnX=.344,YarnY=.648;
    private static readonly int[] InvitePoseAt={160,320,510,680,840,int.MaxValue};

    private void ConfigureYarnInvitation(Grid host)
    {
        var ringBrush=new SolidColorBrush(Color.FromRgb(255,236,172));ringBrush.Freeze();
        _inviteRing.Stroke=ringBrush;
        _inviteRing.StrokeThickness=1.2;
        _inviteRing.StrokeDashArray=new DoubleCollection{2.0,2.5};
        _inviteLayer.Children.Add(_inviteRing);
        host.Children.Add(_inviteLayer);
    }

    private bool YarnInviteBlocked()=>!IsVisible||ActivityAway||_farmVisitPending||_pondVisitPending||NestActive||
        _dragging||_carryPose>=0||_play!=Game.None||_playingBody||_state!="idle"||_goalX is not null||
        _menu.IsOpen||_sizeDialog is not null||_chatPanel?.IsVisible==true||_submitGate.IsBusy||_bubble?.IsVisible==true||
        _thinkingToken!=0||_chatterRun is not null||BowlEatingActive;

    private void UpdateYarnInvitationPreflight(long now)
    {
        if(!_yarnInvite.Active)return;
        if(YarnInviteBlocked() || CareClock.State.Mood>=YarnInvitationGate.LowMood)
            FinishYarnInvite(now,YarnInvitationGate.InterruptedCooldownMs);

    }

    private bool UpdateYarnInvitation(long now)
    {
        if(!_yarnInvite.Active)
        {
            var blocked=now<_inviteBootDelay||_petClicks.IsPressed||Forms.Control.MouseButtons!=Forms.MouseButtons.None||YarnInviteBlocked();
            if(!_yarnInvite.CanStart(now,CareClock.State.Mood,blocked))return false;
            _inviteArt??=ReadWetYarnInvitation(InviteAtlas);
            if(Array.Exists(_inviteArt,f=>f is null)){
                _yarnInvite.Finish(now,YarnInvitationGate.IgnoreCooldownMs);
                return false;
            }
            EndRoam(now);
            _mouseShake.Clear();
            _careDraw=-1;_careIcon.Visibility=_careRef.Visibility=Visibility.Collapsed;
            _yarnInvite.Start(now); _inviteTick=now; _inviteMoving=_inviteFacingRight=false;
            _inviteFrame=-1;
        }
        if(YarnInviteBlocked()){
            FinishYarnInvite(now,YarnInvitationGate.InterruptedCooldownMs);return false;
        }
        var p=Forms.Cursor.Position;
        bool moving=FollowInvitationCursor(now,p);
        var age=_yarnInvite.Age(now);
        int frame=Array.FindIndex(InvitePoseAt,t=>age<t);
        if(frame<0)frame=5;
        var strip=_inviteFacingRight?(_inviteRight??=ReadWetYarnInvitation(InviteAtlas,right:true)):_inviteArt!;
        bool walk=false;
        if(_yarnInvite.TargetReady(now))
        {
            const string asset="Doulong-Yarn-Walk-Frames.png";
            var path=_inviteFacingRight?(_walkRight??=ReadWetYarnInvitation(asset,right:true,walking:true)):
                (_walkLeft??=ReadWetYarnInvitation(asset,walking:true));
            if(Array.TrueForAll(path,f=>f.HasValue))
            {
                strip=path;walk=true;
                frame=moving?(int)((now-_inviteMoveAt)/100%6):0;
            }
        }
        int key=frame+(_inviteFacingRight?6:0)+(walk?12:0);
        if(_inviteFrame!=key&&!_yarnInvite.Pressed)
        {
            _inviteFrame=key;
            SetRenderedFrame(strip[frame]!.Value);
        }
        bool target=PointerOnInvitationYarn(p);
        bool held=Forms.Control.MouseButtons.HasFlag(Forms.MouseButtons.Left)&&_pet.IsMouseCaptured;
        if(_yarnInvite.Poll(now,target,held))
        {
            ClearYarnInviteArt();
            _petClicks.Clear();
            if(_pet.IsMouseCaptured)_pet.ReleaseMouseCapture();
            StartPetPlay(Game.Ball);
            return true;
        }
        DrawYarnInviteTarget(now,target);
        return true;
    }

    private YarnLaneCrossing? _inviteCrossing;
    private string? _invitePointerScreen;
    private long _invitePointerSince;
    private bool FollowInvitationCursor(long now,System.Drawing.Point p)
    {
        double delta=Math.Clamp(now-_inviteTick,0,65)/1000.0;
        _inviteTick=now;
        bool moved=false;
        if(_yarnInvite.TargetReady(now)&&!_yarnInvite.Pressed&&!_petClicks.IsPressed&&
            Forms.Control.MouseButtons==Forms.MouseButtons.None&&!PointerOnInvitationYarn(p)&&TryGetPetRect(out var rect))
        {
            var screen=Forms.Screen.FromRectangle(rect);
            var target=Forms.Screen.AllScreens.FirstOrDefault(s=>s.Bounds.Contains(p));
            if(_invitePointerScreen!=target?.DeviceName)
            {
                _invitePointerScreen=target?.DeviceName;
                _invitePointerSince=now;
            }
            if(_inviteCrossing is YarnLaneCrossing bridge && delta>0)
            {
                var step=bridge.Advance(rect.X,delta,rect.Width);
                int x=(int)Math.Round(step.X);
                if(x==rect.X&&!step.Arrived)x+=bridge.Direction;
                moved=MoveInviting(rect.X,x,step.Top,now);
                if(step.Arrived||x==bridge.ToX)_inviteCrossing=null;
            }
            else if(target is not null && GetLane(screen,rect.Width,rect.Height) is int lane)
            {
                var area=screen.WorkingArea;
                if(target.DeviceName==screen.DeviceName)
                {
                    int x=YarnInvitationGate.FollowX(rect.X,rect.Width,p.X,area.Left,area.Right,delta,_inviteMoving);
                    moved=MoveInviting(rect.X,x,lane,now);
                }
                else if(now-_invitePointerSince>=190 && delta>0 &&
                    NextInviteCrossing(screen,target,rect.Width,rect.Height) is YarnLaneCrossing route)
                {
                    int x=YarnInvitationGate.StepToward(rect.X,(int)route.FromX,rect.Width,delta);
                    moved=MoveInviting(rect.X,x,lane,now);
                    if(x==route.FromX)_inviteCrossing=route;
                }
            }
        }
        _inviteMoving=moved;
        return moved;
    }

    private bool MoveInviting(int before,int after,int lane,long now)
    {
        if(before==after)return false;
        _inviteFacingRight=after>before;
        if(!_inviteMoving)_inviteMoveAt=now;
        MoveNative(after,lane);
        return true;
    }

    private static YarnLaneCrossing? NextInviteCrossing(Forms.Screen source,Forms.Screen target,int width,int height)
    {
        var queue=new Queue<(Forms.Screen screen,YarnLaneCrossing? first)>();
        var seen=new HashSet<string>{source.DeviceName};
        var screens=Forms.Screen.AllScreens;
        queue.Enqueue((source,null));
        while(queue.TryDequeue(out var item))
        {
            if(item.screen.DeviceName==target.DeviceName)return item.first;
            if(GetLane(item.screen,width,height) is not int y)continue;
            foreach(var next in screens)
            {
                if(seen.Contains(next.DeviceName)||GetLane(next,width,height) is not int nextY)continue;
                var path=YarnLaneCrossing.Between(AsWorkArea(item.screen.Bounds),AsWorkArea(next.Bounds),
                    AsWorkArea(item.screen.WorkingArea),AsWorkArea(next.WorkingArea),y,nextY,width,height);
                if(path is null)continue;
                seen.Add(next.DeviceName);
                queue.Enqueue((next,item.first??path));
            }
        }
        return null;
    }

    private double PaintedYarnX=>_inviteFrame>=12?.29:YarnX;
    private double InviteX(double x)=>_inviteFacingRight?1-x:x;

    private bool PointerOnInvitationYarn(System.Drawing.Point screen)
    {
        if(!_yarnInvite.Active||!TryGetPetRect(out var r)||_renderedFrame is not Frame f)return false;
        double x=screen.X-(r.Left+r.Width*InviteX(PaintedYarnX));
        double y=screen.Y-(r.Top+r.Height*(YarnY+(208-f.AlphaBottom)/208.0));
        return YarnInvitationGate.InsideTarget(x,y,0,0,Math.Clamp(r.Width*.145,10,38),Math.Clamp(r.Height*.124,10,35));
    }

    private void DrawYarnInviteTarget(long now,bool hovered)
    {
        if(!_yarnInvite.TargetReady(now)||_renderedFrame is not Frame f){
            _inviteLayer.Visibility=Visibility.Collapsed;return;
        }
        _inviteLayer.Visibility=Visibility.Visible;
        double radius=Math.Clamp(ActualWidth*.122,9,31);
        _inviteRing.Width=_inviteRing.Height=radius*2;
        Canvas.SetLeft(_inviteRing,ActualWidth*InviteX(PaintedYarnX)-radius);
        Canvas.SetTop(_inviteRing,ActualHeight*(YarnY+(208-f.AlphaBottom)/208.0)-radius);
        _inviteRing.Opacity=_yarnInvite.Pressed?.77:.25+(hovered?.20:0)+.10*Math.Sin(now/240.0);
        _inviteRing.StrokeThickness=1.2+_yarnInvite.Progress(now)*1.8;
    }

    private bool TryPressInvitationYarn(long now,System.Drawing.Point p)
    {
        if(!_yarnInvite.Press(now,PointerOnInvitationYarn(p)))return false;
        if(_pet.CaptureMouse())return true;
        _yarnInvite.Release();
        return true;
    }

    private void ClearYarnInviteArt(){_inviteFrame=-1;_inviteCrossing=null;_invitePointerScreen=null;_inviteLayer.Visibility=Visibility.Collapsed;}
    private void FinishYarnInvite(long now,int cooldown)
    {
        _yarnInvite.Finish(now,cooldown);
        ClearYarnInviteArt();
        if(_state=="idle"&&_play==Game.None&&!ActivityAway&&!NestActive&&!_playingBody)
            SetState("idle",now);
    }

    internal static int CheckYarnInviteArt()
    {
        var strip=ReadWetYarnInvitation(InviteAtlas);
        var distinct=new HashSet<string>();
        var pixels=new byte[192*208*4];
        foreach(var pose in strip){
            if(pose is not Frame f || !f.Bitmap.IsFrozen || f.AlphaBottom<197 || f.AlphaBottom>207)return 185;
            f.Bitmap.CopyPixels(pixels,192*4,0);
            distinct.Add(Convert.ToHexString(SHA256.HashData(pixels)));
        }
        return distinct.Count==6?0:186;
    }
}
