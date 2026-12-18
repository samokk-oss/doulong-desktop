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
    private readonly ComboBox advertised=new(){IsEditable=true,IsTextSearchEnabled=false};
    private readonly TextBox port=new(){Text=DirectLan.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture),MaxLength=5};
    private readonly TextBox inviteBox=new(){MaxLength=125};
    private readonly ComboBox roster=new();
    private readonly CancellationTokenSource closed=new();
    private CancellationTokenSource? session;
    private DirectHost? host;
    private readonly DeskVisitView desk;
    private readonly Queue<DirectCommand> commands=new();
    private static readonly System.Windows.Media.Brush Ink=Color("#522F70"), Soft=Color("#F4E6FA");
    private readonly StackPanel home=new(), guest=new(), room=new(), consent=new(), movement=new(), peersPanel=new();
    private readonly TextBlock roomNote=new(){TextWrapping=TextWrapping.Wrap};
    private readonly Expander advanced=new(){Header="异地连接设置",IsExpanded=false,Margin=new Thickness(0,13,0,0)};
    private readonly Button create,enterJoin,join,copy,leave,ask,accept,decline;
    private bool joining;
    private DirectCommand? pose;
    private DirectState? state;
    private int seq;
    private readonly Func<bool>? canVisit;
    private bool disposing;
    internal DirectWindow(Application app,Action<bool>? onAway=null,Func<Rect>? area=null,Func<double>? anchor=null,Func<bool>? canVisit=null,Action? onClose=null)
    {
        this.canVisit=canVisit;
        window=new Window{Title="豆龙 · 好友串门",Width=340,MinHeight=165,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,
            MaxHeight=SystemParameters.WorkArea.Height-24,
            Background=(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#FFF4FC")!,
            WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var panel=new StackPanel{Margin=new Thickness(17)};
        var title=new TextBlock{Text="好友串门",FontSize=23,Foreground=Ink,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)};
        panel.Children.Add(title);
        panel.Children.Add(home);panel.Children.Add(guest);panel.Children.Add(room);
        Label(home,"请朋友来桌面玩，或去朋友家坐坐。");
        var choices=Row(home);
        create=Add(choices,"开房",()=>_=Open(true),true);
        enterJoin=Add(choices,"加入好友",()=>{joining=true;status.Text="";Refresh();inviteBox.Focus();});
        var network=new StackPanel{Margin=new Thickness(3,6,3,2)};
        advanced.Content=network;home.Children.Add(advanced);
        Label(network,"房主地址");network.Children.Add(advertised);
        LoadAddresses();
        Add(network,"重新检测本机地址",LoadAddresses);
        Label(network,"TCP 端口");network.Children.Add(port);
        Label(network,"局域网不用改。异地填外网可访问的地址，并转发同一个端口。");

        Label(guest,"粘贴好友发给你的邀请。");
        inviteBox.Padding=new Thickness(7);guest.Children.Add(inviteBox);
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
        roster.Margin=new Thickness(0,6,0,0);peersPanel.Children.Add(roster);
        ask=Add(peersPanel,"去串门",()=>{if(roster.SelectedItem is Seat a)Enqueue(new("request",a.Id));},true);
        room.Children.Add(consent);
        var consentActions=Row(consent);
        accept=Add(consentActions,"同意来访",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("accept",v.Id));},true);
        decline=Add(consentActions,"先不接待",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("decline",v.Id));});
        room.Children.Add(movement);
        var x=new Slider{Minimum=0,Maximum=1000,Value=650,Margin=new Thickness(2,8,2,2),ToolTip="在好友桌面移动"};
        movement.Children.Add(x);x.ValueChanged+=(_,_)=>{if(state?.Visit?.Phase==VisitPhase.Away)pose=new("pose",++seq,(int)x.Value,"walk");};
        var awayActions=Row(movement);
        Add(awayActions,"挥爪",()=>{if(state?.Visit?.Phase==VisitPhase.Away)pose=new("pose",++seq,(int)x.Value,"wave");});
        Add(awayActions,"叫它回家",()=>{if(state?.Visit is {Phase:VisitPhase.Away} v)Enqueue(new("return",v.Id));},true);
        leave=Add(panel,"离开房间",()=>session?.Cancel());
        status.Foreground=Ink;status.Margin=new Thickness(0,7,0,0);
        status.Visibility=Visibility.Collapsed;
        panel.Children.Add(status);
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock)).AddValueChanged(status,StatusChanged);
        desk=new(v=>onAway?.Invoke(v),
            (a,id)=>Enqueue(new(a,id)),area??(()=>SystemParameters.WorkArea),anchor??(()=>SystemParameters.WorkArea.Right-245));
        window.Content=new ScrollViewer{Content=panel};
        window.Closed+=(_,_)=>{disposing=true;Dispose();if(onClose is null)app.Shutdown();else onClose();};
        Refresh();
    }
    private sealed record Seat(int Id){public override string ToString()=>Id==0?"房主":"玩家 "+(Id+1);}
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
    private void RefreshStatus()=>status.Visibility=string.IsNullOrWhiteSpace(status.Text)?Visibility.Collapsed:Visibility.Visible;
    private static Visibility Shown(bool value)=>value?Visibility.Visible:Visibility.Collapsed;
    internal void Show(){if(disposing)return;if(!window.IsVisible)window.Show();if(window.WindowState==WindowState.Minimized)window.WindowState=WindowState.Normal;window.Activate();}
    private void LoadAddresses()
    {
        var options=DirectLan.Discover();
        advertised.ItemsSource=options.Select(x=>x.ToString()).ToArray();
        advertised.SelectedIndex=options.Length>0?0:-1;
        if(options.Length==0)advertised.Text="";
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
        var previous=(roster.SelectedItem as Seat)?.Id;
        int[] peers=state is null?[]:state.Members.Where(a=>a!=state.Actor).ToArray();
        var seats=peers.Select(a=>new Seat(a)).ToArray();
        roster.ItemsSource=seats;
        if(previous is int a&&peers.Contains(a))roster.SelectedIndex=Array.IndexOf(peers,a);else if(peers.Length>0)roster.SelectedIndex=0;
        var waiting=session is null&&state is null;
        home.Visibility=Shown(waiting&&!joining);
        guest.Visibility=Shown(waiting&&joining);
        room.Visibility=Shown(state is not null);
        copy.Visibility=Shown(state is not null&&host is not null);
        leave.Visibility=Shown(!waiting);
        leave.Content=state is null?"取消":"离开房间";
        var phase=state?.Visit?.Phase;
        peersPanel.Visibility=Shown(phase is null&&peers.Length>0);
        roster.Visibility=Shown(peers.Length>1);
        consent.Visibility=Shown(phase==VisitPhase.Invited);
        movement.Visibility=Shown(phase==VisitPhase.Away);
        ask.IsEnabled=peers.Length>0;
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
            ui.room.Visibility!=Visibility.Collapsed||ui.advanced.IsExpanded||ui.leave.Visibility!=Visibility.Collapsed)
            throw new InvalidOperationException("friend visit landing layout");
        ui.LayoutMeasure();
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