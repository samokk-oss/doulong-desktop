using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Doulong;

internal sealed partial class PetWindow
{
    private static readonly Lazy<ResourceDictionary> Candy = new(LoadCandy);

    private static ResourceDictionary LoadCandy()
    {
        try {
            if(Application.LoadComponent(new Uri("/Doulong;component/CandyTheme.xaml", UriKind.Relative)) is ResourceDictionary theme &&
                theme["Sky"] is Brush && theme["Lilac"] is Brush && theme["Milk"] is Brush && theme["Peach"] is Brush &&
                theme["Candy"] is ControlTemplate && theme["Field"] is ControlTemplate && theme["Pearl"] is ControlTemplate)
                return theme;
        } catch(Exception ex) when(ex is System.IO.IOException or InvalidOperationException or System.Windows.Markup.XamlParseException) {
            // A staging build or installer can omit the compiled XAML. Never crash a window on first use.
        }
        return (ResourceDictionary)System.Windows.Markup.XamlReader.Parse(CandyFallback);
    }

    // Last-known-good skin kept in source so even a code-only package can open its windows.
    private const string CandyFallback = """
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <LinearGradientBrush x:Key="Sky" StartPoint="0,0" EndPoint="1,1">
    <GradientStop Color="#DCC9FF" Offset="0"/><GradientStop Color="#F8D9F0" Offset=".63"/><GradientStop Color="#FFE6D9" Offset="1"/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key="Lilac" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="#C2A2FC" Offset="0"/><GradientStop Color="#9266D6" Offset=".45"/><GradientStop Color="#8051BD" Offset="1"/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key="Milk" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="#FFFCFF" Offset="0"/><GradientStop Color="#E5D5FF" Offset="1"/>
  </LinearGradientBrush>
  <LinearGradientBrush x:Key="Peach" StartPoint="0,0" EndPoint="0,1">
    <GradientStop Color="#FFF2F5" Offset="0"/><GradientStop Color="#FFBECE" Offset="1"/>
  </LinearGradientBrush>
  <ControlTemplate x:Key="Candy" TargetType="Button">
    <Grid>
      <Border CornerRadius="16" Background="{TemplateBinding BorderBrush}" Margin="0,3,0,0"/>
      <Grid x:Name="Face" Margin="0,0,0,3">
        <Border Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="1.2" CornerRadius="16"/>
        <Border Margin="2,2,2,1" BorderBrush="#96FFFFFF" BorderThickness="1,1,1,0" CornerRadius="14"/>
        <Ellipse Width="8" Height="4" Margin="7,5,0,0" Fill="White" HorizontalAlignment="Left" VerticalAlignment="Top" RenderTransformOrigin=".5,.5">
          <Ellipse.RenderTransform><RotateTransform Angle="-24"/></Ellipse.RenderTransform>
        </Ellipse>
        <Ellipse Width="3" Height="3" Margin="16,4,0,0" Fill="#F8FFFFFF" HorizontalAlignment="Left" VerticalAlignment="Top"/>
        <Border x:Name="Glow" Background="White" Opacity="0" CornerRadius="16"/>
        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" Margin="{TemplateBinding Padding}"/>
      </Grid>
    </Grid>
    <ControlTemplate.Triggers>
      <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Glow" Property="Opacity" Value=".17"/></Trigger>
      <Trigger Property="IsPressed" Value="True"><Setter TargetName="Face" Property="Margin" Value="0,2,0,1"/></Trigger>
      <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".48"/></Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <ControlTemplate x:Key="Field" TargetType="TextBox">
    <Border x:Name="Box" CornerRadius="10" Background="#FFFDFF" BorderBrush="#DECBF1" BorderThickness="1.5">
      <ScrollViewer x:Name="PART_ContentHost"/>
    </Border>
    <ControlTemplate.Triggers>
      <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Box" Property="BorderBrush" Value="#A883E0"/></Trigger>
    </ControlTemplate.Triggers>
  </ControlTemplate>
  <ControlTemplate x:Key="Rail" TargetType="RepeatButton">
    <Border Background="Transparent"><Border Height="12" CornerRadius="6" Background="{TemplateBinding Background}"/></Border>
  </ControlTemplate>
  <ControlTemplate x:Key="Pearl" TargetType="Slider">
    <Grid Height="40" Background="Transparent">
      <Border Margin="12,0" Height="12" CornerRadius="6" Background="#E8DCF5"/>
      <Track x:Name="PART_Track">
        <Track.DecreaseRepeatButton>
          <RepeatButton Command="Slider.DecreaseLarge" Background="{StaticResource Lilac}" Template="{StaticResource Rail}"/>
        </Track.DecreaseRepeatButton>
        <Track.Thumb>
          <Thumb Width="32" Height="32" Cursor="Hand">
            <Thumb.Template>
              <ControlTemplate TargetType="Thumb">
                <Grid>
                  <Ellipse Fill="#AC6EAB"/>
                  <Ellipse Margin="1,1,1,4" Fill="{StaticResource Peach}" Stroke="White" StrokeThickness="2"/>
                  <Ellipse Width="9" Height="6" Fill="White" Margin="7,6,0,0" HorizontalAlignment="Left" VerticalAlignment="Top"/>
                  <Ellipse Width="4" Height="4" Fill="White" Margin="18,6,0,0" HorizontalAlignment="Left" VerticalAlignment="Top"/>
                </Grid>
              </ControlTemplate>
            </Thumb.Template>
          </Thumb>
        </Track.Thumb>
        <Track.IncreaseRepeatButton>
          <RepeatButton Command="Slider.IncreaseLarge" Background="Transparent" Template="{StaticResource Rail}"/>
        </Track.IncreaseRepeatButton>
      </Track>
    </Grid>
  </ControlTemplate>
</ResourceDictionary>
""";

    private static Brush CandyBrush(string name) => (Brush)Candy.Value[name];
    private static ControlTemplate CandyTemplate(string name) => (ControlTemplate)Candy.Value[name];

    private static void PaintCandy(Button button, bool selected)
    {
        bool pink = button.Content is "删除" or "×";
        button.Background = CandyBrush(pink ? "Peach" : selected ? "Lilac" : "Milk");
        button.BorderBrush = pink ? Tone(212,133,161) : selected ? Tone(104,65,158) : Tone(180,151,217);
        button.Foreground = pink ? Tone(130,49,85) : selected ? Brushes.White : BookCover;
    }

    private void StyleAdjustment(Window window, StackPanel content, TextBlock caption, Slider slider)
    {
        window.WindowStyle = WindowStyle.None;
        window.AllowsTransparency = true;
        window.Background = Brushes.Transparent;
        window.Width = 386;
        window.FontFamily = PetFont;
        window.Content = null;
        content.Margin = new Thickness(22,15,22,19);
        caption.Foreground = BookCover;
        caption.FontWeight = FontWeights.Bold;
        caption.FontSize = 19;
        slider.Template = CandyTemplate("Pearl");
        slider.Margin = new Thickness(0,10,0,12);
        var header = new Grid { Margin = new Thickness(15,7,12,7), Background = Brushes.Transparent };
        header.Children.Add(new Image { Source = _strips["idle"][0].Bitmap, Width = 48, Height = 48,
            HorizontalAlignment = HorizontalAlignment.Left });
        var title = BookText("豆龙  ✦  " + window.Title.Replace("豆龙",""), 16, BookCover, true);
        title.VerticalAlignment = VerticalAlignment.Center;
        title.Margin = new Thickness(58,0,44,0);
        header.Children.Add(title);
        var close = BookButton("×");
        close.HorizontalAlignment = HorizontalAlignment.Right;
        close.VerticalAlignment = VerticalAlignment.Center;
        close.Padding = new Thickness(0);
        close.Width = 34;
        close.FontSize = 18;
        close.Margin = new Thickness(0);
        close.IsCancel = true;
        close.Click += (_,_) => window.Close();
        header.Children.Add(close);
        UseDragHeader(window,header,window.Title=="主动搭话概率"?"chance":"size",()=>close.IsMouseOver);
        var stack = new StackPanel();
        stack.Children.Add(header);
        stack.Children.Add(new Border { Background = Tone(255,251,255), CornerRadius = new CornerRadius(19),
            Margin = new Thickness(8,0,8,8), Child = content });
        window.Content = new Border { CornerRadius = new CornerRadius(24), BorderBrush = Tone(183,149,219),
            BorderThickness = new Thickness(2), Background = CandyBrush("Sky"), Child = stack };
    }
}
