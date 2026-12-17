using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using Drawing=System.Drawing;
namespace Doulong;
internal sealed partial class PetWindow {
    private Drawing.Point? _toolbarPinned;
    private Drawing.Point _toolbarDragPointer,_toolbarDragOffset;
    private bool _toolbarPress,_toolbarMoving;
    private void EnableToolbarDrag(Border grip){
        grip.Cursor=Cursors.SizeAll;
        var pulse=new DispatcherTimer(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(20)};
        IntPtr MenuHandle()=>PresentationSource.FromVisual(_menu) is HwndSource source?source.Handle:IntPtr.Zero;
        void End(){_toolbarPress=false;_toolbarMoving=false;pulse.Stop();}
        void Move(){
            if(!_toolbarPress||!_menu.IsOpen||Forms.Control.MouseButtons.HasFlag(Forms.MouseButtons.Left)==false){End();return;}
            var pointer=Forms.Cursor.Position;
            if(!_toolbarMoving){
                var slop=Forms.SystemInformation.DragSize;
                if(Math.Abs(pointer.X-_toolbarDragPointer.X)<Math.Max(2,slop.Width/2)&&
                   Math.Abs(pointer.Y-_toolbarDragPointer.Y)<Math.Max(2,slop.Height/2))return;
                _toolbarMoving=true;
                foreach(var child in _menu.Items.OfType<MenuItem>())child.IsSubmenuOpen=false;
            }
            var hwnd=MenuHandle();if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var box))return;
            var pos=ClampToolbarPoint(new(pointer.X-_toolbarDragOffset.X,pointer.Y-_toolbarDragOffset.Y),
                Forms.Screen.FromPoint(pointer).WorkingArea,box.Right-box.Left,box.Bottom-box.Top);
            if(pos==_toolbarPinned&&box.Left==pos.X&&box.Top==pos.Y)return;
            SetWindowPos(hwnd,IntPtr.Zero,pos.X,pos.Y,0,0,0x0001|0x0004|0x0010);
            _toolbarPinned=pos;
        }
        grip.PreviewMouseLeftButtonDown+=(_,e)=>{
            var hwnd=MenuHandle();if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var box))return;
            var point=Forms.Cursor.Position;
            _toolbarDragPointer=point;_toolbarDragOffset=new(point.X-box.Left,point.Y-box.Top);
            _toolbarPress=true;_toolbarMoving=false;
            e.Handled=true;pulse.Start();
        };
        _menu.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,new MouseButtonEventHandler((_,e)=>{
            if(!_toolbarPress)return;
            e.Handled=true;End();
        }),true);
        pulse.Tick+=(_,_)=>Move();
        _menu.Closed+=(_,_)=>End();
        _menu.Opened+=(_,_)=>Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>{
            if(!_menu.IsOpen||_toolbarMoving||_toolbarPinned is not Drawing.Point pinned)return;
            var hwnd=MenuHandle();if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var box))return;
            var pos=ClampToolbarPoint(pinned,Forms.Screen.FromPoint(pinned).WorkingArea,
                box.Right-box.Left,box.Bottom-box.Top);
            SetWindowPos(hwnd,IntPtr.Zero,pos.X,pos.Y,0,0,0x0001|0x0004|0x0010);
            _toolbarPinned=pos;
        }));
        Closed+=(_,_)=>End();
    }
    private static Drawing.Point ClampToolbarPoint(Drawing.Point point,Drawing.Rectangle work,int width,int height)=>
        new(Math.Clamp(point.X,work.Left,Math.Max(work.Left,work.Right-Math.Max(0,width))),
            Math.Clamp(point.Y,work.Top,Math.Max(work.Top,work.Bottom-Math.Max(0,height))));
}
