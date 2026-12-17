using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Doulong;
internal sealed record FarmCrop(string Key,string Name,int Seed,int Yield,int Seconds,string Glyph);
internal sealed record FarmPlot(string Key,DateTimeOffset Sown,DateTimeOffset ReadyAt,bool Watered);
internal sealed record FarmAction(string Operation,int Plot,string Crop);
internal sealed record FarmSave(int Coins,FarmPlot?[] Plots,PondSave? Pond=null,DoulongCareSave? Care=null,DoulongBowlServing? Bowl=null);
internal sealed class DoulongFarmCore {
    internal static readonly FarmCrop[] Crops={
        new("carrot","萝卜",0,7,120,"🥕"),new("strawberry","草莓",6,13,300,"🍓"),new("sunflower","向日葵",10,24,600,"🌻")
    };
    internal const int Fields=5;
    private readonly string _file;
    internal FarmSave State {get;private set;}=new(15,new FarmPlot?[Fields]);
    internal bool Ready{get;private set;}=true;
    internal DoulongFarmCore(string file){
        _file=file;
        try{
            var f=new FileInfo(file);
            if(!f.Exists)return;
            FarmSave? saved=f.Length<16000&&(f.Attributes&FileAttributes.ReparsePoint)==0?
                JsonSerializer.Deserialize<FarmSave>(File.ReadAllText(file)):null;
            if(saved is null||saved.Coins is <0 or >1_000_000||saved.Plots is not {Length:Fields}||
                saved.Plots.Any(p=>p is not null&&(Crop(p.Key) is null||p.ReadyAt<p.Sown||p.ReadyAt-p.Sown>TimeSpan.FromMinutes(11)))){
                Ready=false;return;
            }
            State=saved;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){Ready=false;}
    }
    internal bool SavePond(PondSave pond,int delta){
        long newBalance=(long)State.Coins+delta;
        return newBalance is >=0 and <=1_000_000&&Save(State with{Coins=(int)newBalance,Pond=pond});
    }
    internal bool SaveBowl(DoulongBowlServing? bowl,int delta,DoulongCareSave? care,DoulongBowlServing? expected){
        long next=(long)State.Coins+delta;
        if(!Ready||next is <0 or >1_000_000||bowl is {Valid:false}||care is {Valid:false}||State.Bowl!=expected)return false;
        return Save(State with{Coins=(int)next,Bowl=bowl,Care=care??State.Care});
    }
    internal bool SaveCare(DoulongCareSave care,int price){
        if(!care.Valid||price<0||State.Coins<price)return false;
        return Save(State with{Coins=State.Coins-price,Care=care});
    }
    internal static FarmCrop? Crop(string? key)=>Crops.FirstOrDefault(c=>c.Key==key);
    private bool Save(FarmSave value){
        if(!Ready)return false;
        string? tmp=null;
        try{
            var dir=Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0)return false;
            tmp=Path.Combine(dir.FullName,Guid.NewGuid().ToString("N")+".farm.tmp");
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(stream,value);stream.Flush(true);
            }
            File.Move(tmp,_file,true);State=value;return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){return false;}
        finally{if(tmp is not null)try{File.Delete(tmp);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){}}
    }
    internal bool Work(int i,string seed,DateTimeOffset now,out string status){
        status="";
        if(!Ready){status="农场存档暂时打不开，原来的田地没有改动。";return false;}
        if(i<0||i>=Fields)return false;
        var plants=(FarmPlot?[])State.Plots.Clone();var old=plants[i];int coins=State.Coins;
        if(old is null){
            var crop=Crop(seed);
            if(crop is null){status="先选一种种子。";return false;}
            if(coins<crop.Seed){status="金币不够啦，等地里的作物收成再种。";return false;}
            coins-=crop.Seed;plants[i]=new(crop.Key,now,now.AddSeconds(crop.Seconds),false);
            status=crop.Seed==0?$"已经免费种下{crop.Name}。":$"种下{crop.Name}，花了 {crop.Seed} 金币";
        }else{
            var crop=Crop(old.Key)!;
            if(now>=old.ReadyAt){
                plants[i]=null;int reward=Math.Min(crop.Yield,1_000_000-coins);coins+=reward;
                status=$"收获{crop.Name}，赚了 {reward} 金币";
            }else if(!old.Watered){
                long advance=(long)(crop.Seconds*.28);
                var ready=old.ReadyAt.AddSeconds(-advance);
                plants[i]=old with{Watered=true,ReadyAt=ready<now?now:ready};
                status=$"给{crop.Name}浇了水，长得更快了";
            }else{status=$"{crop.Name}浇过水啦，还要长一会儿。";return false;}
        }
        if(Save(State with{Coins=coins,Plots=plants}))return true;
        status="这次没有保存成功，田地和金币都没变。";return false;
    }
    internal FarmAction[] Allowed(DateTimeOffset now){
        if(!Ready)return Array.Empty<FarmAction>();
        return State.Plots.SelectMany((p,i)=>p switch{
            null=>Crops.Where(c=>c.Seed<=State.Coins).Select(c=>new FarmAction("plant",i,c.Key)),
            _ when now>=p.ReadyAt=>new[]{new FarmAction("harvest",i,p.Key)},
            {Watered:false}=>new[]{new FarmAction("water",i,p.Key)},
            _=>Array.Empty<FarmAction>()
        }).Take(20).ToArray();
    }
    internal bool Apply(string operation,int plot,string? crop,DateTimeOffset now,out string label){
        label="";
        if(crop is null||!Allowed(now).Any(a=>a.Operation==operation&&a.Plot==plot&&a.Crop==crop))return false;
        return Work(plot,crop,now,out label);
    }
    internal bool Auto(DateTimeOffset now,out string status){
        status="";
        int harvest=Array.FindIndex(State.Plots,p=>p is not null&&now>=p.ReadyAt);
        if(harvest>=0)return Work(harvest,"",now,out status);
        int water=Array.FindIndex(State.Plots,p=>p is {Watered:false});
        if(water>=0)return Work(water,"",now,out status);
        int sow=Array.FindIndex(State.Plots,p=>p is null);
        if(sow<0)return false;
        var affordable=Crops.Where(c=>c.Seed<=State.Coins).ToArray();
        if(affordable.Length==0)return false;
        var pick=affordable.OrderBy(c=>State.Plots.Count(p=>p?.Key==c.Key)).First();
        return Work(sow,pick.Key,now,out status);
    }
}

internal sealed partial class PetWindow {
    private DoulongFarmCore? _doulongFarm;
    private Window? _doulongFarmWindow;
    private Action? _farmRefresh;
    private string _farmLastAction="";
    private DoulongFarmCore FarmCore()=>_doulongFarm??=new DoulongFarmCore(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","farm.v1.json"));
    private object GetDoulongFarmPlan(){
        var farm=FarmCore();
        var now=DateTimeOffset.Now;
        return new {
            ready=farm.Ready, coins=farm.State.Coins,maxSteps=5,
            crops=DoulongFarmCore.Crops.Select(c=>new{key=c.Key,name=c.Name,seedCost=c.Seed,harvestValue=c.Yield,growSeconds=c.Seconds}).ToArray(),
            plots=farm.State.Plots.Select((p,i)=>new{plot=i,crop=p?.Key,stage=p is null?"empty":now>=p.ReadyAt?"ready":"growing",
                watered=p?.Watered??false,remainingSeconds=p is null?0:Math.Max(0,(int)Math.Ceiling((p.ReadyAt-now).TotalSeconds))}).ToArray(),
            actions=farm.Allowed(now).Select(a=>new{operation=a.Operation,plot=a.Plot,crop=a.Crop}).ToArray()
        };
    }
    private bool ApplyDoulongFarmPlan(string operation,int plot,string? crop,out string label){
        if(!FarmCore().Apply(operation,plot,crop,DateTimeOffset.Now,out label))return false;
        _farmLastAction="豆龙"+label+"。";_farmRefresh?.Invoke();return true;
    }
    private bool TryDoulongFarmWork(out string actionLabel){
        if(!FarmCore().Auto(DateTimeOffset.Now,out actionLabel))return false;
        _farmLastAction="豆龙"+actionLabel+"。";_farmRefresh?.Invoke();return true;
    }
    private static BitmapSource? FarmReadArt(string file){
        try{
            var dir=Path.Combine(AppContext.BaseDirectory,"Art","ui");
            var f=new FileInfo(Path.Combine(dir,file));
            if(!f.Exists||f.Length>24_000_000||(f.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            using var input=f.OpenRead();
            var image=BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(image.PixelWidth>4096||image.PixelHeight>4096)return null;
            image.Freeze();return image;
        }catch(Exception e) when(e is IOException or NotSupportedException or InvalidOperationException or UnauthorizedAccessException){return null;}
    }
    private static BitmapSource?[] FarmAtlas(){
        var sprites=new BitmapSource?[12];
        if(FarmReadArt("Doulong-Farm-Game-Atlas.png") is not BitmapSource sheet)return sprites;
        if(sheet.PixelWidth<120||sheet.PixelHeight<90)return sprites;
        for(int i=0;i<12;i++){
            int col=i%4,row=i/4,l=col*sheet.PixelWidth/4,t=row*sheet.PixelHeight/3;
            int w=(col+1)*sheet.PixelWidth/4-l,h=(row+1)*sheet.PixelHeight/3-t;
            var baseCrop=new CroppedBitmap(sheet,new Int32Rect(l,t,w,h));
            var bgra=new FormatConvertedBitmap(baseCrop,PixelFormats.Bgra32,null,0);
            byte[] rgba=new byte[w*h*4];int x1=w,y1=h,x2=-1,y2=-1;
            bgra.CopyPixels(rgba,w*4,0);
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(rgba[(y*w+x)*4+3]>48){
                x1=Math.Min(x1,x);x2=Math.Max(x2,x);y1=Math.Min(y1,y);y2=Math.Max(y2,y);
            }
            if(x2<x1||y2<y1)continue;
            var trim=new CroppedBitmap(baseCrop,new Int32Rect(x1,y1,x2-x1+1,y2-y1+1));
            trim.Freeze();sprites[i]=trim;
        }
        return sprites;
    }

    private void OpenDoulongFarm(){
        if(_doulongFarmWindow is not null){_doulongFarmWindow.Activate();return;}
        var farm=FarmCore();var sprites=FarmAtlas();
        var ink=Tone(83,50,101);var outline=Tone(146,104,172);var cream=Tone(255,246,226);
        var glass=Tone(245,224,253);var subtle=Tone(97,66,118);
        const double sceneW=800,sceneH=515;
        var panel=new Canvas{Width=sceneW,Height=sceneH,Background=Tone(207,237,179),ClipToBounds=true};
        if(FarmReadArt("Doulong-Farm-Scene.png") is BitmapSource backdrop)
            panel.Children.Add(new Image{Width=sceneW,Height=sceneH,Source=backdrop,Stretch=Stretch.UniformToFill,IsHitTestVisible=false});
        else{
            for(int i=0;i<5;i++){
                var terrace=new System.Windows.Shapes.Ellipse{Width=405,Height=105,Fill=Tone((byte)(186+i*6),(byte)(218+i*4),146),IsHitTestVisible=false};
                Canvas.SetLeft(terrace,-140+i*200);Canvas.SetTop(terrace,68+i*55);panel.Children.Add(terrace);
            }
            var path=new System.Windows.Shapes.Path{Data=Geometry.Parse("M0 438 C260 405 335 320 400 236 C465 145 640 205 800 165"),
                Stroke=Tone(236,209,157),StrokeThickness=30,IsHitTestVisible=false};
            panel.Children.Add(path);
        }
        void Put(UIElement child,double x,double y){Canvas.SetLeft(child,x);Canvas.SetTop(child,y);panel.Children.Add(child);}
        FrameworkElement Icon(int n,double width,double height,string glyph,double glyphSize=30){
            if(sprites[n] is BitmapSource source)return new Image{Width=width,Height=height,Source=source,Stretch=Stretch.Uniform,IsHitTestVisible=false};
            return new TextBlock{Text=glyph,Width=width,Height=height,TextAlignment=TextAlignment.Center,FontSize=glyphSize,
                FontFamily=new FontFamily("Segoe UI Emoji, Microsoft YaHei UI"),Foreground=ink,IsHitTestVisible=false};
        }
        Border Tag(UIElement child,Brush background,double size=14)=>new(){Child=child,Background=background,
            BorderThickness=new Thickness(1.4),BorderBrush=outline,CornerRadius=new CornerRadius(size),Padding=new Thickness(10,5,10,5)};
        
        var dragGround=new Border{Width=800,Height=58,Background=Brushes.Transparent};
        Put(dragGround,0,0);
        var balance=new StackPanel{Orientation=Orientation.Horizontal};
        balance.Children.Add(Icon(10,31,27,"🪙",22));
        var coins=new TextBlock{FontSize=20,FontWeight=FontWeights.Bold,Foreground=ink,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(6,0,0,0)};
        balance.Children.Add(coins);Put(Tag(balance,cream),625,14);
        var win=new Window{Title="豆龙的小农场",Width=810,Height=532,MinWidth=530,MinHeight=359,
            WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.CanResize,ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen,
            FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI Emoji"),FontSize=14,Background=cream,Foreground=ink,UseLayoutRounding=true};
        _doulongFarmWindow=win;
        UseDragHeader(win,dragGround,"farm");
        
        UseDragHeader(win,balance,"farm");
        ControlTemplate CandyButton(){
            var template=new ControlTemplate(typeof(Button));var frame=new FrameworkElementFactory(typeof(Border));
            frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));frame.SetValue(Border.BorderThicknessProperty,new Thickness(1.5));
            frame.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            frame.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            frame.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var cp=new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
            frame.AppendChild(cp);template.VisualTree=frame;return template;
        }
        var candy=CandyButton();
        var close=new Button{Template=candy,Content="×",Width=42,Height=39,Padding=new Thickness(0),FontSize=25,Foreground=ink,Background=cream,BorderBrush=outline};
        close.Click+=(_,_)=>win.Close();Put(close,741,15);
        win.PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape){e.Handled=true;win.Close();}};

        var tools=new StackPanel{Orientation=Orientation.Horizontal};
        
        string seed=DoulongFarmCore.Crops[0].Key;
        var picks=new Button[DoulongFarmCore.Crops.Length];
        int CropFrame(string key,bool mature)=>key switch {"carrot"=>mature?3:2,"strawberry"=>mature?5:4,_=>mature?7:6};
        void PaintBelt(){
            for(int i=0;i<picks.Length;i++)picks[i].Background=DoulongFarmCore.Crops[i].Key==seed?glass:cream;
        }
        for(int i=0;i<picks.Length;i++){
            var crop=DoulongFarmCore.Crops[i];var row=new StackPanel{Orientation=Orientation.Horizontal};
            row.Children.Add(Icon(CropFrame(crop.Key,true),33,32,crop.Glyph,22));
            row.Children.Add(new TextBlock{Text=crop.Seed==0?$"{crop.Name}  免费":$"{crop.Name}  {crop.Seed}",Foreground=ink,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(2,0,0,0)});
            var pick=new Button{Template=candy,Content=row,BorderBrush=outline,Margin=new Thickness(4,0,0,0),Padding=new Thickness(6,1,6,1),
                ToolTip=crop.Seed==0?$"免费种子 · 收获 {crop.Yield} 金币":$"种子 {crop.Seed} 金币 · 收获 {crop.Yield} 金币"};
            System.Windows.Automation.AutomationProperties.SetName(pick,"选"+crop.Name+"种子");
            pick.Click+=(_,_)=>{seed=crop.Key;PaintBelt();};picks[i]=pick;tools.Children.Add(pick);
        }
        PaintBelt();
        
        
        Put(Tag(tools,cream),174,452);
        var noticeText=new TextBlock{FontSize=13,Foreground=subtle};
        var notice=Tag(noticeText,cream,10);notice.Visibility=Visibility.Collapsed;Put(notice,20,76);

        (double x,double y)[] spots={(112,172),(324,142),(536,171),(220,310),(439,308)};
        var plots=new Button[DoulongFarmCore.Fields];var stamps=new string?[plots.Length];
        var badges=new TextBlock[plots.Length];var plantIcons=new Grid[plots.Length];var glows=new Border[plots.Length];
        var taps=new long[plots.Length];var lastPlants=new FarmPlot?[plots.Length];
        int lastCoins=farm.State.Coins;
        Button Tile(Grid parts){
            var template=new ControlTemplate(typeof(Button));
            var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);
            presenter.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Stretch);template.VisualTree=presenter;
            return new Button{Template=template,Content=parts,Width=149,Height=108,Cursor=System.Windows.Input.Cursors.Hand,IsEnabled=farm.Ready,
                Background=Brushes.Transparent,Focusable=true};
        }
        void Pop(int i,int sprite,string glyph,string label){
            var fx=new StackPanel{Orientation=Orientation.Horizontal,IsHitTestVisible=false};
            fx.Children.Add(Icon(sprite,40,38,glyph,23));
            fx.Children.Add(new TextBlock{Text=label,Foreground=ink,FontSize=19,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center});
            var effect=Tag(fx,cream,16);effect.IsHitTestVisible=false;System.Windows.Controls.Panel.SetZIndex(effect,30);
            var spot=spots[i];Put(effect,spot.x+48,spot.y+16);
            var lift=new TranslateTransform();effect.RenderTransform=lift;
            var move=new System.Windows.Media.Animation.DoubleAnimation(0,-59,TimeSpan.FromMilliseconds(950));
            var fade=new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(750)){BeginTime=TimeSpan.FromMilliseconds(240)};
            fade.Completed+=(_,_)=>panel.Children.Remove(effect);
            effect.BeginAnimation(UIElement.OpacityProperty,fade);lift.BeginAnimation(TranslateTransform.YProperty,move);
        }
        void Refresh(){
            var state=farm.State;coins.Text=state.Coins.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var now=DateTimeOffset.Now;
            if(!farm.Ready){noticeText.Text="农场存档打不开，未覆盖旧数据。";notice.Visibility=Visibility.Visible;}
            for(int i=0;i<plots.Length;i++){
                var p=state.Plots[i];var old=lastPlants[i];
                if(old is not null&&p is null&&state.Coins>lastCoins){
                    int gain=Math.Min(DoulongFarmCore.Crop(old.Key)!.Yield,state.Coins-lastCoins);Pop(i,10,"🪙",$"+{gain}");
                }else if(old is {Watered:false}&&p is {Watered:true}&&old.Sown==p.Sown)Pop(i,8,"💧","✦");
                else if(stamps[i] is not null&&old is null&&p is not null)Pop(i,11,"🌱","✦");
                lastPlants[i]=p;
                var crop=DoulongFarmCore.Crop(p?.Key);bool mature=p is not null&&now>=p.ReadyAt;
                int left=p is null?0:Math.Max(0,(int)Math.Ceiling((p.ReadyAt-now).TotalSeconds));
                bool newlySown=p is not null&&!mature&&(now-p.Sown).TotalSeconds<8;
                string stateKey=p is null?"empty":p.Key+(mature?"/ripe":newlySown?"/sown":"/sprout");
                if(stamps[i]!=stateKey){
                    stamps[i]=stateKey;plantIcons[i].Children.Clear();
                    if(p is not null&&crop is not null){
                        var plant=Icon(newlySown?1:CropFrame(p.Key,mature),mature?91:60,mature?77:53,
                            newlySown?"🌰":mature?crop.Glyph:"🌱",mature?51:32);
                        plant.VerticalAlignment=VerticalAlignment.Bottom;plant.HorizontalAlignment=HorizontalAlignment.Center;
                        plant.Margin=new Thickness(0,0,0,20);plantIcons[i].Children.Add(plant);
                    }
                }
                badges[i].Text=p is null?"＋":mature?"✦":$"{left/60}:{left%60:00}"+(p.Watered?"  •":"");
                glows[i].Opacity=mature?.63:0;
                var name=p is null?"空地，点击播种":$"{crop?.Name}，"+(mature?"成熟，可收获":p.Watered?"正在生长，已浇水":"正在生长，可浇水");
                System.Windows.Automation.AutomationProperties.SetName(plots[i],name);
                plots[i].ToolTip=name;
            }
            lastCoins=state.Coins;
        }
        for(int i=0;i<plots.Length;i++){
            int index=i;var (x,y)=spots[index];
            var surface=new Grid{Background=Brushes.Transparent};
            var halo=new Border{Width=128,Height=65,CornerRadius=new CornerRadius(45),Background=Tone(255,223,115),
                VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,6),Opacity=0,IsHitTestVisible=false};
            glows[i]=halo;surface.Children.Add(halo);
            FrameworkElement soil=sprites[0] is BitmapSource land
                ?new Image{Source=land,Width=142,Height=81,Stretch=Stretch.Fill,IsHitTestVisible=false}
                :new System.Windows.Shapes.Ellipse{Width=142,Height=65,Fill=Tone(153,104,77),Stroke=Tone(102,68,56),StrokeThickness=2,IsHitTestVisible=false};
            soil.VerticalAlignment=VerticalAlignment.Bottom;soil.HorizontalAlignment=HorizontalAlignment.Center;soil.Margin=new Thickness(0,0,0,4);surface.Children.Add(soil);
            plantIcons[i]=new Grid{IsHitTestVisible=false};surface.Children.Add(plantIcons[i]);
            badges[i]=new TextBlock{Foreground=ink,FontSize=12,FontWeight=FontWeights.Bold,TextAlignment=TextAlignment.Center};
            var chip=Tag(badges[i],cream,11);chip.Padding=new Thickness(8,1,8,1);chip.HorizontalAlignment=HorizontalAlignment.Center;
            chip.VerticalAlignment=VerticalAlignment.Bottom;chip.IsHitTestVisible=false;surface.Children.Add(chip);
            var focus=new Border{CornerRadius=new CornerRadius(15),BorderBrush=cream,BorderThickness=new Thickness(2.2),IsHitTestVisible=false,Visibility=Visibility.Collapsed};
            surface.Children.Add(focus);
            var plot=Tile(surface);plots[i]=plot;
            void FocusTile()=>focus.Visibility=plot.IsKeyboardFocused||plot.IsMouseOver?Visibility.Visible:Visibility.Collapsed;
            plot.MouseEnter+=(_,_)=>FocusTile();plot.MouseLeave+=(_,_)=>FocusTile();plot.GotKeyboardFocus+=(_,_)=>FocusTile();plot.LostKeyboardFocus+=(_,_)=>FocusTile();
            plot.Click+=(_,_)=>{
                long tick=Environment.TickCount64;var current=farm.State.Plots[index];var now=DateTimeOffset.Now;
                if(taps[index]!=0&&tick-taps[index]<350)return;
                taps[index]=tick;
                if(!farm.Work(index,seed,now,out string message)&&!(current is {Watered:true}&&now<current.ReadyAt)){
                    noticeText.Text=message;notice.Visibility=Visibility.Visible;
                }else notice.Visibility=Visibility.Collapsed;
                Refresh();
            };
            Put(plot,x,y);
        }
        var worker=new Image{Width=91,Height=98,Stretch=Stretch.Uniform,Visibility=Visibility.Collapsed,IsHitTestVisible=false};
        Panel.SetZIndex(worker,20);Put(worker,0,0);
        FrameworkElement? gesture=null;
        long seenVisit=long.MinValue;
        void MoveWorker(){

            if(!FarmAway||_farmScenePlot<0||_farmScenePlot>=spots.Length){
                worker.Visibility=Visibility.Collapsed;if(gesture is not null)gesture.Visibility=Visibility.Collapsed;
                return;
            }
            var now=Environment.TickCount64;
            long elapsed=Math.Max(0,now-_farmSceneAt);
            var (fieldX,fieldY)=spots[_farmScenePlot];
            (double x,double y) gate=(42,355), elbow=(175,376), plot=(fieldX+60,fieldY+52);
            (double x,double y) Lerp((double x,double y) from,(double x,double y) to,double progress)=>
                (from.x+(to.x-from.x)*Math.Clamp(progress,0,1),from.y+(to.y-from.y)*Math.Clamp(progress,0,1));
            bool ending=_farmBackAt>now&&_farmBackAt-now<=2600;
            string pose; (double x,double y) spot;
            if(ending){
                double elapsedExit=2600-(_farmBackAt-now);
                spot=elapsedExit<1600?Lerp(plot,elbow,elapsedExit/1600):Lerp(elbow,gate,(elapsedExit-1600)/1000);
                pose=elapsedExit<1600&&plot.x<elbow.x?"right":"left";
            }else if(elapsed<_farmSceneTravelMs&&_farmSceneFromPlot>=0&&_farmSceneFromPlot<spots.Length){
                var (fromX,fromY)=spots[_farmSceneFromPlot];
                (double x,double y) from=(fromX+60,fromY+52);
                spot=Lerp(from,plot,elapsed/(double)_farmSceneTravelMs);
                pose=plot.x<from.x?"left":"right";
            }else if(elapsed<_farmSceneTravelMs){
                spot=elapsed<800?Lerp(gate,elbow,elapsed/800d):Lerp(elbow,plot,(elapsed-800)/1800d);
                pose=elapsed>=800&&plot.x<elbow.x?"left":"right";
            }else{
                spot=plot;pose="idle";
            }
            long workAge=_farmSceneAppliedAt>=0?now-_farmSceneAppliedAt:-1;
            var chore=!ending&&pose=="idle"&&workAge>=0?FarmChorePose(_farmSceneOperation,workAge):null;
            int frame=(int)((elapsed/(pose=="idle"?210:115))%100000);
            if(chore is not null){if(!ReferenceEquals(worker.Source,chore))worker.Source=chore;}
            else if(_strips.TryGetValue(pose,out var strip)&&strip.Length!=0){
                var image=strip[frame%strip.Length].Bitmap;
                if(!ReferenceEquals(worker.Source,image))worker.Source=image;
            }
            Canvas.SetLeft(worker,spot.x-worker.Width*.5);
            Canvas.SetTop(worker,spot.y-worker.Height*.78);
            worker.Visibility=Visibility.Visible;
            if(seenVisit!=_farmSceneAt){
                seenVisit=_farmSceneAt;
                if(gesture is not null)panel.Children.Remove(gesture);
                int sprite=_farmSceneOperation switch{"water"=>8,"harvest"=>9,_=>11};
                string glyph=_farmSceneOperation switch{"water"=>"💧","harvest"=>"🧺",_=>"🌱"};
                gesture=Icon(sprite,45,44,glyph,26);gesture.Visibility=Visibility.Collapsed;Panel.SetZIndex(gesture,21);Put(gesture,0,0);
            }
            if(gesture is not null){
                bool working=FarmChoreFrames.Value is null&&!ending&&workAge>=0&&workAge<7000;
                gesture.Visibility=working?Visibility.Visible:Visibility.Collapsed;
                if(working){
                    double shift=Math.Sin(workAge/290d)*5;
                    Canvas.SetLeft(gesture,spot.x+24);
                    Canvas.SetTop(gesture,spot.y-29+shift);
                }
            }
        }
        var workerClock=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(64)};
        workerClock.Tick+=(_,_)=>MoveWorker();
        var view=new Viewbox{Stretch=Stretch.Uniform,Child=panel};
        win.Content=new Border{BorderThickness=new Thickness(3),BorderBrush=outline,Background=cream,Child=view};
        var clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1)};
        _farmRefresh=Refresh;clock.Tick+=(_,_)=>Refresh();
        win.Closed+=(_,_)=>{workerClock.Stop();clock.Stop();_farmRefresh=null;_doulongFarmWindow=null;};
        Refresh();MoveWorker();win.Show();clock.Start();workerClock.Start();
    }
}
