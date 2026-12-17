using System;
using System.IO;
using System.Text.Json;
using System.Windows.Threading;

namespace Doulong;
internal sealed partial class PetWindow {
    private int _roomThinkingToken;
    private void ConfigureRoomThinking(){
        var clock=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(500)};
        void Poll(){
            bool active=!ActivityAway&&_syncToggle?.IsChecked==true&&RoomThoughtMarker.AnyActive(
                Path.Combine(ChatterPath,"RoomThinking"),DateTimeOffset.UtcNow);
            if(active && _roomThinkingToken==0)_roomThinkingToken=BeginReplyThinking();
            else if(!active && _roomThinkingToken!=0){var token=_roomThinkingToken;_roomThinkingToken=0;EndReplyThinking(token);}
        }
        clock.Tick+=(_,_)=>Poll();
        ContentRendered+=(_,_)=>{clock.Start();Poll();};
        Closed+=(_,_)=>{clock.Stop();_roomThinkingToken=0;};
    }
}

internal static class RoomThoughtMarker {
    internal static bool AnyActive(string folder,DateTimeOffset now){
        try{
            var dir=new DirectoryInfo(folder);
            if(!dir.Exists||dir.Parent is null||dir.Parent.Parent is null||
                ((dir.Attributes|dir.Parent.Attributes|dir.Parent.Parent.Attributes)&FileAttributes.ReparsePoint)!=0)return false;
            int remaining=64;
            foreach(var file in dir.EnumerateFiles("*.json",SearchOption.TopDirectoryOnly)){
                if(remaining--==0)break;
                var stem=Path.GetFileNameWithoutExtension(file.Name);
                if(file.Extension!=".json"||!Guid.TryParseExact(stem,"N",out var id)||stem!=id.ToString("N")||
                    (file.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0||
                    file.Length is <20 or >256)continue;
                if(Read(file,now))return true;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException){}
        return false;
    }
    private static bool Read(FileInfo file,DateTimeOffset now){
        try{
            var age=now.UtcDateTime-file.LastWriteTimeUtc;
            if(age<TimeSpan.FromSeconds(-15)||age>TimeSpan.FromMinutes(20))return false;
            using var input=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            Span<byte> data=stackalloc byte[257];int length=input.ReadAtLeast(data,257,false);
            if(length is <20 or >256)return false;
            using var json=JsonDocument.Parse(data[..length].ToArray());
            var root=json.RootElement;
            return root.ValueKind==JsonValueKind.Object&&root.TryGetProperty("active",out var active)&&active.ValueKind==JsonValueKind.True&&
                root.TryGetProperty("expiresUtc",out var expires)&&expires.ValueKind==JsonValueKind.String&&expires.TryGetDateTimeOffset(out var at)&&
                at.Offset==TimeSpan.Zero&&at>now&&at<=now.AddMinutes(20);
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){return false;}
    }
}
