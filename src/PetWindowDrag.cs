using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Forms=System.Windows.Forms;

namespace Doulong;
internal sealed partial class PetWindow {
    private readonly Dictionary<string,System.Drawing.Point> _uiWindowPositions=new(StringComparer.Ordinal);

    private void UseDragHeader(Window window,FrameworkElement header,string key,Func<bool>? blocked=null)
    {
        header.Cursor=Cursors.SizeAll;
        header.MouseLeftButtonDown+=(_,e)=>{
            if(e.Handled||e.LeftButton!=MouseButtonState.Pressed||blocked?.Invoke()==true)return;
            var hwnd=new WindowInteropHelper(window).Handle;
            if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var before))return;
            e.Handled=true;
            try{window.DragMove();}catch(InvalidOperationException){return;}
            if(GetWindowRect(hwnd,out var after)&&(after.Left!=before.Left||after.Top!=before.Top)){
                _uiWindowPositions[key]=new System.Drawing.Point(after.Left,after.Top);
                RestoreUiWindowPosition(window,key);
            }
        };
        window.ContentRendered+=(_,_)=>RestoreUiWindowPosition(window,key);
    }
    private bool RestoreUiWindowPosition(Window window,string key){
        if(!_uiWindowPositions.TryGetValue(key,out var requested))return false;
        var hwnd=new WindowInteropHelper(window).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var r))return false;
        int width=r.Right-r.Left,height=r.Bottom-r.Top;
        var area=Forms.Screen.FromPoint(new System.Drawing.Point(requested.X+Math.Max(0,width/2),requested.Y+18)).WorkingArea;
        var p=ClampDraggedPanel(area,requested,width,height);
        SetWindowPos(hwnd,IntPtr.Zero,p.X,p.Y,0,0,0x0001|0x0004|0x0010);
        return true;
    }
    private static System.Drawing.Point ClampDraggedPanel(System.Drawing.Rectangle work,System.Drawing.Point requested,int width,int height)
    {
        return new(Math.Clamp(requested.X,work.Left,Math.Max(work.Left,work.Right-width)),
                   Math.Clamp(requested.Y,work.Top,Math.Max(work.Top,work.Bottom-height)));
    }
}
