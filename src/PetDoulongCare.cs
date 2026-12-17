using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed record DoulongCareSave(int Fullness,int Mood,int Energy){
    internal static DoulongCareSave Fresh=>new(88,84,92);
    internal bool Valid=>Fullness is >=0 and <=100&&Mood is >=0 and <=100&&Energy is >=0 and <=100;
    internal bool CanVisit=>Fullness>=30&&Mood>=30&&Energy>=25;
    internal DoulongCareSave Change(int fullness=0,int mood=0,int energy=0)=>
        new(Math.Clamp(Fullness+fullness,0,100),Math.Clamp(Mood+mood,0,100),Math.Clamp(Energy+energy,0,100));
}

internal sealed class DoulongCareClock {
    internal DoulongCareClock(DoulongCareSave initial){State=initial;}
    internal DoulongCareSave State{get;set;}
    private long _hunger,_bored,_awake,_asleep;
    private static int Steps(ref long ticks,long dt,long period){
        ticks+=dt; int n=(int)(ticks/period);ticks%=period;return n;
    }
    internal void Advance(long milliseconds,bool sleeping){
        var dt=Math.Clamp(milliseconds,0L,5000L); // no offline drain or catch-up from standby
        if(dt==0)return;
        if(sleeping){State=State.Change(energy:Steps(ref _asleep,dt,3000));return;}
        State=State.Change(fullness:-Steps(ref _hunger,dt,90_000),
            mood:-Steps(ref _bored,dt,150_000),energy:-Steps(ref _awake,dt,120_000));
    }
}

internal sealed partial class PetWindow {
    private DoulongCareClock? _careClock;
    private DoulongCareClock CareClock=>_careClock??=new DoulongCareClock(FarmCore().State.Care is {Valid:true} saved?saved:DoulongCareSave.Fresh);
    private long _careLast=-1,_careCheckpoint,_lastPlayMood=-360_000;
    private readonly TextBlock _careRef=new(){FontSize=24,FontFamily=new FontFamily("Segoe UI Emoji"),IsHitTestVisible=false,
        HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,5,8,0)};
    private readonly Image _careIcon=new(){Width=26,Height=26,IsHitTestVisible=false,Stretch=Stretch.Uniform,
        HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,3,5,0)};
    private Frame?[]? _careArt;
    private BitmapSource?[]? _careIcons;
    private int _careDraw=-1;
    private (int Fullness,int Mood) DoulongNeeds()=>(CareClock.State.Fullness,CareClock.State.Mood);
    private int DoulongEnergy()=>CareClock.State.Energy;
    private bool CanDoAutomaticGame()=>CareClock.State.CanVisit;
    private static bool NeedEnergy(DoulongCareSave s)=>s.Energy<25;
    private void ConfigureCare(Grid root){
        BuildCareHover();
        root.Children.Add(_careRef);root.Children.Add(_careIcon);
        _careRef.Visibility=_careIcon.Visibility=Visibility.Collapsed;
        Closed+=(_,_)=>SaveCareIfChanged();
    }
    private void SaveCareIfChanged(){
        if(_careClock is not null&&FarmCore().State.Care!=_careClock.State)
            FarmCore().SaveCare(_careClock.State,0);
    }
    private bool TryFeedDoulong(int price,int fullness,int mood){
        if(price is <0 or >100||fullness is <1 or >100||mood is <0 or >100||
            FarmCore().State.Coins<price)return false;
        var clock=CareClock;var next=clock.State.Change(fullness:fullness,mood:mood);
        if(clock.State.Fullness==100||next==clock.State||!FarmCore().SaveCare(next,price))return false;
        clock.State=next;
        return true;
    }
    private void RewardPlayMood(int value,long now){
        if(now-_lastPlayMood<8000)return;
        _lastPlayMood=now;
        CareClock.State=CareClock.State.Change(mood:value);
        SaveCareIfChanged();
    }
    private void SpendChoreNeeds(){
        CareClock.State=CareClock.State.Change(fullness:-2,energy:-3);
        SaveCareIfChanged();
    }
    private static int CareLook(DoulongCareSave s)=>s.Fullness<30?0:s.Mood<30?1:s.Energy<25?2:-1;
    private void UpdateCareClock(long now){
        var clock=CareClock;
        long delta=_careLast<0?0:now-_careLast;_careLast=now;
        clock.Advance(delta,_nestPhase==NestPhase.Asleep);
        UpdateCareHover(now,clock.State);
        if(now>=_careCheckpoint){
            _careCheckpoint=now+30000;
            SaveCareIfChanged();
        }
        if(_nestPhase!=NestPhase.Awake||_yarnInvite.Active||BowlEatingActive||ActivityAway||_playingBody||_state!="idle"||_play!=Game.None||_dragging||_thinkingToken!=0){
            _careIcon.Visibility=_careRef.Visibility=Visibility.Collapsed;_careDraw=-1;
        }
    }
    private bool ShowCarePose(long now){
        int state=CareLook(CareClock.State);
        if(state<0){
            if(_careDraw!=-1){
                _careDraw=-1;_careIcon.Visibility=_careRef.Visibility=Visibility.Collapsed;_gazeFrame=null;ShowFrame(now);
            }
            return false;
        }
        _careArt??=ReadBodyStrip("Doulong-Care-Poses.png",maxHeight:187);
        _careIcons??=ReadKitchenIcons();
        int f=state*2+(now%2100>=1400?1:0);
        if(_careDraw!=f){
            _careDraw=f;
            SetRenderedFrame(_careArt[f]??_strips["idle"][state switch{0=>f%2==0?1:3,1=>f%2==0?4:2,_=>f%2==0?3:2}]);
        }
        _careIcon.Source=_careIcons[state switch {0=>5,1=>4,_=>3}];
        _careRef.Text=state switch {0=>"🍞",1=>"♡",_=>"☾"};
        _careIcon.Visibility=_careIcon.Source is null?Visibility.Collapsed:Visibility.Visible;
        _careRef.Visibility=_careIcon.Source is null?Visibility.Visible:Visibility.Collapsed;
        return true;
    }


    private readonly System.Windows.Controls.Primitives.Popup _careHover=new(){
        AllowsTransparency=true,StaysOpen=true,IsHitTestVisible=false,
        Placement=System.Windows.Controls.Primitives.PlacementMode.Custom
    };
    private readonly TextBlock[] _careValues=new TextBlock[3];
    private readonly Border[] _careFills=new Border[3];
    private long _careHoverSince=-1;
    private void BuildCareHover(){
        _careHover.PlacementTarget=_pet;
        _careHover.CustomPopupPlacementCallback=(popup,target,offset)=>new[]{
            new System.Windows.Controls.Primitives.CustomPopupPlacement(new Point((target.Width-popup.Width)/2,-popup.Height-5),
                System.Windows.Controls.Primitives.PopupPrimaryAxis.Horizontal),
            new System.Windows.Controls.Primitives.CustomPopupPlacement(new Point((target.Width-popup.Width)/2,target.Height+5),
                System.Windows.Controls.Primitives.PopupPrimaryAxis.Horizontal)
        };
        var lines=new StackPanel{Width=145};
        string[] labels={"饱食度","心情","精力"};
        Brush[] color={Tone(231,151,91),Tone(219,113,160),Tone(126,139,212)};
        for(int i=0;i<3;i++){
            var line=new StackPanel{Margin=new Thickness(1,2,1,4)};
            var heading=new DockPanel{LastChildFill=false};
            var name=PetText(labels[i],12,Tone(75,48,100));
            var value=PetText("",11,Tone(94,66,113));
            DockPanel.SetDock(name,Dock.Left);DockPanel.SetDock(value,Dock.Right);
            heading.Children.Add(name);heading.Children.Add(value);line.Children.Add(heading);
            var track=new Grid{Background=Tone(240,228,248),Height=5,Margin=new Thickness(0,2,0,0)};
            var fill=new Border{Height=5,HorizontalAlignment=HorizontalAlignment.Left,CornerRadius=new CornerRadius(3),Background=color[i]};
            track.Children.Add(fill);line.Children.Add(track);lines.Children.Add(line);
            _careValues[i]=value;_careFills[i]=fill;
        }
        _careHover.Child=new Border{Background=Tone(255,249,255),BorderBrush=Tone(185,147,212),
            BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(14),Padding=new Thickness(9,6,9,5),
            Child=lines,IsHitTestVisible=false};
        _careHover.Opened+=(_,_)=>{
            if(System.Windows.PresentationSource.FromVisual(_careHover.Child) is System.Windows.Interop.HwndSource popup){
                int style=PlayGetWindowLong(popup.Handle,-20);
                PlaySetWindowLong(popup.Handle,-20,style|0x08000020);
            }
        };
        Closed+=(_,_)=>_careHover.IsOpen=false;
    }

    private bool HoverOnDoulong(){
        if(!_pet.IsMouseOver||_renderedFrame is not Frame shown)return false;
        var bitmap=shown.Bitmap;var point=System.Windows.Input.Mouse.GetPosition(_pet);
        double scale=Math.Min(_pet.ActualWidth/bitmap.Width,_pet.ActualHeight/bitmap.Height);
        if(scale<=0)return false;
        double x=(point.X-(_pet.ActualWidth-bitmap.Width*scale)/2)/(bitmap.Width*scale);
        double y=(point.Y-(_pet.ActualHeight-bitmap.Height*scale)/2)/(bitmap.Height*scale);
        if(x is <0 or >=1||y is <0 or >=1)return false;
        var pixel=new CroppedBitmap(bitmap,new Int32Rect((int)(x*bitmap.PixelWidth),(int)(y*bitmap.PixelHeight),1,1));
        BitmapSource rgba=pixel.Format==PixelFormats.Bgra32?pixel:new FormatConvertedBitmap(pixel,PixelFormats.Bgra32,null,0);
        rgba.CopyPixels(_careProbePixel,4,0);
        return _careProbePixel[3]>=38;
    }
    private readonly byte[] _careProbePixel=new byte[4];
    private long _careNextHoverCheck;
    private void UpdateCareHover(long now,DoulongCareSave state){
        if(now<_careNextHoverCheck)return;_careNextHoverCheck=now+85;
        if(_menu.IsOpen){FillToolbarCare(state);_careHoverSince=-1;_careHover.IsOpen=false;return;}
        bool hovered=!BowlEatingActive&&!ActivityAway&&!_dragging&&!_menu.IsOpen&&_chatPanel?.IsVisible!=true&&HoverOnDoulong();
        if(!hovered){_careHoverSince=-1;_careHover.IsOpen=false;return;}
        if(_careHoverSince<0)_careHoverSince=now;
        if(now-_careHoverSince<350)return;
        FillCareMeter(0,state.Fullness);FillCareMeter(1,state.Mood);FillCareMeter(2,state.Energy);
        _careHover.IsOpen=true;
    }
    private readonly TextBlock[] _toolbarCareNumbers=new TextBlock[3];
    private readonly Border[] _toolbarCareBars=new Border[3];

    private FrameworkElement BuildToolbarCareStrip(){
        var row=new StackPanel{Orientation=Orientation.Horizontal,IsHitTestVisible=false};
        System.Windows.Automation.AutomationProperties.SetName(row,"豆龙状态栏");
        string[] labels={"饱食度","心情","精力"};
        Brush[] colors={Tone(231,151,91),Tone(219,113,160),Tone(126,139,212)};
        for(int i=0;i<3;i++){
            var chip=new StackPanel{Width=106,Margin=new Thickness(9,1,9,1)};
            var head=new DockPanel{LastChildFill=false};
            var label=PetText(labels[i],11,Tone(75,48,100));
            var value=PetText("",11,Tone(94,66,113));
            DockPanel.SetDock(label,Dock.Left);DockPanel.SetDock(value,Dock.Right);
            head.Children.Add(label);head.Children.Add(value);chip.Children.Add(head);
            var fill=new Border{Height=4,HorizontalAlignment=HorizontalAlignment.Left,
                Background=colors[i],CornerRadius=new CornerRadius(2)};
            chip.Children.Add(new Border{Height=4,Margin=new Thickness(0,3,0,0),Background=Tone(236,224,245),
                CornerRadius=new CornerRadius(2),Child=fill});
            row.Children.Add(chip);
            _toolbarCareNumbers[i]=value;_toolbarCareBars[i]=fill;
        }
        _menu.Opened+=(_,_)=>{
            _careHover.IsOpen=false;_careHoverSince=-1;FillToolbarCare(CareClock.State);
        };
        _menu.Closed+=(_,_)=>{_careHoverSince=-1;};
        return new Border{Padding=new Thickness(4,4,4,4),Background=Tone(255,247,253),CornerRadius=new CornerRadius(10),Child=row,
            IsHitTestVisible=false};
    }
    private void FillToolbarCare(DoulongCareSave state){
        var values=new[]{state.Fullness,state.Mood,state.Energy};
        for(int i=0;i<3;i++){
            var text=$"{values[i]}/100";
            if(_toolbarCareNumbers[i].Text!=text){
                _toolbarCareNumbers[i].Text=text;
                _toolbarCareBars[i].Width=106*values[i]/100.0;
            }
        }
    }

    internal static int CheckToolbarCare(){
        _=new System.Windows.Application{ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown};
        var pet=new PetWindow{Opacity=0};
        try{
            pet.Show();pet.UpdateLayout();
            pet._menu.PlacementTarget=pet._pet;
            pet.CareClock.State=new DoulongCareSave(41,57,83);
            pet._menu.IsOpen=true;
            pet.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.Loaded);
            pet._menu.ApplyTemplate();
            pet.UpdateCareHover(Environment.TickCount64+100,new DoulongCareSave(41,57,83));
            pet._menu.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            pet._menu.Arrange(new System.Windows.Rect(pet._menu.DesiredSize));
            pet._menu.UpdateLayout();
            File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"toolbar-care-test.log"),$"open={pet._menu.IsOpen}; dc={pet._menu.DataContext?.GetType().Name}; row={((pet._menu.DataContext as Border)?.Child as StackPanel)?.ActualHeight}; values={string.Join(",",Array.ConvertAll(pet._toolbarCareNumbers,x=>x?.Text))}; separate={pet._careHover.IsOpen}");
            if(pet._menu.DataContext is not Border {Child:StackPanel row}||row.Children.Count!=3||row.ActualHeight<1||
                pet._toolbarCareNumbers[0].Text!="41/100"||pet._toolbarCareNumbers[1].Text!="57/100"||pet._toolbarCareNumbers[2].Text!="83/100"||pet._careHover.IsOpen)return 181;
            pet.UpdateCareHover(Environment.TickCount64+1000,new DoulongCareSave(39,60,78));
            if(pet._toolbarCareNumbers[1].Text!="60/100"||pet._toolbarCareBars[1].Width<63||pet._careHover.IsOpen)return 182;
            pet._menu.IsOpen=false;
            return pet._careHoverSince==-1?0:183;
        }catch(Exception e){File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"toolbar-care-test.log"),e.ToString());return 184;}
        finally{pet._menu.IsOpen=false;pet.Close();}
    }

    private void FillCareMeter(int i,int value){
        var text=$"{value}/100";
        if(_careValues[i].Text!=text){_careValues[i].Text=text;_careFills[i].Width=143*value/100.0;}
    }

    internal static BitmapSource?[] ReadKitchenIcons(){
        var items=new BitmapSource?[6];
        var atlas=FarmReadArt("Doulong-Kitchen-Icons.png");
        if(atlas is null||atlas.PixelWidth<300||atlas.PixelHeight<200||atlas.PixelWidth%3!=0||atlas.PixelHeight%2!=0)return items;
        int w=atlas.PixelWidth/3,h=atlas.PixelHeight/2;
        for(int j=0;j<6;j++){var tile=new CroppedBitmap(atlas,new Int32Rect(j%3*w,j/3*h,w,h));tile.Freeze();items[j]=tile;}
        return items;
    }

    internal static int CheckCare(){
        if(Array.Exists(ReadBodyStrip("Doulong-Care-Poses.png",maxHeight:187),f=>f is null)||Array.Exists(ReadKitchenIcons(),f=>f is null))return 119;
        var c=new DoulongCareClock(new(31,31,25));
        static void Run(DoulongCareClock clock,int seconds,bool sleeping){for(var i=0;i<seconds;i++)clock.Advance(1000,sleeping);}
        if(!c.State.CanVisit)return 120;
        Run(c,95,false);
        if(c.State.Fullness!=30||c.State.Mood!=31||!c.State.CanVisit)return 121;
        Run(c,30,false);
        if(c.State.Energy!=24||c.State.CanVisit)return 122;
        Run(c,6,true);
        if(c.State.Energy!=26||!c.State.CanVisit)return 123;
        Run(c,60,false);
        if(c.State.CanVisit||c.State.Fullness!=29||CareLook(c.State)!=0)return 124;
        c.State=c.State.Change(fullness:24,mood:-5);
        if(c.State.CanVisit||CareLook(c.State)!=1)return 125;
        c.State=c.State.Change(mood:16,energy:-12);
        if(c.State.CanVisit||CareLook(c.State)!=2)return 126;
        Run(c,420,true);
        if(c.State.Energy!=100||!c.State.CanVisit)return 127;
        var temp=Path.Combine(Path.GetTempPath(),"Doulong-care-test-"+Guid.NewGuid().ToString("N"));
        try{
            Directory.CreateDirectory(temp);var save=Path.Combine(temp,"farm.json");
            var farm=new DoulongFarmCore(save);
            if(!farm.SaveCare(new(50,70,41),6)||farm.State.Coins!=9||farm.SaveCare(new(60,75,41),12))return 128;
            if(!farm.SaveCare(new(74,76,41),0)||!farm.Work(0,"carrot",DateTimeOffset.Now,out _)||
                new DoulongFarmCore(save).State.Care!=new DoulongCareSave(74,76,41))return 129;
        }finally{var save=Path.Combine(temp,"farm.json");if(File.Exists(save))File.Delete(save);if(Directory.Exists(temp))Directory.Delete(temp);}
        return 0;
    }
}