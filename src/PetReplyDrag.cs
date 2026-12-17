using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace Doulong;

internal sealed partial class PetWindow
{
    private sealed class ReplyDragState
    {
        public bool Manual;
        public bool Moving;
    }

    private static bool FromTitleHandle(Grid title,Button exclusion,Point point)
    {
        if(point.X<0||point.Y<0||point.X>title.ActualWidth||point.Y>title.ActualHeight)return false;
        if(exclusion.Visibility!=Visibility.Visible||exclusion.ActualWidth<=0||exclusion.ActualHeight<=0)return true;
        var corner=exclusion.TranslatePoint(new Point(),title);
        return !new System.Windows.Rect(corner,new Size(exclusion.ActualWidth,exclusion.ActualHeight)).Contains(point);
    }

    private static void WireReplyDrag(Grid title,Button close,Window host,ReplyDragState state,Action changed)
    {
        title.Background??=System.Windows.Media.Brushes.Transparent;
        title.Cursor=Cursors.SizeAll;
        close.Cursor=Cursors.Arrow;
        title.MouseLeftButtonDown+=(_,e)=>{
            if(e.LeftButton!=MouseButtonState.Pressed||!FromTitleHandle(title,close,e.GetPosition(title)))return;
            var hwnd=new WindowInteropHelper(host).Handle;
            if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var before))return;
            e.Handled=true;state.Moving=true;
            try{host.DragMove();}
            catch(InvalidOperationException){}
            finally{
                state.Moving=false;
                if(GetWindowRect(hwnd,out var after)&&(after.Left!=before.Left||after.Top!=before.Top))
                    state.Manual=true;
                if(state.Manual)ClampManualReplyWindow(host);
                changed();
            }
        };
    }

    private static Forms.Screen? ReplyWindowScreen(Window host)
    {
        var hwnd=new WindowInteropHelper(host).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var pos))return null;
        return Forms.Screen.FromRectangle(System.Drawing.Rectangle.FromLTRB(pos.Left,pos.Top,pos.Right,pos.Bottom));
    }

    private static int ClampReplyAxis(int min,int max,int start,int size)=>
        Math.Clamp(start,min,Math.Max(min,max-size));

    private static void ClampManualReplyWindow(Window host)
    {
        var hwnd=new WindowInteropHelper(host).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var pos))return;
        if(ReplyWindowScreen(host) is not Forms.Screen screen)return;
        var a=screen.WorkingArea;
        var p=(x:ClampReplyAxis(a.Left,a.Right,pos.Left,pos.Right-pos.Left), y:ClampReplyAxis(a.Top,a.Bottom,pos.Top,pos.Bottom-pos.Top));
        if(p.x!=pos.Left||p.y!=pos.Top)
            SetWindowPos(hwnd,IntPtr.Zero,p.x,p.y,0,0,0x0001|0x0004|0x0010);
    }
}
