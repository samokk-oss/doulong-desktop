using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Gdi=System.Drawing;
using Forms=System.Windows.Forms;
using GeometryPath=System.Windows.Shapes.Path;

namespace Doulong;

internal sealed partial class PetWindow
{
    internal sealed record ManualRegion(string Device,Gdi.Rectangle Display,Gdi.Rectangle Box);

    internal static Gdi.Rectangle ManualRegionBox(Gdi.Rectangle monitor,Gdi.Point a,Gdi.Point b)
    {
        if(monitor.Width<=0||monitor.Height<=0)return Gdi.Rectangle.Empty;
        int x1=Math.Clamp(a.X,monitor.Left,monitor.Right), x2=Math.Clamp(b.X,monitor.Left,monitor.Right);
        int y1=Math.Clamp(a.Y,monitor.Top,monitor.Bottom), y2=Math.Clamp(b.Y,monitor.Top,monitor.Bottom);
        return Gdi.Rectangle.FromLTRB(Math.Min(x1,x2),Math.Min(y1,y2),Math.Max(x1,x2),Math.Max(y1,y2));
    }

    internal static bool ValidManualRegion(ManualRegion region)=>
        region.Display.Contains(region.Box)&&region.Box.Width>=6&&region.Box.Height>=6&&
        region.Box.Width<=8192&&region.Box.Height<=8192&&(long)region.Box.Width*region.Box.Height<=34_000_000;

    [StructLayout(LayoutKind.Sequential)] private struct ManualNativePoint { internal int X,Y; }
    [DllImport("user32.dll",SetLastError=true)] [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetPhysicalCursorPos(out ManualNativePoint point);

    private Task<ManualRegion?> SelectManualRegion()
    {
        var completion=new TaskCompletionSource<ManualRegion?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var windows=new List<Window>();
        Window? dragging=null;
        Gdi.Point start=default;
        bool done=false;
        void Finish(ManualRegion? value){
            if(done)return;
            done=true;dragging=null;
            foreach(var window in windows.ToArray()){
                if(window.Content is FrameworkElement root&&root.IsMouseCaptured)root.ReleaseMouseCapture();
                if(window.IsLoaded||window.IsVisible)window.Close();
            }
            completion.TrySetResult(value);
        }

        try{
            foreach(var screen in Forms.Screen.AllScreens){
                var display=screen.Bounds;
                if(display.Width<=0||display.Height<=0)continue;
                var canvas=new Canvas{Background=Brushes.Transparent,ClipToBounds=true,Cursor=Cursors.Cross,
                    Focusable=true};
                var veil=new GeometryPath{Fill=new SolidColorBrush(Color.FromArgb(105,16,10,30)),IsHitTestVisible=false};
                var rim=new Border{BorderThickness=new Thickness(2),BorderBrush=Brushes.White,IsHitTestVisible=false,
                    Visibility=Visibility.Collapsed};
                var hint=new Border{CornerRadius=new CornerRadius(13),Background=Tone(37,27,59),
                    Padding=new Thickness(14,8,14,8),IsHitTestVisible=false,
                    Child=PetText("拖动框选  ·  Esc 取消",14,Brushes.White)};
                Canvas.SetLeft(hint,22);Canvas.SetTop(hint,20);
                canvas.Children.Add(veil);canvas.Children.Add(rim);canvas.Children.Add(hint);
                var overlay=new Window{Owner=this,Title="框选截图",Content=canvas,Background=Brushes.Transparent,
                    AllowsTransparency=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                    ShowInTaskbar=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.Manual,
                    Left=-10000,Top=-10000,Width=100,Height=100};
                windows.Add(overlay);
                void Place(){
                    var hwnd=new WindowInteropHelper(overlay).Handle;
                    if(hwnd!=IntPtr.Zero)SetWindowPos(hwnd,IntPtr.Zero,display.Left,display.Top,display.Width,display.Height,0x0004|0x0010);
                }
                void Paint(Gdi.Rectangle? physical=null){
                    var mask=new GeometryGroup{FillRule=FillRule.EvenOdd};
                    mask.Children.Add(new RectangleGeometry(new System.Windows.Rect(0,0,Math.Max(0,canvas.ActualWidth),Math.Max(0,canvas.ActualHeight))));
                    if(physical is Gdi.Rectangle p&&p.Width>0&&p.Height>0){
                        var p1=canvas.PointFromScreen(new Point(p.Left,p.Top));var p2=canvas.PointFromScreen(new Point(p.Right,p.Bottom));
                        var cut=new System.Windows.Rect(p1,p2);
                        mask.Children.Add(new RectangleGeometry(cut));
                        Canvas.SetLeft(rim,cut.Left);Canvas.SetTop(rim,cut.Top);
                        rim.Width=cut.Width;rim.Height=cut.Height;rim.Visibility=Visibility.Visible;
                    }else rim.Visibility=Visibility.Collapsed;
                    veil.Data=mask;
                }
                overlay.SourceInitialized+=(_,_)=>Place();
                overlay.SizeChanged+=(_,_)=>{if(!done)Paint();};
                overlay.Closed+=(_,_)=>{if(!done){windows.Remove(overlay);Finish(null);}};
                overlay.PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Finish(null);}};
                canvas.PreviewMouseRightButtonDown+=(_,e)=>{e.Handled=true;Finish(null);};
                canvas.PreviewMouseLeftButtonDown+=(_,e)=>{
                    if(done||dragging is not null||!GetPhysicalCursorPos(out var pos))return;
                    var point=new Gdi.Point(pos.X,pos.Y);
                    if(!display.Contains(point)||!canvas.CaptureMouse())return;
                    start=point;dragging=overlay;canvas.Focus();hint.Visibility=Visibility.Hidden;e.Handled=true;
                };
                canvas.PreviewMouseMove+=(_,e)=>{
                    if(done||!ReferenceEquals(dragging,overlay)||!GetPhysicalCursorPos(out var p))return;
                    if(e.LeftButton!=MouseButtonState.Pressed){Finish(null);return;}
                    Paint(ManualRegionBox(display,start,new Gdi.Point(p.X,p.Y)));
                };
                canvas.LostMouseCapture+=(_,_)=>{if(!done&&ReferenceEquals(dragging,overlay))Finish(null);};
                canvas.PreviewMouseLeftButtonUp+=(_,e)=>{
                    if(done||!ReferenceEquals(dragging,overlay))return;
                    e.Handled=true;
                    if(!GetPhysicalCursorPos(out var p)){Finish(null);return;}
                    var selected=new ManualRegion(screen.DeviceName,display,ManualRegionBox(display,start,new Gdi.Point(p.X,p.Y)));
                    if(ValidManualRegion(selected)){Finish(selected);return;}
                    dragging=null;canvas.ReleaseMouseCapture();hint.Visibility=Visibility.Visible;Paint();
                };
                overlay.Show();Place();Paint();
            }
            if(windows.Count==0)Finish(null);
        }catch(Exception e) when(e is InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception){Finish(null);}
        return completion.Task;
    }
}
