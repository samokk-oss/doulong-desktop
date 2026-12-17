using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Runtime.InteropServices;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private enum Game { None, Pat, Ball, Caught }
    private Game _play;
    private long _playStart,_playEnds,_lastYarnTick;
    private readonly Canvas _playLayer=new(){IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    private readonly TextBlock _playMarker=new(){IsHitTestVisible=false,FontWeight=FontWeights.Bold,FontFamily=new FontFamily("Segoe UI Symbol")};
    private Window? _yarnBall;
    private YarnFlight? _yarn;
    private YarnHunter? _hunter;
    private YarnFlight.Arena? _ballArena;
    private double? _oldBallX,_oldBallY;

    private string? _playScreen,_hunterScreen,_crossTo;
    private YarnLaneCrossing? _laneCrossing;
    private long _ballScreenSince;
    private double _petPosition,_yarnUnit;
    private long _kickAt;
    private Ellipse? _kickRing;

    private void AddPetPlay(Grid host)
    {
        host.Children.Add(_playLayer); ConfigurePlayArt();
        var games=new MenuItem {Header="逗逗豆龙"};
        var child=new MenuItem {Header="追毛球"};
        child.Click+=(_,_)=>StartPetPlay(Game.Ball);
        games.Items.Add(child);
        _menu.Items.Insert(Math.Min(2,_menu.Items.Count),games);
    }

    private void StartPetPlay(Game game)
    {
        long now=Environment.TickCount64;
        StopPetPlay(now);
        _dizzyUntil=0;_reactionLayer.Visibility=Visibility.Collapsed;
        WakeNest(now);EndRoam(now);_mouseShake.Clear();
        _play=game;_playStart=now;_playEnds=now+1610;
        if(game==Game.Ball) _lastYarnTick=now+130;
        else _playLayer.Visibility=Visibility.Visible;
    }

    private void StopPetPlay(long now)
    {
        if(_play==Game.None)return;
        _play=Game.None; _playScreen=_hunterScreen=_crossTo=null; _laneCrossing=null; _yarn=null; _hunter=null; _ballArena=null; _oldBallX=_oldBallY=null; _kickAt=0;
        _playLayer.Visibility=Visibility.Collapsed;
        CloseYarnWindow();
        ResetBodyPlay();
        EndRoam(now); SetState("idle",now);
        _nextRoam=now+2500;
    }

    private void CloseYarnWindow()
    {
        _yarnBall?.Close();_yarnBall=null;_rollingYarn=null;_kickRing=null;
    }

    private bool UpdatePetPlay(long now)
    {
        if(_play==Game.None)return false;
        if(_dragging){StopPetPlay(now);return false;}
        if(_play==Game.Pat)
        {
            if(now>=_playEnds || _menu.IsOpen || _sizeDialog is not null || _chatPanel?.IsVisible==true)
            {if(now>=_playEnds)RewardPlayMood(9,now);StopPetPlay(now);return false;}
            PaintPlayBody(now); PaintPlayArt(now);return true;
        }
        if(now<_lastYarnTick)return true;
        double dt=Math.Clamp((now-_lastYarnTick)/1000.0,0,.06);_lastYarnTick=now;
        if(_menu.IsOpen || _sizeDialog is not null || _chatPanel?.IsVisible==true)return true;
        if(!TryGetPetRect(out var rect)){StopPetPlay(now);return false;}
        var pointer=Forms.Cursor.Position;
        var current=Forms.Screen.FromRectangle(rect);
        var own=_hunterScreen is null?current:Array.Find(Forms.Screen.AllScreens,s=>s.DeviceName==_hunterScreen)??current;
        var screen=_playScreen is null?Forms.Screen.FromPoint(pointer):
            Array.Find(Forms.Screen.AllScreens,s=>s.DeviceName==_playScreen)??own;
        if(_yarn is null || _yarn.State is YarnFlight.Phase.Follow or YarnFlight.Phase.Held or YarnFlight.Phase.Pending)
        {
            var underPointer=Forms.Screen.FromPoint(pointer);
            var entering=AsWorkArea(underPointer.Bounds);
            if((_playScreen is null || underPointer.DeviceName==_playScreen || TaskbarLane.PointerEntered(entering,pointer.X,pointer.Y)) &&
                GetLane(underPointer,rect.Width,rect.Height) is not null)screen=underPointer;
        }
        if(GetLane(screen,rect.Width,rect.Height) is not int ballTop || GetLane(own,rect.Width,rect.Height) is not int petTop)
        {StopPetPlay(now);return false;}
        var work=screen.WorkingArea;
        var ownWork=own.WorkingArea;
        var dpi=VisualTreeHelper.GetDpi(this);
        _yarnUnit=Math.Clamp(rect.Width/150.0,.62,2.25);
        var bounds=new YarnFlight.Arena(work.Left,work.Top,work.Right,ballTop+rect.Height,
            Math.Min((work.Width-rect.Width)/2.0,Math.Max(8,PlayBallSize*.5*dpi.DpiScaleX)));
        if(bounds.Radius<7 || bounds.Right-bounds.Left<=rect.Width || bounds.Floor-bounds.Top<rect.Height)
        {StopPetPlay(now);return false;}
        _ballArena=bounds;
        bool changedScreen=_playScreen!=screen.DeviceName;
        if(changedScreen){_playScreen=screen.DeviceName;_ballScreenSince=now;_oldBallX=_oldBallY=null;}
        if(_yarn is null)
        {
            _yarn=new YarnFlight(pointer.X,pointer.Y,bounds);_hunter=new YarnHunter();
            _hunterScreen=own.DeviceName;_petPosition=rect.X;
            OpenYarnBall();
        }
        var ball=_yarn; var hunter=_hunter!;
        if(ball.State==YarnFlight.Phase.Follow)
            ball.Follow(pointer.X,pointer.Y,bounds);
        else if(ball.State is YarnFlight.Phase.Pending or YarnFlight.Phase.Held)
        {
            if((PlayGetMouseState(1)&0x8000)==0)ReleaseBall(now,pointer);
            else ball.Track(now,pointer.X,pointer.Y,bounds,_yarnUnit);
        }
        ball.Step(dt,bounds,_yarnUnit);
        if(_play==Game.Caught){
            double residual=hunter.AdvanceCaughtLanding(dt);
            MoveNative((int)Math.Round(_petPosition),petTop-(int)Math.Round(residual));
            if(residual>0)return true;
            if(ball.Play(dt)){StopPetPlay(now);return false;}
            _playLayer.Visibility=Visibility.Visible;
            PaintPlayBody(now);PaintPlayArt(now);
            return true;
        }
        bool sameScreen=own.DeviceName==screen.DeviceName;
        if(_laneCrossing is YarnLaneCrossing active)
        {
            var transfer=active.Advance(_petPosition,dt,rect.Width);
            _petPosition=transfer.X;
            MoveNative((int)Math.Round(transfer.X),transfer.Top);
            PlayWalk(active.Direction,now);
            if(transfer.Arrived){_hunterScreen=_crossTo;_crossTo=null;_laneCrossing=null;_oldBallX=_oldBallY=null;}
            PaintYarnWindow(now);return true;
        }
        if(!sameScreen && !hunter.IsJumping && ball.State!=YarnFlight.Phase.Follow && now-_ballScreenSince>=115 &&
            YarnLaneCrossing.Between(AsWorkArea(own.Bounds),AsWorkArea(screen.Bounds),AsWorkArea(ownWork),AsWorkArea(work),
                petTop,ballTop,rect.Width,rect.Height) is YarnLaneCrossing bridge)
        {
            double walk=Math.Clamp(190+rect.Width*.43,205,337)*dt;
            _petPosition+=Math.Clamp(bridge.FromX-_petPosition,-walk,walk);
            MoveNative((int)Math.Round(_petPosition),petTop);
            PlayWalk(bridge.Direction,now);
            if(_petPosition==bridge.FromX){_laneCrossing=bridge;_crossTo=screen.DeviceName;}
            PaintYarnWindow(now);return true;
        }
        bool sweeping=sameScreen && !changedScreen && _oldBallX is double prevX && _oldBallY is double prevY &&
            Math.Abs(prevX-ball.X)+Math.Abs(prevY-ball.Y)<200*_yarnUnit;
        bool Touches()=>sameScreen && ball.CanCatch &&
            (hunter.Touches(_petPosition,rect.Width,rect.Height,bounds.Floor,ball.X,ball.Y,bounds.Radius) ||
             sweeping && hunter.TouchesPath(_petPosition,rect.Width,rect.Height,bounds.Floor,_oldBallX!.Value,_oldBallY!.Value,ball.X,ball.Y,bounds.Radius));
        bool FinishCatch()
        {
            if(!ball.Catch(hunter.Facing))return false;
            // Cancel ascent the instant the paw hits. An already airborne pet only settles downward,
            // without playing any more jump frames; a grounded catch never starts a jump.
            hunter.CatchAtCurrentHeight(rect.Height);
            CloseYarnWindow();_play=Game.Caught;_playLayer.Visibility=Visibility.Collapsed;
            RewardPlayMood(20,now);
            return true;
        }
        if(Touches() && FinishCatch())return true;
        double before=_petPosition;
        _petPosition=hunter.Step(dt,_petPosition,rect.Width,rect.Height,bounds,ball,
            sameScreen && (ball.State is YarnFlight.Phase.Free or YarnFlight.Phase.Held or YarnFlight.Phase.Pending));
        MoveNative((int)Math.Round(_petPosition),petTop-(int)Math.Round(hunter.Offset(rect.Height)));
        if(Touches() && FinishCatch())return true;
        _oldBallX=ball.X;_oldBallY=ball.Y;

        if(hunter.IsJumping) ShowBallJumpPose(hunter,now);
        else if(Math.Abs(before-_petPosition)>1.25) PlayWalk(_petPosition<before?-1:1,now);
        else {
            if(_playingBody){ResetBodyPlay();SetState("idle",now);}
            if(_state!="idle")SetState("idle",now);
            var frames=_strips["look"];
            int? look=ball.Y<petTop+rect.Height*.45 && Math.Abs(ball.X-(_petPosition+rect.Width*.5))<=rect.Width*.155?0:
                CursorGaze.SelectFrame(ball.X-(_petPosition+rect.Width*.44),ball.Y-(petTop+rect.Height*.42),_gazeFrame);
            if(look!=_gazeFrame){
                _gazeFrame=look;
                SetRenderedFrame(look is int i && i<frames.Length?frames[i]:_strips["idle"][_index]);
            }
        }
        PaintYarnWindow(now);
        return true;
    }

    private void PlayWalk(int direction,long now)
    {
        if(_playingBody)ResetBodyPlay();
        string state=direction<0?"left":"right";
        if(_state!=state)SetState(state,now);
    }


    private void ReleaseBall(long now,System.Drawing.Point pointer)
    {
        double center=TryGetPetRect(out var pet)?pet.Left+pet.Width*.5:pointer.X;
        if(_ballArena is YarnFlight.Arena arena && _yarn?.Release(now,pointer.X,pointer.Y,arena,_yarnUnit,pointer.X<center?-1:1)==true)
            _kickAt=now;
    }

    private void ShowBallJumpPose(YarnHunter hunter,long now)
    {
        int frame=hunter.Frame;
        bool worried=CareClock.State.Mood<YarnInvitationGate.LowMood;
        int strip=worried?5:4;
        if(_playingBody && _lastStrip==strip && _lastPose==frame)return;
        _playingBody=true;_lastStrip=strip;_lastPose=frame;
        SetRenderedFrame(PouncePose(frame,worried));
    }


    private double PlayBallSize => Math.Clamp(ActualWidth*.205,16,42);

    private void OpenYarnBall()
    {
        double s=PlayBallSize;
        var art=new Image { Source=_playArt[3],Width=s/.89,Height=s/.89,Margin=new Thickness(s*.112,0,0,0),Stretch=Stretch.Uniform,IsHitTestVisible=false,
            RenderTransformOrigin=new Point(.45,.5),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center };
        RenderOptions.SetBitmapScalingMode(art,BitmapScalingMode.HighQuality);
        _rollingYarn=new RotateTransform(); art.RenderTransform=_rollingYarn;
        // Transparent pixels around the circle don't intercept clicks. The small circular surface does.
        var visual=new Grid { Cursor=Cursors.Hand };
        var hit=new Ellipse{Width=s+4,Height=s+4,Fill=Brushes.Transparent};
        System.Windows.Automation.AutomationProperties.SetName(hit,"毛球：点击放下，轻点弹跳和滚动，按住拖，松手甩出");
        visual.Children.Add(hit);
        if(art.Source is not null) visual.Children.Add(art);
        else visual.Children.Add(new Ellipse{Width=s,Height=s,Fill=Tone(137,87,180),IsHitTestVisible=false});
        _kickRing=new Ellipse{Width=s+5,Height=s+5,Stroke=Tone(236,196,255),StrokeThickness=1.6,Opacity=0,
            RenderTransformOrigin=new Point(.5,.5),IsHitTestVisible=false};
        visual.Children.Add(_kickRing);
        hit.MouseLeftButtonDown+=(_,e)=>{
            var position=Forms.Cursor.Position;long now=Environment.TickCount64;
            if(_yarn?.Press(now,position.X,position.Y)==true)_kickAt=now;
            e.Handled=true;
        };
        hit.MouseLeftButtonUp+=(_,e)=>{ReleaseBall(Environment.TickCount64,Forms.Cursor.Position);e.Handled=true;};
        hit.MouseRightButtonDown+=(_,e)=>{e.Handled=true;StopPetPlay(Environment.TickCount64);};
        var win=new Window{Owner=this,Width=s+14,Height=s+10,ShowInTaskbar=false,ShowActivated=false,Topmost=true,AllowsTransparency=true,
          Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=visual,Left=-10000,Top=-10000,Focusable=false};
        win.SourceInitialized+=(_,_)=>{
            var h=new WindowInteropHelper(win).Handle;
            int style=PlayGetWindowLong(h,-20);PlaySetWindowLong(h,-20,(style|0x08000000)&~0x00000020);
        };
        _yarnBall=win;win.Show();
    }

    private void PaintYarnWindow(long now)
    {
        if(_yarnBall is null || _yarn is null)return;
        var h=new WindowInteropHelper(_yarnBall).Handle;
        if(h==IntPtr.Zero || !GetWindowRect(h,out var bounds))return;
        int w=bounds.Right-bounds.Left, height=bounds.Bottom-bounds.Top;
        int x=(int)Math.Round(_yarn.X)-w/2;
        int top=(int)Math.Round(_yarn.Y)-height/2;
        if(_rollingYarn is not null)_rollingYarn.Angle=_yarn.Angle;
        if(_kickRing is not null){
            double pop=_kickAt==0?1:Math.Clamp((now-_kickAt)/235.0,0,1);
            _kickRing.Opacity=.85*(1-pop);
            _kickRing.RenderTransform=new ScaleTransform(1+.34*pop,1+.34*pop);
        }
        SetWindowPos(h,IntPtr.Zero,x,top,0,0,0x0001|0x0004|0x0010);
    }

    [DllImport("user32.dll",EntryPoint="GetAsyncKeyState")] private static extern short PlayGetMouseState(int key);
    [DllImport("user32.dll",EntryPoint="GetWindowLongW")] private static extern int PlayGetWindowLong(IntPtr hwnd,int kind);
    [DllImport("user32.dll",EntryPoint="SetWindowLongW")] private static extern int PlaySetWindowLong(IntPtr hwnd,int kind,int value);
}
