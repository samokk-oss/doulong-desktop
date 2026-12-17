using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace Doulong;

internal sealed partial class PetWindow
{
    private TextBox? _chatInput;
    private static readonly FontFamily PetFont = new("Segoe UI, Microsoft YaHei UI");
    private static SolidColorBrush Tone(byte r,byte g,byte b) { var c=new SolidColorBrush(Color.FromRgb(r,g,b));c.Freeze();return c; }
    private static readonly Brush PetPaper=Tone(251,248,255), PetInk=Tone(42,29,58), PetMuted=Tone(97,76,119), PetLine=Tone(220,205,238),
        PetPurple=Tone(94,59,159), PetLavender=Tone(237,228,250), PetWhite=Tone(255,255,255);

    private void PolishPetMenu()
    {
        _menu.FontFamily=PetFont;
        _menu.FontSize=13;
        _menu.Padding=new Thickness(4);
        _menu.BorderBrush=PetLine;
        _menu.Background=PetPaper;
        _menu.Foreground=PetInk;
        foreach(var control in _menu.Items)
            if(control is MenuItem item) {
                item.Padding=new Thickness(9,5,12,5);
                if((item.Header as string)=="和豆龙聊天…"){item.FontWeight=FontWeights.SemiBold;item.Foreground=PetPurple;}
            }
    }

    private static TextBlock PetText(string value,double size,Brush color)=>new(){
        Text=value,FontFamily=PetFont,FontSize=size,Foreground=color,TextWrapping=TextWrapping.Wrap
    };
    private static Button PetButton(string caption,bool primary)
    {
        var button = BookButton(caption,primary);
        button.Margin = new Thickness(0);
        button.MinWidth = primary ? 85 : 34;
        if (caption == "×")
        {
            button.Padding = new Thickness(0);
            button.FontSize = 18;
        }
        return button;
    }

    private Border PetCard(UIElement child)=>new(){
        Background=CandyBrush("Sky"),BorderBrush=Tone(177,143,210),BorderThickness=new Thickness(1.6),CornerRadius=new CornerRadius(24),Child=child,
        Margin=new Thickness(7), Effect=new DropShadowEffect{BlurRadius=15,ShadowDepth=2,Opacity=0.2,Color=Color.FromRgb(58,33,84)}
    };
    private Window PetChrome(string title,double width,UIElement contents,bool activate=true)=>new(){
        Owner=this,Title=title,Width=width,SizeToContent=SizeToContent.Height,ShowInTaskbar=false,ShowActivated=activate,Topmost=true,
        AllowsTransparency=true,Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Content=PetCard(contents)
    };

    private Grid TitleRow(string title,string subtitle,Button close)
    {
        var line=new Grid();
        line.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(53) });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
        line.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
        var face=new Image { Source=_strips["idle"][0].Bitmap,Width=35,Height=35,Stretch=Stretch.Uniform };
        var chip=new Border{Width=43,Height=43,CornerRadius=new CornerRadius(22),Background=Brushes.White,BorderBrush=Tone(194,162,228),BorderThickness=new Thickness(1),Child=face,
            HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center};
        var names=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,6,0)};
        var label=PetText(title+"  ✦",16,BookCover);label.FontWeight=FontWeights.SemiBold;
        names.Children.Add(label);
        close.VerticalAlignment=VerticalAlignment.Top;
        line.Children.Add(chip);Grid.SetColumn(names,1);line.Children.Add(names);Grid.SetColumn(close,2);line.Children.Add(close);
        return line;
    }

    private static TextBox CreatePetInput()
    {
        var box=new TextBox{AcceptsReturn=true, TextWrapping=TextWrapping.Wrap, MaxLength=800, Height=74,
            Padding=new Thickness(9,7,9,7), VerticalScrollBarVisibility=ScrollBarVisibility.Auto,BorderThickness=new Thickness(0),
            Background=Brushes.Transparent,Foreground=PetInk,CaretBrush=PetPurple,FontFamily=PetFont,FontSize=14};
        AutomationProperties.SetName(box,"写给豆龙");
        return box;
    }

    private Window ComposePetChatWindow(TextBox input,TextBlock status,Button send,bool paired,Button camera)
    {
        var root=new StackPanel{Margin=new Thickness(15)};
        var close=PetButton("×",false);
        AutomationProperties.SetName(close,"收起聊天");
        var dragHeader=TitleRow("和豆龙聊天","",close);
        dragHeader.Background=Brushes.Transparent;root.Children.Add(dragHeader);
        var inputLayer=new Grid();
        var hint=PetText(paired?"写点什么给豆龙…":"配对后即可输入",14,PetMuted);
        hint.Margin=new Thickness(10,7,8,0);hint.VerticalAlignment=VerticalAlignment.Top;hint.IsHitTestVisible=false;
        inputLayer.Children.Add(input);inputLayer.Children.Add(hint);
        input.IsEnabled=paired;
        input.TextChanged+=(_,_)=>hint.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        var entry=new Border{Background=PetWhite,BorderBrush=PetLine,BorderThickness=new Thickness(1.5),
            CornerRadius=new CornerRadius(16),Margin=new Thickness(0,12,0,10),Child=inputLayer};
        input.GotKeyboardFocus+=(_,_)=>entry.BorderBrush=PetPurple;
        input.LostKeyboardFocus+=(_,_)=>entry.BorderBrush=PetLine;
        root.Children.Add(entry);
        var footer=new Grid();
        footer.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        footer.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var flags=new StackPanel{Margin=new Thickness(0,0,6,0),VerticalAlignment=VerticalAlignment.Center};
        flags.Children.Add(status);
        AutomationProperties.SetName(status,"发送状态");
        AutomationProperties.SetLiveSetting(status,AutomationLiveSetting.Polite);
        var controls=new StackPanel{Orientation=Orientation.Horizontal};
        camera.Margin=new Thickness(0,0,6,0);controls.Children.Add(camera);controls.Children.Add(send);
        footer.Children.Add(flags);Grid.SetColumn(controls,1);footer.Children.Add(controls);root.Children.Add(footer);
        var tool=PetChrome("豆龙聊天",354,root);
        UseDragHeader(tool,dragHeader,"chat",()=>close.IsMouseOver);
        close.Click+=(_,_)=>tool.Hide();
        return tool;
    }

    private (Border Card,Button Close) ComposePetReplyCard(string value,System.Windows.Media.Imaging.BitmapSource? picture)
    {
        var root=new StackPanel{Margin=new Thickness(14)};
        var close=PetButton("×",false);AutomationProperties.SetName(close,"关闭回复");
        root.UseLayoutRounding=true;root.SnapsToDevicePixels=true;
        TextOptions.SetTextFormattingMode(root,TextFormattingMode.Display);
        TextOptions.SetTextRenderingMode(root,TextRenderingMode.Grayscale);
        var uniform=new FontFamily("Microsoft YaHei UI");
        var title=TitleRow("豆龙的回复","",close);
        foreach(UIElement entry in title.Children)
            if(entry is StackPanel names)foreach(UIElement element in names.Children)
                if(element is TextBlock label)label.FontFamily=uniform;
        close.FontFamily=uniform;
        root.Children.Add(title);
        var reply=new TextBox{Text=value,IsReadOnly=true,MaxHeight=235,MinHeight=32,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(0),
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Foreground=PetInk,
            FontFamily=uniform,FontSize=14,Margin=new Thickness(1,9,1,2),UseLayoutRounding=true,SnapsToDevicePixels=true};
        AutomationProperties.SetName(reply,"豆龙的回复正文");
        if(!string.IsNullOrWhiteSpace(value))
        {
            reply.Margin = new Thickness(0);
            root.Children.Add(new Border {
                Background=Tone(255,253,255), CornerRadius=new CornerRadius(6,16,16,16),
                BorderBrush=Brushes.White, BorderThickness=new Thickness(1.5),
                Padding=new Thickness(12,9,12,9), Margin=new Thickness(0,10,0,0), Child=reply
            });
        }
        if(picture is not null){
            var image=new Image{Source=picture,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
                MaxHeight=220,HorizontalAlignment=HorizontalAlignment.Center,UseLayoutRounding=true,SnapsToDevicePixels=true};
            RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
            AutomationProperties.SetName(image,"豆龙回复附图");
            root.Children.Add(new Border{Child=image,Background=PetLavender,BorderBrush=PetLine,BorderThickness=new Thickness(1),
                CornerRadius=new CornerRadius(12),Padding=new Thickness(5),Margin=new Thickness(0,8,0,1)});
        }
        var card=PetCard(root);card.Margin=new Thickness(7,5,7,4);
        return (card,close);
    }
}