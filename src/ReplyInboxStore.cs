using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed record ReplyInboxEntry(string Text,BitmapSource? Image,DateTimeOffset When);

internal sealed class ReplyInboxStore(string folder)
{
    private const int MaxCount=1000, MaxPng=8*1024*1024, MaxFile=MaxPng+64*1024, MaxText=16000;
    private const long MaxTotal=256L*1024*1024;
    private const int Magic=0x31424944; // DIB1
    private const int NoUi=1;
    private static readonly UTF8Encoding Utf8=new(false,true);

    internal static ReplyInboxStore Local() => new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DoulongDesktopCommunity","ReplyInbox"));
    private static bool Ordinary(FileSystemInfo f)=>f.Exists&&(f.Attributes&FileAttributes.ReparsePoint)==0;
    private bool DirectoryReady(){
        var dir=new DirectoryInfo(folder);
        return Ordinary(dir)&&dir.Parent is { } parent&&Ordinary(parent);
    }
    private static bool LooksValid(FileInfo f)=>Ordinary(f)&&f.Length is >0 and <=MaxFile;
    private static bool IsFileName(string id)=>Guid.TryParseExact(id,"N",out _);
    private FileInfo[] Files()=>new DirectoryInfo(folder).GetFiles("*.reply",SearchOption.TopDirectoryOnly)
        .Where(f=>IsFileName(Path.GetFileNameWithoutExtension(f.Name))).ToArray();
    internal bool TryList(out string[] ids){
        ids=Array.Empty<string>();
        try{
            try{File.GetAttributes(folder);}catch(FileNotFoundException){return true;}catch(DirectoryNotFoundException){return true;}
            if(!DirectoryReady())return false;
            ids=Files().OrderByDescending(f=>f.CreationTimeUtc).ThenByDescending(f=>f.Name,StringComparer.Ordinal)
                .Select(f=>Path.GetFileNameWithoutExtension(f.Name)).ToArray();
            return true;
        }catch(Exception e) when(Expected(e)){return false;}
    }
    internal bool TryWrite(ReplyInboxEntry entry,out string error){
        error="收件夹无法保存，回复仍留在这里。";
        string? tmp=null;
        byte[]? plaintext=null;
        try{
            if(entry.Text.Length>MaxText){
                error="这条回复太长，未收起。";return false;
            }
            if(!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            if(!DirectoryReady())return false;
            var gateFile=new FileInfo(Path.Combine(folder,"store.lock"));
            if(gateFile.Exists&&!Ordinary(gateFile))return false;
            using var gate=new FileStream(gateFile.FullName,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
            var files=Files();
            if(files.Any(f=>!Ordinary(f)))return false;
            if(files.Length>=MaxCount){
                error="收件夹已满，请先删除不需要的记录。回复没有收起。";return false;
            }
            using var clear=new MemoryStream();
            using var w=new BinaryWriter(clear,Utf8,true);
            w.Write(Magic);w.Write(entry.When.ToUnixTimeMilliseconds());w.Write(entry.Text);
            if(entry.Image is { } image){
                if(image.PixelWidth>4096||image.PixelHeight>4096||(long)image.PixelWidth*image.PixelHeight>8000000){
                    error="图片尺寸超出收件夹上限，回复没有收起。";return false;
                }
                using var png=new MemoryStream();
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(image,null,null,null));
                encoder.Save(png);
                if(png.Length>MaxPng){
                    error="图片超过 8 MB，回复没有收起。";return false;
                }
                w.Write((int)png.Length);
                png.WriteTo(clear);
                if(png.TryGetBuffer(out var pngData))Array.Clear(pngData.Array!,0,(int)png.Length);
            }else w.Write(0);
            w.Flush();
            if(!clear.TryGetBuffer(out var data))return false;
            plaintext=data.Array!;
            byte[]? encrypted=Transform(plaintext,(int)clear.Length,true);
            if(encrypted is null||encrypted.Length>MaxFile)return false;
            if(files.Sum(f=>f.Length)>MaxTotal-encrypted.Length){
                error="收件夹已满，请先删除不需要的记录。回复没有收起。";return false;
            }
            var id=Guid.NewGuid().ToString("N");
            tmp=Path.Combine(folder,id+".tmp");
            using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                output.Write(encrypted);output.Flush(true);
            }
            File.Move(tmp,Path.Combine(folder,id+".reply"));
            tmp=null;
            error="";
            return true;
        }catch(Exception e) when(Expected(e)){return false;}
        finally{
            if(plaintext is not null)Array.Clear(plaintext);
            if(tmp is not null)try{File.Delete(tmp);}catch(Exception ex) when(Expected(ex)){}
        }
    }

    internal ReplyInboxEntry? Read(string id){
        if(!IsFileName(id))return null;
        byte[]? clear=null;
        try{
            if(!DirectoryReady())return null;
            var file=new FileInfo(Path.Combine(folder,id+".reply"));
            if(!LooksValid(file))return null;
            byte[] enc=File.ReadAllBytes(file.FullName);
            if(enc.Length>MaxFile)return null;
            clear=Transform(enc,enc.Length,false);
            if(clear is null)return null;
            using var stream=new MemoryStream(clear,false);
            using var r=new BinaryReader(stream,Utf8);
            if(r.ReadInt32()!=Magic)return null;
            var when=DateTimeOffset.FromUnixTimeMilliseconds(r.ReadInt64()).ToLocalTime();
            var text=r.ReadString();
            if(text.Length>MaxText)return null;
            int png=r.ReadInt32();
            if(png<0||png>MaxPng||stream.Length-stream.Position!=png)return null;
            BitmapSource? image=null;
            if(png>0){
                if(!ReplyImageEnvelope.ValidPng(clear.AsSpan((int)stream.Position,png)))return null;
                using var img=new MemoryStream(clear,(int)stream.Position,png,false);
                image=BitmapFrame.Create(img,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
                image.Freeze();
            }
            return new ReplyInboxEntry(text,image,when);
        }catch(Exception e) when(Expected(e)){return null;}
        finally{if(clear is not null)Array.Clear(clear);}
    }

    internal bool Delete(string id){
        if(!IsFileName(id))return false;
        try{
            if(!DirectoryReady())return false;
            var file=new FileInfo(Path.Combine(folder,id+".reply"));
            if(!Ordinary(file))return false;
            file.Delete();return true;
        }catch(Exception e) when(Expected(e)){return false;}
    }

    private static bool Expected(Exception e)=>e is IOException or UnauthorizedAccessException or
        InvalidOperationException or ArgumentException or FormatException or System.Security.SecurityException or NotSupportedException or System.IO.FileFormatException;

    [StructLayout(LayoutKind.Sequential)] private struct Blob { public int Length; public IntPtr Data; }
    [DllImport("crypt32.dll",SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptProtectData(ref Blob input,IntPtr description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob result);
    [DllImport("crypt32.dll",SetLastError=true)]
    [return:MarshalAs(UnmanagedType.Bool)]
    private static extern bool CryptUnprotectData(ref Blob input,IntPtr description,IntPtr entropy,IntPtr reserved,IntPtr prompt,int flags,out Blob result);
    [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr pointer);

    private static byte[]? Transform(byte[] source,int length,bool encrypt){
        var pin=GCHandle.Alloc(source,GCHandleType.Pinned);
        Blob result=default;
        try{
            var input=new Blob{Length=length,Data=pin.AddrOfPinnedObject()};
            bool ok=encrypt?CryptProtectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,NoUi,out result):
                CryptUnprotectData(ref input,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,NoUi,out result);
            if(!ok||result.Length is <=0 or >MaxFile)return null;
            byte[] copy=new byte[result.Length];
            Marshal.Copy(result.Data,copy,0,copy.Length);
            return copy;
        }finally{
            if(result.Data!=IntPtr.Zero){
                if(!encrypt&&result.Length is >0 and <=MaxFile){
                    byte[] zero=new byte[Math.Min(result.Length,65536)];
                    for(int n=0;n<result.Length;n+=zero.Length)Marshal.Copy(zero,0,IntPtr.Add(result.Data,n),Math.Min(result.Length-n,zero.Length));
                }
                LocalFree(result.Data);
            }
            pin.Free();
        }
    }
}
