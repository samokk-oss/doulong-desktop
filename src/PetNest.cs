using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Globalization;
using System.Windows.Input;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Forms=System.Windows.Forms;

namespace Doulong;
internal sealed partial class PetWindow {
    private const string NestAtlas="Doulong-Nest-Sleep-Atlas.png";
    private enum NestPhase { Awake, Walking, Settling, Asleep, Waking }
    private NestPhase _nestPhase;
    private Frame[]? _nestFrames;
    private Forms.Screen? _nestScreen;
    private int _nestGoal,_nestFrame=-1;
    private long _nestPhaseAt,_nestNext=Environment.TickCount64+8000,_nestRestRefusalAt=-10_000;
    private MenuItem? _nestAction,_autoNest;
    private bool NestActive=>_nestPhase!=NestPhase.Awake;
    private double _nestHomeRatio=.82,_nestDragRatio;
    private string? _nestHomeMonitor,_nestWalkFrom,_nestWalkInto;
    private sealed record NestHome(string Monitor,double Ratio);
    private static string NestHomeFile=>Path.ChangeExtension(NestPositionFile,"home.v2.json");
    private static bool SafeNestMonitor(string? screen)=>!string.IsNullOrWhiteSpace(screen)&&screen.Length<=128&&screen.All(c=>!char.IsControl(c));
    private static bool UsableNestHome(NestHome? home)=>home is not null&&SafeNestMonitor(home.Monitor)&&double.IsFinite(home.Ratio)&&home.Ratio>=0&&home.Ratio<=1;
    private bool _nestPointerDown,_nestDragging;
    private System.Drawing.Point _nestPointerStart;
    private Forms.Screen? _nestDragScreen;
    private int _nestPointerOffset;
    private static string NestPositionFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","nest-x.v1");
    private static string NestAutoOff=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","auto-energy-rest.off");
    private void ConfigureNest(MenuItem play){
        try{
            var f=new FileInfo(NestPositionFile);
            if(f.Exists && f.Length<=64&&(f.Attributes&FileAttributes.ReparsePoint)==0&&
                double.TryParse(File.ReadAllText(f.FullName),NumberStyles.Float,CultureInfo.InvariantCulture,out double value)&&double.IsFinite(value))
                _nestHomeRatio=Math.Clamp(value,0,1);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        try{
            var f=new FileInfo(NestHomeFile);
            if(f.Exists&&f.Length<=512&&(f.Attributes&FileAttributes.ReparsePoint)==0&&
                JsonSerializer.Deserialize<NestHome>(File.ReadAllText(f.FullName)) is NestHome home&&UsableNestHome(home)){
                _nestHomeMonitor=home.Monitor;_nestHomeRatio=home.Ratio;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
        bool available=File.Exists(Path.Combine(AppContext.BaseDirectory,"Art","interactions",NestAtlas));
        _nestAction=new MenuItem{Header="回小窝休息",IsEnabled=available};
        _nestAction.Click+=(_,_)=>Dispatcher.BeginInvoke(new Action(()=>{
            if(NestActive)WakeNest(Environment.TickCount64,true);else RequestNest(Environment.TickCount64,true);
        }));
        play.Items.Add(_nestAction);
        _autoNest=new MenuItem{Header="精力低时自动回窝",IsCheckable=true,IsChecked=!File.Exists(NestAutoOff),IsEnabled=available};
        _autoNest.Click+=(_,_)=>{
            try{
                if(_autoNest.IsChecked)File.Delete(NestAutoOff);
                else{Directory.CreateDirectory(Path.GetDirectoryName(NestAutoOff)!);File.WriteAllText(NestAutoOff,"1");}
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){_autoNest.IsChecked=!File.Exists(NestAutoOff);}
        };
        play.Items.Add(_autoNest);ConfigureEmptyNest();
    }

    private static int NestHomeX(WorkArea work,int width,double ratio=.82)=>work.Left+(int)Math.Round(Math.Max(0,work.Right-work.Left-width)*Math.Clamp(ratio,0,1));
    private static double NestRatioAt(WorkArea work,int width,int x){
        int travel=Math.Max(0,work.Right-work.Left-width);
        return travel==0?0:Math.Clamp((x-(double)work.Left)/travel,0,1);
    }
    private static bool NestIsDrag(System.Drawing.Point from,System.Drawing.Point to,int thresholdX,int thresholdY)=>
        Math.Abs(to.X-from.X)>=Math.Max(2,thresholdX)||Math.Abs(to.Y-from.Y)>=Math.Max(2,thresholdY);
    private bool NestBusy()=>BowlEatingActive||ActivityAway||_play!=Game.None||_thinkingToken!=0||_dragging||_menu.IsOpen||_chatPanel?.IsVisible==true||
        _notebook?.IsVisible==true||_sizeDialog?.IsVisible==true||_chanceDialog?.IsVisible==true||_state=="dizzy";

    private static Frame[]? LoadNestFrames(){
        try{
            using var input=File.OpenRead(Path.Combine(AppContext.BaseDirectory,"Art","interactions",NestAtlas));
            var sheet=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            int w=sheet.PixelWidth/4,h=sheet.PixelHeight/2;
            if(w<80||h<80||w>1350||h>1350||sheet.PixelWidth%4!=0||sheet.PixelHeight%2!=0)return null;
            var floor=AlphaBottom(new CroppedBitmap(sheet,new Int32Rect(0,0,w,h)));
            if(floor<h*.45)return null;
            const int outW=192,outH=208,baseRow=203;
            double scale=Math.Min(190d/w,baseRow/(double)floor);
            var frames=new Frame[8];
            for(int i=0;i<8;i++){
                var crop=new CroppedBitmap(sheet,new Int32Rect(i%4*w,i/4*h,w,h));
                if(AlphaBottom(crop)<h*.45)return null;
                var drawing=new DrawingVisual();
                using(var dc=drawing.RenderOpen())dc.DrawImage(crop,new System.Windows.Rect((outW-w*scale)/2,baseRow-floor*scale,w*scale,h*scale));
                var b=new RenderTargetBitmap(outW,outH,96,96,PixelFormats.Pbgra32);
                b.Render(drawing);b.Freeze();frames[i]=new Frame(b,100,baseRow);
            }
            return frames;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException){return null;}
    }

    private Forms.Screen? ResolveNestHome(Forms.Screen? initial=null){
        var screens=Forms.Screen.AllScreens;
        if(_nestHomeMonitor is null){
            var chosen=initial??Forms.Screen.PrimaryScreen??screens.FirstOrDefault();
            if(chosen is not null){_nestHomeMonitor=chosen.DeviceName;SaveNestPosition();}
            return chosen;
        }
        return screens.FirstOrDefault(x=>x.DeviceName==_nestHomeMonitor)??Forms.Screen.PrimaryScreen??screens.FirstOrDefault();
    }
    private static bool NestCanWalk(WorkArea a,WorkArea b,int y,int intoY,int direction)=>
        TaskbarLane.AreSideNeighbors(a,b,direction)&&TaskbarLane.CanBridge(a,b,y,intoY,direction);
    private static Forms.Screen? NestNextScreen(Forms.Screen source,Forms.Screen home,int width,int height){
        var list=Forms.Screen.AllScreens;
        var seen=new HashSet<string>{source.DeviceName};
        var queue=new Queue<(Forms.Screen current,Forms.Screen? first)>();queue.Enqueue((source,null));
        while(queue.TryDequeue(out var step)){
            if(step.current.DeviceName==home.DeviceName)return step.first;
            if(GetLane(step.current,width,height) is not int lane)continue;
            foreach(var next in list){
                if(seen.Contains(next.DeviceName)||GetLane(next,width,height) is not int otherY)continue;
                int direction=next.Bounds.Left<step.current.Bounds.Left?-1:1;
                if(!NestCanWalk(AsWorkArea(step.current.WorkingArea),AsWorkArea(next.WorkingArea),lane,otherY,direction))continue;
                seen.Add(next.DeviceName);queue.Enqueue((next,step.first??next));
            }
        }
        return null;
    }
    private static bool AutoNestDue(int energy)=>energy<25;
    private static bool CanNestRest(int energy)=>energy<85;
    private static bool NestRestComplete(int energy)=>energy>=100;
    private void RefuseNestRest(long now){
        if(now-_nestRestRefusalAt<3500)return;
        _nestRestRefusalAt=now;
        AppendPersistentBubble("我还精神着呢，先不睡啦。");
    }
    private void RequestNest(long now,bool manual=false){
        if(!CanNestRest(DoulongEnergy())){if(manual)RefuseNestRest(now);return;}
        if(NestBusy()||!TryGetPetRect(out var rect))return;
        _nestFrames??=LoadNestFrames();
        if(_nestFrames is null){_nestNext=now+720000;if(_nestAction is not null)_nestAction.IsEnabled=false;if(_autoNest is not null)_autoNest.IsEnabled=false;return;}
        var screen=Forms.Screen.FromRectangle(rect);
        var home=ResolveNestHome(screen);if(home is null)return;
        var work=AsWorkArea(home.WorkingArea);
        if(!RoamGeometry.CanFit(work,rect.Width,rect.Height)||GetLane(home,rect.Width,rect.Height) is null||
            (home.DeviceName!=screen.DeviceName&&NestNextScreen(screen,home,rect.Width,rect.Height) is null))return;
        EndRoam(now);_nestScreen=home;_nestWalkFrom=screen.DeviceName;_nestWalkInto=null;
        _nestGoal=NestHomeX(work,rect.Width,_nestHomeRatio);_nestPhase=NestPhase.Walking;
        _nestPhaseAt=now;_nestFrame=-1;_nestNext=now+20_000;
        if(_nestAction is not null)_nestAction.Header="叫醒豆龙";
        SetState(_nestGoal<rect.X?"left":"right",now);
    }

    private void WakeNest(long now,bool animate=false){
        _nestDropScreen=null;
        if(!NestActive)return;
        if(animate&&(_nestPhase is NestPhase.Asleep or NestPhase.Settling)){
            _nestPhase=NestPhase.Waking;_nestPhaseAt=now;PaintNest(7);return;
        }
        _nestPhase=NestPhase.Awake;_nestScreen=null;_nestWalkFrom=null;_nestWalkInto=null;_nestFrame=-1;_nestNext=now+20_000;
        if(_nestAction is not null)_nestAction.Header="回小窝休息";
        SaveCareIfChanged();
        EndRoam(now);SetState("idle",now);_nextRoam=now+4500;
    }

    private void PaintNest(int frame){
        if(_nestFrame==frame||_nestFrames is null)return;
        _nestFrame=frame;SetRenderedFrame(_nestFrames[frame]);
    }
    private static int NestSleepFrame(long elapsed)=>(elapsed%3200) switch {<900=>4,<1750=>5,<2600=>6,_=>5};
    private bool UpdateNest(long now){
        if(_nestPhase==NestPhase.Awake){
            if(_nestDropScreen is not null&&TrySettleNestDrop(now))return true;
            if(_nestPointerDown){if(_goalX is not null)EndRoam(now);return true;}
            if(_autoNest is {IsEnabled:true,IsChecked:true}&&now>=_nestNext&&AutoNestDue(DoulongEnergy())){
                _nestNext=now+3500;
                RequestNest(now);
            }
            return false;
        }
        if(!TryGetPetRect(out var rect)||_nestScreen is null){WakeNest(now);return false;}
        var actual=Forms.Screen.FromRectangle(rect);
        if(_nestPhase==NestPhase.Walking){
            if(_menu.IsOpen)return true;
            if(NestBusy()||!CanNestRest(DoulongEnergy())||now-_nestPhaseAt>=180000){WakeNest(now);return false;}
            var displays=Forms.Screen.AllScreens;
            var home=displays.FirstOrDefault(s=>s.DeviceName==_nestScreen.DeviceName);
            var from=displays.FirstOrDefault(s=>s.DeviceName==_nestWalkFrom);
            if(home is null||from is null||GetLane(from,rect.Width,rect.Height) is not int lane){WakeNest(now);return false;}
            bool onHome=from.DeviceName==home.DeviceName;
            int goal;
            Forms.Screen? across=null;
            if(onHome){goal=NestHomeX(AsWorkArea(home.WorkingArea),rect.Width,_nestHomeRatio);}
            else{
                across=_nestWalkInto is null?NestNextScreen(from,home,rect.Width,rect.Height):
                    displays.FirstOrDefault(s=>s.DeviceName==_nestWalkInto);
                if(across is null||GetLane(across,rect.Width,rect.Height) is not int acrossY){WakeNest(now);return false;}
                int direction=across.Bounds.Left<from.Bounds.Left?-1:1;
                if(!NestCanWalk(AsWorkArea(from.WorkingArea),AsWorkArea(across.WorkingArea),lane,acrossY,direction)){
                    WakeNest(now);return false;
                }
                _nestWalkInto=across.DeviceName;
                goal=TaskbarLane.TransferEdgeX(AsWorkArea(across.WorkingArea),rect.Width,direction,entering:true);
            }
            string pose=goal<rect.X?"left":"right";
            if(goal!=rect.X&&_state!=pose)SetState(pose,now);
            int next=RoamGeometry.Step(rect.X,goal,6);
            MoveNative(next,lane);
            if(next==goal){
                if(onHome){
                    _nestScreen=home;_nestPhase=NestPhase.Settling;_nestPhaseAt=now;PaintNest(1);UpdateEmptyNest();
                }else{_nestWalkFrom=across!.DeviceName;_nestWalkInto=null;}
            }else if(now>=_frameUntil){_index=(_index+1)%_strips[_state].Length;ShowFrame(now);}
            return true;
        }
        if(actual.DeviceName!=_nestScreen.DeviceName||actual.Bounds!=_nestScreen.Bounds||
            GetLane(actual,rect.Width,rect.Height) is not int y){WakeNest(now);return false;}
        if(_nestPhase==NestPhase.Waking){
            if(now-_nestPhaseAt>=450){WakeNest(now);return false;}
            PaintNest(7);return true;
        }
        if(rect.Y!=y||rect.X!=NestHomeX(AsWorkArea(actual.WorkingArea),rect.Width,_nestHomeRatio)){WakeNest(now);return false;}
        long age=now-_nestPhaseAt;
        if(_nestPhase==NestPhase.Settling){
            if(age<1150){PaintNest(age<350?1:age<750?2:3);return true;}
            _nestPhase=NestPhase.Asleep;_nestPhaseAt=now;age=0;
        }
        if(NestRestComplete(DoulongEnergy())){WakeNest(now,true);return true;}
        PaintNest(NestSleepFrame(age));return true;
    }

    private Window? _emptyNest;
    private System.Windows.Interop.HwndSource? _emptyNestSource;
    private byte[]? _nestMask;
    private System.Drawing.Rectangle? _emptyNestPlacement;
    private readonly System.Windows.Threading.DispatcherTimer _emptyNestClock=
        new(System.Windows.Threading.DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(230)};
    private bool _emptyNestDraining;
    private bool EmptyNestWanted=>_nestPhase is NestPhase.Awake or NestPhase.Walking;

    private void ConfigureEmptyNest(){
        _emptyNestClock.Tick+=(_,_)=>UpdateEmptyNest();
        ContentRendered+=(_,_)=>{_emptyNestClock.Start(); Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded,new Action(UpdateEmptyNest));};
        Closed+=(_,_)=>{_emptyNestDraining=true;_emptyNestClock.Stop();_emptyNest?.Close();_emptyNest=null;};
    }
    private void UpdateEmptyNest(){
        if(_emptyNestDraining)return;
        if(!EmptyNestWanted||!TryGetPetRect(out var pet)){
            if(_emptyNest?.IsVisible==true)_emptyNest.Hide();
            _emptyNestPlacement=null;return;
        }
        if(_nestFrames is null){
            if(_nestArtTried)return;
            _nestArtTried=true;_nestFrames=LoadNestFrames();
            if(_nestFrames is null)return;
        }
        var screen=_nestPointerDown&&_nestDragScreen is not null?_nestDragScreen:ResolveNestHome(Forms.Screen.FromRectangle(pet));
        if(screen is null)return;
        var work=AsWorkArea(screen.WorkingArea);
        if(!RoamGeometry.CanFit(work,pet.Width,pet.Height)||GetLane(screen,pet.Width,pet.Height) is not int y){
            if(_emptyNest?.IsVisible==true)_emptyNest.Hide();
            _emptyNestPlacement=null;return;
        }
        var rect=new System.Drawing.Rectangle(NestHomeX(work,pet.Width,_nestPointerDown?_nestDragRatio:_nestHomeRatio),y,pet.Width,pet.Height);
        if(_emptyNest is null){
            var empty=_nestFrames[0];
            var bitmap=new FormatConvertedBitmap(empty.Bitmap,PixelFormats.Bgra32,null,0);
            _nestMask=new byte[bitmap.PixelWidth*bitmap.PixelHeight*4];
            bitmap.CopyPixels(_nestMask,bitmap.PixelWidth*4,0);
            var art=new Image{Source=empty.Bitmap,Stretch=Stretch.Uniform};
            var shift=new TranslateTransform();
            art.RenderTransform=shift;
            art.SizeChanged+=(_,_)=>shift.Y=TaskbarLane.FootShift(empty.Bitmap.PixelHeight,empty.AlphaBottom,art.ActualHeight);
            var wrap=new Grid{ClipToBounds=true};wrap.Children.Add(art);
            var window=new Window{Title="豆龙的小窝",WindowStyle=WindowStyle.None,AllowsTransparency=true,
                ShowActivated=false,ShowInTaskbar=false,Focusable=false,Topmost=true,ResizeMode=ResizeMode.NoResize,
                WindowStartupLocation=WindowStartupLocation.Manual,Left=-10000,Top=-10000,
                Width=Width,Height=Height,Background=Brushes.Transparent,Content=wrap};
            window.PreviewMouseLeftButtonDown+=(_,e)=>{
                if(ActivityAway||NestActive||_nestPointerDown||_emptyNestPlacement is not System.Drawing.Rectangle bounds)return;
                _nestPointerStart=Forms.Cursor.Position;
                _nestPointerOffset=Math.Clamp(_nestPointerStart.X-bounds.Left,0,Math.Max(0,bounds.Width-1));
                _nestDragScreen=Forms.Screen.FromRectangle(bounds);_nestDragRatio=_nestHomeRatio;
                if(!wrap.CaptureMouse()){_nestDragScreen=null;return;}
                _nestPointerDown=true;_nestDragging=false;e.Handled=true;
            };
            window.PreviewMouseMove+=(_,e)=>{
                if(!_nestPointerDown)return;
                if(ActivityAway||e.LeftButton!=MouseButtonState.Pressed){EndNestPointer(wrap,false);return;}
                UpdateNestDrag(Forms.Cursor.Position);e.Handled=true;
            };
            window.PreviewMouseLeftButtonUp+=(_,e)=>{
                if(!_nestPointerDown)return;
                UpdateNestDrag(Forms.Cursor.Position);EndNestPointer(wrap,true);e.Handled=true;
            };
            wrap.LostMouseCapture+=(_,_)=>EndNestPointer(wrap,false);
            window.SourceInitialized+=(_,_)=>{
                var handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
                PlaySetWindowLong(handle,-20,PlayGetWindowLong(handle,-20)|0x08000000|0x80);
                _emptyNestSource=System.Windows.Interop.HwndSource.FromHwnd(handle);
                _emptyNestSource?.AddHook(EmptyNestHit);
            };
            window.Closed+=(_,_)=>{_emptyNestSource?.RemoveHook(EmptyNestHit);_emptyNestSource=null;_emptyNest=null;_emptyNestPlacement=null;};
            _emptyNest=window;
        }
        bool showing=!_emptyNest.IsVisible;
        if(showing)_emptyNest.Show();
        var hwnd=new System.Windows.Interop.WindowInteropHelper(_emptyNest).Handle;
        if(hwnd==IntPtr.Zero)return;
        int style=PlayGetWindowLong(hwnd,-20);
        int wanted=ActivityAway?style|0x20:style&~0x20;
        if(style!=wanted)PlaySetWindowLong(hwnd,-20,wanted);
        if(showing||_emptyNestPlacement!=rect||NestIsAbovePet(hwnd)){
            // Place the empty bed behind the pet, not above it, even after farm and DPI transitions.
            SetWindowPos(hwnd,_handle==IntPtr.Zero?new IntPtr(-1):_handle,rect.X,rect.Y,rect.Width,rect.Height,0x0010|0x0200);
            _emptyNestPlacement=rect;
        }
    }
    private void UpdateNestDrag(System.Drawing.Point current){
        if(_nestDragScreen is null||_emptyNestPlacement is not System.Drawing.Rectangle bounds)return;
        var threshold=Forms.SystemInformation.DragSize;
        if(!_nestDragging&&!NestIsDrag(_nestPointerStart,current,threshold.Width/2,threshold.Height/2))return;
        _nestDragging=true;
        var pointer=Forms.Screen.FromPoint(current);
        if(pointer.DeviceName!=_nestDragScreen.DeviceName){
            int direction=pointer.Bounds.Left<_nestDragScreen.Bounds.Left?-1:1;
            if(TaskbarLane.AreSideNeighbors(AsWorkArea(_nestDragScreen.Bounds),AsWorkArea(pointer.Bounds),direction)&&
                TaskbarLane.PointerEntered(AsWorkArea(pointer.Bounds),current.X,current.Y)&&GetLane(pointer,bounds.Width,bounds.Height) is not null)
                _nestDragScreen=pointer;
        }
        _nestDragRatio=NestRatioAt(AsWorkArea(_nestDragScreen.WorkingArea),bounds.Width,current.X-_nestPointerOffset);
        UpdateEmptyNest();
    }
    private void EndNestPointer(UIElement target,bool clickAllowed){
        if(!_nestPointerDown)return;
        bool moved=_nestDragging;var chosen=_nestDragScreen;
        _nestPointerDown=false;_nestDragging=false;_nestDragScreen=null;
        if(target.IsMouseCaptured)target.ReleaseMouseCapture();
        if(moved&&clickAllowed&&chosen is not null){_nestHomeMonitor=chosen.DeviceName;_nestHomeRatio=_nestDragRatio;SaveNestPosition();}
        if(moved)UpdateEmptyNest();
        else if(clickAllowed&&!ActivityAway&&!NestActive)RequestNest(Environment.TickCount64);
    }
    private void SaveNestPosition(){
        string? tmp=null;
        try{
            if(!SafeNestMonitor(_nestHomeMonitor))return;var dir=Directory.CreateDirectory(Path.GetDirectoryName(NestHomeFile)!);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0||(File.Exists(NestHomeFile)&&(File.GetAttributes(NestHomeFile)&FileAttributes.ReparsePoint)!=0))return;
            tmp=Path.Combine(dir.FullName,"nest-home-"+Guid.NewGuid().ToString("N")+".tmp");
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                var bytes=JsonSerializer.SerializeToUtf8Bytes(new NestHome(_nestHomeMonitor!,_nestHomeRatio));
                stream.Write(bytes);stream.Flush(true);
            }
            File.Move(tmp,NestHomeFile,true);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        finally{if(tmp is not null){try{File.Delete(tmp);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}}
    }
    private bool NestIsAbovePet(IntPtr bed){
        if(_handle==IntPtr.Zero)return false;
        // Search upward from the pet; among sibling topmost windows it must not encounter the bed.
        IntPtr n=GetNestNeighbor(_handle,3);
        for(int i=0;i<128&&n!=IntPtr.Zero;i++,n=GetNestNeighbor(n,3))if(n==bed)return true;
        return false;
    }
    [DllImport("user32.dll",EntryPoint="GetWindow")]private static extern IntPtr GetNestNeighbor(IntPtr handle,uint command);
    private bool _nestArtTried;
    private IntPtr EmptyNestHit(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled){
        if(msg!=0x84)return IntPtr.Zero;
        handled=true;
        if(ActivityAway||NestActive||_nestMask is null||!GetWindowRect(hwnd,out var r))return new IntPtr(-1);
        long raw=lParam.ToInt64();int x=(short)(raw&0xffff)-r.Left,y=(short)((raw>>16)&0xffff)-r.Top;
        int w=r.Right-r.Left,h=r.Bottom-r.Top;if(w<=0||h<=0)return new IntPtr(-1);
        double scale=Math.Min(w/192d,h/208d),spaceX=(w-192*scale)*.5,spaceY=(h-208*scale)*.5+h*5d/208;
        int px=(int)Math.Floor((x-spaceX)/scale),py=(int)Math.Floor((y-spaceY)/scale);
        return px>=0&&px<192&&py>=0&&py<208&&_nestMask[(py*192+px)*4+3]>=24?new IntPtr(1):new IntPtr(-1);
    }

    private string? _nestDropScreen;
    private static bool NestDropHits(System.Drawing.Rectangle pet,System.Drawing.Rectangle bed){
        if(pet.Width<=0||pet.Height<=0||bed.Width<=0||bed.Height<=0)return false;
        int center=pet.Left+pet.Width/2;
        int lip=Math.Max(1,(int)Math.Round(bed.Width*.20));
        return center>=bed.Left+lip&&center<=bed.Right-lip&&
            Math.Abs((long)pet.Bottom-bed.Bottom)<=Math.Max(2,bed.Height/18)&&
            Math.Min(pet.Right,bed.Right)-Math.Max(pet.Left,bed.Left)>=Math.Min(pet.Width,bed.Width)*.6;
    }
    private bool NestDropAnchor(Forms.Screen requested,out int x,out int y){
        x=y=0;
        if(NestActive||NestBusy()||_nestPointerDown||_emptyNest is not {IsVisible:true}||_nestFrames is null||
            !TryGetPetRect(out var pet)||Forms.Screen.FromRectangle(pet).DeviceName!=requested.DeviceName||
            ResolveNestHome(requested)?.DeviceName!=requested.DeviceName)return false;
        var work=AsWorkArea(requested.WorkingArea);
        if(!RoamGeometry.CanFit(work,pet.Width,pet.Height)||GetLane(requested,pet.Width,pet.Height) is not int lane)return false;
        x=NestHomeX(work,pet.Width,_nestHomeRatio);y=lane;
        return NestDropHits(pet,new System.Drawing.Rectangle(x,y,pet.Width,pet.Height));
    }
    private void QueueNestDrop(Forms.Screen requested){
        _nestDropScreen=NestDropAnchor(requested,out _,out _)?requested.DeviceName:null;
    }
    private bool TrySettleNestDrop(long now){
        var device=_nestDropScreen;_nestDropScreen=null;
        var screen=Array.Find(Forms.Screen.AllScreens,s=>s.DeviceName==device);
        if(screen is null||!NestDropAnchor(screen,out var x,out var y))return false;
        if(!CanNestRest(DoulongEnergy())){RefuseNestRest(now);return false;}
        EndRoam(now);
        MoveNative(x,y);
        _nestScreen=screen;_nestGoal=x;_nestFrame=-1;_nestPhaseAt=now;_nestNext=now+720000;
        _nestPhase=NestPhase.Settling;
        if(_nestAction is not null)_nestAction.Header="叫醒豆龙";
        PaintNest(1);UpdateEmptyNest();return true;
    }
    internal static int CheckNestLogic(){
        if(!AutoNestDue(0)||!AutoNestDue(24)||AutoNestDue(25)||AutoNestDue(100)||
            !CanNestRest(84)||CanNestRest(85)||CanNestRest(100)||NestRestComplete(99)||!NestRestComplete(100))return 90;
        var nap=new DoulongCareClock(new(55,73,24));
        for(int i=0;i<228;i++)nap.Advance(1000,true);
        if(nap.State.Energy!=100||nap.State.Fullness!=55||nap.State.Mood!=73||AutoNestDue(nap.State.Energy))return 91;
        var bed=new System.Drawing.Rectangle(-540,800,144,156);
        if(!NestDropHits(new(-540,800,144,156),bed)||!NestDropHits(new(-505,800,144,156),bed)||
            NestDropHits(new(-475,800,144,156),bed)||NestDropHits(new(-630,800,144,156),bed)||
            NestDropHits(new(-540,750,144,156),bed)||NestDropHits(new(-750,800,144,156),bed))return 94;
        if(NestSleepFrame(0)!=4||NestSleepFrame(1000)!=5||NestSleepFrame(1800)!=6||NestSleepFrame(3200)!=4)return 98;
        var work=new WorkArea(-1920,0,0,1040);
        int x=NestHomeX(work,144);
        if(x<work.Left||x+144>work.Right||RoamGeometry.Step(work.Left,x,6)!=work.Left+6)return 99;
        for(int i=-2100;i<=100;i+=7){
            double ratio=NestRatioAt(work,144,i);int pos=NestHomeX(work,144,ratio);
            if(pos!=Math.Clamp(i,work.Left,work.Right-144))return 96;
        }
        if(NestIsDrag(new(20,20),new(21,21),3,3)||!NestIsDrag(new(20,20),new(320,20),3,3))return 95;
        var left=new WorkArea(-1920,0,0,1040);var right=new WorkArea(0,0,1920,1040);
        if(!NestCanWalk(left,right,882,882,1)||!NestCanWalk(right,left,882,882,-1)||
            NestCanWalk(left,right,882,872,1)||NestCanWalk(left,new WorkArea(3,0,1920,1040),882,882,1)||
            NestCanWalk(left,new WorkArea(0,1000,1920,2040),882,882,1))return 92;
        var restored=JsonSerializer.Deserialize<NestHome>(JsonSerializer.Serialize(new NestHome("Display-A",.3)));
        if(!UsableNestHome(restored)||restored!.Monitor!="Display-A"||restored.Ratio!=.3||
            UsableNestHome(new NestHome("",.5))||UsableNestHome(new NestHome("bad",1.4)))return 93;
        return LoadNestFrames() is {Length:8}?0:97;
    }


}
