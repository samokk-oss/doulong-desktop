using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Doulong;
internal sealed partial class PetWindow {
    private Window? _interestLens;
    private DispatcherTimer? _interestClock;
    private static string LensPath(Guid id)=>System.IO.Path.Combine(GlanceFolder,id.ToString("N")+".lens");
    private void CloseInterestLens(){_interestClock?.Stop();_interestLens?.Close();_interestLens=null;}
    private void MaybeShowLens(Guid id,IntPtr hwnd,ScreenTarget target){
        if(!ScreenRouteOn() || _dragging || _menu.IsOpen || !SameScreenTarget(hwnd,target))return;
        var b=target.Bounds;
        try{
            var path=new FileInfo(LensPath(id));
            if(!path.Exists||path.Length is <14 or >384||(path.Attributes&FileAttributes.ReparsePoint)!=0||
               (DateTime.UtcNow-path.LastWriteTimeUtc).TotalSeconds>100)return;
            using var document=JsonDocument.Parse(File.ReadAllText(path.FullName));
            var obj=document.RootElement;
            if(!obj.TryGetProperty("id",out var proof)||proof.ValueKind!=JsonValueKind.String||!proof.TryGetGuid(out var found)||found!=id||
               !obj.TryGetProperty("x",out var x)||!x.TryGetDouble(out double u)||!obj.TryGetProperty("y",out var y)||!y.TryGetDouble(out double v)||
               !LensGeometry.Map(u,v,b.Left,b.Top,b.Width,b.Height,out _))return;
            ShowLens(hwnd,target,u,v);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException){}
    }
    private static Canvas LensArt(){
        var ink=Tone(75,47,121);var lilac=Tone(224,202,255);var pearl=Tone(255,253,255);
        var art=new Canvas{Width=86,Height=86,IsHitTestVisible=false,Background=Brushes.Transparent};
        void Handle(Brush color,double thickness,double x1,double y1,double x2,double y2){
            art.Children.Add(new Line{X1=x1,Y1=y1,X2=x2,Y2=y2,Stroke=color,StrokeThickness=thickness,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        }
        Handle(ink,13,50,50,73,73);Handle(lilac,8,52,52,73,73);Handle(pearl,1.6,58,56,68,66);
        void Ring(int diameter,Brush color,double weight){
            var ring=new Ellipse{Width=diameter,Height=diameter,Stroke=color,StrokeThickness=weight,Fill=Brushes.Transparent};
            Canvas.SetLeft(ring,34-diameter/2d);Canvas.SetTop(ring,34-diameter/2d);art.Children.Add(ring);
        }
        Ring(52,ink,5);Ring(48,lilac,2);
        art.Children.Add(new System.Windows.Shapes.Path{Stroke=pearl,StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,
            StrokeEndLineCap=PenLineCap.Round,Data=Geometry.Parse("M15,29 C17,21 22,17 28,16")});
        return art;
    }
    private void ShowLens(IntPtr hwnd,ScreenTarget target,double u,double v){
        CloseInterestLens();
        var win=new Window{Owner=this,Width=86,Height=86,Title="豆龙的放大镜",Left=-10000,Top=-10000,
            ShowInTaskbar=false,Topmost=true,ShowActivated=false,Focusable=false,IsHitTestVisible=false,AllowsTransparency=true,
            Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=LensArt()};
        win.SourceInitialized+=(_,_)=>{
            var handle=new WindowInteropHelper(win).Handle;
            PlaySetWindowLong(handle,-20,PlayGetWindowLong(handle,-20)|0x08000000|0x00000020);
        };
        long start=Environment.TickCount64;int lastX=int.MinValue,lastY=int.MinValue;
        void Tick(){
            if(!ReferenceEquals(_interestLens,win))return;
            long age=Environment.TickCount64-start;
            var screen=target.Bounds;
            if(age>=6200||!ScreenRouteOn()||!SameScreenTarget(hwnd,target)||!LensGeometry.Map(u,v,screen.Left,screen.Top,screen.Width,screen.Height,out var p)){CloseInterestLens();return;}
            var handle=new WindowInteropHelper(win).Handle;
            if(handle==IntPtr.Zero||!GetWindowRect(handle,out var b))return;
            int x=p.X-(int)Math.Round((b.Right-b.Left)*34.0/86.0);
            int y=p.Y-(int)Math.Round((b.Bottom-b.Top)*34.0/86.0);
            win.Opacity=LensGeometry.Fade(age);
            if(x==lastX&&y==lastY)return;
            lastX=x;lastY=y;SetWindowPos(handle,IntPtr.Zero,x,y,0,0,0x0001|0x0004|0x0010);
        }
        var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(50)};
        timer.Tick+=(_,_)=>Tick();win.ContentRendered+=(_,_)=>Tick();
        win.Closed+=(_,_)=>{timer.Stop();if(ReferenceEquals(_interestLens,win))_interestLens=null;};
        _interestClock=timer;_interestLens=win;win.Show();timer.Start();Tick();
    }
    internal static int CheckLensArt(){
        var art=LensArt();return art.Children.Count==6&&!art.IsHitTestVisible&&art.Background==Brushes.Transparent?0:71;
    }
    [StructLayout(LayoutKind.Sequential)] private struct LensPoint{internal int X,Y;}
    [DllImport("user32.dll",EntryPoint="ClientToScreen")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool InterestClientToScreen(IntPtr hwnd,ref LensPoint p);
}
