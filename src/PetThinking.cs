using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using ShapePath=System.Windows.Shapes.Path;

namespace Doulong;

internal sealed partial class PetWindow
{
    private const string ThinkAtlas="Doulong-Think-Frames.png";
    private Frame?[]? _thinkFrames;
    private int _thinkingToken,_thinkingPose=-1;
    private readonly PendingThoughts _pendingThoughts=new();
    private long _thinkingStarted;
    private Window? _thinkingCloud;
    private readonly Ellipse[] _thinkDots=new Ellipse[3];
    private DispatcherTimer? _thinkClock;
    private int _placedThoughtX=int.MinValue,_placedThoughtY=int.MinValue;

    private int BeginReplyThinking()
    {
        if(ActivityAway)return 0;
        WakeNest(Environment.TickCount64);int token=_pendingThoughts.Start();
        if(_thinkingToken!=0)return token;
        _thinkingToken=token;_thinkingStarted=Environment.TickCount64;_thinkingPose=-1;
        if(_play==Game.None&&!_dragging&&_state!="dizzy")EndRoam(_thinkingStarted);
        if(_thinkingCloud is null){
            const double width=83,height=51;
            var ink=Tone(86,55,131);
            var face=Tone(255,252,255);
            var area=new Canvas{Width=width,Height=height,IsHitTestVisible=false};
            var cloud=new ShapePath{
                Stroke=ink,StrokeThickness=1.7,StrokeLineJoin=PenLineJoin.Round,Fill=face,
                Data=Geometry.Parse("M12,32 C4,31 4,21 10,18 C8,11 16,6 23,8 C28,2 39,2 45,7 C54,3 66,6 68,13 C76,13 80,23 75,29 C74,36 65,39 57,37 C51,42 41,41 35,37 C27,41 18,39 12,32 Z")
            };
            area.Children.Add(cloud);
            var trail=new Ellipse{Width=9,Height=6,Stroke=ink,StrokeThickness=1.35,Fill=face};
            Canvas.SetLeft(trail,27);Canvas.SetTop(trail,41);area.Children.Add(trail);
            var bead=new Ellipse{Width=4,Height=3,Stroke=ink,StrokeThickness=1,Fill=face};
            Canvas.SetLeft(bead,21);Canvas.SetTop(bead,48);area.Children.Add(bead);
            for(int i=0;i<3;i++){
                var dot=new Ellipse{Width=7,Height=7,Fill=ink,Opacity=0};
                Canvas.SetLeft(dot,25+i*12.5);Canvas.SetTop(dot,19);area.Children.Add(dot);_thinkDots[i]=dot;
            }
            var window=new Window{Owner=this,Title="豆龙正在思考",Width=width,Height=height,Left=-10000,Top=-10000,
                ShowInTaskbar=false,ShowActivated=false,Topmost=true,Focusable=false,IsHitTestVisible=false,
                AllowsTransparency=true,Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=area};
            System.Windows.Automation.AutomationProperties.SetName(window,"豆龙正在思考");
            window.SourceInitialized+=(_,_)=>{
                var hwnd=new WindowInteropHelper(window).Handle;
                int flags=PlayGetWindowLong(hwnd,-20);
                PlaySetWindowLong(hwnd,-20,flags|0x08000000|0x00000020);
            };
            window.ContentRendered+=(_,_)=>PaintThinkingCloud();
            window.Closed+=(_,_)=>{if(ReferenceEquals(_thinkingCloud,window)){_thinkingCloud=null;_thinkClock?.Stop();}};
            _placedThoughtX=_placedThoughtY=int.MinValue;
            _thinkingCloud=window;
            try{window.Show();}catch(InvalidOperationException){_thinkingCloud=null;EndReplyThinking(token);return 0;}
            if(_thinkClock is null){
                _thinkClock=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(35)};
                _thinkClock.Tick+=(_,_)=>PaintThinkingCloud();
            }
            _thinkClock.Start();
        }
        PaintThinkingCloud();
        return token;
    }

    private void EndReplyThinking(int token)
    {
        if(token==0 || !_pendingThoughts.FinishAndWasLast(token))return;
        _thinkingToken=0;_thinkingPose=-1;
        _thinkClock?.Stop();
        _thinkingCloud?.Close();
        if(_state=="think")SetState("idle",Environment.TickCount64);
    }

    private bool UpdateThinkingPose(long now)
    {
        if(_thinkingToken==0 || _state=="dizzy" || _menu.IsOpen || _sizeDialog?.IsVisible==true)
            return false;
        if(_state!="think"){_state="think";_gazeFrame=null;_thinkingPose=-1;}
        int slot=ThinkingPlayback.Frame(now-_thinkingStarted);
        var appearance=SadThink(slot)??_thinkFrames?[slot]??_strips["idle"][0];
        if(_thinkingPose!=slot||_renderedFrame is not Frame shown||!ReferenceEquals(shown.Bitmap,appearance.Bitmap)){
            _thinkingPose=slot;
            SetRenderedFrame(appearance);
        }
        return true;
    }

    private void PaintThinkingCloud()
    {
        if(_thinkingCloud is not {IsVisible:true} cloud || _thinkingToken==0)return;
        long elapsed=Environment.TickCount64-_thinkingStarted;
        for(int i=0;i<3;i++)_thinkDots[i].Opacity=ThinkingPlayback.Dot(elapsed,i);
        var h=new WindowInteropHelper(cloud).Handle;
        if(h==IntPtr.Zero || !GetWindowRect(h,out var native) || !TryGetPetRect(out var pet))return;
        var desktop=AreaFor(pet);
        int width=native.Right-native.Left,height=native.Bottom-native.Top;
        int wx=pet.Left+(int)(pet.Width*.52),wy=pet.Top-height+19;
        bool hasStack=_bubble is {IsVisible:true};
        if(hasStack){
            var candidates=new[]{(x:pet.Right-20,y:pet.Top-28),(x:pet.Left-width+23,y:pet.Top-28),(x:wx,y:wy)};
            var s=new WindowInteropHelper(_bubble!).Handle;
            if(GetWindowRect(s,out var stack)){
                int best=int.MaxValue;
                foreach(var c in candidates){
                    var q=RoamGeometry.Clamp(desktop,c.x,c.y,width,height);
                    int intersects=Math.Max(0,Math.Min(q.x+width,stack.Right)-Math.Max(q.x,stack.Left))*
                                   Math.Max(0,Math.Min(q.y+height,stack.Bottom)-Math.Max(q.y,stack.Top));
                    int cost=intersects*4 + Math.Abs(q.x-c.x)+Math.Abs(q.y-c.y);
                    if(cost<best){best=cost;wx=q.x;wy=q.y;}
                    if(cost==0)break;
                }
            }
        }
        var pos=RoamGeometry.Clamp(desktop,wx,wy,width,height);
        if(pos.x!=_placedThoughtX || pos.y!=_placedThoughtY){
            _placedThoughtX=pos.x;_placedThoughtY=pos.y;
            SetWindowPos(h,IntPtr.Zero,pos.x,pos.y,0,0,0x0001|0x0004|0x0010);
        }
    }

    internal static int CheckThinkingArt()
    {
        var strip=ReadBodyStrip(ThinkAtlas);
        var distinct=new HashSet<string>();
        var bytes=new byte[192*208*4];
        foreach(var pose in strip){
            if(pose is not Frame f || f.AlphaBottom<197 || f.AlphaBottom>207 || !f.Bitmap.IsFrozen)return 64;
            f.Bitmap.CopyPixels(bytes,192*4,0);distinct.Add(Convert.ToHexString(SHA256.HashData(bytes)));
        }
        return distinct.Count==6?0:65;
    }
}
