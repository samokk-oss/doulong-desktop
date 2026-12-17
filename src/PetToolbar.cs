using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Doulong;
internal sealed partial class PetWindow
{
    private void RestylePetToolbar()
    {
        var toolbar=(ResourceDictionary)XamlReader.Parse(ToolbarSkin);
        var barTemplate=(ControlTemplate)toolbar["ToolbarShell"];
        var barPanel=(ItemsPanelTemplate)toolbar["ToolbarPanel"];
        var chipStyle=(Style)toolbar["ToolbarChip"];
        var entryStyle=(Style)toolbar["ToolbarEntry"];
        var dividerStyle=(Style)toolbar["ToolbarDivider"];
        _menu.Resources.MergedDictionaries.Add(toolbar);
        _menu.Template=barTemplate;_menu.ItemsPanel=barPanel;
        _menu.FontFamily=new FontFamily("Microsoft YaHei UI, Segoe UI");
        _menu.FontSize=13;_menu.UseLayoutRounding=true;_menu.SnapsToDevicePixels=true;
        AutomationProperties.SetName(_menu,"豆龙工具条");
        var originals=_menu.Items.OfType<MenuItem>().ToList();
        var byName=originals.ToDictionary(i=>i.Header as string??"",StringComparer.Ordinal);
        _menu.Items.Clear();
        MenuItem? Take(string key){
            if(!byName.TryGetValue(key,out var existing))return null;
            originals.Remove(existing);return existing;
        }
        void Add(MenuItem parent,MenuItem? item){if(item is not null)parent.Items.Add(item);}
        void Decorate(MenuItem entry){
            entry.Style=entryStyle;entry.ToolTip=null;
            foreach(var item in entry.Items.OfType<MenuItem>())Decorate(item);
            foreach(var sep in entry.Items.OfType<Separator>())sep.Style=dividerStyle;
        }
        void Root(MenuItem item,string label,Brush pastel,string path){
            foreach(var child in item.Items.OfType<MenuItem>())Decorate(child);
            foreach(var sep in item.Items.OfType<Separator>())sep.Style=dividerStyle;
            item.Style=chipStyle;item.ToolTip=null;item.Background=new LinearGradientBrush(((SolidColorBrush)pastel).Color,Colors.White,90);
            AutomationProperties.SetName(item,label);
            var row=new StackPanel{Orientation=Orientation.Horizontal,IsHitTestVisible=false};
            var glyph=label switch {"游戏"=>null,"休息"=>ReadKitchenIcons()[3],"厨房"=>ReadKitchenIcons()[5],_=>DoulongUiArt.Icon(label switch {"聊天"=>0,"手帐"=>1,"玩耍"=>2,"农场"=>1,"外观"=>3,"搭话"=>4,_=>5})};
            var fallback=new Path{ Data=Geometry.Parse(path),Width=19,Height=19,Stretch=Stretch.Uniform,
                Stroke=Tone(98,62,136),StrokeThickness=1.65,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
            FrameworkElement icon=glyph is null?fallback:new Image{Source=glyph,Width=21,Height=21,Stretch=Stretch.Uniform};
            if(label=="游戏")AutomationProperties.SetName(icon,"游戏手柄图标");
            RenderOptions.SetBitmapScalingMode(icon,BitmapScalingMode.HighQuality);
            row.Children.Add(icon);
            row.Children.Add(new TextBlock{Text=label,FontSize=13,FontWeight=FontWeights.SemiBold,
                Foreground=Tone(67,39,95),VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(5,0,0,1)});
            item.Header=row;_menu.Items.Add(item);
        }
        var portrait=new Image{Source=_strips["idle"][0].Bitmap,Width=31,Height=31,Stretch=Stretch.Uniform,Opacity=.98};
        _menu.Tag=new Border{Background=Tone(235,218,253),BorderThickness=new Thickness(1),BorderBrush=Tone(220,198,242),
            CornerRadius=new CornerRadius(13),Width=39,Height=39,Child=portrait,Margin=new Thickness(0,0,4,0)};
        if(_menu.Tag is Border grip)EnableToolbarDrag(grip);
        _menu.DataContext=BuildToolbarCareStrip();
        var chat=Take("和豆龙聊天…");
        if(chat is not null)Root(chat,"聊天",Tone(240,223,255),"M3,4 H18 Q20,4 20,6 V14 Q20,16 18,16 H10 L5,20 V16 H3 Q1,16 1,14 V6 Q1,4 3,4 M6,10 H6.1 M10.5,10 H10.6 M15,10 H15.1");
        var book=Take("豆龙手帐");
        if(book is not null)Root(book,"手帐",Tone(255,234,209),"M5,2 H18 V20 H4 Q2,20 2,18 V4 Q2,2 5,2 M5,2 V17 M5,17 H18 M9,7 H15 M9,11 H13 M14,2 V7 L15.5,6 L17,7 V2");
        var play=Take("逗逗豆龙");
        if(play is not null)Root(play,"玩耍",Tone(255,221,237),"M16,15 C22,15 21,20 18,20 H13 M15,4 C18,6 18,12 14,16 C10,20 4,18 2,14 C0,10 3,4 8,3 C11,2 13,3 15,4 M5,4 C6,8 10,12 15,15 M3,6 C4,11 8,15 11,17 M10,3 C10,6 14,9 17,10");
        var rest=new MenuItem();ConfigureNest(rest);
        var restStatus=new MenuItem{IsEnabled=false};rest.Items.Insert(0,restStatus);
        _menu.Opened+=(_,_)=>{var s=CareClock.State;restStatus.Header=$"精力 {s.Energy}/100";};
        Root(rest,"休息",Tone(223,225,252),"M16,2 C7,3 3,9 5,15 C8,23 18,22 21,15 C14,18 9,12 16,2 Z");
        var kitchen=new MenuItem();
        var openKitchen=new MenuItem{Header="打开小厨房"};openKitchen.Click+=(_,_)=>OpenDoulongKitchen();
        kitchen.Items.Add(openKitchen);
        Root(kitchen,"厨房",Tone(255,231,208),"M3,12 H21 M4,12 Q5,20 12,20 Q19,20 20,12 M8,4 Q7,6 8,8 M12,3 Q11,5 12,8 M16,4 Q15,6 16,8");
        var farm=new MenuItem();AddFarmChips(farm,play);
        ConfigurePondMenu(farm);
        var pondEntry=farm.Items.OfType<MenuItem>().FirstOrDefault(m=>Equals(m.Header,"鱼塘…"));
        if(pondEntry is not null){
            farm.Items.Remove(pondEntry);farm.Items.Insert(Math.Min(1,farm.Items.Count),pondEntry);
        }
        if(_farmComeBack is MenuItem returnHome&&farm.Items.Contains(returnHome)){
            farm.Items.Remove(returnHome);
            farm.Items.Add(new Separator());
            farm.Items.Add(returnHome);
        }
        Root(farm,"游戏",Tone(248,236,197),"M7,5 H15 C17.6,5 19.5,7 20,9.3 L21,15.4 C21.45,18.35 18.6,19.4 16.7,17.5 L14.5,15.1 H7.5 L5.3,17.5 C3.4,19.4 .55,18.35 1,15.4 L2,9.3 C2.5,7 4.4,5 7,5 Z M7,8.7 V12.9 M4.9,10.8 H9.1 M14.4,10.8 H14.5 M17.2,8.9 H17.3");
        var look=new MenuItem();
        Add(look,Take("大小…"));Add(look,Take("跟随鼠标视线"));Add(look,Take("自动巡游"));
        Root(look,"外观",Tone(222,243,234),"M1,11 C4,6 8,4 11,4 C14,4 18,6 21,11 C18,16 14,18 11,18 C8,18 4,16 1,11 M14,11 A3,3 0 1 1 8,11 A3,3 0 0 1 14,11");
        var chatter=new MenuItem();
        var master=originals.FirstOrDefault(x=>ReferenceEquals(x,_chatterToggle));
        if(master is not null){originals.Remove(master);Add(chatter,master);}
        var chance=originals.FirstOrDefault(i=>i.Header is string s&&s.StartsWith("主动搭话概率",StringComparison.Ordinal));
        if(chance is not null){originals.Remove(chance);Add(chatter,chance);}
        // Older configurations may still expose these four rows; the current build omits them from the toolbar.
        foreach(string obsolete in new[]{"允许偶尔看一眼前台窗口","截图范围：不限创作软件","测试主动搭话（前台窗口截图）","测试文字搭话（不截图）"})Take(obsolete);
        Root(chatter,"搭话",Tone(231,225,255),"M11,2 Q12,8 18,10 Q12,12 11,18 Q9,12 3,10 Q9,8 11,2 M18,2 V6 M16,4 H20 M4,15 V19 M2,17 H6");
        var settings=new MenuItem();AddReplyInboxMenu(settings);
        Add(settings,Take("同步对话到气泡"));Add(settings,Take("运行时隐藏 ChatGPT 横幅"));
        var exit=Take("退出豆龙");
        foreach(var item in originals.ToArray())settings.Items.Add(item);
        if(exit is not null){settings.Items.Add(new Separator());settings.Items.Add(exit);}
        Root(settings,"设置",Tone(236,226,248),"M9,2 H13 L14,5 L17,4 L19,7 L17,10 V12 L19,15 L17,18 L14,17 L13,20 H9 L8,17 L5,18 L3,15 L5,12 V10 L3,7 L5,4 L8,5 Z M14,11 A3,3 0 1 1 8,11 A3,3 0 0 1 14,11");
    }

    private const string ToolbarSkin = """
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <SolidColorBrush x:Key="ToolOutline" Color="#9C77C4"/>
  <SolidColorBrush x:Key="ToolText" Color="#4B2D6A"/>
  <ItemsPanelTemplate x:Key="ToolbarPanel">
    <StackPanel Orientation="Horizontal" KeyboardNavigation.DirectionalNavigation="Cycle"/>
  </ItemsPanelTemplate>
  <ControlTemplate x:Key="ToolbarShell" TargetType="{x:Type ContextMenu}">
    <Border BorderBrush="{StaticResource ToolOutline}" BorderThickness="1.5" CornerRadius="26" Padding="9,8"
            SnapsToDevicePixels="True">
      <Border.Background>
        <LinearGradientBrush StartPoint="0,0" EndPoint="1,.6">
          <GradientStop Color="#E4D3FF" Offset="0"/><GradientStop Color="#FFEAFA" Offset=".6"/><GradientStop Color="#FFE3DF" Offset="1"/>
        </LinearGradientBrush>
      </Border.Background>
      <StackPanel Orientation="Vertical">
        <StackPanel Orientation="Horizontal">
          <ContentPresenter Content="{TemplateBinding Tag}" VerticalAlignment="Center"/>
          <ItemsPresenter VerticalAlignment="Center" KeyboardNavigation.TabNavigation="Cycle"/>
        </StackPanel>
        <ContentPresenter Content="{Binding RelativeSource={RelativeSource TemplatedParent}, Path=DataContext}"
            HorizontalAlignment="Center" Margin="0,5,0,0"/>
      </StackPanel>
    </Border>
  </ControlTemplate>
  <Style x:Key="ToolbarDivider" TargetType="{x:Type Separator}">
    <Setter Property="Height" Value="9"/>
    <Setter Property="Template">
      <Setter.Value><ControlTemplate TargetType="{x:Type Separator}">
        <Border Height="1" Margin="7,0" Background="#EAD9F4" VerticalAlignment="Center"/>
      </ControlTemplate></Setter.Value>
    </Setter>
  </Style>
  <Style x:Key="ToolbarEntry" TargetType="{x:Type MenuItem}">
    <Setter Property="FontFamily" Value="Microsoft YaHei UI, Segoe UI"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Foreground" Value="{StaticResource ToolText}"/>
    <Setter Property="Padding" Value="8,6,10,6"/>
    <Setter Property="MinHeight" Value="32"/>
    <Setter Property="Margin" Value="1,1"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="{x:Type MenuItem}">
          <Grid>
            <Border x:Name="Hot" CornerRadius="9" Background="Transparent" Padding="{TemplateBinding Padding}">
              <Grid>
                <Grid.ColumnDefinitions><ColumnDefinition Width="20"/><ColumnDefinition Width="*"/><ColumnDefinition Width="12"/></Grid.ColumnDefinitions>
                <Border x:Name="Box" Width="12" Height="12" Background="#F6EBFF" BorderBrush="#B195CF" BorderThickness="1" CornerRadius="4"
                        HorizontalAlignment="Left" VerticalAlignment="Center" Visibility="Collapsed"/>
                <Path x:Name="Tick" Data="M1,6 L4,9 L10,2" Stroke="#6D4898" StrokeThickness="1.65" StrokeStartLineCap="Round" StrokeEndLineCap="Round"
                      HorizontalAlignment="Left" VerticalAlignment="Center" Margin="0,0,1,1" Visibility="Collapsed"/>
                <ContentPresenter Grid.Column="1" ContentSource="Header" RecognizesAccessKey="True" VerticalAlignment="Center"/>
                <Path x:Name="Arrow" Grid.Column="2" Data="M1,1 L5,5 L1,9" Stroke="#8F6BAE" StrokeThickness="1.5" HorizontalAlignment="Center"
                      VerticalAlignment="Center" Visibility="Collapsed"/>
              </Grid>
            </Border>
            <Popup x:Name="PART_Popup" IsOpen="{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}" AllowsTransparency="True"
                   Placement="Right" PlacementTarget="{Binding ElementName=Hot}" HorizontalOffset="4" Focusable="False">
              <Border Background="#FFF9FD" BorderBrush="{StaticResource ToolOutline}" BorderThickness="1.5" CornerRadius="15" Padding="5">
                <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle"/>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Hot" Property="Background" Value="#F0E1FF"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Hot" Property="Background" Value="#F0E1FF"/></Trigger>
            <Trigger Property="IsSubmenuOpen" Value="True"><Setter TargetName="Hot" Property="Background" Value="#F0E1FF"/></Trigger>
            <Trigger Property="IsCheckable" Value="True"><Setter TargetName="Box" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="IsChecked" Value="True"><Setter TargetName="Tick" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="HasItems" Value="True"><Setter TargetName="Arrow" Property="Visibility" Value="Visible"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Hot" Property="Opacity" Value=".42"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key="ToolbarChip" TargetType="{x:Type MenuItem}">
    <Setter Property="Margin" Value="3,0"/>
    <Setter Property="Padding" Value="9,6,10,6"/>
    <Setter Property="MinHeight" Value="37"/>
    <Setter Property="MinWidth" Value="63"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="{x:Type MenuItem}">
          <Grid>
            <Border CornerRadius="18" Background="#B497CF" Margin="0,3,0,0"/>
            <Grid x:Name="Cap" Margin="0,0,0,3">
              <Border x:Name="Pill" CornerRadius="18" Background="{TemplateBinding Background}" BorderBrush="#BFA1DC" BorderThickness="1"
                      Padding="12,8,12,6" MinHeight="39" MinWidth="{TemplateBinding MinWidth}">
                <ContentPresenter ContentSource="Header" HorizontalAlignment="Center" VerticalAlignment="Center" RecognizesAccessKey="True"/>
              </Border>
              <Border IsHitTestVisible="False" CornerRadius="16" Margin="2" BorderBrush="#CFFFFFFF" BorderThickness="1"/>
              <Ellipse Width="9" Height="4" HorizontalAlignment="Left" VerticalAlignment="Top" Margin="8,5,0,0" Fill="White" IsHitTestVisible="False">
                <Ellipse.RenderTransform><RotateTransform Angle="-20" CenterX="4" CenterY="2"/></Ellipse.RenderTransform>
              </Ellipse>
              <Ellipse Width="3.5" Height="3.5" HorizontalAlignment="Left" VerticalAlignment="Top" Margin="19,4,0,0" Fill="White" IsHitTestVisible="False"/>
            </Grid>
            <Popup x:Name="PART_Popup" IsOpen="{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}" AllowsTransparency="True"
                   Placement="Top" PlacementTarget="{Binding ElementName=Pill}" VerticalOffset="-8" Focusable="False">
              <Border Background="#FFF9FD" BorderBrush="{StaticResource ToolOutline}" BorderThickness="1.5" CornerRadius="15" Padding="5" MinWidth="142">
                <ItemsPresenter KeyboardNavigation.DirectionalNavigation="Cycle"/>
              </Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Pill" Property="BorderBrush" Value="#AC81CC"/><Setter TargetName="Pill" Property="Background" Value="#EDDAFF"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="Pill" Property="BorderBrush" Value="#AC81CC"/></Trigger>
            <Trigger Property="IsSubmenuOpen" Value="True"><Setter TargetName="Cap" Property="Margin" Value="0,2,0,1"/><Setter TargetName="Pill" Property="BorderBrush" Value="#9666BD"/><Setter TargetName="Pill" Property="Background" Value="#EDDAFF"/></Trigger>
            <Trigger Property="IsEnabled" Value="False"><Setter TargetName="Pill" Property="Opacity" Value=".42"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>
""";
}
