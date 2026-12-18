using System.Windows;
using System.Windows.Controls;

namespace Doulong.FriendVisit;

internal static class Program
{
    [STAThread] private static int Main(string[] args)
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Length==1&&args[0]=="--direct-test")
        {
            app.Dispatcher.InvokeAsync(async()=>{
                try{await DirectTest.Run();app.Shutdown(0);}
                catch(Exception e){System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory,"visit-direct-test-error.txt"),e.ToString());app.Shutdown(42);}
            });
            return app.Run();
        }
        if(args.Length==0||(args.Length==1&&args[0]=="--direct"))
        {
            using var client=new DirectWindow(app);client.Show();return app.Run();
        }
        if(args.Length==1&&args[0]=="--self-test")return Verify();
        if(args.Length==2&&int.TryParse(args[1],out int port)&&port is >=1024 and <=65535)
        {
            if(args[0]=="--network-self-test"){app.Dispatcher.InvokeAsync(()=>RunNetworkSelfTest(app,port));return app.Run();}
            if(args[0]=="--connect-port")
            {
                using var room=new LoopbackRoom(port,false);
                room.HostWindow.Closed+=(_,_)=>app.Shutdown();room.HostWindow.Show();return app.Run();
            }
        }
        if(args.Length==2&&args[0]=="--connect-https"&&ParsePublic(args[1]) is Uri server)
        {
            using var room=new LoopbackRoom(server,false);
            room.HostWindow.Closed+=(_,_)=>app.Shutdown();room.HostWindow.Show();return app.Run();
        }
        if(args.Length!=1||args[0]!="--preview")return 2;
        var pane=new Window{Title="豆龙 · 桌面串门预览",Width=345,Height=320,WindowStartupLocation=WindowStartupLocation.CenterScreen};
        var content=new StackPanel{Margin=new Thickness(18)};
        var status=new TextBlock{Text="本地预览，不连接网络或修改存档。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
        content.Children.Add(status);
        DeskVisitView? v=null;
        v=new DeskVisitView(hidden=>status.Text=hidden?"你的豆龙去串门了，桌面留下木牌。":"你的豆龙在家。",(_,_)=>v?.Apply(null),()=>SystemParameters.WorkArea,()=>SystemParameters.WorkArea.Right-290);
        void Add(string label,Action act)
        {
            var b=new Button{Content=label,Margin=new Thickness(0,3,0,3),Padding=new Thickness(7)};
            b.Click+=(_,_)=>act();content.Children.Add(b);
        }
        Add("预览：我家留下木牌",()=>v.Apply(new(1,2,VisitPhase.Away)));
        Add("预览：好友到我的桌面",()=>{v.Apply(new(2,1,VisitPhase.Hosting));status.Text="访客在你的桌面上。";});
        var x=new Slider{Minimum=0,Maximum=1000,Value=650,Margin=new Thickness(0,6,0,6)};
        int seq=0;
        x.ValueChanged+=(_,_)=>v.ApplyPose(1,++seq,(int)x.Value,"walk");
        content.Children.Add(x);
        Add("预览：访客挥爪",()=>v.ApplyPose(1,++seq,(int)x.Value,"wave"));
        Add("模拟断线：清掉木牌或访客",()=>{v.Apply(null);status.Text="串门已结束。";});
        pane.Content=content;
        pane.Closed+=(_,_)=>{v.Dispose();app.Shutdown();};
        pane.Show();return app.Run();
    }


    private static async Task RunNetworkSelfTest(Application app,int port)
    {
        using var home=new LoopbackRoom(port,true);
        using var friend=new LoopbackRoom(port,true);
        try
        {
            home.HostWindow.Show();friend.HostWindow.Show();
            await Task.WhenAll(home.Ready,friend.Ready).WaitAsync(TimeSpan.FromSeconds(30));
            home.Send(new{op="host"});await Wait(()=>home.Invite is not null);
            friend.Send(new{op="join",invite=home.Invite});
            await Wait(()=>friend.Actor>0&&home.Roster.Length==2&&friend.Roster.Length==2);
            home.SendVisit("request",friend.Actor);
            await Wait(()=>home.Visit?.Phase==VisitPhase.Asking&&friend.Visit?.Phase==VisitPhase.Invited);
            if(home.Desk.SignVisible||friend.Desk.VisitorVisible)throw new InvalidOperationException("overlay without agreement");
            friend.SendVisit("accept",friend.Visit!.Id);
            await Wait(()=>home.Desk.SignVisible&&friend.Desk.VisitorVisible);
            var before=friend.Desk.VisitorX;
            home.SendPose(950,"wave");
            await Wait(()=>friend.Desk.VisitorX!=before);
            home.Desk.ReturnButton!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Wait(()=>!home.Desk.SignVisible&&!friend.Desk.VisitorVisible);
            home.SendVisit("request",friend.Actor);
            await Wait(()=>friend.Visit?.Phase==VisitPhase.Invited);
            friend.SendVisit("accept",friend.Visit!.Id);
            await Wait(()=>home.Desk.SignVisible&&friend.Desk.VisitorVisible);
            friend.Send(new{op="leave"});
            await Wait(()=>!home.Desk.SignVisible&&!friend.Desk.VisitorVisible&&home.Roster.Length==1);
            app.Shutdown(0);
        }
        catch(Exception e)
        {
            // No chat, invite, endpoint or secret from the room is written.
            System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory,"visit-preview-test-error.txt"),
                e.GetType().Name + ": " + e.Message);
            app.Shutdown(41);
        }
    }
    private static async Task Wait(Func<bool> done)
    {
        var deadline=Environment.TickCount64+14000;
        while(!done())
        {
            if(Environment.TickCount64>=deadline)throw new TimeoutException("Timed out waiting for native visit state.");
            await Task.Delay(65);
        }
    }

    private static Uri? ParsePublic(string input)
    {
        if(input.Length>255||!Uri.TryCreate(input,UriKind.Absolute,out var uri)||
            uri.Scheme!=Uri.UriSchemeHttps||uri.AbsolutePath!="/"||uri.Query.Length!=0||
            uri.Fragment.Length!=0||uri.IsLoopback||uri.UserInfo.Length!=0||uri.HostNameType!=UriHostNameType.Dns)return null;
        return uri;
    }
    private static int Verify()
    {
        var changes=new List<bool>();
        var actions=new List<(string,int)>();
        using var view=new DeskVisitView(changes.Add,(s,id)=>actions.Add((s,id)),()=>new Rect(-12000,-13000,640,480),()=>double.PositiveInfinity);
        view.Apply(new(1,2,VisitPhase.Asking));
        if(view.SignVisible||view.VisitorVisible||changes.Count!=0)return 11;
        view.Apply(new(1,2,VisitPhase.Away));
        if(!view.SignVisible||view.VisitorVisible||!changes.SequenceEqual(new[]{true}))return 12;
        var first=view.ReturnButton;
        view.Apply(new(1,2,VisitPhase.Away));
        if(first!=view.ReturnButton)return 13;
        first!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!view.SignVisible||actions.Last()!=("return",1))return 14;
        view.Apply(null);
        if(view.SignVisible||!changes.SequenceEqual(new[]{true,false}))return 15;

        view.Apply(new(2,7,VisitPhase.Hosting));
        if(view.SignVisible||!view.VisitorVisible||changes.Count!=2)return 16;
        var start=view.VisitorX;
        if(view.ApplyPose(6,1,900,"walk")||view.VisitorX!=start||!view.ApplyPose(7,2,1000,"wave"))return 17;
        if(view.VisitorX!=-12000+640-157||view.ApplyPose(7,1,100,"walk")||view.ApplyPose(7,3,1001,"walk"))return 18;
        view.DismissButton!.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if(!view.VisitorVisible||actions.Last()!=("dismiss",2))return 19;
        view.Apply(null);
        if(view.VisitorVisible||view.SignVisible||view.ApplyPose(7,4,100,"idle"))return 20;
        return 0;
    }
}
