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
    private readonly TextBlock pet=new(){Text="你的豆龙在家"};
    private readonly ComboBox advertised=new(){IsEditable=true,IsTextSearchEnabled=false};
    private readonly TextBox port=new(){Text=DirectLan.DefaultPort.ToString(System.Globalization.CultureInfo.InvariantCulture),MaxLength=5};
    private readonly TextBox inviteBox=new(){MaxLength=125};
    private readonly ComboBox roster=new();
    private readonly CancellationTokenSource closed=new();
    private CancellationTokenSource? session;
    private DirectHost? host;
    private readonly DeskVisitView desk;
    private readonly Queue<DirectCommand> commands=new();
    private readonly Button create,join,copy,leave,ask,accept,decline;
    private DirectCommand? pose;
    private DirectState? state;
    private int seq;
    private readonly Func<bool>? canVisit;
    private bool disposing;
    internal DirectWindow(Application app,Action<bool>? onAway=null,Func<Rect>? area=null,Func<double>? anchor=null,Func<bool>? canVisit=null,Action? onClose=null)
    {
        this.canVisit=canVisit;
        window=new Window{Title="豆龙 · 好友串门",Width=420,Height=650,MaxHeight=SystemParameters.WorkArea.Height-20,
            Background=(System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#FFF4FC")!,
            WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var panel=new StackPanel{Margin=new Thickness(16)};
        panel.Children.Add(new TextBlock{Text="不需要托管服务。房主负责开房，好友粘贴完整邀请。",TextWrapping=TextWrapping.Wrap});
        panel.Children.Add(new TextBlock{Text="房主地址（自动选本机 IPv4，异地可手改）"});panel.Children.Add(advertised);
        LoadAddresses();
        Add(panel,"重新检测本机地址",()=>{if(session is null)LoadAddresses();});
        panel.Children.Add(new TextBlock{Text="TCP 端口（外部与本机端口相同）"});panel.Children.Add(port);
        create=Add(panel,"开房",()=>_=Open(true));
        copy=Add(panel,"复制完整邀请",Copy);
        panel.Children.Add(new TextBlock{Text="好友给我的邀请"});panel.Children.Add(inviteBox);
        Add(panel,"粘贴好友邀请",()=>{
            if(session is not null)return;
            try{
                var text=Clipboard.GetText().Trim();
                if(!DirectInvite.TryParse(text,out _)){status.Text="剪贴板里没有完整的豆龙邀请。";return;}
                inviteBox.Text=text;status.Text="已填好邀请，点「加入好友的房间」即可。";
            }catch(System.Runtime.InteropServices.ExternalException){status.Text="暂时读不到剪贴板，请重试。";}
        });
        join=Add(panel,"加入好友的房间",()=>_=Open(false));
        panel.Children.Add(status);panel.Children.Add(pet);panel.Children.Add(roster);
        ask=Add(panel,"去选中的玩家桌面串门",()=>{if(roster.SelectedItem is int a)Enqueue(new("request",a));});
        accept=Add(panel,"同意来访",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("accept",v.Id));});
        decline=Add(panel,"拒绝来访",()=>{if(state?.Visit is {Phase:VisitPhase.Invited} v)Enqueue(new("decline",v.Id));});
        var x=new Slider{Minimum=0,Maximum=1000,Value=650};
        panel.Children.Add(x);x.ValueChanged+=(_,_)=>{if(state?.Visit?.Phase==VisitPhase.Away)pose=new("pose",++seq,(int)x.Value,"walk");};
        Add(panel,"挥爪",()=>{if(state?.Visit?.Phase==VisitPhase.Away)pose=new("pose",++seq,(int)x.Value,"wave");});
        leave=Add(panel,"退出房间",()=>session?.Cancel());
        desk=new(v=>{pet.Visibility=v?Visibility.Collapsed:Visibility.Visible;onAway?.Invoke(v);},
            (a,id)=>Enqueue(new(a,id)),area??(()=>SystemParameters.WorkArea),anchor??(()=>SystemParameters.WorkArea.Right-245));
        window.Content=new ScrollViewer{Content=panel};
        window.Closed+=(_,_)=>{disposing=true;Dispose();if(onClose is null)app.Shutdown();else onClose();};
        Refresh();
    }
    private static Button Add(Panel p,string text,Action click)
    {
        var b=new Button{Content=text,Padding=new Thickness(5),Margin=new Thickness(0,2,0,2)};
        b.Click+=(_,_)=>click();p.Children.Add(b);return b;
    }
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
            status.Text=hosting?"房间已打开。复制邀请给好友。":"已加入房主房间。";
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
        var previous=roster.SelectedItem;
        int[] peers=state is null?[]:state.Members.Where(a=>a!=state.Actor).ToArray();
        roster.ItemsSource=peers;
        if(previous is int a&&peers.Contains(a))roster.SelectedItem=a;else if(peers.Length>0)roster.SelectedIndex=0;
        create.IsEnabled=join.IsEnabled=advertised.IsEnabled=port.IsEnabled=inviteBox.IsEnabled=session is null;
        copy.IsEnabled=host is not null&&state is not null;leave.IsEnabled=session is not null;
        ask.IsEnabled=state is {Visit:null}&&peers.Length>0;
        accept.IsEnabled=decline.IsEnabled=state?.Visit?.Phase==VisitPhase.Invited;
    }
    public void Dispose(){closed.Cancel();host?.Dispose();desk.Dispose();if(!disposing){disposing=true;window.Close();}}
}