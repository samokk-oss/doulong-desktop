using System.Windows;
namespace Doulong.FriendVisit;
internal static class Program
{
    [STAThread] private static int Main(string[] args)
    {
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        if(args.Length==1&&args[0]=="--direct-test"){
            app.Dispatcher.InvokeAsync(async()=>{
                try{await DirectTest.Run();app.Shutdown(0);}
                catch(Exception e){System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory,"visit-direct-test-error.txt"),e.ToString());app.Shutdown(42);}
            });
            return app.Run();
        }
        if(args.Length!=0)return 2;
        using var direct=new DirectWindow(app);direct.Show();return app.Run();
    }
}