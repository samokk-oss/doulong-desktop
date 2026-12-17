using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Doulong;
internal sealed partial class PetWindow {
    internal bool StartFarmProbe {get;init;}
    private bool _farmAway;
    private int _farmScenePlot=-1,_farmSceneFromPlot=-1,_farmSceneTravelMs=2600;
    private long _farmSceneAppliedAt=-1;
    private int _farmStepsApplied;
    private bool _farmVisitManual,_farmVisitAsChatter;
    private Guid _farmBatchId;
    private string? _farmBatchDirectory,_farmBatchLine;
    private readonly Queue<FarmVisitStep> _farmSteps=new();
    private FarmVisitStep? _farmCurrentStep;
    private readonly record struct FarmVisitStep(string Operation,int Plot,string Crop);
    private long _farmSceneAt;
    private string _farmSceneOperation="";
    private bool FarmAway=>_farmAway;
    private long _farmBackAt;
    private readonly HashSet<(string Operation,int Plot)> _farmAttempted=new();
    private MenuItem? _farmAuto,_farmComeBack,_farmPlayMenu;
    private bool _farmVisitPending,_farmPlayWasEnabled;
    private Frame? _farmSign;
    private readonly CancellationTokenSource _farmLife=new();
    private static string FarmAutoOff=>Path.Combine(BookFolder,"auto-farm.off");
    private static string FarmOutbox=>Path.Combine(ChatterPath,"FarmOutbox");
    private readonly DispatcherTimer _farmClock=new(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(4)};
    private bool FarmBridgeOn=>_farmAuto?.IsChecked==true&&!File.Exists(FarmAutoOff)&&
        _syncToggle?.IsChecked==true&&!File.Exists(SyncPausePath)&&!string.IsNullOrWhiteSpace(_chatAccess);

    private void AddFarmChips(MenuItem entry,MenuItem? play){
        _farmPlayMenu=play;
        var open=new MenuItem{Header="农场…"};
        open.Click+=(_,_)=>OpenDoulongFarm();
        entry.Items.Add(open);
        _farmComeBack=new MenuItem{Header="叫豆龙回桌面",IsEnabled=false};
        _farmComeBack.Click+=(_,_)=>{var now=Environment.TickCount64;ReturnFromFarm(now);ReturnFromPond(now);};
        entry.Items.Add(_farmComeBack);
        _farmAuto=new MenuItem{Header="豆龙照料农场",IsCheckable=true,IsChecked=!File.Exists(FarmAutoOff),IsEnabled=!string.IsNullOrWhiteSpace(_chatAccess)};
        _farmAuto.Click+=(_,_)=>{
            try{
                if(_farmAuto.IsChecked){File.Delete(FarmAutoOff);}
                else{Directory.CreateDirectory(BookFolder);File.WriteAllText(FarmAutoOff,"off");ReturnFromFarm(Environment.TickCount64);}
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException){
                _farmAuto.IsChecked=!File.Exists(FarmAutoOff);
                AppendPersistentBubble("农场照料设置没保存成功。");
            }
        };
        entry.Items.Add(_farmAuto);
        _farmClock.Tick+=(_,_)=>TryRandomGameOuting();
        ContentRendered+=(_,_)=>{
            _farmClock.Start();
            if(StartFarmProbe){
                var start=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(3)};
                long deadline=Environment.TickCount64+90000;
                start.Tick+=(_,_)=>{
                    if(Environment.TickCount64>=deadline||!FarmBridgeOn){start.Stop();return;}
                    if(FarmBusy(true))return;
                    start.Stop();AskFarmAgent(true);
                };start.Start();
            }
        };
        Closed+=(_,_)=>{_farmClock.Stop();_farmLife.Cancel();};
    }

    private bool FarmBusy(bool manual)=>BowlEatingActive||ActivityAway||_pondVisitPending||_farmVisitPending||NestActive||_dragging||_play!=Game.None||_menu.IsOpen||
        _thinkingToken!=0||_state=="dizzy"||_chatterRun is not null||_chatPanel?.IsVisible==true||
        _sizeDialog?.IsVisible==true||_chanceDialog?.IsVisible==true||(!manual&&_notebook?.IsVisible==true);

    private async void AskFarmAgent(bool manual,bool asChatter=false)
    {
        if(NestActive||(!manual&&!CanDoAutomaticGame()))return;
        if(!FarmBridgeOn){
            if(manual)AppendPersistentBubble("先打开「让豆龙照料」和对话同步，我才能从这里接到农活。");
            return;
        }
        if(!manual){
            var clock=DateTime.Now.TimeOfDay;
            if(!PondHours(clock))return;
        }
        if(FarmBusy(manual))return;
        var state=JsonSerializer.SerializeToElement(GetDoulongFarmPlan());
        if(!state.TryGetProperty("actions",out var actions)||actions.ValueKind!=JsonValueKind.Array||actions.GetArrayLength() is <1 or >20){
            if(manual)AppendPersistentBubble("田里现在没有要做的活，等作物再长一会儿。");
            return;
        }
        _farmVisitPending=true;
        string? snapshot=null,plan=null;
        try{
            var date=DateTimeOffset.UtcNow;
            var dir=Directory.CreateDirectory(FarmOutbox);
            if((dir.Attributes&FileAttributes.ReparsePoint)!=0||dir.Parent is null||
                 (dir.Parent.Attributes&FileAttributes.ReparsePoint)!=0)return;
            CleanupOldFarmOutbox(dir,date.UtcDateTime);
            var id=Guid.NewGuid();
            var key=id.ToString("N");
            string proposed=Path.Combine(dir.FullName,key+".json");
            plan=Path.Combine(dir.FullName,key+".plan");
            using(var f=new FileStream(proposed,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                snapshot=proposed;
                JsonSerializer.Serialize(f,new {id,requestedUtc=date,origin=asChatter?"chatter":"farm",farm=state});f.Flush(true);
            }
            using var wait=CancellationTokenSource.CreateLinkedTokenSource(_farmLife.Token);
            wait.CancelAfter(TimeSpan.FromSeconds(145));
            using var sent=await ChatSubmit(_chatAccess!,id,"@doulong/farm/v1:"+key,wait.Token);
            if(!sent.IsSuccessStatusCode){
                if(manual)AppendPersistentBubble("这次没收到下地指令，你还是可以自己进农场。");
                return;
            }
            while(FarmBridgeOn&&(!asChatter||_chatterToggle?.IsChecked==true)){
                await Task.Delay(1000,wait.Token);
                if(!FarmBridgeOn||(asChatter&&_chatterToggle?.IsChecked!=true))break;
                var f=new FileInfo(plan);
                if(!f.Exists)continue;
                if(f.Length is <20 or >1024||(f.Attributes&FileAttributes.ReparsePoint)!=0||
                    f.LastWriteTimeUtc<date.UtcDateTime.AddSeconds(-4))return;
                using var parsed=JsonDocument.Parse(File.ReadAllText(plan));
                var cmd=parsed.RootElement;
                if(!ReadFarmVisit(cmd,id,actions,out var steps))return;
                if((!manual&&!CanDoAutomaticGame())||BowlEatingActive||!FarmBridgeOn||PondAway||_pondVisitPending||
                    NestActive||_play!=Game.None||_dragging||_thinkingToken!=0||_chatPanel?.IsVisible==true)return;
                string? words=asChatter&&cmd.TryGetProperty("line",out var line)&&line.ValueKind==JsonValueKind.String&&
                    line.GetString() is {Length:>0 and <=96} clean?clean:null;
                BeginFarmVisit(steps,manual,asChatter,dir.FullName,id,words,Environment.TickCount64);
                return;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or
            OperationCanceledException or System.Net.Http.HttpRequestException){
            if(manual&&!_farmLife.IsCancellationRequested&&FarmBridgeOn)
                AppendPersistentBubble("这次没收到下地指令；你仍可以进农场。");
        }finally{
            DeleteFarmHandoff(snapshot);DeleteFarmHandoff(plan);
            _farmVisitPending=false;
        }
    }

    private static bool ReadFarmVisit(JsonElement doc,Guid id,JsonElement offers,out FarmVisitStep[] steps){
        steps=Array.Empty<FarmVisitStep>();
        if(doc.ValueKind!=JsonValueKind.Object||!doc.TryGetProperty("id",out var key)||key.ValueKind!=JsonValueKind.String||
            !key.TryGetGuid(out var proof)||proof!=id||offers.ValueKind!=JsonValueKind.Array)return false;
        var found=new List<FarmVisitStep>(4);var seen=new HashSet<int>();
        bool ReadStep(JsonElement piece){
            if(piece.ValueKind!=JsonValueKind.Object||
                !piece.TryGetProperty("operation",out var op)||op.ValueKind!=JsonValueKind.String||
                op.GetString() is not ("plant" or "water" or "harvest")||
                !piece.TryGetProperty("plot",out var target)||target.ValueKind!=JsonValueKind.Number||!target.TryGetInt32(out int i)||i is <0 or >4||
                !piece.TryGetProperty("crop",out var kind)||kind.ValueKind!=JsonValueKind.String||
                kind.GetString() is not {Length:>0 and <20} crop||!seen.Add(i))return false;
            string operation=op.GetString()!;
            if(!offers.EnumerateArray().Any(item=>item.GetProperty("operation").GetString()==operation&&
                item.GetProperty("plot").GetInt32()==i&&item.GetProperty("crop").GetString()==crop))return false;
            found.Add(new(operation,i,crop));return true;
        }
        if(doc.TryGetProperty("steps",out var batch)){
            if(batch.ValueKind!=JsonValueKind.Array||batch.GetArrayLength() is <1 or >5||
                doc.TryGetProperty("operation",out _)||doc.TryGetProperty("plot",out _)||doc.TryGetProperty("crop",out _))return false;
            foreach(var piece in batch.EnumerateArray())if(!ReadStep(piece))return false;
        }else if(!ReadStep(doc))return false;
        steps=found.OrderBy(s=>s.Operation switch{"harvest"=>0,"water"=>1,_=>2}).ToArray();
        return true;
    }
    private void BeginFarmVisit(FarmVisitStep[] steps,bool manual,bool chatter,string dir,Guid id,string? words,long now){
        if(steps.Length==0||FarmAway)return;
        _farmAttempted.Clear();_farmSteps.Clear();foreach(var step in steps)_farmSteps.Enqueue(step);
        _farmVisitManual=manual;_farmVisitAsChatter=chatter;_farmStepsApplied=0;_farmScenePlot=-1;
        _farmBatchId=id;_farmBatchDirectory=dir;_farmBatchLine=words;
        BeginFarmStep(now);
        DepartForFarm(now,_farmSceneOperation);
    }
    internal static FarmAction? NextFarmTask(DoulongFarmCore farm,DateTimeOffset wall,HashSet<(string Operation,int Plot)> attempted){
        return farm.Allowed(wall).Where(a=>!attempted.Contains((a.Operation,a.Plot))&&
            (a.Operation!="plant"||DoulongFarmCore.Crop(a.Crop) is FarmCrop crop&&
                (crop.Seed==0||farm.State.Coins-crop.Seed>=5)))
            .OrderBy(a=>a.Operation switch{"harvest"=>0,"water"=>1,_=>2})
            .ThenBy(a=>farm.State.Plots.Count(p=>p?.Key==a.Crop))
            .ThenBy(a=>a.Plot).FirstOrDefault();
    }
    private void BeginFarmStep(long now,bool finishing=false){
        var wall=DateTimeOffset.Now;
        FarmVisitStep? step=null;
        if(!finishing){
            while(_farmSteps.TryDequeue(out var planned)){
                if(FarmCore().Allowed(wall).Any(a=>a.Operation==planned.Operation&&a.Plot==planned.Plot&&a.Crop==planned.Crop)
                    && !_farmAttempted.Contains((planned.Operation,planned.Plot))){
                    step=planned;break;
                }
            }
            if(step is null&&NextFarmTask(FarmCore(),wall,_farmAttempted) is FarmAction next)
                step=new(next.Operation,next.Plot,next.Crop);
        }
        if(step is not FarmVisitStep chosen){
            _farmCurrentStep=null;_farmBackAt=now+2600;
            if(_farmVisitManual&&_farmStepsApplied==0)AppendPersistentBubble("田里的情况变了，这趟没有重复动手。");
            return;
        }
        _farmAttempted.Add((chosen.Operation,chosen.Plot));
        _farmCurrentStep=chosen;
        _farmSceneFromPlot=_farmScenePlot;_farmScenePlot=chosen.Plot;_farmSceneOperation=chosen.Operation;
        _farmSceneAt=now;_farmSceneAppliedAt=-1;
        _farmSceneTravelMs=_farmSceneFromPlot<0?2600:1750;
        if(FarmAway){
            _farmSign=ComposeFarmSign(chosen.Operation);
            SetRenderedFrame(_farmSign.Value);
        }
    }
    private void AdvanceFarmVisit(long now){
        if(_farmCurrentStep is not FarmVisitStep step)return;
        if(_farmSceneAppliedAt>=0){
            if(now-_farmSceneAppliedAt>=7000)BeginFarmStep(now);
            return;
        }
        if(now-_farmSceneAt<_farmSceneTravelMs)return;
        if(!FarmBridgeOn||(_farmVisitAsChatter&&_chatterToggle?.IsChecked!=true)||(!_farmVisitManual&&!CanDoAutomaticGame())||
            BowlEatingActive||NestActive||_play!=Game.None||_dragging||_thinkingToken!=0||_chatPanel?.IsVisible==true){
            _farmSteps.Clear();BeginFarmStep(now,finishing:true);return;
        }
        if(!ApplyDoulongFarmPlan(step.Operation,step.Plot,step.Crop,out _)){
            BeginFarmStep(now);return;
        }
        _farmSceneAppliedAt=now;SpendChoreNeeds();
        if(++_farmStepsApplied==1&&_farmVisitAsChatter&&_chatterToggle?.IsChecked==true&&
            _farmBatchDirectory is string folder&&_farmBatchLine is string words){
            AppendPersistentBubble(words);
            WriteFarmChatterDone(folder,_farmBatchId,step.Operation,step.Plot);
        }
    }

    private static void WriteFarmChatterDone(string folder,Guid id,string operation,int plot){
        string? tmp=null;
        try{
            var dir=new DirectoryInfo(folder);
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0||dir.Parent is null||
                (dir.Parent.Attributes&FileAttributes.ReparsePoint)!=0)return;
            string key=id.ToString("N");string dest=Path.Combine(folder,key+".done");
            tmp=Path.Combine(folder,key+".done.tmp");
            using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(stream,new{id,operation,plot,applied=true});
                stream.Flush(true);
            }
            File.Move(tmp,dest,false);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        finally{DeleteFarmHandoff(tmp);}
    }
    private static void DeleteFarmHandoff(string? path){
        if(path is null)return;
        try{
            if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0)
                File.Delete(path);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    private static void CleanupOldFarmOutbox(DirectoryInfo dir,DateTime now){
        foreach(var f in dir.EnumerateFiles("*",SearchOption.TopDirectoryOnly)){
            if(f.Extension is not (".json" or ".plan" or ".done")||!Guid.TryParseExact(Path.GetFileNameWithoutExtension(f.Name),"N",out _)||
                (f.Attributes&FileAttributes.ReparsePoint)!=0||now-f.LastWriteTimeUtc<TimeSpan.FromMinutes(8))continue;
            DeleteFarmHandoff(f.FullName);
        }
    }

    private void DepartForFarm(long now,string operation){
        WakeNest(now);EndRoam(now);
        _farmAway=true;
        _farmBackAt=long.MaxValue;
        _farmSign=ComposeFarmSign(operation);
        SetRenderedFrame(_farmSign.Value);
        AutomationProperties.SetName(_pet,"豆龙去了农场");
        if(_farmPlayMenu is not null){_farmPlayWasEnabled=_farmPlayMenu.IsEnabled;_farmPlayMenu.IsEnabled=false;}
        if(_farmComeBack is not null)_farmComeBack.IsEnabled=true;
        QueueBubblePosition();
    }
    private void ReturnFromFarm(long now){
        if(!_farmAway)return;
        EndFarmSignPress(false);_farmAway=false;_farmSign=null;_farmScenePlot=-1;_farmSceneFromPlot=-1;_farmSceneOperation="";_farmSceneAppliedAt=-1;
        _farmSteps.Clear();_farmCurrentStep=null;_farmBatchDirectory=null;_farmBatchLine=null;
        if(_farmPlayMenu is not null)_farmPlayMenu.IsEnabled=_farmPlayWasEnabled;
        if(_farmComeBack is not null)_farmComeBack.IsEnabled=false;
        AutomationProperties.SetName(_pet,"豆龙");SetState("idle",now);
        _nextRoam=now+10000;
        QueueBubblePosition();
    }
    private bool UpdateFarmPresence(long now){
        if(!_farmAway)return false;
        AdvanceFarmVisit(now);
        if(now>=_farmBackAt&&!_signPress){ReturnFromFarm(now);return false;}
        if(_farmSign is Frame sign && (_renderedFrame is not Frame shown || !ReferenceEquals(shown.Bitmap,sign.Bitmap)))SetRenderedFrame(sign);
        if(now>=_nextAnchorCheck){_nextAnchorCheck=now+800;ClampToScreen();}
        return true;
    }
    private bool _signPress,_signDragging;
    private int _signOffset;
    private System.Drawing.Point _signStart;
    private bool HandleFarmSignClick(MouseButtonEventArgs e){
        if(!ActivityAway)return false;
        e.Handled=true;
        if(!TryGetPetRect(out var r)||!_pet.CaptureMouse())return true;
        _signStart=System.Windows.Forms.Cursor.Position;_signOffset=Math.Clamp(_signStart.X-r.Left,0,r.Width-1);
        _signPress=true;_signDragging=false;return true;
    }
    private bool HandleFarmSignMove(System.Windows.Input.MouseEventArgs e){
        if(!ActivityAway)return false;
        if(!_signPress)return true;
        if(e.LeftButton!=MouseButtonState.Pressed){EndFarmSignPress(false);return true;}
        MoveHeldFarmSign(System.Windows.Forms.Cursor.Position);e.Handled=true;return true;
    }
    private bool HandleFarmSignRelease(MouseButtonEventArgs e){
        if(!ActivityAway)return false;
        if(_signPress)MoveHeldFarmSign(System.Windows.Forms.Cursor.Position);
        EndFarmSignPress(true);e.Handled=true;return true;
    }
    private void MoveHeldFarmSign(System.Drawing.Point point){
        if(!_signPress||!TryGetPetRect(out var r))return;
        var threshold=System.Windows.Forms.SystemInformation.DragSize;
        if(!_signDragging&&!NestIsDrag(_signStart,point,threshold.Width/2,threshold.Height/2))return;
        _signDragging=true;
        var screen=System.Windows.Forms.Screen.FromPoint(point);
        if(GetLane(screen,r.Width,r.Height) is not int lane)return;
        var work=AsWorkArea(screen.WorkingArea);
        MoveNative(TaskbarLane.DragX(work,point.X,_signOffset,r.Width),lane);
    }
    private void EndFarmSignPress(bool mayOpen){
        if(!_signPress)return;
        bool moved=_signDragging;
        _signPress=false;_signDragging=false;
        if(_pet.IsMouseCaptured)_pet.ReleaseMouseCapture();
        if(!moved&&mayOpen&&ActivityAway){
            _menu.PlacementTarget=_pet;_menu.Placement=PlacementMode.MousePoint;_menu.IsOpen=true;
        }
    }

    private static Frame ComposeFarmSign(string operation,bool pond=false){
        const int w=420,h=225;
        var art=new DrawingVisual();
        using(var d=art.RenderOpen()){
            var area=new System.Windows.Rect(0,0,w,h);
            BitmapSource? image=null;
            try{
                var source=Path.Combine(AppContext.BaseDirectory,"Art","ui","Doulong-Farm-Wood-Sign-Real.png");
                if(File.Exists(source)){
                    using var src=File.OpenRead(source);
                    image=BitmapDecoder.Create(src,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Frames[0];
                }
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException){}
            if(image is not null)d.DrawImage(image,area);
            else{
                d.DrawRoundedRectangle(Tone(202,137,86),null,new System.Windows.Rect(198,146,24,65),8,8);
                d.DrawRoundedRectangle(Tone(249,209,156),new Pen(Tone(120,73,49),4),new System.Windows.Rect(16,35,388,133),28,28);
            }
            void Label(string value,double size,double y){
                var t=new FormattedText(value,CultureInfo.GetCultureInfo("zh-CN"),FlowDirection.LeftToRight,
                    new Typeface(PetFont,FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),size,Tone(83,41,37),1);
                d.DrawText(t,new Point((w-t.Width)/2d,y));
            }
            Label(pond?"豆龙在鱼塘":"豆龙在农场",37,49);
            Label(pond?(operation=="cast"?"抛竿中":"收线中"):(operation=="plant"?"播种中":operation=="water"?"浇水中":"收成中"),25,96);
        }
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bitmap.Render(art);bitmap.Freeze();
        // The pet uses a portrait frame. Put the wide plaque on that same frame, with
        // the actual opaque tip of its stake at the sprite floor, before uniform display.
        const int portraitWidth=384,portraitHeight=416,floor=405;
        int stake=AlphaBottom(bitmap);
        double scale=Math.Min(380d/w,floor/(double)Math.Max(1,stake));
        var sprite=new DrawingVisual();
        using(var pen=sprite.RenderOpen())
            pen.DrawImage(bitmap,new System.Windows.Rect((portraitWidth-w*scale)/2,floor-stake*scale,w*scale,h*scale));
        var fitted=new RenderTargetBitmap(portraitWidth,portraitHeight,96,96,PixelFormats.Pbgra32);
        fitted.Render(sprite);fitted.Freeze();
        return new Frame(fitted,1000,AlphaBottom(fitted));
    }
}
