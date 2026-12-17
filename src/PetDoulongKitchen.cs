using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class PetWindow
{
    internal static readonly (int Price,int Fullness,int Mood) KitchenDefault=(3,7,1);
    private sealed record KitchenOption(string Name,string Art,string Emoji,int Price,int Fullness,int Mood,bool IsLiquid=false);
    private static readonly KitchenOption[] KitchenMenu={
        new("热牛奶","Doulong-Food-Milk.png","🥛",KitchenDefault.Price,KitchenDefault.Fullness,KitchenDefault.Mood,IsLiquid:true),
        new("奶香饭团","Doulong-Food-RiceBall.png","🍙",6,17,4),
        new("星星松饼","Doulong-Food-Pancakes.png","🥞",10,33,8)
    };
    private Window? _doulongKitchen;

    private static BitmapSource? KitchenImage(string name)
    {
        try{
            var file=new FileInfo(Path.Combine(AppContext.BaseDirectory,"Art","ui",name));
            if(!file.Exists||file.Length is <=0 or >12000000||(file.Attributes&FileAttributes.ReparsePoint)!=0)return null;
            using var stream=file.OpenRead();
            var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth=name=="Doulong-Kitchen-Bg.png"?600:144;
            bitmap.StreamSource=stream;bitmap.EndInit();bitmap.Freeze();return bitmap;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or InvalidOperationException or FormatException){return null;}
    }

    private void OpenDoulongKitchen()
    {
        if(_doulongKitchen is Window existing){existing.Activate();return;}
        var cream=Tone(255,250,243);var lavender=Tone(240,224,253);
        var line=Tone(211,177,218);var ink=Tone(86,54,108);var text=Tone(103,79,119);
        var root=new StackPanel{Margin=new Thickness(15),Width=414};
        var close=PetButton("×",false);
        AutomationProperties.SetName(close,"关闭小厨房");
        var title=TitleRow("豆龙的小厨房","",close);
        title.Background=Brushes.Transparent;
        root.Children.Add(title);

        var counter=new Grid{Height=86,ClipToBounds=true};
        if(KitchenImage("Doulong-Kitchen-Bg.png") is BitmapSource background)
            counter.Children.Add(new Image{Source=background,Stretch=Stretch.UniformToFill,Opacity=.72,IsHitTestVisible=false});
        var labels=new StackPanel{Margin=new Thickness(10,4,10,9),VerticalAlignment=VerticalAlignment.Bottom};
        var wallet=PetText("",15,ink);wallet.FontWeight=FontWeights.SemiBold;
        var needs=PetText("",12,text);
        labels.Children.Add(wallet);labels.Children.Add(needs);
        counter.Children.Add(new Border{CornerRadius=new CornerRadius(10),Background=Tone(255,251,246),
            BorderBrush=line,BorderThickness=new Thickness(1),Margin=new Thickness(9),VerticalAlignment=VerticalAlignment.Bottom,Child=labels});
        root.Children.Add(new Border{Background=lavender,BorderBrush=line,BorderThickness=new Thickness(1.15),
            CornerRadius=new CornerRadius(14),Margin=new Thickness(0,10,0,7),Child=counter});

        var rows=new StackPanel();root.Children.Add(rows);
        var status=PetText("",12,text);status.Margin=new Thickness(4,7,4,0);status.MinHeight=19;
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);root.Children.Add(status);
        var stage=new ScrollViewer{Content=root,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=540};
        var win=PetChrome("豆龙的小厨房",467,stage);
        _doulongKitchen=win;
        UseDragHeader(win,title,"kitchen",()=>close.IsMouseOver);
        close.Click+=(_,_)=>win.Close();
        win.ContentRendered+=(_,_)=>{if(!RestoreUiWindowPosition(win,"kitchen"))PinNearPet(win,true);};

        var actions=new Button[KitchenMenu.Length];
        var walletCore=FarmCore();
        bool committing=false;
        void Refresh(){
            var (full,mood)=DoulongNeeds();
            int gold=walletCore.State.Coins;
            wallet.Text=walletCore.Ready?$"金币  {gold}":"金币暂不可用";
            needs.Text=$"饱食度 {full}/100   ·   心情 {mood}/100   ·   精力 {DoulongEnergy()}/100";
            for(int i=0;i<KitchenMenu.Length;i++){
                var food=KitchenMenu[i];
                actions[i].IsEnabled=!committing&&FoodPlacementAvailable&&walletCore.Ready&&gold>=food.Price;
            }
        }
        var generated=ReadKitchenIcons();
        for(int i=0;i<KitchenMenu.Length;i++){
            int index=i;var food=KitchenMenu[i];
            var row=new Grid();
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(52)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
            row.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
            FrameworkElement icon=(generated[i]??KitchenImage(food.Art)) is BitmapSource art ?
                new Image{Source=art,Stretch=Stretch.Uniform,Width=44,Height=43} :
                new TextBlock{Text=food.Emoji,FontFamily=new FontFamily("Segoe UI Emoji"),FontSize=23,TextAlignment=TextAlignment.Center};
            icon.IsHitTestVisible=false;
            icon.VerticalAlignment=VerticalAlignment.Center;
            row.Children.Add(icon);
            var message=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,7,0)};
            var name=PetText(food.Name,14,ink);name.FontWeight=FontWeights.SemiBold;message.Children.Add(name);
            message.Children.Add(PetText($"饱腹 +{food.Fullness}   心情 +{food.Mood}",11,text));
            Grid.SetColumn(message,1);row.Children.Add(message);
            var serve=PetButton("购买 · "+food.Price+" 金币",true);
            serve.MinWidth=84;serve.VerticalAlignment=VerticalAlignment.Center;
            AutomationProperties.SetName(serve,$"花费{food.Price}金币购买{food.Name}");
            Grid.SetColumn(serve,2);row.Children.Add(serve);actions[i]=serve;
            serve.Click+=(_,_)=>{
                if(committing)return;
                committing=true;
                try{
                    status.Text=BeginFoodPlacement(index)?"在饭盆上点一下放下食物。":"没能取出食物，金币没有变。";
                }finally{committing=false;Refresh();}
            };
            rows.Children.Add(new Border{Background=cream,BorderBrush=line,BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(12),Margin=new Thickness(0,3,0,3),Padding=new Thickness(6,5,8,5),Child=row});
        }
        var clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(2)};
        _foodPlacementRefresh=Refresh;clock.Tick+=(_,_)=>Refresh();
        win.Closed+=(_,_)=>{clock.Stop();_foodPlacementRefresh=null;if(ReferenceEquals(_doulongKitchen,win))_doulongKitchen=null;};
        Refresh();
        win.Show();clock.Start();
    }
}
