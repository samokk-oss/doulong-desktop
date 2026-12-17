using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Forms=System.Windows.Forms;
namespace Doulong;
internal sealed partial class PetWindow {
    private static readonly string GlanceFolder=Path.Combine(ChatterPath,"GlanceInbox");
    private static string GlanceFlag=>Path.Combine(ChatterPath,"creative-window-glance.enabled");
    private static string WideGlanceFlag=>Path.Combine(ChatterPath,"foreground-window-glance.enabled");
    private static bool ScreenConsent()=>false;
    private readonly record struct ScreenTarget(uint Owner,IntPtr Monitor,Rectangle Bounds);
    private static bool TryScreenTarget(IntPtr hwnd,out ScreenTarget target){
        target=default;
        if(hwnd==IntPtr.Zero||ChatterForeground()!=hwnd||ChatterProcess(hwnd,out uint pid)==0||pid==0||pid==(uint)Environment.ProcessId||
            !GlanceVisible(hwnd)||GlanceIconic(hwnd)||(GlanceAffinity(hwnd,out uint affinity)&&affinity!=0))return false;
        try{
            using var process=Process.GetProcessById((int)pid);
            if(ChatterPolicy.Scene(process.ProcessName,true) is null)return false;
            var monitor=GlanceMonitor(hwnd,2);
            if(monitor==IntPtr.Zero)return false;
            var bounds=Forms.Screen.FromHandle(hwnd).Bounds;
            if(bounds.Width<128||bounds.Height<80||bounds.Width>8192||bounds.Height>8192||(long)bounds.Width*bounds.Height>34_000_000)return false;
            target=new(pid,monitor,bounds);return true;
        }catch(Exception e) when(e is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception){return false;}
    }
    private static bool SameScreenTarget(IntPtr hwnd,ScreenTarget target)=>TryScreenTarget(hwnd,out var match)&&target==match;
    private static Task<string?> CaptureOneMonitor(IntPtr hwnd, ScreenTarget target, Guid id, CancellationToken ct) => Task.FromResult<string?>(null);
    private static void EraseGlance(string? path){
        if(path is null)return;
        try{File.Delete(path);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    [DllImport("user32.dll",EntryPoint="IsWindowVisible")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GlanceVisible(IntPtr hwnd);
    [DllImport("user32.dll",EntryPoint="IsIconic")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GlanceIconic(IntPtr hwnd);
    [DllImport("user32.dll",EntryPoint="GetWindowDisplayAffinity")] [return:MarshalAs(UnmanagedType.Bool)] private static extern bool GlanceAffinity(IntPtr hwnd,out uint affinity);
    [DllImport("user32.dll",EntryPoint="MonitorFromWindow")] private static extern IntPtr GlanceMonitor(IntPtr hwnd,uint flags);
}
