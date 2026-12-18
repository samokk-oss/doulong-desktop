using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Doulong.FriendVisit;

internal sealed class LoopbackRoom : IDisposable
{
    internal readonly Window HostWindow;
    internal readonly DeskVisitView Desk;
    private readonly WebView2 web = new();
    private readonly Uri source;
    private readonly TextBlock status = new(){Text="正在启动本机联机引擎。", TextWrapping=TextWrapping.Wrap};
    private readonly ComboBox memberList = new(){IsEnabled=false};
    private readonly TextBlock localPet = new(){Text="你的豆龙在家",FontWeight=FontWeights.SemiBold};
    private readonly TaskCompletionSource ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Button create, join, request, accept, decline;
    private bool disposed;
    internal Task Ready => ready.Task;
    internal string? Invite {get;private set;}
    internal int Actor {get;private set;}=-1;
    internal int[] Roster {get;private set;}=[];
    internal VisitSnapshot? Visit {get;private set;}
    internal string? Error {get;private set;}

    internal LoopbackRoom(int port,bool test) : this(new Uri($"http://127.0.0.1:{port}"),test) { }
    internal LoopbackRoom(Uri server,bool test)
    {
        source=new Uri(server,"/desktop.html");
        HostWindow=new Window{Title="豆龙 · 桌面串门联机预览", Width=340,Height=435,ShowInTaskbar=!test,
            ShowActivated=!test,WindowStartupLocation=test?WindowStartupLocation.Manual:WindowStartupLocation.CenterScreen};
        if(test){HostWindow.Left=-15000;HostWindow.Top=-15000;}
        Desk=new DeskVisitView(hidden=>localPet.Visibility=hidden?Visibility.Collapsed:Visibility.Visible,SendVisit,
            test?()=>new Rect(-16000,-16000,620,430):()=>SystemParameters.WorkArea,
            test?()=>-15700:()=>SystemParameters.WorkArea.Right-240);
        var panel=new StackPanel{Margin=new Thickness(14)};
        var box=new TextBox{MaxLength=10,Margin=new Thickness(0,4,0,4)};
        var wslider=new Slider{Minimum=0,Maximum=1000,SmallChange=20,LargeChange=100,Value=650};
        panel.Children.Add(status);panel.Children.Add(localPet);
        create=Add(panel,"创建房间",()=>Send(new{op="host"}));
        panel.Children.Add(box);
        join=Add(panel,"输入邀请码加入",()=>Send(new{op="join",invite=box.Text.Trim().ToUpperInvariant()}));
        panel.Children.Add(memberList);
        request=Add(panel,"去这位玩家的桌面",()=>{if(memberList.SelectedItem is int id)SendVisit("request",id);});
        accept=Add(panel,"同意来访",()=>{if(Visit is {Phase:VisitPhase.Invited} v)SendVisit("accept",v.Id);});
        decline=Add(panel,"拒绝来访",()=>{if(Visit is {Phase:VisitPhase.Invited} v)SendVisit("decline",v.Id);});
        panel.Children.Add(wslider);
        Add(panel,"挥爪",()=>SendPose((int)wslider.Value,"wave"));
        wslider.ValueChanged+=(_,_)=>SendPose((int)wslider.Value,"walk");
        Add(panel,"退出房间",()=>Send(new{op="leave"}));
        web.Width=2;web.Height=2;web.HorizontalAlignment=HorizontalAlignment.Left;web.IsHitTestVisible=false;
        panel.Children.Add(web);HostWindow.Content=panel;
        RefreshButtons();
        HostWindow.Loaded+=async(_,_)=>await Start();
        HostWindow.Closed+=(_,_)=>Dispose();
    }
    private static Button Add(StackPanel p,string label,Action a)
    {
        var b=new Button{Content=label,Margin=new Thickness(0,3,0,3),Padding=new Thickness(6)};
        b.Click+=(_,_)=>a();p.Children.Add(b);return b;
    }
    private async Task Start()
    {
        try
        {
            // Dedicated WebView2 profile: no regular Edge cookies or chat profile.
            var dir=Path.Combine(Path.GetTempPath(),"Doulong-FriendVisit-"+Guid.NewGuid().ToString("N"));
            var env=await CoreWebView2Environment.CreateAsync(userDataFolder:dir);
            if(disposed)return;
            await web.EnsureCoreWebView2Async(env);
            if(disposed)return;
            var core=web.CoreWebView2;
            core.Settings.AreHostObjectsAllowed=false;
            core.Settings.AreDevToolsEnabled=false;
            core.Settings.AreDefaultContextMenusEnabled=false;
            core.Settings.IsStatusBarEnabled=false;
            core.NewWindowRequested+=(_,e)=>e.Handled=true;
            core.NavigationStarting+=(_,e)=>{if(e.Uri!=source.AbsoluteUri)e.Cancel=true;};
            core.FrameNavigationStarting+=(_,e)=>e.Cancel=true;
            core.PermissionRequested+=(_,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.DownloadStarting+=(_,e)=>e.Cancel=true;
            core.ProcessFailed+=(_,_)=>Closed("联机引擎断开，豆龙已回家。");
            core.WebMessageReceived+=(_,e)=>Receive(e.Source,e.WebMessageAsJson);
            core.Navigate(source.AbsoluteUri);
        }
        catch(Exception ex){ready.TrySetException(ex);Closed("本机联机引擎无法启动。");}
    }

    private static bool Number(JsonElement j,string name,out int n)
    {n=0;return j.TryGetProperty(name,out var k)&&k.ValueKind==JsonValueKind.Number&&k.TryGetInt32(out n);}
    private static string? Str(JsonElement j,string name)=>
        j.TryGetProperty(name,out var k)&&k.ValueKind==JsonValueKind.String?k.GetString():null;
    private void Receive(string origin,string raw)
    {
        if(disposed||origin!=source.AbsoluteUri||raw.Length>1024)return;
        try
        {
            using var doc=JsonDocument.Parse(raw,new JsonDocumentOptions{MaxDepth=6});
            var e=doc.RootElement;
            if(e.ValueKind!=JsonValueKind.Object)return;
            switch(Str(e,"type"))
            {
            case "ready":
                ready.TrySetResult();status.Text="本机联机预览已就绪。";RefreshButtons();break;
            case "joined" when Number(e,"actor",out int actor)&&actor>=0:
                var code=Str(e,"invite");
                if(code is null||!System.Text.RegularExpressions.Regex.IsMatch(code,@"\A[23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{10}\z",System.Text.RegularExpressions.RegexOptions.CultureInvariant))return;
                Invite=code; Actor=actor; Error=null;
                status.Text="房间邀请码："+code;RefreshButtons();break;
            case "roster":
                if(!e.TryGetProperty("members",out var a)||a.ValueKind!=JsonValueKind.Array||a.GetArrayLength()>4)return;
                var v=new List<int>(4);
                foreach(var i in a.EnumerateArray()){if(i.ValueKind!=JsonValueKind.Number||!i.TryGetInt32(out int n)||n<0||v.Contains(n))return;v.Add(n);}
                Roster=v.ToArray();RefreshButtons();break;
            case "visit":
                if(!e.TryGetProperty("visit",out var m))return;
                if(m.ValueKind==JsonValueKind.Null){Visit=null;Desk.Apply(null);RefreshButtons();return;}
                if(m.ValueKind!=JsonValueKind.Object||!Number(m,"id",out int visitId)||visitId<=0||!Number(m,"peer",out int peer)||peer<0||!Roster.Contains(peer)||peer==Actor)return;
                var phase=Str(m,"phase") switch{
                    "asking"=>VisitPhase.Asking,"invited"=>VisitPhase.Invited,"away"=>VisitPhase.Away,"hosting"=>VisitPhase.Hosting,_=>(VisitPhase?)null};
                if(phase is null)return;
                Visit=new(visitId,peer,phase.Value);Desk.Apply(Visit);RefreshButtons();break;
            case "pose":
                if(Number(e,"id",out int id)&&e.TryGetProperty("pose",out var p)&&p.ValueKind==JsonValueKind.Object&&Number(p,"seq",out int seq)&&Number(p,"x",out int x))
                    Desk.ApplyPose(id,seq,x,Str(p,"action")??"");
                break;
            case "room-closed": Closed("房间已结束，豆龙已回家。");break;
            case "error":
                Error=Str(e,"reason");
                status.Text=Error switch
                {"room-full"=>"房间已满。","invalid-invite"=>"邀请码不对。","not-found"=>"找不到该房间。","direct-connection-failed"=>"双方网络未能直连。","visit"=>"这次未能开始串门。",_=>"暂时连不上房间。"};
                break;
            }
        }catch(JsonException){}
    }
    private void RefreshButtons()
    {
        create.IsEnabled=join.IsEnabled=ready.Task.IsCompletedSuccessfully&&Invite is null;
        var current=memberList.SelectedItem;
        var others=Roster.Where(x=>x!=Actor).ToArray();
        if(memberList.ItemsSource is not int[] existing||!others.SequenceEqual(existing)){
            memberList.ItemsSource=others;
            if(current is int x&&others.Contains(x))memberList.SelectedItem=x;
            else if(others.Length>0)memberList.SelectedIndex=0;
        }
        memberList.IsEnabled=Invite is not null&&others.Length!=0;
        request.IsEnabled=memberList.IsEnabled&&Visit is null;
        accept.IsEnabled=decline.IsEnabled=Visit?.Phase==VisitPhase.Invited;
    }
    private void Closed(string text)
    {
        Desk.Apply(null);Visit=null;Roster=[];Actor=-1;Invite=null;status.Text=text;RefreshButtons();
    }
    internal void Send<T>(T message)
    {
        if(!disposed&&ready.Task.IsCompletedSuccessfully)web.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }
    internal void SendVisit(string action,int arg)=>Send(new{op="visit",action,arg});
    internal void SendPose(int x,string action)=>Send(new{op="pose",action,x});
    public void Dispose()
    {
        if(disposed)return;
        Desk.Dispose();disposed=true;web.Dispose();ready.TrySetCanceled();
    }
}
