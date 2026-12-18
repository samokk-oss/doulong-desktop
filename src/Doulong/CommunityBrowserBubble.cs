#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Doulong.CommunityBubble;
namespace Doulong;
internal sealed class CommunityBrowserBubble {
 private readonly Dictionary<string,long> seen=new(StringComparer.Ordinal);
 private readonly Window window;
 private readonly Action<string,System.Windows.Media.Imaging.BitmapSource?,string?,Func<bool>?> display;
 private readonly CancellationTokenSource life=new();
 private bool started;
 private static bool Paused()=>Binding.Load() is null;

 private readonly Func<bool> sleeping;
 private readonly Func<int> begin;
 private readonly Action<int> end;
 private System.Windows.Threading.DispatcherTimer? leaseTimer;
 private int thinkingToken;
 private long deadline;
 private void FinishThinking(){
  int token=thinkingToken;thinkingToken=0;deadline=0;leaseTimer?.Stop();
  if(token!=0)end(token);
 }
 private string ApplyStatus(string status){
  if(status=="idle"){FinishThinking();return "signal-ok";}
  if(Paused()||sleeping()){FinishThinking();return "paused";}
  if(thinkingToken==0)thinkingToken=begin();
  if(thinkingToken==0)return "signal-ok";
  deadline=Environment.TickCount64+7000;
  if(leaseTimer is null){
   leaseTimer=new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background,window.Dispatcher);
   leaseTimer.Interval=TimeSpan.FromMilliseconds(350);
   leaseTimer.Tick+=(_,_)=>{if(Environment.TickCount64>=deadline||Paused()||sleeping())FinishThinking();};
  }
  leaseTimer.Start();
  return "signal-ok";
 }
internal static void Attach(Window window,Action<string,System.Windows.Media.Imaging.BitmapSource?,string?,Func<bool>?> display,Func<bool> sleeping,Func<int> begin,Action<int> end){
  var receiver=new CommunityBrowserBubble(window,display,sleeping,begin,end);
  window.Loaded+=(_,_)=>receiver.Start();
  window.Closed+=(_,_)=>{receiver.FinishThinking();receiver.life.Cancel();};
  if(window.IsLoaded)receiver.Start();
 }
 private CommunityBrowserBubble(Window w,Action<string,System.Windows.Media.Imaging.BitmapSource?,string?,Func<bool>?> d,Func<bool> sleeping,Func<int> begin,Action<int> end){window=w;display=d;this.sleeping=sleeping;this.begin=begin;this.end=end;}
 private void Start(){if(started)return;started=true;_=Task.Run(Run);}
 private async Task Run(){
  while(!life.IsCancellationRequested){
   try{
    using var p=new NamedPipeServerStream(Wire.PipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly);
    await p.WaitForConnectionAsync(life.Token).ConfigureAwait(false);
    using var req=CancellationTokenSource.CreateLinkedTokenSource(life.Token);
    req.CancelAfter(TimeSpan.FromSeconds(5));
    var n=await Wire.ReadAsync<Notice>(p,req.Token).ConfigureAwait(false);
    string s="rejected";
    var binding=Binding.Load();
    if(n is not null&&binding is not null&&Wire.Valid(n,binding))s=await window.Dispatcher.InvokeAsync(()=>Apply(n,binding),System.Windows.Threading.DispatcherPriority.Background,req.Token).Task.ConfigureAwait(false);
    await Wire.WriteAsync(p,new Reply(s),req.Token).ConfigureAwait(false);
   }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or OperationCanceledException){
    if(life.IsCancellationRequested)break;
    try{await Task.Delay(200,life.Token).ConfigureAwait(false);}catch(OperationCanceledException){break;}
   }
  }
 }
 private string Apply(Notice n,Binding binding){
  if(!Wire.Valid(n,binding))return "rejected";
  if(Binding.Load()!=binding){FinishThinking();return "paused";}
  if(n.StatusSignal is string status)return ApplyStatus(status);
  long now=Environment.TickCount64;
  if(seen.Count>256){
   var old=new List<string>();
   foreach(var entry in seen)if(now-entry.Value>180000)old.Add(entry.Key);
   foreach(var id in old)seen.Remove(id);
  }
  if(seen.ContainsKey(n.Id))return "duplicate";
  if(seen.Count>=8192)return "busy";

  System.Windows.Media.Imaging.BitmapSource? bitmap=null;
  if(Wire.Image(n) is byte[] bytes){
   try{
    using var stream=new MemoryStream(bytes,false);
    var image=new System.Windows.Media.Imaging.BitmapImage();
    image.BeginInit();image.StreamSource=stream;image.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
    image.EndInit();image.Freeze();bitmap=image;
   }catch(Exception e) when(e is ArgumentException or NotSupportedException or IOException or InvalidOperationException){}
  }
  var files=n.Attachments??Array.Empty<string>();
  var text=n.Body;
  if(files.Length>0)text+=(text.Length>0?"\n":"")+"附件："+string.Join("、",files);
  if(n.HasImage&&bitmap is null)text+=(text.Length>0?"\n":"")+"图片预览不可用，请在会话查看。";
  if(bitmap is not null&&string.IsNullOrWhiteSpace(text))text="图片";
  var hasMedia=n.HasImage||files.Length>0;
  Func<bool>? open=hasMedia?()=>{
   try{
    var url="https://chatgpt.com/dots/"+Uri.EscapeDataString(binding.Room)+"?message_id="+Uri.EscapeDataString(n.Id);
    using var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
    return process is not null;
   }catch(Exception e) when(e is System.ComponentModel.Win32Exception or InvalidOperationException){return false;}
  }:null;
  display(text,bitmap,hasMedia?"打开原消息":null,open);

  seen[n.Id]=now;
  return "displayed";
 }
}