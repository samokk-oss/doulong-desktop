#nullable enable
using System;
using System.Buffers.Binary;
using System.IO;
using System.Security.Principal;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Doulong.CommunityBubble;

internal sealed record Binding(string Room, string ExtensionOrigin)
{
    private static readonly string LocalFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongCommunityWebBubble");
    internal static Binding? Load()
    {
        try
        {
            var directory = new DirectoryInfo(LocalFolder);
            if (!directory.Exists || (directory.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var info = new FileInfo(Path.Combine(LocalFolder, "binding.json"));
            if (!info.Exists || info.Length is < 1 or > 4096 || (info.Attributes & FileAttributes.ReparsePoint) != 0) return null;
            var binding = JsonSerializer.Deserialize<Binding>(File.ReadAllText(info.FullName));
            return binding?.Room is { } id && Regex.IsMatch(id, @"\A[A-Za-z0-9_~-]{6,180}\z")
                && binding.ExtensionOrigin is { } origin && Regex.IsMatch(origin, @"\Achrome-extension://[a-p]{32}/\z") ? binding : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }
}
internal sealed record Notice(string Room, string Id, string Role, bool Completed, string Body, long Created, string? ImagePng=null, bool HasImage=false, string[]? Attachments=null, string? StatusSignal=null);
internal sealed record Reply(string Status);

internal static class Wire
{
    internal const int Limit = 550000;
    internal static string PipeName => "Doulong.Community.WebBubble." + WindowsIdentity.GetCurrent().User!.Value;
 internal static bool Valid(Notice? n, Binding b) {
  long now=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
  if(n is null||n.Room!=b.Room||n.Role!="assistant"||n.Id is null||
     !Regex.IsMatch(n.Id,@"\A[A-Za-z0-9_~-]{1,128}\z",RegexOptions.CultureInvariant)||
     n.Created<now-90000||n.Created>now+3000||n.Body is null||n.Body.Length>20000||n.Body.Contains('\0'))return false;
  if(n.StatusSignal is not null)
   return n.StatusSignal is ("thinking" or "idle")&&!n.Completed&&n.Created>=now-8000&&n.Body.Length==0&&!n.HasImage&&
      string.IsNullOrEmpty(n.ImagePng)&&(n.Attachments is null||n.Attachments.Length==0);
  if(!n.Completed)return false;
  var files=n.Attachments??Array.Empty<string>();
  if(files.Length>8)return false;
  foreach(var file in files)
   if(string.IsNullOrWhiteSpace(file)||file.Length>120||
      !Regex.IsMatch(file,@"\A[^\x00-\x1F\x7F/\\\u202A-\u202E\u2066-\u2069]{1,110}\.[A-Za-z0-9]{1,10}\z"))return false;
  if(!string.IsNullOrEmpty(n.ImagePng)&&Image(n) is null)return false;
  return !string.IsNullOrWhiteSpace(n.Body)||n.HasImage||files.Length>0;
 }

 public static bool ValidPng(byte[] b){
  if(b.Length<33||b.Length>240000||BinaryPrimitives.ReadUInt64BigEndian(b)!=0x89504E470D0A1A0AUL||
      BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(8))!=13||BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(12))!=0x49484452)return false;
  var w=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16));var h=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20));
  if(w<1||w>540||h<1||h>540)return false;
  if(b[24]!=8||b[25] is not(2 or 6)||b[26]!=0||b[27]!=0||b[28]!=0)return false;
  var i=8;bool data=false;
  while(i+12<=b.Length){
   uint n=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i));
   if(n>(uint)(b.Length-i-12))return false;
   uint kind=BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(i+4));
   if(kind==0x49444154u)data=true;
   if(kind==0x49454E44u)return n==0&&data&&i+12==b.Length;
   i+=12+(int)n;
  }
  return false;
 }
 public static byte[]? Image(Notice n){
  if(string.IsNullOrEmpty(n.ImagePng))return null;
  if(n.ImagePng.Length>320000||!n.HasImage)return null;
  try{var b=Convert.FromBase64String(n.ImagePng);return ValidPng(b)?b:null;}
  catch(FormatException){return null;}
 }

    internal static async Task<T?> ReadAsync<T>(Stream stream, CancellationToken token)
    {
        byte[] header = new byte[4];
        await stream.ReadExactlyAsync(header, token);
        int length = BinaryPrimitives.ReadInt32LittleEndian(header);
        if (length < 1 || length > Limit) throw new InvalidDataException("Invalid native frame length.");
        byte[] bytes = new byte[length];
        await stream.ReadExactlyAsync(bytes, token);
        return JsonSerializer.Deserialize<T>(bytes);
    }
    internal static async Task WriteAsync<T>(Stream stream, T value, CancellationToken token)
    {
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        if (bytes.Length > Limit) throw new InvalidDataException("Native frame too large.");
        byte[] header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, bytes.Length);
        await stream.WriteAsync(header, token);
        await stream.WriteAsync(bytes, token);
        await stream.FlushAsync(token);
    }
}
