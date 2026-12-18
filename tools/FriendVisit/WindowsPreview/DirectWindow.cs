using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Net.Security;
using System.Windows;
using System.Windows.Controls;

namespace Doulong.FriendVisit;

internal sealed class DirectWindow : IDisposable
{
    private readonly Window window;
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap};
    private readonly TextBox advertised=new(){MaxLength=15};
    private readonly TextBox port=new(){Text=DirectLan.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture),MaxLength=5};
    private readonly TextBox inviteBox=new(){MaxLength=125};
    private int movementX=650;
    private IPAddress[] addresses=[];
    private int addressIndex;
    private readonly CancellationTokenSource closed=new();
    private CancellationTokenSource? session;
    private DirectHost? host;
    private readonly DeskVisitView desk;
    private readonly Queue<DirectCommand> commands=new();
    private static readonly System.Windows.Media.Brush Ink=Color("#522F70"), Soft=Color("#F4E6FA");
    private readonly StackPanel home=new(), guest=new(), room=new(), consent=new(), movement=new(), peersPanel=new();
    private readonly TextBlock roomNote=new(){TextWrapping=TextWrapping.Wrap};
    private readonly StackPanel advanced=new(){Visibility=Visibility.Collapsed,Margin=new Thickness(2,4,2,1)};
    private readonly Button create,enterJoin,join,copy,leave,accept,decline;
    private Button settings=null!;
    private bool joining;
    private DirectCommand? pose;
    private DirectState? state;
    private int seq;
    private readonly Func<bool>? canVisit;
    private bool disposing;
    internal DirectWindow(Application app,Action<bool>? onAway=null,Func<Rect>? area=null,Func<double>? anchor=null,Func<bool>? canVisit=null,Action? onClose=null)
    {
        this.canVisit=canVisit;
        window=new Window{Title="豆龙 · 好友串门",Width=334,MinHeight=155,Height=170,SizeToContent=SizeToContent.Manual,ResizeMode=ResizeMode.NoResize,
            MaxHeight=SystemParameters.WorkArea.Height-24,WindowStyle=WindowStyle.None,AllowsTransparency=true,
            Background=System.Windows.Media.Brushes.Transparent,ShowInTaskbar=false,UseLayoutRounding=true,
            WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var frame=new Border{CornerRadius=new CornerRadius(20),BorderBrush=Color("#C39BD9"),BorderThickness=new Thickness(1),
            Background=new System.Windows.Media.LinearGradientBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#FFF4FB"),
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#F3E9FF"),55)};
        var shell=new DockPanel{LastChildFill=true};
        var bar=new DockPanel{LastChildFill=true,Margin=new Thickness(14,10,12,0)};
        var close=Add(bar,"×",window.Close);DockPanel.SetDock(close,Dock.Right);
        close.Width=30;close.MinHeight=29;close.Padding=new Thickness(3,0,3,2);close.Margin=new Thickness(4,0,0,1);close.FontSize=19;
        System.Windows.Automation.AutomationProperties.SetName(close,"关闭好友串门");
        close.ToolTip="关闭好友串门";
        var grip=new Border{Background=System.Windows.Media.Brushes.Transparent,Padding=new Thickness(1,2,0,4),Cursor=System.Windows.Input.Cursors.SizeAll};
        var title=new TextBlock{Text="好友串门",FontSize=21,Foreground=Ink,FontWeight=FontWeights.SemiBold};
        grip.Child=title;bar.Children.Add(grip);
        grip.MouseLeftButtonDown+=(_,e)=>{if(e.ButtonState==System.Windows.Input.MouseButtonState.Pressed){try{window.DragMove();}catch(InvalidOperationException){}e.Handled=true;}};
        DockPanel.SetDock(bar,Dock.Top);shell.Children.Add(bar);
        var panel=new StackPanel{Margin=new Thickness(15,5,15,13)};
        panel.Children.Add(home);panel.Children.Add(guest);panel.Children.Add(room);
        shell.Children.Add(panel);frame.Child=shell;window.Content=frame;
        Label(home,"请朋友来桌面玩，或去朋友家坐坐。");
        var choices=Row(home);
        create=Add(choices,"开房",()=>_=Open(true),true);
        enterJoin=Add(choices,"加入好友",()=>{joining=true;status.Text="";Refresh();inviteBox.Focus();});
        settings=Add(home,"异地连接设置  +",()=>{
            bool open=advanced.Visibility!=Visibility.Visible;advanced.Visibility=Shown(open);
            settings.Content=open?"异地连接设置  −":"异地连接设置  +";
            FitWindow();
        });
        settings.HorizontalAlignment=HorizontalAlignment.Left;
        settings.Margin=new Thickness(0,8,0,0);
        home.Children.Add(advanced);
        Label(advanced,"房主地址");StyleField(advertised);advanced.Children.Add(advertised);
        LoadAddresses();
        var addressOptions=Row(advanced);
        Add(addressOptions,"重新检测",LoadAddresses);
        Add(addressOptions,"换本机地址",CycleAddress);
        Label(advanced,"端口");StyleField(port);advanced.Children.Add(port);
        Label(advanced,"局域网不用改。异地填外网可访问的地址，并转发同一个端口。");

        Label(guest,"粘贴好友发给你的邀请。");
        StyleField(inviteBox);guest.Children.Add(inviteBox);
        var guestActions=Row(guest);
        Add(guestActions,"从剪贴板粘贴",()=>{
            if(session is not null)return;
            try{
                var text=Clipboard.GetText().Trim();
                if(!DirectInvite.TryParse(text,out _)){status.Text="剪贴板里没有完整的豆龙邀请。";return;}
                inviteBox.Text=text;status.Text="已填好邀请，点「加入」即可。";
            }catch(System.Runtime.InteropServices.ExternalException){status.Text="暂时读不到剪贴板，请重试。";}
        });
        join=Add(guestActions,"加入",()=>_=Open(false),true);join.IsDefault=true;
        Add(guest,"返回",()=>{joining=false;status.Text="";Refresh();});
        room.Children.Add(roomNote);
        copy=Add(room,"复制邀请",Copy,true);
        room.Children.Add(peersPanel);
        peersPanel.Margin=new Thickness(0,5,0,0);
        room.Children.Add(consent);
        var consentActions=Row(consent);
        accept=Add(consentActions,"同意来访",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("accept",v.Id));},true);
        decline=Add(consentActions,"先不接待",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("decline",v.Id));});
        room.Children.Add(movement);
        var awayActions=Row(movement);
        Add(awayActions,"向左",()=>MoveAtFriend(-100,"walk"));
        Add(awayActions,"向右",()=>MoveAtFriend(100,"walk"));
        Add(awayActions,"挥爪",()=>MoveAtFriend(0,"wave"));
        Add(movement,"叫它回家",()=>{if(state?.Visit is {Phase:VisitPhase.Away} v)Enqueue(new("return",v.Id));},true);
        leave=Add(panel,"离开房间",()=>session?.Cancel());
        status.Foreground=Ink;status.Margin=new Thickness(0,7,0,0);
        status.Visibility=Visibility.Collapsed;
        panel.Children.Add(status);
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(status,StatusChanged);
        desk=new(v=>onAway?.Invoke(v),
            (a,id)=>Enqueue(new(a,id)),area??(()=>SystemParameters.WorkArea),anchor??(()=>SystemParameters.WorkArea.Right-245));
         window.Closed+=(_,_)=>{disposing=true;Dispose();if(onClose is null)app.Shutdown();else onClose();};
        Refresh();
    }
    private void MoveAtFriend(int delta,string action)
    {
        if(state?.Visit?.Phase!=VisitPhase.Away)return;
        movementX=Math.Clamp(movementX+delta,0,1000);pose=new("pose",++seq,movementX,action);
    }
    private static void StyleField(TextBox field)
    {
        field.Foreground=Ink;field.CaretBrush=Ink;field.Background=Color("#FFF9FD");
        field.BorderBrush=Color("#D5B7E5");field.BorderThickness=new Thickness(1);field.MinHeight=32;
        var template=new ControlTemplate(typeof(TextBox));
        var plate=new FrameworkElementFactory(typeof(Border),"Field");
        plate.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));
        plate.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        plate.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
        plate.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        plate.SetValue(Border.PaddingProperty,new Thickness(8,5,8,5));
        var host=new FrameworkElementFactory(typeof(ScrollViewer),"PART_ContentHost");
        host.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);
        host.SetValue(ScrollViewer.VerticalScrollBarVisibilityProperty,ScrollBarVisibility.Hidden);
        plate.AppendChild(host);template.VisualTree=plate;
        var focus=new Trigger{Property=UIElement.IsKeyboardFocusWithinProperty,Value=true};
        focus.Setters.Add(new Setter(Border.BorderBrushProperty,Color("#A36CB6"),"Field"));template.Triggers.Add(focus);
        field.Template=template;
    }
    private static System.Windows.Media.Brush Color(string hex)=>(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString(hex)!;
    private static StackPanel Row(Panel panel)
    {
        var row=new StackPanel{Orientation=Orientation.Horizontal};panel.Children.Add(row);return row;
    }
    private static void Label(Panel panel,string text)
    {
        panel.Children.Add(new TextBlock{Text=text,Foreground=Ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,6)});
    }
    private static Button Add(Panel p,string text,Action click,bool primary=false)
    {
        var b=new Button{Content=text,Padding=new Thickness(12,5,12,5),MinHeight=33,Margin=new Thickness(0,3,p is StackPanel{Orientation:Orientation.Horizontal}?6:0,3),
            Foreground=Ink,Background=primary?Color("#E8C6F6"):Soft,BorderBrush=Color("#D1AADF"),BorderThickness=new Thickness(1)};
        var tmpl=new ControlTemplate(typeof(Button));
        var shell=new FrameworkElementFactory(typeof(Border),"Shell");
        shell.SetValue(Border.CornerRadiusProperty,new CornerRadius(13));
        shell.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Control.BackgroundProperty));
        shell.SetValue(Border.BorderBrushProperty,new TemplateBindingExtension(Control.BorderBrushProperty));
        shell.SetValue(Border.BorderThicknessProperty,new TemplateBindingExtension(Control.BorderThicknessProperty));
        shell.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Control.PaddingProperty));
        var caption=new FrameworkElementFactory(typeof(ContentPresenter));
        caption.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        caption.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        shell.AppendChild(caption);tmpl.VisualTree=shell;
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
        hover.Setters.Add(new Setter(Border.BackgroundProperty,Color("#F5D8FE"),"Shell"));tmpl.Triggers.Add(hover);
        var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};
        focus.Setters.Add(new Setter(Border.BorderBrushProperty,Color("#9B64B2"),"Shell"));tmpl.Triggers.Add(focus);
        var off=new Trigger{Property=UIElement.IsEnabledProperty,Value=false};
        off.Setters.Add(new Setter(UIElement.OpacityProperty,.55,"Shell"));tmpl.Triggers.Add(off);
        b.Template=tmpl;
        b.Click+=(_,_)=>click();p.Children.Add(b);return b;
    }
    private void StatusChanged(object? sender,EventArgs e)=>RefreshStatus();
    private void RefreshStatus()
    {
        status.Visibility=string.IsNullOrWhiteSpace(status.Text)?Visibility.Collapsed:Visibility.Visible;
        FitWindow();
    }
    private void FitWindow()
    {
        if(disposing||window is null)return;
        bool note=!string.IsNullOrWhiteSpace(status.Text);
        double want;
        if(state is { } r)
        {
            int rows=r.Visit is null?Math.Max(0,r.Members.Length-1):r.Visit.Phase switch{VisitPhase.Away=>2,VisitPhase.Invited=>1,_=>0};
            want=142+(host is not null?41:0)+rows*39+(note?26:0);
        }
        else if(session is not null)want=155;
        else if(joining)want=211+(note?26:0);
        else want=(advanced.Visibility==Visibility.Visible?374:170)+(note?26:0);
        window.Height=Math.Min(window.MaxHeight,want);
    }
    private static Visibility Shown(bool value)=>value?Visibility.Visible:Visibility.Collapsed;
    internal void Show(){if(disposing)return;if(!window.IsVisible)window.Show();if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;window.Activate();}
    private void LoadAddresses()
    {
        addresses=DirectLan.Discover();addressIndex=0;
        advertised.Text=addresses.Length>0?addresses[0].ToString():"";
    }
    private void CycleAddress()
    {
        if(addresses.Length==0){LoadAddresses();return;}
        addressIndex=(addressIndex+1)%addresses.Length;advertised.Text=addresses[addressIndex].ToString();
    }
    private void Copy()
    {
        if(host is null||!IPAddress.TryParse(advertised.Text.Trim(),out var ip)||!int.TryParse(port.Text,out var n)||
           !DirectInvite.TryParse(host.Invite(ip,n).ToString(),out var invitation))
        {status.Text="请输入有效的 IPv4 地址。";return;}
        try{Clipboard.SetText(invitation!.ToString());status.Text="邀请已复制，10 分钟内有效。只发给你信任的好友。";}
        catch(System.Runtime.InteropServices.ExternalException){status.Text="剪贴板暂不可用，请重试。";}
    }
    private void Enqueue(DirectCommand c)
    {
        if((c.Op is "request" or "accept")&&canVisit?.Invoke()==false){status.Text="豆龙正在忙，稍等一会儿再串门。";return;}
        if(state is not null&&commands.Count<8)commands.Enqueue(c);
    }
    private async Task Open(bool hosting)
    {
        if(session is not null)return;
        DirectInvite? target=null;
        if(hosting){
            if(!int.TryParse(port.Text,out var n)||n is <1024 or >65535||
                !IPAddress.TryParse(advertised.Text.Trim(),out var ip)||ip.AddressFamily!=System.Net.Sockets.AddressFamily.InterNetwork||
                ip.ToString()!=advertised.Text.Trim()||ip.GetAddressBytes()[0] is 0 or >=224)
            {status.Text="没找到可用的本机地址，或端口不合规。请重新检测，或手动填写。";return;}
            try{host=new DirectHost(IPAddress.Any,n);}
            catch(System.Net.Sockets.SocketException){status.Text="端口无法监听，换一个端口再试。";return;}
            catch(System.Security.Cryptography.CryptographicException){status.Text="无法建立房间加密，请检查 Windows 加密设置。";return;}
            target=host.LocalInvite;
        }else if(!DirectInvite.TryParse(inviteBox.Text.Trim(),out target)){status.Text="邀请码不完整：请粘贴房主发来的整串邀请。";return;}
        using var current=CancellationTokenSource.CreateLinkedTokenSource(closed.Token);
        session=current;Refresh();status.Text="正在建立加密连接…";
        using var client=new DirectClient();
        try{
            using var budget=CancellationTokenSource.CreateLinkedTokenSource(current.Token);
            budget.CancelAfter(TimeSpan.FromSeconds(7));
            var first=await client.Connect(target!,budget.Token);
            if(first.Actor<0){status.Text=first.Error=="room-full"?"房间已满。":"找不到房间，或邀请已过期。";return;}
            Apply(first);
            status.Text=hosting?"":"已加入房主房间。";
            while(!current.IsCancellationRequested){
                using var reply=CancellationTokenSource.CreateLinkedTokenSource(current.Token);
                reply.CancelAfter(TimeSpan.FromSeconds(5));
                var cmd=commands.Count>0?commands.Dequeue():pose??new("poll");
                if(ReferenceEquals(cmd,pose))pose=null;
                var next=await client.Exchange(cmd,reply.Token);
                if(next.Actor!=first.Actor)throw new System.IO.InvalidDataException();
                Apply(next);if(next.Error=="visit")status.Text="这次串门请求已失效，或对方正在忙。";
                await Task.Delay(100,current.Token);
            }
        }catch(System.Security.Authentication.AuthenticationException){status.Text="房主身份与邀请不匹配，请重新索取邀请。";}
        catch(Exception e) when(e is System.IO.IOException or System.Net.Sockets.SocketException or System.IO.InvalidDataException or System.Text.Json.JsonException or OperationCanceledException or ObjectDisposedException){
            status.Text=current.IsCancellationRequested?"已离开房间，豆龙已回家。":
                state is null?"连不到房主。请检查地址、Windows 防火墙及异地端口转发。":"连接已断开，豆龙已回家。";
        }finally{
            host?.Dispose();host=null;state=null;session=null;commands.Clear();pose=null;seq=0;
            desk.Apply(null);Refresh();
        }
    }
    private void Apply(DirectState next)
    {
        var old=state;state=next;
        if(next.Visit is {Phase:VisitPhase.Away or VisitPhase.Hosting} active&&canVisit?.Invoke()==false)
        {
            commands.Clear();pose=null;
            commands.Enqueue(new(active.Phase==VisitPhase.Away?"return":"dismiss",active.Id));
            desk.Apply(null);
        }
        else desk.Apply(next.Visit);
        if(next.Visit is {Phase:VisitPhase.Hosting} v&&next.Seq>=0)desk.ApplyPose(v.Peer,next.Seq,next.X,next.Action);
        if(old?.Visit!=next.Visit||old is null||!old.Members.SequenceEqual(next.Members))Refresh();
    }
    private void Refresh()
    {
        int[] peers=state is null?[]:state.Members.Where(a=>a!=state.Actor).ToArray();
        peersPanel.Children.Clear();
        foreach(int a in peers)
            Add(peersPanel,a==0?"去房主家串门":$"去玩家 {a+1} 家串门",()=>Enqueue(new("request",a)),true);
        var waiting=session is null&&state is null;
        home.Visibility=Shown(waiting&&!joining);
        guest.Visibility=Shown(waiting&&joining);
        room.Visibility=Shown(state is not null);
        copy.Visibility=Shown(state is not null&&host is not null);
        leave.Visibility=Shown(!waiting);
        leave.Content=state is null?"取消":"离开房间";
        var phase=state?.Visit?.Phase;
        peersPanel.Visibility=Shown(phase is null&&peers.Length>0);
         consent.Visibility=Shown(phase==VisitPhase.Invited);
        movement.Visibility=Shown(phase==VisitPhase.Away);
         roomNote.Text=phase switch {
            VisitPhase.Asking=>"等好友点头呢。",
            VisitPhase.Invited=>"好友的豆龙想来玩。",
            VisitPhase.Away=>"豆龙正在好友的桌面玩。",
            VisitPhase.Hosting=>"好友的豆龙来串门啦。",
            _=>peers.Length==0?"等好友加入。":$"房间里有 {peers.Length+1} 人。"
        };
        RefreshStatus();
    }
    private bool disposed;
    internal static void VerifyLayout()
    {
        using var ui=new DirectWindow(Application.Current,onClose:()=>{});
        if(ui.home.Visibility!=Visibility.Visible||ui.guest.Visibility!=Visibility.Collapsed||
            ui.room.Visibility!=Visibility.Collapsed||ui.advanced.Visibility!=Visibility.Collapsed||ui.leave.Visibility!=Visibility.Collapsed||
            ui.window.WindowStyle!=WindowStyle.None||!ui.window.AllowsTransparency||ui.window.ShowInTaskbar)
            throw new InvalidOperationException("friend visit landing layout");
        ui.LayoutMeasure();
        var initialHeight=ui.window.Height;
        ui.settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(ui.advanced.Visibility!=Visibility.Visible||ui.window.Height<=initialHeight+60)throw new InvalidOperationException("friend visit advanced layout");
        ui.settings.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        ui.enterJoin.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(ui.home.Visibility!=Visibility.Collapsed||ui.guest.Visibility!=Visibility.Visible||ui.room.Visibility!=Visibility.Collapsed)
            throw new InvalidOperationException("friend visit join layout");
        ui.state=new DirectState(0,[0,1],new VisitSnapshot(1,1,VisitPhase.Invited),-1,650,"idle");
        ui.Refresh();
        if(ui.consent.Visibility!=Visibility.Visible||ui.movement.Visibility!=Visibility.Collapsed)
            throw new InvalidOperationException("friend visit consent layout");
    }
    private void LayoutMeasure()
    {
        window.ApplyTemplate();
        if(window.Content is FrameworkElement c){
            c.Measure(new Size(330,700));c.Arrange(new Rect(new Point(0,0),c.DesiredSize));
            if(c.DesiredSize.Height>255)throw new InvalidOperationException("friend visit landing too tall");
        }
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty,typeof(TextBlock)).RemoveValueChanged(status,StatusChanged);
        closed.Cancel();host?.Dispose();desk.Dispose();closed.Dispose();
        if(!disposing){disposing=true;window.Close();}
    }
}