using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong.WizardV3;
public static class Runtime
{
 public const string Head="wizard-v3", Body="wizard-cloak-v3";
 public const string Marker="Art/WardrobeFull/wizard-v3.release.json";
 public const string CoreFile="Art/WardrobeFull/wizard-v3.png";
 public const string TravelFile="Art/WardrobeFull/wizard-v3-travel.png";
 public const string Prefix="WizardV3Full-";
 static readonly string[] WorkIds="A00 A01 A02 A03 L01 L02 L03 M01 M02 M03 M04 M05 M06 R01 R02 R03 B11 B22 B23 B32 B33".Split(' ');
 static readonly int[] JumpAnchors={267,243,239,272,251,239};
 const BindingFlags Flags=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 static readonly Dictionary<string,BitmapSource[]> Images=new(StringComparer.Ordinal);
 static readonly ConditionalWeakTable<BitmapSource,BitmapSource> Riders=new();
 static readonly ConditionalWeakTable<BitmapSource,int[]> CoreIndices=new();
 static readonly Dictionary<(string,bool,int,bool),BitmapSource[]> Strips=new();

 static readonly Lazy<Type> CurrentVisual=new(()=>Assembly.Load("Doulong03Visual").GetType("Doulong03.Visual",true)!);
 static object? Get(object o,string name)=>o.GetType().GetProperty(name,Flags)?.GetValue(o);
 static BitmapSource? Bitmap(object? o)=>o as BitmapSource ?? (o is null?null:Get(o,"Bitmap") as BitmapSource);
 static bool KnownFailure(Exception e)=>e is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException or InvalidOperationException or TargetInvocationException or FormatException or TypeLoadException or NullReferenceException;
 static string At(string name) {
  var path=AppContext.BaseDirectory;
  foreach(var chunk in name.Split('/')) {
    if(chunk.Length==0||chunk=="."||chunk==".."||chunk.IndexOfAny(new[]{'\\',':'})>=0)throw new InvalidDataException("invalid outfit path");
    path=Path.Combine(path,chunk);
    if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException("outfit path is a reparse point");
  }
  return path;
 }
 static readonly Lazy<Dictionary<string,string>?> AssetHashes=new(()=>{
  try {
   var json=File.ReadAllBytes(At(Marker));
   if(json.Length>65536 || !string.Equals(Convert.ToHexString(SHA256.HashData(json)),ReleasePin.MarkerDigest,StringComparison.OrdinalIgnoreCase))return null;
   using var doc=JsonDocument.Parse(json);var root=doc.RootElement;
   if(root.GetProperty("schema").GetInt32()!=1||root.GetProperty("head").GetString()!=Head||root.GetProperty("body").GetString()!=Body||root.GetProperty("outfit").GetString()!=Head)return null;
   var ret=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(var p in root.GetProperty("files").EnumerateObject()){
    var sha=p.Value.GetString();
    if(sha is null||sha.Length!=64||!sha.All(Uri.IsHexDigit))return null;
    var f=new FileInfo(At(p.Name));
    if(f.Length<33||f.Length>30000000)return null;
    using var data=f.OpenRead();
    if(!string.Equals(Convert.ToHexString(SHA256.HashData(data)),sha,StringComparison.OrdinalIgnoreCase))return null;
    if(!ret.TryAdd(p.Name,sha))return null;
   }
   return ret;
  } catch(Exception e) when(KnownFailure(e)||e is JsonException or KeyNotFoundException) {return null;}
 });
 public static bool Ready()=>AssetHashes.Value!=null;
 public static bool Equipped(string? h,string? b)=>h==Head&&b==Body&&Ready();
 public static string? Scoped(string? x)=>Ready()&&(x==Head||x==Body)?x:null;
 static string Interaction(string name)=>"Art/interactions/"+Prefix+name;
 static string WorkFile(string id)=>"Art/WardrobeFull/wizard-v3-work/"+id+".png";
 static BitmapSource[] Read(string name,int w,int h,int cols,int rows) {
  lock(Images) {
   if(Images.TryGetValue(name,out var old))return old;
   string? sha;
   if(AssetHashes.Value?.TryGetValue(name,out sha)!=true)throw new InvalidDataException("route not verified");
   var data=File.ReadAllBytes(At(name));
   if(!string.Equals(Convert.ToHexString(SHA256.HashData(data)),sha,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("asset changed");
   if(data.Length<33 || data[24]!=8 || data[25]!=6)throw new InvalidDataException("outfit must be RGBA8 PNG");
   using var ms=new MemoryStream(data,false);
   var sheet=BitmapFrame.Create(ms,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   if(sheet.PixelWidth!=w||sheet.PixelHeight!=h)throw new InvalidDataException("outfit dimensions changed");
   var result=new BitmapSource[checked(cols*rows)];
   for(int i=0;i<result.Length;i++){
    int col=i%cols,row=i/cols, x=col*w/cols,y=row*h/rows;
    var frame=new CroppedBitmap(sheet,new Int32Rect(x,y,(col+1)*w/cols-x,(row+1)*h/rows-y));frame.Freeze();result[i]=frame;
   }
   return Images[name]=result;
  }
 }
 static BitmapSource Draw(BitmapSource source,Rect rect,int w=192,int h=208) {
  var vis=new DrawingVisual();RenderOptions.SetBitmapScalingMode(vis,BitmapScalingMode.HighQuality);
  using(var dc=vis.RenderOpen())dc.DrawImage(source,rect);
  var outImg=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);outImg.Render(vis);outImg.Freeze();return outImg;
 }
 public static BitmapSource? Preview(){try{return Ready()?Read(TravelFile,512,512,1,1)[0]:null;}catch(Exception e) when(KnownFailure(e)){return null;}}
 public static bool Preparing(string? x)=>x==Head||x==Body;
 public static BitmapSource? Resolve(object window,BitmapSource? now,string? head,string? body) {
  if(now==null||!Equipped(head,body))return null;
  try{
   if(Riders.TryGetValue(now,out var fitted))return fitted;
   var src=CurrentVisual.Value.GetField("Sources",Flags)!.GetValue(null)!;
   var argv=new object?[]{now,null};
   if(src.GetType().GetMethod("TryGetValue")!.Invoke(src,argv) is true && argv[1] is {} record){
    var strip=Get(record,"Strip")!;int index=(int)Get(record,"Index")!;
    string file=(string)Get(strip,"File")!;
    bool mirror=(bool)Get(strip,"Mirror")!, wet=(bool)Get(strip,"Wet")!;
    int height=(int)Get(strip,"Height")!;
    var anchor=(int[]?)Get(strip,"Anchor");
    string original=file;
    if(file=="Doulong-Sad-Walk-Frames.png"&&mirror){file="Doulong-Sad-Walk-Right-Frames.png";mirror=false;}
    if(wet)file=file.Replace("-Frames.png","-Wet-Frames.png",StringComparison.Ordinal);
    var key=(file,mirror,height,wet);
    if(!Strips.TryGetValue(key,out var loaded)){
     if(!AssetHashes.Value!.ContainsKey(Interaction(file)))return null;
     string route=Path.GetFileName(At(Interaction(file)));
     // Confirm exact bytes again immediately before resolving through the game's existing loader.
     using(var stream=File.OpenRead(At(Interaction(file))))
      if(!string.Equals(Convert.ToHexString(SHA256.HashData(stream)),AssetHashes.Value[Interaction(file)],StringComparison.OrdinalIgnoreCase))return null;
     if(original=="Doulong-Up-Jump-Frames.png")anchor=JumpAnchors;
     string method=height==0?"LoadPetWorkAtlas":"ReadBodyStrip";
     object?[] args=height==0?new object?[]{route}:new object?[]{route,mirror,anchor,height,false};
     if(window.GetType().GetMethod(method,Flags)?.Invoke(null,args) is not Array list)return null;
     loaded=list.Cast<object?>().Select(Bitmap).ToArray()!;
     if(loaded.Any(x=>x is null))return null;
     Strips[key]=loaded;
    }
    if(index<0||index>=loaded.Length)return null; YarnTarget.Remember(loaded[index],original,index,mirror,wet); return loaded[index];
   }
   if(now.PixelWidth!=192||now.PixelHeight!=208)return null;
   var idx=CoreIndices.GetValue(now,img=>{
    var rgba=new byte[192*208*4];new FormatConvertedBitmap(img,PixelFormats.Bgra32,null,0).CopyPixels(rgba,768,0);
    for(int i=0;i<rgba.Length;i+=4)if(rgba[i+3]==0)rgba[i]=rgba[i+1]=rgba[i+2]=0;
    var map=(Dictionary<string,int>)CurrentVisual.Value.GetField("OriginalCells",Flags)!.GetValue(null)!;
    return new[]{map.GetValueOrDefault(Convert.ToHexString(SHA256.HashData(rgba)),-1)};
   })[0];
   return idx>=0&&idx<88?Read(CoreFile,1536,2288,8,11)[idx]:null;
  }catch(Exception e) when(KnownFailure(e)){return null;}
 }
 public static BitmapSource? Nest(object window,BitmapSource? now,string? head,string? body) {
  if(now==null||!Equipped(head,body))return null;
  try{
   var t=window.GetType();
   if(t.GetField("_nestFrames",Flags)?.GetValue(window) is not Array old||old.Length!=8)return null;
   int i=Enumerable.Range(1,7).FirstOrDefault(x=>Bitmap(old.GetValue(x))==now);if(i==0)return null;
   var reference=BitmapFrame.Create(new Uri(Path.Combine(AppContext.BaseDirectory,"Art","interactions","Doulong-Nest-Sleep-Atlas.png")),BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
   if(reference.PixelWidth!=1536||reference.PixelHeight!=1024)return null;
   var crop=new CroppedBitmap(reference,new Int32Rect(0,0,384,512));
   if(t.GetMethod("AlphaBottom",Flags)?.Invoke(null,new object[]{crop}) is not int bottom||bottom<512*.45)return null;
   double s=Math.Min(190.0/384,203.0/bottom);
   return Draw(Read(Interaction("Doulong-Nest-Sleep-Atlas.png"),1536,1024,4,2)[i],new Rect((192-384*s)/2,203-bottom*s,384*s,512*s));
  }catch(Exception e) when(KnownFailure(e)){return null;}
 }
 public static void Work(Grid grid,string? head,string? body){
  if(!Equipped(head,body))return;
  try{
   if(grid.Children.Count==0||grid.Children[0] is not Canvas{Tag: {} desk})return;
   var t=desk.GetType();if(t.FullName!="DoulongStudio.Desk"||t.Assembly.GetName().Name!="Motion")return;
   if(t.GetField("workFrames",Flags)?.GetValue(desk) is not Dictionary<string,ImageSource> map||
      t.GetField("workPose",Flags)?.GetValue(desk) is not Image image||!image.CheckAccess()||map.Count!=21||WorkIds.Any(id=>!map.ContainsKey(id)))return;
   var current=WorkIds.FirstOrDefault(id=>map[id]==image.Source);if(current==null)return;
   var replacement=WorkIds.ToDictionary(id=>id,id=>Read(WorkFile(id),724,724,1,1)[0],StringComparer.Ordinal);
   foreach(var row in replacement)map[row.Key]=row.Value;
   image.Source=replacement[current];
  }catch(Exception e) when(KnownFailure(e)){}
 }
 public static void RegisterRide(Array? frames,string name) {
  if(frames?.Length!=4||!Ready()||!name.StartsWith("Doulong-Toy-Body-",StringComparison.Ordinal))return;
  try{
   var art=Read(Interaction(name),768,208,4,1);
   for(int i=0;i<4;i++)if(Bitmap(frames.GetValue(i)) is {} old)Riders.AddOrUpdate(old,art[i]);
  }catch(Exception e) when(KnownFailure(e)){}
 }
 public static void RegisterSwing(object fit,object source,double scale) {
  if(!double.IsFinite(scale)||scale<=0||scale>2||Bitmap(fit) is not {} a||Bitmap(source) is not {} old||a==old||!Riders.TryGetValue(old,out var art))return;
  Riders.AddOrUpdate(a,Draw(art,new Rect(96*(1-scale),181*(1-scale),192*scale,208*scale)));
 }
 public static BitmapSource[]? Daily(BitmapSource[] original,string name,string? h,string? b) {
  if(!Equipped(h,b)||!name.StartsWith("Doulong-Daily-",StringComparison.Ordinal))return null;
  try{return Read(Interaction(name),1152,240,4,1);}catch(Exception e) when(KnownFailure(e)){return null;}
 }
 public static BitmapSource? Thumbnail(string key,BitmapSource? fallback)=>key==Head?Preview()??fallback:null;
 public static HashSet<string> AddReleased(HashSet<string> input){if(Ready())input.Add(Head);return input;}
 public static Array AddVisible(Array filtered,Array all) {
  if(!Ready()||all.Length!=4)return filtered;
  for(int j=0;j<filtered.Length;j++)if(ReferenceEquals(filtered.GetValue(j),all.GetValue(3)))return filtered;
  var next=Array.CreateInstance(all.GetType().GetElementType()!,filtered.Length+1);
  Array.Copy(filtered,next,filtered.Length); next.SetValue(all.GetValue(3),filtered.Length);return next;
 }
 public static Array FilterVisible(Array all,bool moon,bool postman) { if(all.Length<3)return all; var picks=new List<object?>{all.GetValue(0)}; if(moon)picks.Add(all.GetValue(1)); if(postman)picks.Add(all.GetValue(2)); if(all.Length==4&&Ready())picks.Add(all.GetValue(3)); if(picks.Count==all.Length)return all; var result=Array.CreateInstance(all.GetType().GetElementType()!,picks.Count); for(int i=0;i<picks.Count;i++)result.SetValue(picks[i],i); return result; }
}
