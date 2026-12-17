using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class PetWindow
{
    private bool _pondAway,_pondVisitPending;
    private bool PondAway=>_pondAway;
    private bool ActivityAway=>FarmAway||PondAway;
    private int _pondScenePlot=-1;
    private string _pondSceneOperation="";
    private long _pondSceneAt,_pondBackAt,_pondReelPoseAt;
    private PondCast? _pondAutoLine;
    private long _nextGameOuting=Environment.TickCount64+Random.Shared.Next(55000,90001);
    private MenuItem? _pondAuto;
    private Frame? _pondSign;
    private readonly CancellationTokenSource _pondLife=new();
    private static string PondAutoOff=>Path.Combine(BookFolder,"auto-pond.off");
    private static string PondOutbox=>Path.Combine(ChatterPath,"PondOutbox");

    private void ConfigurePondMenu(MenuItem game)
    {
        var open=new MenuItem{Header="鱼塘…"};
        open.Click+=(_,_)=>OpenDoulongPond();
        game.Items.Add(open);
        _pondAuto=new MenuItem{Header="豆龙自动钓鱼",IsCheckable=true,IsChecked=!File.Exists(PondAutoOff),
            IsEnabled=!string.IsNullOrWhiteSpace(_chatAccess)};
        _pondAuto.Click+=(_,_)=>{
            try{
                if(_pondAuto.IsChecked){File.Delete(PondAutoOff);}
                else{
                    Directory.CreateDirectory(BookFolder);
                    File.WriteAllText(PondAutoOff,"off");
                    ReturnFromPond(Environment.TickCount64);
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                _pondAuto.IsChecked=!File.Exists(PondAutoOff);
                AppendPersistentBubble("自动钓鱼设置没有保存。");
            }
        };
        game.Items.Add(_pondAuto);
        Closed+=(_,_)=>_pondLife.Cancel();
    }

    private bool PondBridgeOn=>_pondAuto?.IsChecked==true&&!File.Exists(PondAutoOff)&&
        _syncToggle?.IsChecked==true&&!File.Exists(SyncPausePath)&&!string.IsNullOrWhiteSpace(_chatAccess);

    internal static bool PondHours(TimeSpan local)=>local>=TimeSpan.FromHours(8)&&local<TimeSpan.FromHours(22.5);
    private bool PondBusy()=>BowlEatingActive||ActivityAway||_farmVisitPending||NestActive||_dragging||_play!=Game.None||_menu.IsOpen||
        _submitGate.IsBusy||_thinkingToken!=0||_state=="dizzy"||_chatterRun is not null||_chatPanel?.IsVisible==true||
        _sizeDialog?.IsVisible==true||_chanceDialog?.IsVisible==true||_notebook?.IsVisible==true||
        _manualScreenPanel?.IsVisible==true;

    private enum GameOuting{None,Farm,Pond}
    private static GameOuting PickGameOuting(bool farm,bool pond,bool coin)=>(farm,pond) switch{
        (true,true)=>coin?GameOuting.Farm:GameOuting.Pond,(true,false)=>GameOuting.Farm,
        (false,true)=>GameOuting.Pond,_=>GameOuting.None
    };

    private bool TryRandomGameOuting(bool asChatter=false)
    {
        long now=Environment.TickCount64;
        if(now<_nextGameOuting||!CanDoAutomaticGame()||!PondHours(DateTime.Now.TimeOfDay)||
            _farmVisitPending||_pondVisitPending||PondBusy()||FarmBusy(false))return false;
        var wall=DateTimeOffset.Now;
        var pick=PickGameOuting(FarmBridgeOn&&FarmCore().Allowed(wall).Length>0,
            PondBridgeOn&&PondCore().Allowed(wall).Any(a=>a.Operation=="reel"||PondCore().Coins>=7),
            Random.Shared.Next(2)==0);
        if(pick==GameOuting.None){_nextGameOuting=now+15000;return false;}
        _nextGameOuting=now+Random.Shared.Next(90000,150001);
        if(pick==GameOuting.Farm)AskFarmAgent(false,asChatter);
        else AskPondAgent();
        return true;
    }

    internal static int CheckPondSchedule()
    {
        if(PickGameOuting(true,true,true)!=GameOuting.Farm||PickGameOuting(true,true,false)!=GameOuting.Pond||
            PickGameOuting(false,true,true)!=GameOuting.Pond||PickGameOuting(true,false,false)!=GameOuting.Farm||
            PickGameOuting(false,false,true)!=GameOuting.None)return 201;
        if(PondHours(TimeSpan.FromHours(7.99))||!PondHours(TimeSpan.FromHours(8))||
            !PondHours(TimeSpan.FromHours(22.49))||PondHours(TimeSpan.FromHours(22.5)))return 202;
        return CheckInstantPondAndFarm();
    }

    internal static bool TryReadPondPlan(JsonElement cmd,Guid id,JsonElement actions,out string operation,out int plot,out string fish)
    {
        operation=fish="";plot=-1;
        if(cmd.ValueKind!=JsonValueKind.Object||cmd.EnumerateObject().Count()!=4||
            !cmd.TryGetProperty("id",out var token)||token.ValueKind!=JsonValueKind.String||
            !token.TryGetGuid(out var proof)||proof!=id||!cmd.TryGetProperty("operation",out var op)||op.ValueKind!=JsonValueKind.String||
            !cmd.TryGetProperty("plot",out var place)||place.ValueKind!=JsonValueKind.Number||!place.TryGetInt32(out var i)||i is <0 or >3||
            !cmd.TryGetProperty("fish",out var choice)||choice.ValueKind!=JsonValueKind.String||
            op.GetString() is not ("cast" or "reel")||choice.GetString() is not ("goldfish" or "koi" or "bluefish" or "moonkoi")||
            (op.GetString()=="cast"&&choice.GetString()=="moonkoi"))return false;
        var selectedOp=op.GetString()!;var selectedFish=choice.GetString()!;
        if(actions.ValueKind!=JsonValueKind.Array||!actions.EnumerateArray().Any(a=>
            a.GetProperty("operation").GetString()==selectedOp&&a.GetProperty("plot").GetInt32()==i&&
            a.GetProperty("fish").GetString()==selectedFish))return false;
        (operation,plot,fish)=(selectedOp,i,selectedFish);
        return true;
    }

    private async void AskPondAgent()
    {
        if(!CanDoAutomaticGame()||_pondVisitPending||!PondHours(DateTime.Now.TimeOfDay)||!PondBridgeOn||PondBusy())return;
        string? snapshot=null,plan=null;
        try{
            var state=JsonSerializer.SerializeToElement(GetDoulongPondPlan());
            if(!state.TryGetProperty("ready",out var ready)||ready.ValueKind!=JsonValueKind.True||
                !state.TryGetProperty("actions",out var actions)||actions.ValueKind!=JsonValueKind.Array||
                actions.GetArrayLength() is <1 or >16){
                return;
            }
            _pondVisitPending=true;
            var date=DateTimeOffset.UtcNow;
            var dir=Directory.CreateDirectory(PondOutbox);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0||dir.Parent is null||
                (dir.Parent.Attributes&FileAttributes.ReparsePoint)!=0)return;
            CleanupOldFarmOutbox(dir,date.UtcDateTime);
            var id=Guid.NewGuid();string key=id.ToString("N");
            string proposed=Path.Combine(dir.FullName,key+".json");
            using(var f=new FileStream(proposed,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                snapshot=proposed;
                JsonSerializer.Serialize(f,new{id,requestedUtc=date,pond=state});f.Flush(true);
            }
            plan=Path.Combine(dir.FullName,key+".plan");
            using var wait=CancellationTokenSource.CreateLinkedTokenSource(_pondLife.Token);
            wait.CancelAfter(TimeSpan.FromSeconds(145));
            using var sent=await ChatSubmit(_chatAccess!,id,"@doulong/pond/v1:"+key,wait.Token);
            if(!sent.IsSuccessStatusCode)return;
            while(PondBridgeOn&&PondHours(DateTime.Now.TimeOfDay)){
                await Task.Delay(1000,wait.Token);
                if(!CanDoAutomaticGame()||!PondBridgeOn||!PondHours(DateTime.Now.TimeOfDay))return;
                var f=new FileInfo(plan);
                if(!f.Exists)continue;
                if(f.Length is <20 or >512||(f.Attributes&FileAttributes.ReparsePoint)!=0||
                    f.LastWriteTimeUtc<date.UtcDateTime.AddSeconds(-4))return;
                using var parsed=JsonDocument.Parse(File.ReadAllText(plan));
                if(!TryReadPondPlan(parsed.RootElement,id,actions,out var op,out var plot,out var fish)||PondBusy())return;
                if(op=="cast"&&ApplyDoulongPondPlan(op,plot,fish,out _,3900)){
                    _pondScenePlot=plot;_pondSceneOperation=op;_pondSceneAt=Environment.TickCount64;_pondReelPoseAt=0;
                    _pondAutoLine=PondCore().ActiveLine;
                    SpendChoreNeeds();
                    DepartForPond(_pondSceneAt,op);
                }else if(op=="reel"&&PondCore().ActiveLine is PondCast line){
                    _pondScenePlot=plot;_pondSceneOperation=op;_pondSceneAt=Environment.TickCount64;_pondReelPoseAt=0;
                    _pondAutoLine=line;
                    SpendChoreNeeds();
                    DepartForPond(_pondSceneAt,op);
                }
                return;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or
            OperationCanceledException or System.Net.Http.HttpRequestException){}
        finally{
            DeleteFarmHandoff(snapshot);DeleteFarmHandoff(plan);
            _pondVisitPending=false;
        }
    }

    private void DepartForPond(long now,string operation)
    {
        EndRoam(now);
        _pondAway=true;
        _pondBackAt=now+13500; // Failsafe only; a single reel normally ends this visit earlier.
        _pondSign=ComposeFarmSign(operation,pond:true);
        SetRenderedFrame(_pondSign.Value);
        AutomationProperties.SetName(_pet,"豆龙去了鱼塘");
        if(_farmComeBack is not null)_farmComeBack.IsEnabled=true;
        QueueBubblePosition();
    }

    private void ReturnFromPond(long now)
    {
        if(!_pondAway)return;
        EndFarmSignPress(false);
        _pondAway=false;_pondAutoLine=null;_pondReelPoseAt=0;_pondSign=null;_pondScenePlot=-1;_pondSceneOperation="";
        if(_farmComeBack is not null)_farmComeBack.IsEnabled=false;
        AutomationProperties.SetName(_pet,"豆龙");SetState("idle",now);
        _nextRoam=now+10000;
        QueueBubblePosition();
    }

    private bool UpdatePondPresence(long now)
    {
        if(!_pondAway)return false;
        if(_pondAutoLine is PondCast paid&&now>=_pondSceneAt+2300){
            var wall=DateTimeOffset.Now;
            if(PondCore().ActiveLine!=paid){_pondAutoLine=null;_pondBackAt=now+2400;}
            else if(wall>=DoulongPondCore.HookReady(paid)){
                _pondAutoLine=null; // One try only, even if the inventory was filled meanwhile.
                _pondReelPoseAt=now;
                if(PondBridgeOn)ApplyDoulongPondPlan("reel",0,paid.Fish,out _);
                _pondBackAt=now+4750;
            }
        }
        if(now>=_pondBackAt&&!_signPress){ReturnFromPond(now);return false;}
        if(_pondSign is Frame sign&&(_renderedFrame is not Frame shown||!ReferenceEquals(shown.Bitmap,sign.Bitmap)))SetRenderedFrame(sign);
        if(now>=_nextAnchorCheck){_nextAnchorCheck=now+800;ClampToScreen();}
        return true;
    }
}
