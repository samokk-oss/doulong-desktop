using System.Windows;
using System.Windows.Controls;

namespace Doulong.FriendVisit;

internal static class Program
{
    [STAThread] private static int Main(string[] args)
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Length==1&&args[0]=="--self-test")return Verify();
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
