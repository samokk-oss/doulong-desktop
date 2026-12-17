using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Doulong;
internal sealed partial class PetWindow {
    private readonly DispatcherTimer _chatterClock=new(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(ChatterPolicy.PeriodSeconds)};
    private MenuItem? _chatterToggle;
    private Window? _chanceDialog;
    private CancellationTokenSource? _chatterRun;
    private static string ChatterPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","ChatPair");
    private static string ChatterMasterFlag=>Path.Combine(ChatterPath,"proactive-app-category.enabled");
    internal bool StartWithManualGlance { get; init; }
    private bool ScreenRouteOn()=>!NestActive&&_chatterToggle?.IsChecked==true&&_syncToggle?.IsChecked==true&&ScreenConsent();
    private void ConfigureChatter(){
        bool paired=!string.IsNullOrWhiteSpace(_chatAccess);
        var toggle=new MenuItem {Header="主动搭话",IsCheckable=true,IsEnabled=paired,IsChecked=paired&&File.Exists(ChatterMasterFlag),
            ToolTip="开启后按设置的概率，每分钟判定一次。触发时看一眼当前屏幕。"};
        _chatterToggle=toggle;_menu.Items.Add(toggle);ConfigureChatterChance();
        toggle.Click+=(_,_)=>{
            try{
                if(toggle.IsChecked){Directory.CreateDirectory(ChatterPath);File.WriteAllText(ChatterMasterFlag,"v1");}
                else if(File.Exists(ChatterMasterFlag))File.Delete(ChatterMasterFlag);
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){toggle.IsChecked=false;}
            if(toggle.IsChecked)_chatterClock.Start();else{_chatterClock.Stop();_chatterRun?.Cancel();CloseInterestLens();}
        };
        _chatterClock.Tick+=async (_,_)=>await CheckForChatter(false);
        ContentRendered+=async (_,_)=>{if(toggle.IsChecked)_chatterClock.Start();if(StartWithManualGlance)await CheckForChatter(true);};
        Closed+=(_,_)=>{_chatterClock.Stop();_chatterRun?.Cancel();CloseInterestLens();};
    }
    private async Task CheckForChatter(bool manual){
        if(_chatterToggle?.IsChecked!=true||_syncToggle?.IsChecked!=true||_chatterRun is not null||_dragging||_menu.IsOpen||_sizeDialog?.IsVisible==true||
            _chanceDialog?.IsVisible==true||_chatPanel?.IsVisible==true||_thinkingToken!=0||NestActive||_yarnInvite.Active||BowlEatingActive||ActivityAway||_play!=Game.None||_state=="dizzy")return;
        if(!manual&&ChatterPolicy.Draw(DateTimeOffset.Now,"screen",_chatterChance,Random.Shared.Next(100)) is null)return;
        if(!manual&&Random.Shared.Next(4)==0&&TryRandomGameOuting(asChatter:true))return;
        if(!ScreenRouteOn())return;
        var hwnd=ChatterForeground();
        if(!TryScreenTarget(hwnd,out var target))return;
        using var run=new CancellationTokenSource(TimeSpan.FromSeconds(108));_chatterRun=run;
        Guid id=Guid.NewGuid();string? png=null;
        try{
            png=await CaptureOneMonitor(hwnd,target,id,run.Token);
            if(png is null||!ScreenRouteOn()||run.IsCancellationRequested||!SameScreenTarget(hwnd,target))return;
            using var sent=await ChatSubmit(_chatAccess!,id,"@doulong/glance/v1:screen:"+id.ToString("N"),run.Token);
            if(!sent.IsSuccessStatusCode)return;
            while(ScreenRouteOn()){
                using var req=PetChatRequest(HttpMethod.Get,"desktop/v1/messages/"+id.ToString("D"));
                using var received=await ChatHttp.SendAsync(req,run.Token);
                if(received.StatusCode is HttpStatusCode.Gone or HttpStatusCode.Forbidden)return;
                if(received.IsSuccessStatusCode){
                    using var json=JsonDocument.Parse(await received.Content.ReadAsStringAsync(run.Token));
                    var body=json.RootElement;
                    if(body.TryGetProperty("id",out var proof)&&proof.ValueKind==JsonValueKind.String&&proof.TryGetGuid(out var found)&&found==id&&
                       body.TryGetProperty("state",out var state)&&state.ValueEquals("replied")&&body.TryGetProperty("room_verified",out var verified)&&verified.ValueKind==JsonValueKind.True&&
                       body.TryGetProperty("reply",out var reply)&&reply.ValueKind==JsonValueKind.String&&reply.GetString() is {Length:>0 and <=240} words){
                        if(ScreenRouteOn()){
                            MaybeShowLens(id,hwnd,target);
                            AppendPersistentBubble(words);
                        }
                        return;
                    }
                }
                await Task.Delay(1700,run.Token);
            }
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException or JsonException){}
        finally{
            EraseGlance(png);EraseGlance(LensPath(id));
            if(ReferenceEquals(_chatterRun,run))_chatterRun=null;
        }
    }
    [DllImport("user32.dll",EntryPoint="GetForegroundWindow")] private static extern IntPtr ChatterForeground();
    [DllImport("user32.dll",EntryPoint="GetWindowThreadProcessId")] private static extern uint ChatterProcess(IntPtr hwnd,out uint process);
}
