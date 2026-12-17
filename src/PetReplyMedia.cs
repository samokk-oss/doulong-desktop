using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Doulong;

internal sealed partial class PetWindow
{
    // Owner-only local handoff for files deliberately attached to replies. Never interprets arbitrary chat
    // text, file links, or server-provided URLs as images and never opens this machine to the network.
    private readonly DispatcherTimer _replyMediaClock=new(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(1200)};
    private static string ReplyMediaPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DoulongDesktopCommunity","ChatPair","ReplyMedia");
    private void ConfigureReplyMedia()
    {
        if(string.IsNullOrWhiteSpace(_chatAccess))return;
        _replyMediaClock.Tick+=(_,_)=>CheckReplyMedia();
        ContentRendered+=(_,_)=>{_replyMediaClock.Start();CheckReplyMedia();};
        Closed+=(_,_)=>_replyMediaClock.Stop();
    }
    private static bool PlainFile(FileSystemInfo item)=>item.Exists && (item.Attributes&FileAttributes.ReparsePoint)==0;
    private void CheckReplyMedia()
    {
        if(_syncToggle?.IsChecked!=true)return;
        try{
            var dir=new DirectoryInfo(ReplyMediaPath);
            if(!PlainFile(dir))return;
            foreach(var marker in dir.EnumerateFiles("*.ready",SearchOption.TopDirectoryOnly)
                         .Where(f=>Guid.TryParseExact(Path.GetFileNameWithoutExtension(f.Name),"N",out _))
                         .OrderBy(f=>f.LastWriteTimeUtc).Take(5)){
                if(!PlainFile(marker))continue;
                var picture=new FileInfo(Path.ChangeExtension(marker.FullName,".png"));
                if(!PlainFile(picture))continue;
                if(marker.Length>14000 || picture.Length>ReplyImageEnvelope.ByteLimit)continue;
                try{
                    using var meta=JsonDocument.Parse(File.ReadAllText(marker.FullName));
                    var obj=meta.RootElement;
                    if(obj.ValueKind!=JsonValueKind.Object || !obj.TryGetProperty("caption",out var cap) || cap.ValueKind!=JsonValueKind.String ||
                       cap.GetString() is not {Length:<=3600} value)continue;
                    byte[] data=File.ReadAllBytes(picture.FullName);
                    if(!ReplyImageEnvelope.ValidPng(data))continue;
                    using var buffer=new MemoryStream(data,false);
                    var bitmap=new BitmapImage();
                    bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=buffer;
                    bitmap.DecodePixelWidth=780;bitmap.EndInit();bitmap.Freeze();
                    marker.Delete();AppendPersistentBubble(value,bitmap);picture.Delete();
                }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException or NotSupportedException or System.IO.FileFormatException){}
            }
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){}
    }
}
