using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
using D=System.Drawing;

namespace Doulong;
internal sealed record DoulongBowlServing(int Food){
    internal bool Valid=>Food is >=0 and <3;
}
internal sealed partial class PetWindow {
    private sealed record BowlPin(string Screen,double Ratio);
    private BowlPin? _foodBowlPin,_foodBowlDraft;
    private Window? _foodBowlWindow,_foodCursorWindow,_milkPourWindow;
    private DispatcherTimer? _milkPourClock;
    private Grid? _foodBowlPlate;
    private FrameworkElement? _foodBowlFood;
    private Image? _foodBowlImage;
    private BitmapSource? _foodBowlEmpty;
    private BitmapSource?[]? _foodBowlMeals;
    private D.Rectangle _foodBowlBounds;
    private D.Point _foodDragStart;
    private int _foodDragOffset,_foodBowlDraw=-2;
    private bool _foodBowlDragging,_foodBowlPointerDown;
    private int _foodHeld=-1;
    private readonly System.Collections.Generic.List<Window> _foodClickShields=new();
    private bool _foodShieldPress,_foodShieldCancel;
    private Action? _foodPlacementRefresh;
    private long FoodBowlRevision { get; set; }
    private bool FoodBowlBeingDragged=>_foodBowlPointerDown;
    private Border? _foodBowlHighlight;
    private BitmapSource?[]? _bowlIcons;
    private readonly DispatcherTimer _foodBowlClock=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(220)};
    private readonly DispatcherTimer _foodCursorClock=new(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(19)};
    private static string BowlPinFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","food-bowl-x.v1.json");
    private bool HasServedFood=>_milkPourClock?.IsEnabled!=true&&FarmCore().State.Bowl is {Valid:true};
    private bool FoodPlacementAvailable=>_foodHeld<0&&FarmCore().Ready&&FarmCore().State.Bowl is null;
    private bool TryGetFoodBowlTarget(out D.Rectangle bounds){
        bounds=_foodBowlBounds;
        return _foodBowlWindow?.IsVisible==true&&bounds.Width>0&&bounds.Height>0;
    }
    private bool TryConsumeBowlFood(){
        var farm=FarmCore();
        if(farm.State.Bowl is not {Valid:true} serving)return false;
        var food=KitchenMenu[serving.Food];var next=CareClock.State.Change(fullness:food.Fullness,mood:food.Mood);
        if(!farm.SaveBowl(null,0,next,serving))return false;
        CareClock.State=next;RefreshBowlFood();_foodPlacementRefresh?.Invoke();return true;
    }
    private static bool BowlHit(D.Rectangle box,D.Point pointer)=>box.Width>0&&box.Height>0&&
        Math.Pow((pointer.X-(box.Left+box.Width*.5))/(box.Width*.38),2)+Math.Pow((pointer.Y-(box.Top+box.Height*.54))/(box.Height*.28),2)<=1;
    private static BowlPin? ValidBowlPin(BowlPin? p)=>p is not null&&!string.IsNullOrWhiteSpace(p.Screen)&&p.Screen.Length<=128&&
        !p.Screen.Any(char.IsControl)&&double.IsFinite(p.Ratio)&&p.Ratio is >=0 and <=1?p:null;
    private void WriteBowlPin(){
        if(ValidBowlPin(_foodBowlPin) is null)return;
        string? tmp=null;
        try{
            var dir=Directory.CreateDirectory(Path.GetDirectoryName(BowlPinFile)!);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0||(File.Exists(BowlPinFile)&&(File.GetAttributes(BowlPinFile)&FileAttributes.ReparsePoint)!=0))return;
            tmp=Path.Combine(dir.FullName,Guid.NewGuid().ToString("N")+".bowl.tmp");
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(stream,_foodBowlPin);stream.Flush(true);
            }
            File.Move(tmp,BowlPinFile,true);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        finally{if(tmp is not null)try{File.Delete(tmp);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}
    }
    private void ConfigureFoodBowl(){
        try{
            var f=new FileInfo(BowlPinFile);
            if(f.Exists&&f.Length<512&&(f.Attributes&FileAttributes.ReparsePoint)==0)
                _foodBowlPin=ValidBowlPin(JsonSerializer.Deserialize<BowlPin>(File.ReadAllText(f.FullName)));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
        _foodBowlClock.Tick+=(_,_)=>UpdateFoodBowl();
        _foodCursorClock.Tick+=(_,_)=>UpdateFoodCursor();
        ContentRendered+=(_,_)=>{
            _foodBowlClock.Start();
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(UpdateFoodBowl));
        };
        Closed+=(_,_)=>{_foodBowlClock.Stop();StopFoodCursor();StopMilkPour();_foodBowlWindow?.Close();};
    }
    private static Window BowlOverlay(string title,double w,double h,UIElement child,bool passthrough){
        var win=new Window{Title=title,Width=w,Height=h,Left=-10000,Top=-10000,WindowStyle=WindowStyle.None,
            ResizeMode=ResizeMode.NoResize,Background=Brushes.Transparent,AllowsTransparency=true,ShowActivated=false,
            ShowInTaskbar=false,Topmost=true,Focusable=false,Content=child};
        win.SourceInitialized+=(_,_)=>{
            var hwnd=new WindowInteropHelper(win).Handle;
            PlaySetWindowLong(hwnd,-20,PlayGetWindowLong(hwnd,-20)|0x08000080|(passthrough?0x20:0));
        };
        return win;
    }
    private FrameworkElement FoodGlyph(int i,double size){
        _bowlIcons??=ReadKitchenIcons();
        return (_bowlIcons[i]??KitchenImage(KitchenMenu[i].Art)) is BitmapSource b
            ?new Image{Source=b,Width=size,Height=size,Stretch=Stretch.Uniform,IsHitTestVisible=false}
            :new TextBlock{Text=KitchenMenu[i].Emoji,FontFamily=new FontFamily("Segoe UI Emoji"),Width=size,Height=size,
                FontSize=size*.61,TextAlignment=TextAlignment.Center,IsHitTestVisible=false};
    }
    private void CreateFoodBowl(){
        var contents=new Grid{ClipToBounds=true,Background=Brushes.Transparent};_foodBowlPlate=contents;
        if(KitchenImage("Doulong-Food-Bowl.png") is BitmapSource art){
            var shift=new TranslateTransform();
            var image=new Image{Source=art,Stretch=Stretch.Uniform,RenderTransform=shift,IsHitTestVisible=false};
            try{
                void AlignImage(){
                    if(image.Source is not BitmapSource shown)return;
                    int bottom=AlphaBottom(shown);
                    double renderedHeight=Math.Min(image.ActualHeight,image.ActualWidth*shown.Height/shown.Width);
                    shift.Y=TaskbarLane.FootShift(shown.PixelHeight,bottom,renderedHeight);
                }
                image.SizeChanged+=(_,_)=>AlignImage();
            }catch(InvalidDataException){}
            _foodBowlImage=image;_foodBowlEmpty=art;_foodBowlMeals=ReadDishSprites();
            contents.Children.Add(image);
        }else{
            var plate=new Canvas{Width=108,Height=66,IsHitTestVisible=false};
            var outline=Tone(120,74,150);
            plate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M8 28 L17 54 Q23 65 54 65 Q85 65 91 54 L100 28 Z"),
                Fill=Tone(223,176,250),Stroke=outline,StrokeThickness=2});
            plate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M8 28 C8 11 100 11 100 28 C100 45 8 45 8 28Z"),
                Fill=Tone(252,236,255),Stroke=outline,StrokeThickness=2});
            plate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M49 48 Q52 44 55 48 Q58 44 61 48 Q61 53 55 56 Q49 53 49 48Z"),Fill=Tone(238,115,176)});
            contents.Children.Add(new Viewbox{Child=plate,Stretch=Stretch.Uniform,IsHitTestVisible=false});
        }
        _foodBowlHighlight=new Border{Width=59,Height=25,CornerRadius=new CornerRadius(13),BorderThickness=new Thickness(1.5),
            BorderBrush=Tone(251,242,191),Visibility=Visibility.Collapsed,IsHitTestVisible=false,VerticalAlignment=VerticalAlignment.Center};
        contents.Children.Add(_foodBowlHighlight);
        var win=BowlOverlay("豆龙的饭盆",76,42,contents,false);_foodBowlWindow=win;
        win.SourceInitialized+=(_,_)=>{
            var source=HwndSource.FromHwnd(new WindowInteropHelper(win).Handle);
            source?.AddHook(FoodBowlHitTest);
            win.Closed+=(_,_)=>source?.RemoveHook(FoodBowlHitTest);
        };
        win.PreviewMouseLeftButtonDown+=(_,e)=>{
            if(_foodHeld>=0||_foodBowlPointerDown)return;
            _foodDragStart=Forms.Cursor.Position;
            _foodDragOffset=Math.Clamp(_foodDragStart.X-_foodBowlBounds.Left,0,Math.Max(0,_foodBowlBounds.Width-1));
            if(!contents.CaptureMouse())return;
            _foodBowlPointerDown=true;_foodBowlDragging=false;_foodBowlDraft=null;e.Handled=true;
        };
        win.PreviewMouseMove+=(_,e)=>{
            if(!_foodBowlPointerDown)return;
            if(e.LeftButton!=MouseButtonState.Pressed){EndBowlDrag(contents,false);return;}
            MoveBowlDrag(Forms.Cursor.Position);e.Handled=true;
        };
        win.PreviewMouseLeftButtonUp+=(_,e)=>{
            if(!_foodBowlPointerDown)return;
            MoveBowlDrag(Forms.Cursor.Position);EndBowlDrag(contents,true);e.Handled=true;
        };
        contents.LostMouseCapture+=(_,_)=>EndBowlDrag(contents,false);
        win.Show();RefreshBowlFood();
    }
    private IntPtr FoodBowlHitTest(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam,ref bool handled){
        if(msg!=0x84)return IntPtr.Zero;
        long raw=lParam.ToInt64();var p=new D.Point((short)(raw&65535),(short)((raw>>16)&65535));
        var b=_foodBowlBounds;
        handled=true;
        if(_foodHeld>=0)return BowlHit(b,p)?new IntPtr(1):new IntPtr(-1);
        return b.Width>0&&b.Height>0&&p.X>=b.Left+b.Width*.07&&p.X<=b.Right-b.Width*.07&&
            p.Y>=b.Top+b.Height*.26&&p.Y<b.Bottom?new IntPtr(1):new IntPtr(-1);
    }
    private void MoveBowlDrag(D.Point p){
        if(!_foodBowlPointerDown||_foodBowlBounds.Width<1)return;
        var delta=Forms.SystemInformation.DragSize;
        if(!_foodBowlDragging&&Math.Abs(p.X-_foodDragStart.X)<Math.Max(2,delta.Width/2)&&Math.Abs(p.Y-_foodDragStart.Y)<Math.Max(2,delta.Height/2))return;
        var screen=Forms.Screen.FromPoint(p);var work=screen.WorkingArea;
        if(GetLane(screen,_foodBowlBounds.Width,_foodBowlBounds.Height) is null)return;
        double ratio=Math.Clamp((p.X-_foodDragOffset-(double)work.Left)/Math.Max(1,work.Width-_foodBowlBounds.Width),0,1);
        _foodBowlDragging=true;_foodBowlDraft=new(screen.DeviceName,ratio);UpdateFoodBowl();
    }
    private void EndBowlDrag(UIElement target,bool commit){
        if(!_foodBowlPointerDown)return;
        if(commit&&_foodBowlDragging&&_foodBowlDraft is BowlPin place){_foodBowlPin=place;WriteBowlPin();}
        _foodBowlDragging=_foodBowlPointerDown=false;_foodBowlDraft=null;
        if(target.IsMouseCaptured)target.ReleaseMouseCapture();
        UpdateFoodBowl();
    }
    private void UpdateFoodBowl(){
        if(_foodBowlWindow is null)CreateFoodBowl();
        var win=_foodBowlWindow!;var hwnd=new WindowInteropHelper(win).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var r))return;
        var all=Forms.Screen.AllScreens;
        if(_foodBowlPin is null){
            var initial=TryGetPetRect(out var pet)?Forms.Screen.FromRectangle(pet):Forms.Screen.PrimaryScreen;
            if(initial is null)return;
            _foodBowlPin=new(initial.DeviceName,.18);WriteBowlPin();
        }
        var pin=_foodBowlDraft??_foodBowlPin;
        var screen=all.FirstOrDefault(s=>s.DeviceName==pin.Screen)??Forms.Screen.PrimaryScreen??all.FirstOrDefault();
        if(screen is null)return;
        int w=r.Right-r.Left,h=r.Bottom-r.Top;
        if(GetLane(screen,w,h) is not int y){if(win.IsVisible)win.Hide();_foodBowlBounds=default;return;}
        var work=screen.WorkingArea;int x=work.Left+(int)Math.Round(Math.Max(0,work.Width-w)*pin.Ratio);
        var next=new D.Rectangle(x,y,w,h);
        if(!win.IsVisible)win.Show();
        if(next!=_foodBowlBounds)FoodBowlRevision++;
        if(next!=_foodBowlBounds||r.Left!=x||r.Top!=y){
            SetWindowPos(hwnd,_handle==IntPtr.Zero?new IntPtr(-1):_handle,x,y,0,0,0x0001|0x0010|0x0200);_foodBowlBounds=next;
        }
        RefreshBowlFood();
    }
    private static BitmapSource?[] ReadDishSprites(){
        var result=new BitmapSource?[4];
        if(FarmReadArt("Doulong-Food-Bowl-Meals.png") is not BitmapSource atlas||atlas.PixelWidth<300||atlas.PixelHeight<200)return result;
        var tiles=new BitmapSource?[4];
        int w=atlas.PixelWidth/2,h=atlas.PixelHeight/2, maxW=0,maxH=0;
        for(int i=0;i<tiles.Length;i++){
            var region=new CroppedBitmap(atlas,new Int32Rect(i%2*w,i/2*h,w,h));
            var rgb=new FormatConvertedBitmap(region,PixelFormats.Bgra32,null,0);
            byte[] raw=new byte[w*h*4];rgb.CopyPixels(raw,w*4,0);
            int x0=w,y0=h,x1=0,y1=0,solid=0;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(raw[(y*w+x)*4+3]>80){
                x0=Math.Min(x0,x);y0=Math.Min(y0,y);x1=Math.Max(x1,x);y1=Math.Max(y1,y);solid++;
            }
            if(x0<5||y0<5||x1>=w-5||y1>=h-5||solid<w*h/12)return result;
            var crop=new CroppedBitmap(region,new Int32Rect(x0-2,y0-2,x1-x0+5,y1-y0+5));
            crop.Freeze();tiles[i]=crop;maxW=Math.Max(maxW,crop.PixelWidth);maxH=Math.Max(maxH,crop.PixelHeight);
        }
        double fit=Math.Min(237.0/maxW,116.0/maxH);
        for(int i=0;i<tiles.Length;i++)if(tiles[i] is BitmapSource picture){
            double ww=picture.PixelWidth*fit,hh=picture.PixelHeight*fit;
            var vis=new DrawingVisual();
            using(var dc=vis.RenderOpen())dc.DrawImage(picture,new System.Windows.Rect((240-ww)/2,119-hh,ww,hh));
            var normalized=new RenderTargetBitmap(240,120,96,96,PixelFormats.Pbgra32);
            normalized.Render(vis);normalized.Freeze();result[i]=normalized;
        }
        return result;
    }

    private void RefreshBowlFood(){
        if(_foodBowlPlate is null||_milkPourClock?.IsEnabled==true)return;
        int current=FarmCore().State.Bowl?.Food??-1;
        if(_foodBowlDraw==current)return;
        _foodBowlDraw=current;FoodBowlRevision++;
        if(_foodBowlFood is not null)_foodBowlPlate.Children.Remove(_foodBowlFood);
        _foodBowlFood=null;
        if(_foodBowlImage is not null){
            var meal=_foodBowlMeals?[Math.Clamp(current+1,0,3)];
            _foodBowlImage.Source=meal??_foodBowlEmpty;
            if(meal is not null)return;
        }
        if(current is >=0 and <3){
            // Fallback only: small enough to stay inside the lip if the atlas is unavailable.
            var icon=FoodGlyph(current,20);icon.VerticalAlignment=VerticalAlignment.Top;icon.HorizontalAlignment=HorizontalAlignment.Center;
            icon.Margin=new Thickness(0,9,0,0);_foodBowlFood=icon;_foodBowlPlate.Children.Add(icon);
        }
    }
    private bool BeginFoodPlacement(int index){
        if(index is <0 or >=3||!FoodPlacementAvailable||_foodBowlPointerDown||Forms.Control.MouseButtons!=Forms.MouseButtons.None)return false;
        UpdateFoodBowl();
        if(!TryGetFoodBowlTarget(out _))return false;
        var token=BowlOverlay("等着放进饭盆",52,52,FoodGlyph(index,48),true);
        if(!StartFoodClickShields())return false;
        try{token.Show();}catch(InvalidOperationException){CloseFoodClickShields();token.Close();return false;}
        if(!FarmCore().SaveBowl(null,-KitchenMenu[index].Price,null,null)){token.Close();CloseFoodClickShields();return false;}
        _foodCursorWindow=token;_foodHeld=index;
        _foodCursorClock.Start();UpdateFoodCursor();return true;
    }
    private void StopFoodCursor(){
        _foodCursorClock.Stop();_foodHeld=-1;CloseFoodClickShields();if(_foodBowlHighlight is not null)_foodBowlHighlight.Visibility=Visibility.Collapsed;_foodCursorWindow?.Close();_foodCursorWindow=null;_foodPlacementRefresh?.Invoke();
    }
    private void UpdateFoodCursor(){
        if(_foodHeld<0||_foodCursorWindow is null){_foodCursorClock.Stop();return;}

        var pointer=Forms.Cursor.Position;
        var hwnd=new WindowInteropHelper(_foodCursorWindow).Handle;
        if(hwnd!=IntPtr.Zero&&GetWindowRect(hwnd,out var box)){
            int x=pointer.X-(box.Right-box.Left)/2,y=pointer.Y-(box.Bottom-box.Top)/2;
            if(box.Left!=x||box.Top!=y)SetWindowPos(hwnd,IntPtr.Zero,x,y,0,0,0x0001|0x0004|0x0010);
        }
        if(_foodBowlHighlight is not null)_foodBowlHighlight.Visibility=
            TryGetFoodBowlTarget(out var visible)&&BowlHit(visible,pointer)?Visibility.Visible:Visibility.Collapsed;
    }
    private bool StartFoodClickShields(){
        try{
            foreach(var screen in Forms.Screen.AllScreens){
                var b=screen.Bounds;
                if(b.Width<=0||b.Height<=0)continue;
                // Layered Windows windows pass through alpha-zero pixels. Alpha=1 is
                // visually near-transparent but gives the app, not the window below, the input.
                var hit=new Grid{Background=new SolidColorBrush(Color.FromArgb(1,0,0,0)),Focusable=true,Cursor=Cursors.Cross};
                                var shield=new Window{Title="放下食物 · Esc 取消",Owner=this,Content=hit,Width=100,Height=100,
                    Left=-10000,Top=-10000,WindowStartupLocation=WindowStartupLocation.Manual,
                    WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,
                    Background=Brushes.Transparent,ShowInTaskbar=false,Topmost=true,ShowActivated=false};
                _foodClickShields.Add(shield);
                shield.PreviewMouseLeftButtonDown+=(_,e)=>{
                    e.Handled=true;
                    if(_foodHeld<0||_foodShieldPress||!hit.CaptureMouse())return;
                    _foodShieldPress=true;
                };
                shield.PreviewMouseLeftButtonUp+=(_,e)=>{
                    e.Handled=true;
                    if(!_foodShieldPress)return;
                    _foodShieldPress=false;
                    if(hit.IsMouseCaptured)hit.ReleaseMouseCapture();
                    if(_foodShieldCancel){StopFoodCursor();return;}
                    CompleteFoodPlacement(Forms.Cursor.Position);
                };
                shield.PreviewMouseRightButtonDown+=(_,e)=>e.Handled=true;
                shield.PreviewMouseRightButtonUp+=(_,e)=>{e.Handled=true;CancelFoodClick();};
                shield.PreviewKeyDown+=(_,e)=>{
                    if(e.Key!=Key.Escape)return;
                    e.Handled=true;CancelFoodClick();
                };
                hit.LostMouseCapture+=(_,_)=>{
                    if(!_foodShieldPress)return;
                    _foodShieldPress=false;
                    // The next release will still be absorbed by the shields. Do not
                    // close the input surface in the middle of a physical click.
                };
                shield.PreviewMouseUp+=(_,e)=>{
                    if(_foodShieldCancel&&e.ChangedButton==MouseButton.Left&&!_foodShieldPress){
                        e.Handled=true;StopFoodCursor();
                    }
                };
                shield.Show();
                var h=new WindowInteropHelper(shield).Handle;
                if(h==IntPtr.Zero||!SetWindowPos(h,IntPtr.Zero,b.Left,b.Top,b.Width,b.Height,0x0004|0x0010)){
                    CloseFoodClickShields();return false;
                }
            }
            if(_foodClickShields.Count==0)return false;
            _foodClickShields[^1].Activate();
            (_foodClickShields[^1].Content as UIElement)?.Focus();
            return true;
        }catch(Exception e) when(e is InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception){
            CloseFoodClickShields();return false;
        }
    }
    private void CancelFoodClick(){
        if(_foodShieldPress){_foodShieldCancel=true;return;}
        StopFoodCursor();
    }
    private void CloseFoodClickShields(){
        _foodShieldPress=_foodShieldCancel=false;
        var closing=_foodClickShields.ToArray();_foodClickShields.Clear();
        foreach(var shield in closing)shield.Close();
    }
    private void CompleteFoodPlacement(D.Point pointer){
        if(_foodHeld<0)return;
        int chosen=_foodHeld;
        bool landed=TryGetFoodBowlTarget(out var target)&&BowlHit(target,pointer);
        if(landed&&!FarmCore().SaveBowl(new DoulongBowlServing(chosen),0,null,null))return; // retry without a second charge
        StopFoodCursor();
        if(landed&&KitchenMenu[chosen].IsLiquid)PlayMilkPour(target,chosen);
        else RefreshBowlFood();
    }

    private void StopMilkPour(){
        _milkPourClock?.Stop();_milkPourClock=null;
        var win=_milkPourWindow;_milkPourWindow=null;win?.Close();
    }
    private void PlayMilkPour(D.Rectangle fixedBowl,int foodIndex){
        StopMilkPour();
        var scene=new Canvas{Width=76,Height=57,IsHitTestVisible=false};
        var tilt=new RotateTransform(0);
        var cup=FoodGlyph(foodIndex,36);cup.RenderTransformOrigin=new Point(.56,.50);cup.RenderTransform=tilt;
        Canvas.SetTop(cup,1);Canvas.SetLeft(cup,7);scene.Children.Add(cup);
        var spill=new System.Windows.Shapes.Path{
            Data=Geometry.Parse("M37,20 C40,26 40,28 42,35 Q44,43 40,50"),
            Stroke=Tone(255,253,235),StrokeThickness=3.4,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,
            Opacity=0,IsHitTestVisible=false
        };
        scene.Children.Add(spill);
        var drops=new System.Windows.Shapes.Ellipse{Width=11,Height=3,Fill=Tone(255,250,226),Opacity=0,IsHitTestVisible=false};
        Canvas.SetTop(drops,49);Canvas.SetLeft(drops,34);scene.Children.Add(drops);
        var win=BowlOverlay("正在倒牛奶",76,57,scene,true);
        try{win.Show();}
        catch(InvalidOperationException){RefreshBowlFood();return;}
        _milkPourWindow=win;
        var hwnd=new WindowInteropHelper(win).Handle;
        if(hwnd==IntPtr.Zero||!GetWindowRect(hwnd,out var r)){StopMilkPour();RefreshBowlFood();return;}
        var w=r.Right-r.Left;var h=r.Bottom-r.Top;
        SetWindowPos(hwnd,new IntPtr(-1),fixedBowl.Left+fixedBowl.Width/2-w/2,fixedBowl.Top+fixedBowl.Height/2-h*49/57,0,0,0x0001|0x0010);
        long start=Environment.TickCount64;
        var clock=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(24)};
        _milkPourClock=clock;
        clock.Tick+=(_,_)=>{
            long elapsed=Environment.TickCount64-start;
            if(elapsed>=615|| !TryGetFoodBowlTarget(out var now) || now!=fixedBowl){
                StopMilkPour();RefreshBowlFood();return;
            }
            var turn=Math.Clamp(elapsed/145d,0,1)*Math.Clamp((615-elapsed)/160d,0,1);
            tilt.Angle=65*turn;
            spill.Opacity=Math.Clamp((elapsed-125)/70d,0,1)*Math.Clamp((495-elapsed)/90d,0,1);
            drops.Opacity=.85*spill.Opacity;
        };
        clock.Start();
    }

    internal static bool CheckFoodBowlBounds()=>BowlHit(new D.Rectangle(-330,954,108,66),new D.Point(-276,985))&&
        !BowlHit(new D.Rectangle(-330,954,108,66),new D.Point(-325,957))&&!BowlHit(default,new D.Point(0,0));
}
