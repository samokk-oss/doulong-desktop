using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class ManualScreenEnvelope
{
    internal const int MaxEdge=1600, MaxBytes=12*1024*1024;
    internal static readonly TimeSpan Retention=TimeSpan.FromMinutes(4);
    internal static string Marker(Guid id)=>"@doulong/snapshot/v2:"+id.ToString("N");

    internal static bool Stage(string folder,Guid id,DateTimeOffset now,BitmapSource image,string question)
    {
        if(id==Guid.Empty||question.Length>800||image.PixelWidth is <1 or >MaxEdge||image.PixelHeight is <1 or >MaxEdge)return false;
        string key=id.ToString("N");
        string png=Path.Combine(folder,key+".png"),meta=Path.Combine(folder,key+".json");
        string? tempPng=null,tempMeta=null,ours=null;
        try{
            var dir=Directory.CreateDirectory(folder);
            if(!Ordinary(dir)||dir.Parent is not DirectoryInfo parent||!Ordinary(parent)||
               parent.Parent is not DirectoryInfo app||!Ordinary(app))return false;
            Cleanup(folder,now);
            if(Directory.EnumerateFiles(folder,"*.json",SearchOption.TopDirectoryOnly).Take(8).Count()>=8)return false;
            if(File.Exists(png)||File.Exists(meta))return false;
            using var buffer=new MemoryStream();
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(image,null,null,null));encoder.Save(buffer);
            if(buffer.Length is <45 or >MaxBytes||!buffer.TryGetBuffer(out var raw))return false;
            var bytes=raw.AsSpan(0,(int)buffer.Length);
            var sha256=Convert.ToHexStringLower(SHA256.HashData(bytes));
            using(var f=new FileStream(png+".tmp",FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                tempPng=png+".tmp";f.Write(bytes);f.Flush(true);
            }
            using(var f=new FileStream(meta+".tmp",FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                tempMeta=meta+".tmp";
                JsonSerializer.Serialize(f,new{id,requestedUtc=now,question,captureKind="region",width=image.PixelWidth,height=image.PixelHeight,sha256});
                f.Flush(true);
            }
            File.Move(tempPng,png,false);tempPng=null;ours=png;
            File.Move(tempMeta,meta,false);tempMeta=null;ours=null;
            return true;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or InvalidOperationException or NotSupportedException or ArgumentException){return false;}
        finally{Delete(tempPng);Delete(tempMeta);Delete(ours);}
    }

    private static bool Ordinary(FileSystemInfo f)=>f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0;
    private static void Delete(string? path){
        try{if(path is not null&&Ordinary(new FileInfo(path)))File.Delete(path);}
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
    internal static void Remove(string folder,Guid id){
        try {
            var directory=new DirectoryInfo(folder);
            if(!Ordinary(directory)||directory.Parent is not DirectoryInfo parent||!Ordinary(parent))return;
            var key=id.ToString("N");Delete(Path.Combine(folder,key+".json"));Delete(Path.Combine(folder,key+".png"));
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }

    internal static void Cleanup(string folder,DateTimeOffset now){
        try{
            var dir=new DirectoryInfo(folder);
            if(!Ordinary(dir)||dir.Parent is not DirectoryInfo parent||!Ordinary(parent))return;
            foreach(var f in dir.EnumerateFiles("*",SearchOption.TopDirectoryOnly)){
                var parts=f.Name.Split('.');
                if(parts.Length is <2 or >3||!Guid.TryParseExact(parts[0],"N",out _)||
                    parts[1] is not ("json" or "png")||(parts.Length==3&&parts[2]!="tmp")||
                    now.UtcDateTime-f.LastWriteTimeUtc<Retention||!Ordinary(f))continue;
                Delete(f.FullName);
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
    }
}

internal sealed partial class PetWindow
{
    private static string ManualScreenFolder=>Path.Combine(ChatterPath,"SnapshotOutbox");
    private static void CleanManualScreens()=>ManualScreenEnvelope.Cleanup(ManualScreenFolder,DateTimeOffset.UtcNow);
    private bool ManualScreenPaired=>!string.IsNullOrWhiteSpace(_chatAccess)&&_syncToggle?.IsChecked==true&&!File.Exists(SyncPausePath);
    private enum ManualScreenResult { Rejected, Accepted, Unknown }

    private static bool TryReadRegionReply(JsonElement data,Guid id,out string reply)
    {
        reply="";
        if(data.ValueKind!=JsonValueKind.Object||!data.TryGetProperty("id",out var proof)||proof.ValueKind!=JsonValueKind.String||
            !proof.TryGetGuid(out var match)||match!=id||!data.TryGetProperty("state",out var state)||state.ValueKind!=JsonValueKind.String||
            !state.ValueEquals("replied")||!data.TryGetProperty("room_verified",out var ready)||ready.ValueKind!=JsonValueKind.True||
            !data.TryGetProperty("reply",out var payload)||payload.ValueKind!=JsonValueKind.String)return false;
        reply=payload.GetString()??"";
        return !string.IsNullOrWhiteSpace(reply);
    }

    private async Task WatchManualScreenReceipt(Guid id,int thinking)
    {
        using var limit=new CancellationTokenSource(TimeSpan.FromMinutes(4));
        var ct=limit.Token;
        long started=Environment.TickCount64;int delay=1300;
        string? received=null;
        try{
            while(!ct.IsCancellationRequested&&ManualScreenPaired&&!Dispatcher.HasShutdownStarted){
                await Task.Delay(delay,ct);
                if(!ManualScreenPaired||Dispatcher.HasShutdownStarted)return;
                delay=ReplyTiming.ReceiptDelay(Environment.TickCount64-started);
                try{
                    using var request=PetChatRequest(HttpMethod.Get,"desktop/v1/messages/"+id.ToString("D"));
                    using var response=await ChatHttp.SendAsync(request,ct);
                    if(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized or HttpStatusCode.Gone)return;
                    if(!response.IsSuccessStatusCode)continue;
                    using var document=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                    if(!TryReadRegionReply(document.RootElement,id,out var words))continue;
                    received=words;
                    ManualScreenEnvelope.Remove(ManualScreenFolder,id);
                    return;
                }catch(Exception e) when(!ct.IsCancellationRequested&&e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException or JsonException){}
            }
        }catch(OperationCanceledException) when(ct.IsCancellationRequested){}
        finally{
            if(!Dispatcher.HasShutdownStarted){
                EndReplyThinking(thinking);
                if(received is not null&&ManualScreenPaired)ShowChatBubble(received);
            }
        }
    }

    internal static int CheckRegionThinking()
    {
        var id=new Guid("f92aa4ac-7532-4332-a5ce-5584db253a07");
        static JsonDocument Receipt(Guid id,string state,bool verified,string reply)=>JsonDocument.Parse(
            JsonSerializer.Serialize(new{id,state,room_verified=verified,reply}));
        using var genuine=Receipt(id,"replied",true,"收到框选截图");
        using var pending=Receipt(id,"accepted",true,"");
        using var unverified=Receipt(id,"replied",false,"不能显示");
        if(!TryReadRegionReply(genuine.RootElement,id,out var result)||result!="收到框选截图"||
            TryReadRegionReply(genuine.RootElement,Guid.NewGuid(),out _)||TryReadRegionReply(pending.RootElement,id,out _)||
            TryReadRegionReply(unverified.RootElement,id,out _))return 171;
        using var empty=Receipt(id,"replied",true," ");
        if(TryReadRegionReply(empty.RootElement,id,out _))return 172;
        _=new System.Windows.Application{ShutdownMode=System.Windows.ShutdownMode.OnExplicitShutdown};
        var pet=new PetWindow{Opacity=0};
        _=new System.Windows.Interop.WindowInteropHelper(pet).EnsureHandle();
        try{
            var text=pet.BeginReplyThinking();var photo=pet.BeginReplyThinking();
            if(text==0||photo==text||pet._thinkingCloud?.IsVisible!=true)return 173;
            pet.EndReplyThinking(photo);
            if(pet._thinkingToken==0||pet._thinkingCloud?.IsVisible!=true)return 174;
            pet.EndReplyThinking(text);
            if(pet._thinkingToken!=0||pet._thinkingCloud is not null)return 175;
            var single=pet.BeginReplyThinking();
            if(single==0||!pet.UpdateThinkingPose(Environment.TickCount64)||pet._state!="think")return 176;
            pet.EndReplyThinking(single);
            return pet._state=="idle"&&pet._thinkingCloud is null?0:177;
        }catch(Exception error){File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"region-think-smoke.log"),error.ToString());return 178;}finally{pet.Close();}
    }
    private async Task<ManualScreenResult> QueueManualScreenAsync(BitmapSource image,string question)
    {
        if(!ManualScreenPaired)return ManualScreenResult.Rejected;
        Guid id=Guid.NewGuid();
        if(!await Task.Run(()=>ManualScreenEnvelope.Stage(ManualScreenFolder,id,DateTimeOffset.UtcNow,image,question)))
            return ManualScreenResult.Rejected;
        if(!ManualScreenPaired){
            ManualScreenEnvelope.Remove(ManualScreenFolder,id);
            return ManualScreenResult.Rejected;
        }
        bool keep=false;
        int thinking=BeginReplyThinking();
        try{
            using var response=await ChatSubmit(_chatAccess!,id,ManualScreenEnvelope.Marker(id),CancellationToken.None);
            if(response.IsSuccessStatusCode){keep=true;_=WatchManualScreenReceipt(id,thinking);return ManualScreenResult.Accepted;}
            if((int)response.StatusCode is 400 or 401 or 403 or 413 or 423 or 429)return ManualScreenResult.Rejected;
            keep=true;_=WatchManualScreenReceipt(id,thinking);return ManualScreenResult.Unknown;
        }catch(Exception e) when(e is HttpRequestException or OperationCanceledException){
            keep=true;_=WatchManualScreenReceipt(id,thinking);return ManualScreenResult.Unknown;
        }finally{if(!keep){EndReplyThinking(thinking);ManualScreenEnvelope.Remove(ManualScreenFolder,id);}}
    }
}
