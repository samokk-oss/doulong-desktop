using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace Doulong;
internal sealed record PondSpecies(string Key,string Name,int BaitCost,int Reward,int Sprite,string Glyph,bool Rare=false);
internal sealed record PondCast(string Fish,DateTimeOffset CastAt,DateTimeOffset BiteAt);
internal sealed record PondSave(PondCast?[] Cells,System.Collections.Generic.Dictionary<string,int>? Inventory=null,int PremiumCasts=0);
internal sealed record PondAction(string Operation,int Plot,string Fish);
internal sealed class DoulongPondCore(DoulongFarmCore wallet){
    internal static readonly PondSpecies[] Species={new("goldfish","金鱼",2,7,0,"🐠"),new("koi","锦鲤",5,14,2,"🎏"),new("bluefish","蓝鳍鱼",9,22,4,"🐟"),new("moonkoi","月光锦鲤",0,34,2,"🌙",true)};
    internal static readonly PondSpecies[] Baits=Species.Where(s=>!s.Rare).ToArray();
    internal static string CatchKey(string bait,int premiumCasts)=>bait=="bluefish"&&premiumCasts%4==3?"moonkoi":bait;
    internal int PremiumUntilRare=>4-State.PremiumCasts%4;
    internal int ActiveSlot{
        get{
            int slot=-1;var slots=State.Cells;
            for(int i=0;i<slots.Length;i++)if(slots[i] is PondCast candidate&&
                (slot<0||candidate.CastAt<slots[slot]!.CastAt))slot=i;
            return slot;
        }
    }
    internal PondCast? ActiveLine=>ActiveSlot is int slot&&slot>=0?State.Cells[slot]:null;
    internal int QueuedLines=>Math.Max(0,State.Cells.Count(c=>c is not null)-1);
    internal const int HookAnimationMs=1580;
    internal static DateTimeOffset HookReady(PondCast line)=>line.BiteAt<line.CastAt.AddMilliseconds(HookAnimationMs)
        ?line.BiteAt:line.CastAt.AddMilliseconds(HookAnimationMs);
    internal static double Meter(DateTimeOffset bite,DateTimeOffset now){
        double phase=(Math.Max(0,(now-bite).TotalMilliseconds)%2900)/1450;
        return phase<=1?phase:2-phase;
    }
    internal static double WindowStart(string fish)=>fish=="moonkoi"?.51:.35;
    internal static double WindowEnd(string fish)=>fish=="moonkoi"?.64:.71;
    internal static bool HitsWindow(string fish,double value)=>double.IsFinite(value)&&value>=WindowStart(fish)&&value<=WindowEnd(fish);
    private static readonly PondSave Empty=new(new PondCast?[4]);
    internal PondSave State=>wallet.State.Pond is {Cells.Length:4} pond?pond:Empty;
    internal const int InventoryCap=9999;
    internal int Coins=>wallet.State.Coins;
    internal int FishCount(string fish)=>State.Inventory?.TryGetValue(fish,out int n)==true?n:0;
    internal static string Rarity(string fish)=>fish switch {"goldfish"=>"普通","koi"=>"少见","bluefish"=>"稀有","moonkoi"=>"极稀有",_=>"未知"};
    internal static PondSpecies? Kind(string? k)=>Species.FirstOrDefault(s=>s.Key==k);
    internal bool Ready=>wallet.Ready&&(wallet.State.Pond is null||(wallet.State.Pond.Cells is {Length:4} cells&&cells.All(f=>f is null||Kind(f.Fish) is not null&&
                f.BiteAt>=f.CastAt&&f.BiteAt-f.CastAt<=TimeSpan.FromMinutes(3))&&
        (wallet.State.Pond.PremiumCasts is >=0 and <=3)&&(wallet.State.Pond.Inventory is null||(wallet.State.Pond.Inventory.Count<=Species.Length&&
            wallet.State.Pond.Inventory.All(kv=>Kind(kv.Key) is not null&&kv.Value is >=1 and <=InventoryCap)))));
    internal PondAction[] Allowed(DateTimeOffset now){
        if(!Ready)return Array.Empty<PondAction>();
        var line=ActiveLine;
        if(line is null)return Baits.Where(s=>Coins>=s.BaitCost&&FishCount(CatchKey(s.Key,State.PremiumCasts))<InventoryCap).Select(s=>new PondAction("cast",0,s.Key)).ToArray();
        return now>=HookReady(line)&&FishCount(line.Fish)<InventoryCap?new[]{new PondAction("reel",0,line.Fish)}:Array.Empty<PondAction>();
    }
    internal bool Apply(string op,int i,string? fish,DateTimeOffset now,out string label,int deliveryDelayMs=0){
        label="";
        if(!Allowed(now).Any(a=>a.Operation==op&&a.Plot==i&&a.Fish==fish))return false;
        var s=Kind(fish)!;var copy=(PondCast?[])State.Cells.Clone();
        int delta;var stock=State.Inventory;int premium=State.PremiumCasts;
                if(op=="cast"){
            var castAt=now.AddMilliseconds(deliveryDelayMs);
            copy[0]=new(CatchKey(s.Key,premium),castAt,castAt.AddMilliseconds(HookAnimationMs));
            if(s.Key=="bluefish")premium=(premium+1)%4;
            delta=-s.BaitCost;label=$"抛竿了，鱼饵花了 {s.BaitCost} 金币";
        }
                else if(op=="reel"){
            int slot=ActiveSlot;if(slot<0)return false;copy[slot]=null;delta=0;
            stock=stock is null?new(StringComparer.Ordinal):new(stock,StringComparer.Ordinal);
            stock[s.Key]=FishCount(s.Key)+1;
            label=$"钓起{s.Name}（{Rarity(s.Key)}），已放进仓库";
        }
        else return false;
        if(wallet.SavePond(State with{Cells=copy,Inventory=stock,PremiumCasts=premium},delta))return true;
        label="鱼塘没有保存成功，鱼和金币都没变。";return false;
    }
    internal bool MissReel(int i,PondCast expected,DateTimeOffset now,out string label){
        label="鱼塘没能保存，原样保留了这竿。";
                int slot=ActiveSlot;
        if(!Ready||i!=0||slot<0||State.Cells[slot]!=expected||now<HookReady(expected))return false;
        var cells=(PondCast?[])State.Cells.Clone();
        cells[slot]=null;
        if(!wallet.SavePond(State with{Cells=cells},0))return false;
        label="鱼跑掉了";return true;
    }
    internal bool SellOne(string? fish,out string label){
        label="";
        if(!Ready||Kind(fish) is not PondSpecies kind||FishCount(kind.Key)<=0){label="仓库里没有这条鱼。";return false;}
        if(Coins>1_000_000-kind.Reward){label="金币已接近上限，这条鱼先留在仓库。";return false;}
        var stock=new System.Collections.Generic.Dictionary<string,int>(State.Inventory!,StringComparer.Ordinal);
        int amount=FishCount(kind.Key);
        if(amount==1)stock.Remove(kind.Key);else stock[kind.Key]=amount-1;
        if(!wallet.SavePond(State with {Inventory=stock},kind.Reward)){label="没有保存成功，鱼和金币都没变。";return false;}
        label=$"卖出 1 条{kind.Name}，获得 {kind.Reward} 金币";return true;
    }
}
internal sealed partial class PetWindow{
    private DoulongPondCore? _pond;
    private Window? _pondWindow;
    private Action? _pondRefresh;
    private DoulongPondCore PondCore()=>_pond??=new(FarmCore());
    private object GetDoulongPondPlan(){
        var p=PondCore();var now=DateTimeOffset.Now;
        return new{ready=p.Ready,coins=p.Coins,species=DoulongPondCore.Species.Select(s=>new{key=s.Key,name=s.Name,baitCost=s.BaitCost,catchValue=s.Reward,salePrice=s.Reward,biteSeconds=2,rare=s.Rare,rarity=DoulongPondCore.Rarity(s.Key)}).ToArray(),
            bait=DoulongPondCore.Baits.Select((s,i)=>new{key=s.Key,tier=i+1,cost=s.BaitCost,catchValue=s.Reward,biteSeconds=2,
                rareAtPlot=i==2?(int?)0:null,rareFish=i==2?"moonkoi":null,rareNext=i==2&&p.PremiumUntilRare==1,premiumUntilRare=i==2?(int?)p.PremiumUntilRare:null}).ToArray(),
            queuedLegacyLines=p.QueuedLines,plots=new[]{p.ActiveLine}.Select(f=>new{plot=0,fish=f?.Fish,stage=f is null?"empty":now>=DoulongPondCore.HookReady(f)?"bite":"waiting",
                remainingSeconds=f is null?0:Math.Max(0,(int)Math.Ceiling((DoulongPondCore.HookReady(f)-now).TotalSeconds))}).ToArray(),
            inventory=DoulongPondCore.Species.Where(s=>p.FishCount(s.Key)>0).Select(s=>new{fish=s.Key,name=s.Name,
                rarity=DoulongPondCore.Rarity(s.Key),count=p.FishCount(s.Key),salePrice=s.Reward}).ToArray(),
            actions=p.Allowed(now).Select(a=>new{operation=a.Operation,plot=a.Plot,fish=a.Fish}).ToArray()};
    }
    private bool ApplyDoulongPondPlan(string operation,int plot,string? fish,out string label,int deliveryDelayMs=0){
        if(!PondCore().Apply(operation,plot,fish,DateTimeOffset.Now,out label,deliveryDelayMs))return false;
        _pondRefresh?.Invoke();_farmRefresh?.Invoke();return true;
    }
    private static BitmapSource? PondImage(string folder,string name){
        try{
            var f=new FileInfo(Path.Combine(AppContext.BaseDirectory,"Art",folder,name));
            if(!f.Exists||f.Length>18_000_000||(f.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            using var stream=f.OpenRead();var b=BitmapFrame.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            if(b.PixelWidth>4096||b.PixelHeight>4096)return null;b.Freeze();return b;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException){return null;}
    }
    private static BitmapSource?[] PondIcons(){
        var tiles=new BitmapSource?[9];
        if(PondImage("ui","Doulong-Pond-Fish-Atlas.png") is not BitmapSource sheet||sheet.PixelWidth<120||sheet.PixelHeight<120)return tiles;
        for(int i=0;i<9;i++){
            int x=i%3,y=i/3,l=x*sheet.PixelWidth/3,t=y*sheet.PixelHeight/3;
            int w=(x+1)*sheet.PixelWidth/3-l,h=(y+1)*sheet.PixelHeight/3-t;
            var crop=new CroppedBitmap(sheet,new Int32Rect(l,t,w,h));
            var bgra=new FormatConvertedBitmap(crop,PixelFormats.Bgra32,null,0);var a=new byte[w*h*4];bgra.CopyPixels(a,w*4,0);
            int left=w,top=h,right=-1,bottom=-1;
            for(int r=0;r<h;r++)for(int c=0;c<w;c++)if(a[(r*w+c)*4+3]>=44){left=Math.Min(left,c);top=Math.Min(top,r);right=Math.Max(right,c);bottom=Math.Max(bottom,r);}
            if(right<left||bottom<top)continue;
            var trim=new CroppedBitmap(crop,new Int32Rect(left,top,right-left+1,bottom-top+1));trim.Freeze();tiles[i]=trim;
        }
        return tiles;
    }
    private static BitmapSource? PondFloatArt(){
        if(PondImage("ui","Doulong-Pond-Float.png") is not BitmapSource raw)return null;
        double fit=Math.Min(1,512d/Math.Max(raw.PixelWidth,raw.PixelHeight));
        BitmapSource preview=fit<1?new TransformedBitmap(raw,new ScaleTransform(fit,fit)):raw;
        var png=new FormatConvertedBitmap(preview,PixelFormats.Bgra32,null,0);
        int w=png.PixelWidth,h=png.PixelHeight,l=w,t=h,r=-1,b=-1;
        byte[] pixels=new byte[w*h*4];png.CopyPixels(pixels,w*4,0);bool clear=false;
        for(int y=0;y<h;y++)for(int x=0;x<w;x++){
            int a=pixels[(y*w+x)*4+3];if(a<16)clear=true;
            if(a<35)continue;l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
        }
        if(!clear||r<l||b<t)return null;
        l=Math.Max(0,l-2);t=Math.Max(0,t-2);r=Math.Min(w-1,r+2);b=Math.Min(h-1,b+2);
        var trim=new CroppedBitmap(png,new Int32Rect(l,t,r-l+1,b-t+1));trim.Freeze();return trim;
    }
    private static (bool Visible,double Offset,double Wave,double Splash,double Shadow,double Swim) PondFloatMotion(PondCast? line,DateTimeOffset now){
        if(line is null||now<line.CastAt)return (false,0,0,0,0,0);
        double age=(now-line.CastAt).TotalMilliseconds;
        static double Arc(double t,double len)=>t>=0&&t<len?Math.Sin(t*Math.PI/len):0;
        if(age<210)return (true,-44*Math.Pow(1-age/210,2),0,0,0,0);
        if(age<850){
            double swim=(age-210)/640;
            return (true,Math.Sin(swim*Math.PI*2)*1.25,0,0,.68*Math.Clamp(swim*6,0,1),1-Math.Pow(1-swim,2));
        }
        double hit=age-850;
        if(hit<730){
            double bob=15*Arc(hit,260)-6*Arc(hit-250,160)+10*Arc(hit-420,240);
            double splash=Math.Max(Arc(hit,390),.7*Arc(hit-400,300));
            return (true,bob,.02+hit/750,splash,.68*Math.Clamp(1-hit/120,0,1),1);
        }
        // The striking animation happens once; the meter stays available until the player reels.
        return (true,Math.Sin(hit/155)*1.5,0,0,0,1);
    }
    private void OpenDoulongPond(){
        if(_pondWindow is not null){_pondWindow.Activate();return;}
        var pond=PondCore();var icons=PondIcons();var ink=Tone(70,51,102);var paper=Tone(255,247,223);var edge=Tone(122,111,163);var soft=Tone(229,216,250);
        var board=new Canvas{Width=800,Height=515,Background=Tone(178,225,180),ClipToBounds=true};
        void Put(UIElement e,double x,double y){Canvas.SetLeft(e,x);Canvas.SetTop(e,y);board.Children.Add(e);}
        if(PondImage("ui","Doulong-Pond-Scene.png") is BitmapSource scenery)Put(new Image{Source=scenery,Width=800,Height=515,Stretch=Stretch.UniformToFill,IsHitTestVisible=false},0,0);
        else{
            Put(new System.Windows.Shapes.Ellipse{Width=730,Height=385,Fill=Tone(235,208,152)},34,53);
            Put(new System.Windows.Shapes.Ellipse{Width=690,Height=344,Fill=Tone(126,198,219),Stroke=Tone(78,160,188),StrokeThickness=4},53,71);
            Put(new Border{Width=140,Height=78,Background=Tone(185,137,94),CornerRadius=new CornerRadius(11)},22,342);
        }
        Border Card(UIElement child,Brush bg)=>new(){Child=child,Background=bg,BorderBrush=edge,BorderThickness=new Thickness(1.4),CornerRadius=new CornerRadius(13),Padding=new Thickness(9,4,9,4)};
        TextBlock Text(string s,int font=13)=>new(){Text=s,Foreground=ink,FontSize=font,FontWeight=FontWeights.SemiBold,VerticalAlignment=VerticalAlignment.Center};
        FrameworkElement Icon(int i,double w,double h,string glyph,int size=25)=>i>=0&&icons[i] is BitmapSource b
            ?new Image{Source=b,Width=w,Height=h,Stretch=Stretch.Uniform,IsHitTestVisible=false}
            :new TextBlock{Text=glyph,Width=w,Height=h,TextAlignment=TextAlignment.Center,FontSize=size,IsHitTestVisible=false,FontFamily=new FontFamily("Segoe UI Emoji, Microsoft YaHei UI")};
        ControlTemplate ButtonSkin(){
            var t=new ControlTemplate(typeof(Button));var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(content);t.VisualTree=border;return t;
        }
        var skin=ButtonSkin();
        
        var dragGround=new Border{Width=800,Height=58,Background=Brushes.Transparent};
        Put(dragGround,0,0);
        var wallet=Text("",18);
        var walletRow=new StackPanel{Orientation=Orientation.Horizontal};
        var coin=FarmAtlas()[10];
        if(coin is BitmapSource art){
            var gold=new Image{Source=art,Width=23,Height=21,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,5,0),IsHitTestVisible=false};
            RenderOptions.SetBitmapScalingMode(gold,BitmapScalingMode.HighQuality);
            System.Windows.Automation.AutomationProperties.SetName(gold,"鱼塘金币图标");
            walletRow.Children.Add(gold);
        }else{
            var label=Text("金币",14);label.Margin=new Thickness(0,0,5,0);walletRow.Children.Add(label);
        }
        System.Windows.Automation.AutomationProperties.SetName(wallet,"鱼塘金币余额");
        walletRow.Children.Add(wallet);Put(Card(walletRow,paper),614,15);
        var win=new Window{Title="豆龙的小鱼塘",Width=810,Height=531,MinWidth=510,MinHeight=344,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.CanResize,
            ShowInTaskbar=false,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=paper,
            FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI Emoji"),Foreground=ink,UseLayoutRounding=true};
        _pondWindow=win;UseDragHeader(win,dragGround,"pond");UseDragHeader(win,walletRow,"pond");
        var close=new Button{Template=skin,Content="×",Width=42,Height=38,Background=paper,BorderBrush=edge,FontSize=24};
        close.Click+=(_,_)=>win.Close();Put(close,741,15);
        
        var belt=new StackPanel{Orientation=Orientation.Horizontal};
        string picked=DoulongPondCore.Species[0].Key;var choices=new Button[3];
        void SelectBait(){for(int i=0;i<3;i++)choices[i].Background=DoulongPondCore.Species[i].Key==picked?soft:paper;}
        for(int i=0;i<3;i++){
            var s=DoulongPondCore.Baits[i];var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(Icon(s.Sprite+1,33,30,s.Glyph));
            row.Children.Add(Text($"{(i==0?"普通":i==1?"进阶":"高级")}饵  {s.BaitCost}"));
            var b=new Button{Template=skin,Content=row,BorderBrush=edge,Padding=new Thickness(5,1,5,1),Margin=new Thickness(3,0,0,0),
                ToolTip=$"花 {s.BaitCost} 金币 · 抛竿即上鱼 · 鱼的售价 {s.Reward} 金币"+(i==2?" · 每四份高级饵会钓到月光锦鲤":"")};
            b.Click+=(_,_)=>{picked=s.Key;SelectBait();};choices[i]=b;belt.Children.Add(b);
        }
        SelectBait();Put(Card(belt,paper),200,455);
        var note=Text("");var toast=Card(note,paper);toast.Visibility=Visibility.Collapsed;Put(toast,21,70);
        (double x,double y)[] spots={(295,172)};
        var tiles=new Button[1];var status=new TextBlock[1];var animals=new Grid[1];var bobbers=new FrameworkElement[1];var meters=new Canvas[1];var baselines=new Border[1];var sliders=new Border[1]; var drawn=new double[1];
        var bob=new TranslateTransform[1];var ripple=new System.Windows.Shapes.Ellipse[1];
        var rippleScale=new ScaleTransform[1];var spray=new Canvas[1];var sprayLift=new TranslateTransform[1];
        var shadowDrift=new TranslateTransform[1];var drawnFloat=PondFloatArt();var cached=new string?[1];var prior=new PondCast?[1];var taps=new long[1];var missed=new bool[1];
        
        var drawer=new Grid{Width=560,Height=344};
        drawer.RowDefinitions.Add(new(){Height=new GridLength(47)});
        drawer.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});
        drawer.RowDefinitions.Add(new(){Height=new GridLength(28)});
        var bar=new DockPanel();bar.LastChildFill=true;
        var dismiss=new Button{Template=skin,Content="返回鱼塘",Foreground=ink,Background=soft,BorderBrush=edge,Padding=new Thickness(11,4,11,4),Height=31};
        DockPanel.SetDock(dismiss,Dock.Right);bar.Children.Add(dismiss);bar.Children.Add(Text("鱼篓仓库",23));drawer.Children.Add(bar);
        var storage=new Grid();
        storage.ColumnDefinitions.Add(new(){Width=new GridLength(188)});
        storage.ColumnDefinitions.Add(new(){Width=new GridLength(12)});
        storage.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
        Grid.SetRow(storage,1);drawer.Children.Add(storage);
        var collection=new StackPanel();
        storage.Children.Add(Card(collection,soft));
        var inspect=new StackPanel{HorizontalAlignment=HorizontalAlignment.Stretch};
        var portrait=new Grid{Height=96,HorizontalAlignment=HorizontalAlignment.Center};
        var fishTitle=Text("",22);fishTitle.HorizontalAlignment=HorizontalAlignment.Center;
        var badge=Text("",14);badge.HorizontalAlignment=HorizontalAlignment.Center;
        var estimate=Text("",14);estimate.HorizontalAlignment=HorizontalAlignment.Center;
        var sale=new Button{Template=skin,Foreground=ink,Background=soft,BorderBrush=edge,Padding=new Thickness(12,6,12,6),
            Margin=new Thickness(0,11,0,0),HorizontalAlignment=HorizontalAlignment.Center};
        inspect.Children.Add(portrait);inspect.Children.Add(fishTitle);inspect.Children.Add(badge);inspect.Children.Add(estimate);inspect.Children.Add(sale);
        var detail=Card(inspect,paper);Grid.SetColumn(detail,2);storage.Children.Add(detail);
        var warehouseNote=Text("");Grid.SetRow(warehouseNote,2);drawer.Children.Add(warehouseNote);
        var warehouse=Card(drawer,paper);warehouse.Visibility=Visibility.Collapsed;Panel.SetZIndex(warehouse,50);Put(warehouse,111,86);
        var crateRow=new StackPanel{Orientation=Orientation.Horizontal};
        var crate=new Canvas{Width=30,Height=25,Margin=new Thickness(0,0,7,0),IsHitTestVisible=false};
        crate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M4,12 H26 L23,22 Q22,23 20,23 H10 Q8,23 7,21 Z"),
            Fill=Tone(225,163,108),Stroke=Tone(127,81,107),StrokeThickness=1.6,StrokeLineJoin=PenLineJoin.Round});
        crate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M8,12 C10,3 20,3 22,12 M10,16 H22 M11,20 H21"),
            Stroke=Tone(127,81,107),StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round});
        crate.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse("M10,9 Q15,3 20,8 L23,5 L23,11 L20,9 Q15,13 10,9 Z"),
            Fill=Tone(160,225,229),Stroke=Tone(84,131,161),StrokeThickness=1.2,StrokeLineJoin=PenLineJoin.Round});
        crateRow.Children.Add(crate);crateRow.Children.Add(Text("仓库"));
        var storageLink=new Button{Template=skin,Content=crateRow,Background=paper,Foreground=ink,BorderBrush=edge,
            Padding=new Thickness(17,7,17,7),ToolTip="检视鱼和出售"};
        System.Windows.Automation.AutomationProperties.SetName(storageLink,"仓库");Put(storageLink,37,460);
        string? looking=null;
        string? drawnSummary=null;
        int inspectedCount=-1,inspectedGold=-1;
        Brush RarityColor(string key)=>key switch{"moonkoi"=>Tone(165,94,24),"bluefish"=>Tone(127,58,162),
            "koi"=>Tone(42,101,160),_=>ink};
        void RefreshWarehouse(){
            var groups=DoulongPondCore.Species.Where(s=>pond.FishCount(s.Key)>0).ToArray();
            if(looking is null||!groups.Any(s=>s.Key==looking))looking=groups.FirstOrDefault()?.Key;
            string stats=string.Join("|",groups.Select(s=>s.Key+":"+pond.FishCount(s.Key)))+"@"+looking;
            if(stats!=drawnSummary){
                drawnSummary=stats;collection.Children.Clear();
                if(groups.Length==0){collection.Children.Add(Text("还没有鱼"));collection.Children.Add(Text("钓到的鱼会存这里。",12));}
                foreach(var species in groups){
                    var row=new DockPanel();
                    var art=Icon(species.Sprite+1,38,36,species.Glyph,24);DockPanel.SetDock(art,Dock.Left);row.Children.Add(art);
                    var names=new StackPanel();
                    names.Children.Add(Text($"{species.Name} ×{pond.FishCount(species.Key)}",14));
                    var rar=Text(DoulongPondCore.Rarity(species.Key),11);rar.Foreground=RarityColor(species.Key);names.Children.Add(rar);
                    row.Children.Add(names);
                    var b=new Button{Template=skin,Content=row,Foreground=ink,Background=species.Key==looking?paper:soft,BorderBrush=edge,
                        Padding=new Thickness(4,2,8,2),Margin=new Thickness(0,0,0,5)};
                    b.Click+=(_,_)=>{looking=species.Key;warehouseNote.Text="";inspectedCount=-1;RefreshWarehouse();};
                    collection.Children.Add(b);
                }
                inspectedCount=-1;
            }
            var current=DoulongPondCore.Kind(looking);
            int count=current is null?0:pond.FishCount(current.Key);
            if(inspectedCount==count&&inspectedGold==pond.Coins)return;
            inspectedCount=count;inspectedGold=pond.Coins;
            portrait.Children.Clear();
            if(current is null){
                portrait.Children.Add(Icon(7,115,91,"🧺",54));fishTitle.Text="鱼篓还是空的";badge.Text="";estimate.Text="到鱼塘抛一竿吧。";sale.Visibility=Visibility.Collapsed;return;
            }
            portrait.Children.Add(Icon(current.Sprite+1,145,92,current.Glyph,63));fishTitle.Text=current.Name;
            badge.Text="◆ "+DoulongPondCore.Rarity(current.Key);badge.Foreground=RarityColor(current.Key);
            estimate.Text=$"库存 ×{count}   ·   售价 {current.Reward} 金币／条";
            sale.Visibility=Visibility.Visible;sale.Content=$"卖出 1 条  ＋{current.Reward}";sale.IsEnabled=pond.Ready&&count>0&&pond.Coins<=1_000_000-current.Reward;
        }
        sale.Click+=(_,_)=>{
            _=pond.SellOne(looking,out string result);warehouseNote.Text=result;Refresh();
            _farmRefresh?.Invoke();
        };
        void Dismiss(){warehouse.Visibility=Visibility.Collapsed;warehouseNote.Text="";storageLink.Focus();}
        dismiss.Click+=(_,_)=>Dismiss();
        storageLink.Click+=(_,_)=>{warehouse.Visibility=Visibility.Visible;warehouseNote.Text="";RefreshWarehouse();dismiss.Focus();};
        win.PreviewKeyDown+=(_,e)=>{
            if(e.Key!=System.Windows.Input.Key.Escape)return;e.Handled=true;
            if(warehouse.Visibility==Visibility.Visible)Dismiss();else win.Close();
        };
        void Fx(int i,int sprite,string glyph,string text){
            var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(Icon(sprite,39,35,glyph));row.Children.Add(Text(text,18));
            var pop=Card(row,paper);pop.IsHitTestVisible=false;Panel.SetZIndex(pop,12);var loc=spots[i];Put(pop,loc.x+60,loc.y+28);
            var transform=new TranslateTransform();pop.RenderTransform=transform;
            var rise=new System.Windows.Media.Animation.DoubleAnimation(0,-54,TimeSpan.FromMilliseconds(820));
            var fade=new System.Windows.Media.Animation.DoubleAnimation(1,0,TimeSpan.FromMilliseconds(840));fade.Completed+=(_,_)=>board.Children.Remove(pop);
            transform.BeginAnimation(TranslateTransform.YProperty,rise);pop.BeginAnimation(UIElement.OpacityProperty,fade);
        }
        void Refresh(){
            wallet.Text=pond.Coins.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var now=DateTimeOffset.Now;
            if(!pond.Ready){toast.Visibility=Visibility.Visible;note.Text="鱼塘存档打不开，原数据未改。";}
            for(int i=0;i<spots.Length;i++){
                var line=pond.ActiveLine;var s=DoulongPondCore.Kind(line?.Fish);bool bite=line is not null&&now>=DoulongPondCore.HookReady(line);
                if(cached[i] is not null){
                    if(prior[i] is PondCast old&&line!=old){
                        if(missed[i])Fx(i,8,"💦","鱼跑掉了");
                        else if(DoulongPondCore.Kind(old.Fish) is PondSpecies landed)Fx(i,landed.Sprite+1,landed.Glyph,"＋1");
                    }
                }
                missed[i]=false;prior[i]=line;
                string mark=line is null?"empty":line.Fish+(bite?"/bite":"/cast");
                if(cached[i]!=mark){
                    cached[i]=mark;
                }

                                status[i].Text=line is null?"抛竿":bite?(s?.Rare==true?"☾ 月光锦鲤":"对准色带收竿"):"";
                meters[i].Visibility=bite?Visibility.Visible:Visibility.Collapsed;
                if(bite&&s is not null){
                    double lo=DoulongPondCore.WindowStart(line!.Fish),hi=DoulongPondCore.WindowEnd(line.Fish);
                    Canvas.SetLeft(baselines[i],5+112*lo);baselines[i].Width=112*(hi-lo);
                    baselines[i].Background=s.Rare?Tone(250,199,91):Tone(154,233,164);
                }

                var caption=line is null?"抛竿，消耗所选鱼饵":bite?"咬钩了，点击收竿":"鱼影正在靠近";
                tiles[i].ToolTip=caption;System.Windows.Automation.AutomationProperties.SetName(tiles[i],caption);
            }
                        if(warehouse is {Visibility:Visibility.Visible})RefreshWarehouse();
        }
        for(int i=0;i<spots.Length;i++){
            int n=i;var (x,y)=spots[i];var layer=new Grid{Background=Brushes.Transparent};
            var water=new System.Windows.Shapes.Ellipse{Width=170,Height=86,Fill=Tone(86,173,201),Stroke=Tone(193,244,240),StrokeThickness=2,Opacity=.45};
            layer.Children.Add(water);

            var rig=new Canvas{Width=68,Height=60,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Top,
                Margin=new Thickness(90,25,0,0),IsHitTestVisible=false};
            // A submerged silhouette, not a visible fish sprite looping in the water.
            shadowDrift[i]=new TranslateTransform();
            animals[i]=new Grid{Width=56,Height=23,Opacity=0,IsHitTestVisible=false,RenderTransform=shadowDrift[i]};
            animals[i].Children.Add(new System.Windows.Shapes.Path{
                Data=Geometry.Parse("M2 11 Q11 6 17 8 Q29 -1 46 5 Q52 7 55 11 Q51 17 42 19 Q27 22 17 15 Q9 14 2 19 Q5 15 5 12 Z M24 8 Q27 2 35 1 L33 7 Z"),
                Fill=Tone(28,86,117),Stroke=Tone(46,119,142),StrokeThickness=1,StrokeLineJoin=PenLineJoin.Round});
            Canvas.SetLeft(animals[i],5);Canvas.SetTop(animals[i],35);rig.Children.Add(animals[i]);
            var waterline=new System.Windows.Shapes.Ellipse{Width=29,Height=8,Stroke=Tone(210,249,250),StrokeThickness=1.25,Opacity=.5};
            Canvas.SetLeft(waterline,19.5);Canvas.SetTop(waterline,34);rig.Children.Add(waterline);
            rippleScale[i]=new ScaleTransform(.75,.75);
            ripple[i]=new System.Windows.Shapes.Ellipse{Width=34,Height=10,Stroke=Tone(231,255,247),StrokeThickness=1.3,Opacity=0,
                RenderTransformOrigin=new Point(.5,.5),RenderTransform=rippleScale[i]};
            Canvas.SetLeft(ripple[i],17);Canvas.SetTop(ripple[i],33);rig.Children.Add(ripple[i]);
            bob[i]=new TranslateTransform();
            if(drawnFloat is BitmapSource painted){
                double fit=Math.Min(36d/painted.PixelWidth,39d/painted.PixelHeight),fw=painted.PixelWidth*fit,fh=painted.PixelHeight*fit;
                var sprite=new Image{Source=painted,Width=fw,Height=fh,Stretch=Stretch.Uniform,RenderTransform=bob[i]};
                RenderOptions.SetBitmapScalingMode(sprite,BitmapScalingMode.HighQuality);
                // Clip the stem at the waterline, so a hard bite can visibly pull the float underwater.
                var surface=new Canvas{Width=68,Height=39,ClipToBounds=true,IsHitTestVisible=false};
                Canvas.SetLeft(sprite,(68-fw)/2);Canvas.SetTop(sprite,48-fh);
                surface.Children.Add(sprite);rig.Children.Add(surface);
            }else{
                var sprite=new System.Windows.Shapes.Ellipse{Width=12,Height=21,Fill=Tone(242,103,110),Stroke=paper,StrokeThickness=2,RenderTransform=bob[i]};
                Canvas.SetLeft(sprite,28);Canvas.SetTop(sprite,18);rig.Children.Add(sprite);
            }
            sprayLift[i]=new TranslateTransform();
            spray[i]=new Canvas{Width=68,Height=45,Opacity=0,RenderTransform=sprayLift[i]};
            var drops=new System.Windows.Shapes.Path{Data=Geometry.Parse("M24 36 Q17 29 15 23 Q23 24 26 33 Z M43 35 Q46 26 54 22 Q52 31 46 36 Z M33 30 Q28 23 33 17 Q38 23 34 30 Z M13 34 A3 3 0 1 0 13.1 34 M55 31 A2.2 2.2 0 1 0 55.1 31"),
                Fill=Tone(225,254,255),Stroke=Tone(122,215,233),StrokeThickness=1.1,StrokeLineJoin=PenLineJoin.Round};
            spray[i].Children.Add(drops);rig.Children.Add(spray[i]);
            bobbers[i]=rig;System.Windows.Automation.AutomationProperties.SetName(rig,"鱼塘浮漂");
            layer.Children.Add(rig);
            meters[i]=new Canvas{Width=122,Height=12,Background=Tone(69,89,125),VerticalAlignment=VerticalAlignment.Top,
                HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,11,0,0),Visibility=Visibility.Collapsed,IsHitTestVisible=false};
            baselines[i]=new Border{Height=10,CornerRadius=new CornerRadius(3)};Canvas.SetTop(baselines[i],1);meters[i].Children.Add(baselines[i]);
            sliders[i]=new Border{Width=5,Height=12,CornerRadius=new CornerRadius(2),Background=paper};meters[i].Children.Add(sliders[i]);
            layer.Children.Add(meters[i]);
            status[i]=Text("");var chip=Card(status[i],paper);chip.HorizontalAlignment=HorizontalAlignment.Center;
            chip.VerticalAlignment=VerticalAlignment.Bottom;chip.Padding=new Thickness(7,1,7,1);layer.Children.Add(chip);
            var t=new ControlTemplate(typeof(Button));var cp=new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);cp.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Stretch);t.VisualTree=cp;
            var b=new Button{Template=t,Content=layer,Width=186,Height=108,IsEnabled=pond.Ready,Cursor=System.Windows.Input.Cursors.Hand};
            b.MouseEnter+=(_,_)=>water.Opacity=.71;b.MouseLeave+=(_,_)=>water.Opacity=.45;
            b.Click+=(_,_)=>{
                long tick=Environment.TickCount64;if(taps[n]!=0&&tick-taps[n]<350)return;taps[n]=tick;
                var old=pond.ActiveLine;var now=DateTimeOffset.Now;if(old is not null&&(now<DoulongPondCore.HookReady(old)||meters[n].Visibility!=Visibility.Visible))return;
                if(old is not null&&!DoulongPondCore.HitsWindow(old.Fish,drawn[n])){
                    if(pond.MissReel(n,old,now,out string result)){
                        missed[n]=true;toast.Visibility=Visibility.Collapsed;Refresh();
                    }else{note.Text=result;toast.Visibility=Visibility.Visible;}
                    return;
                }
                if(pond.Apply(old is null?"cast":"reel",n,old?.Fish??picked,now,out string msg)){
                    toast.Visibility=Visibility.Collapsed;_farmRefresh?.Invoke();
                }else{note.Text=msg.Length==0?"金币不够买这份鱼饵。":msg;toast.Visibility=Visibility.Visible;}
                Refresh();
            };
            tiles[i]=b;Put(b,x,y);
        }
        var worker=new Image{Width=83,Height=92,Stretch=Stretch.Uniform,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
        var rod=Icon(7,43,45,"🎣");rod.Visibility=Visibility.Collapsed;Panel.SetZIndex(worker,10);Panel.SetZIndex(rod,11);
        Put(worker,0,0);Put(rod,0,0);
        void Motion(){
            long now=Environment.TickCount64;double phase=(now%110000)/800d;
                        var wall=DateTimeOffset.Now;
            for(int i=0;i<spots.Length;i++){
                var line=pond.ActiveLine;
                var motion=PondFloatMotion(line,wall);
                bobbers[i].Visibility=motion.Visible?Visibility.Visible:Visibility.Collapsed;
                animals[i].Opacity=motion.Shadow;
                shadowDrift[i].X=-86*(1-motion.Swim);
                shadowDrift[i].Y=16*(1-motion.Swim)+1.8*Math.Sin(motion.Swim*Math.PI*3)*(1-motion.Swim);
                bob[i].Y=motion.Offset;
                rippleScale[i].ScaleX=.7+motion.Wave*.9;rippleScale[i].ScaleY=.75+motion.Wave*.7;
                ripple[i].Opacity=motion.Wave>0?.68*(1-motion.Wave):0;
                spray[i].Opacity=motion.Splash;sprayLift[i].Y=-motion.Splash*4;
                bool canReel=line is not null&&DoulongPondCore.HookReady(line)<=wall;
                if((meters[i].Visibility==Visibility.Visible)!=canReel)Refresh();
                if(canReel){
                    drawn[i]=DoulongPondCore.Meter(DoulongPondCore.HookReady(line!),wall);Canvas.SetLeft(sliders[i],3+112*drawn[i]);
                }
            }
            if(!PondAway||_pondScenePlot<0||_pondScenePlot>=spots.Length){worker.Visibility=rod.Visibility=Visibility.Collapsed;return;}
            var (x,y)=spots[_pondScenePlot];long age=Math.Max(0,now-_pondSceneAt);
            long remaining=_pondBackAt-now;bool returning=remaining is >0 and <2300;
            double travel=returning?remaining/2300d:Math.Min(1,age/2300d);
            string pose=travel>=.999?"idle":returning?"left":"right";
            var chore=!returning&&travel>=.999?(_pondReelPoseAt>0
                ?PondChorePose("reel",now-_pondReelPoseAt):PondChorePose(_pondSceneOperation,age-2300)):null;
            if(chore is not null){if(!ReferenceEquals(worker.Source,chore))worker.Source=chore;}
            else if(_strips.TryGetValue(pose,out var frames)&&frames.Length>0)worker.Source=frames[(int)((age/(pose=="idle"?200:105))%frames.Length)].Bitmap;
            double px=22+226*travel,py=333-55*travel;
            Canvas.SetLeft(worker,px);Canvas.SetTop(worker,py);worker.Visibility=Visibility.Visible;
            bool work=chore is null&&travel>=.999&&age<10800;
            rod.Visibility=work?Visibility.Visible:Visibility.Collapsed;
            if(work){Canvas.SetLeft(rod,px+56);Canvas.SetTop(rod,py+22+Math.Sin(phase*4)*(_pondSceneOperation=="reel"?9:4));}
        }
        var clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1)};clock.Tick+=(_,_)=>Refresh();
        var movement=new DispatcherTimer(DispatcherPriority.Render){Interval=TimeSpan.FromMilliseconds(30)};movement.Tick+=(_,_)=>Motion();
        _pondRefresh=Refresh;
        win.Closed+=(_,_)=>{clock.Stop();movement.Stop();_pondRefresh=null;_pondWindow=null;};
        win.Content=new Border{BorderBrush=edge,BorderThickness=new Thickness(3),Child=new Viewbox{Child=board,Stretch=Stretch.Uniform}};
        Refresh();Motion();win.Show();clock.Start();movement.Start();
    }
}
