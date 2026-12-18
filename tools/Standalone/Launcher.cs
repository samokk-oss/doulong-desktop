using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;
[assembly:AssemblyTitle("豆龙桌宠")]
[assembly:AssemblyProduct("豆龙桌宠")]
[assembly:AssemblyVersion("1.4.2.0")]
internal static class Program {
 static string Name="Doulong.exe", Prefix="DoulongDesktop.Standalone.";
 [STAThread] static int Main(string[] args) {
  // Package validation must not start or interfere with the desktop game.
  if(args.Length!=0) return Run(args, null);
  try {
   var sid=System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
   using(var lifetime=new Mutex(false, "Local\\"+Prefix+"Game."+sid)){
    bool held=false;
    try {
     try {held=lifetime.WaitOne(0);} catch(AbandonedMutexException){held=true;}
     if(!held)return 0;
     var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
     var cache=Path.Combine(local,"DoulongStandalone");
     // Protect users running a previous release after installing a newer one,
     // and recover if a launcher was stopped while its game survived.
     if(GameProcessesInCache(cache))return 0;
     return Run(args,cache);
    } finally {if(held)lifetime.ReleaseMutex();}
   }
  } catch(Exception ex) {MessageBox.Show(ex.Message,"豆龙桌宠",MessageBoxButtons.OK,MessageBoxIcon.Error); return 1;}
 }
 static bool GameProcessesInCache(string cache) {
  var prefix=Path.GetFullPath(cache).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
  int session;
  using(var self=Process.GetCurrentProcess())session=self.SessionId;
  bool running=false;
  var processes=Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Name));
  try {
   foreach(var p in processes){
    try {
     if(p.SessionId!=session||p.HasExited)continue;
     var file=p.MainModule.FileName;
     if(!file.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
     var sub=file.Substring(prefix.Length);
     if(System.Text.RegularExpressions.Regex.IsMatch(sub,@"\A[0-9a-f]{24}\\app\\Doulong\.exe\z",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant)){running=true;break;}
    } catch(System.ComponentModel.Win32Exception){} catch(InvalidOperationException){}
   }
  } finally {foreach(var p in processes)p.Dispose();}
  return running;
 }
 static int Run(string[] args, string cache) {
  try {
   using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Doulong.Payload"))
   using(var hash=SHA256.Create()) {
    if(s==null) throw new InvalidDataException("安装资源缺失。");
    var id=BitConverter.ToString(hash.ComputeHash(s)).Replace("-","").ToLowerInvariant();
    s.Position=0;
    bool verify=args.Length==1 && args[0]=="--verify-package";
    if(args.Length!=0&&!verify) return 3;
    using(var z=new ZipArchive(s,ZipArchiveMode.Read)) {
     if(verify) {
      Check(z);
      long expected=0,read=0; var b=new byte[1024*1024];
      foreach(var e in z.Entries){expected+=e.Length; using(var es=e.Open()){int n;while((n=es.Read(b,0,b.Length))!=0)read+=n;}}
      return expected==read?0:2;
     }
     using(var gate=new Mutex(false,"Local\\"+Prefix+id.Substring(0,24))) {
      bool held=false;
      try {
       try {held=gate.WaitOne(TimeSpan.FromSeconds(45));} catch(AbandonedMutexException){held=true;}
       if(!held)throw new IOException("豆龙正在准备资源，请稍后重试。");
       var a=cache;
       VerifyDir(a); Directory.CreateDirectory(a); VerifyDir(a);
       var target=Path.Combine(a,id.Substring(0,24));
       VerifyDir(target);
       var ready=Path.Combine(target,"package.ready");
       if(!CacheReady(ready,id)){
        Check(z);
        Directory.CreateDirectory(target);
        VerifyDir(target);
        // A directory rename can fail on Windows while security scanners hold
        // unpacked files open. Build inside the canonical cache under this
        // mutex, then write the ready marker only after every file is complete.
        RefuseLinkedFile(ready);
        foreach(var e in z.Entries){
         var p=Path.GetFullPath(Path.Combine(target,e.FullName.Replace('/',Path.DirectorySeparatorChar)));
         if(!p.StartsWith(target+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("资源路径无效。");
         string parent=target;
         var parts=e.FullName.Split('/');
         for(int idx=0;idx<parts.Length-1;idx++){
          parent=Path.Combine(parent,parts[idx]);
          VerifyDir(parent); Directory.CreateDirectory(parent); VerifyDir(parent);
         }
         RefuseLinkedFile(p);
         using(var es=e.Open())using(var o=new FileStream(p,FileMode.Create,FileAccess.Write,FileShare.None)){
          es.CopyTo(o); if(o.Length!=e.Length)throw new InvalidDataException("资源解压不完整。");
         }
        }
        RefuseLinkedFile(ready);
        File.WriteAllText(ready,id);
       }
       if(!CacheReady(ready,id))throw new IOException("资源缓存验证失败。");
       string app=Path.Combine(target,"app");
       VerifyDir(app);
       var start=new ProcessStartInfo(Path.Combine(app,Name));
       start.WorkingDirectory=app;
       start.UseShellExecute=false;
       start.EnvironmentVariables["DOULONG_SINGLE_EXE"]="1";
       using(var process=Process.Start(start)){
        if(process==null)throw new IOException("豆龙未能启动。");
        process.WaitForExit();
       }
       // Some Windows hosts hand off to a game process at the same path.
       // Keep the lock while such an instance is still alive.
       while(GameProcessesInCache(a))Thread.Sleep(300);
       return 0;
      } finally {if(held)gate.ReleaseMutex();}
     }
    }
   }
  } catch(Exception ex) {if(args.Length==0)MessageBox.Show(ex.Message,"豆龙桌宠",MessageBoxButtons.OK,MessageBoxIcon.Error); return 1;}
 }
 static void RefuseLinkedFile(string p){
  try {
   var a=File.GetAttributes(p);
   if((a&(FileAttributes.Directory|FileAttributes.ReparsePoint))!=0)throw new IOException("资源文件不是普通文件。");
  } catch(FileNotFoundException){} catch(DirectoryNotFoundException){}
 }
 static bool CacheReady(string path,string id){
  RefuseLinkedFile(path);
  return File.Exists(path)&&new FileInfo(path).Length==64&&File.ReadAllText(path)==id;
 }
 static void VerifyDir(string p){if(Directory.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("资源路径不是普通文件夹。");}
 static void Check(ZipArchive z){
  var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
  foreach(var e in z.Entries) {
   if(e.FullName.Length==0||e.FullName.Contains("\\")||e.FullName.Contains(":")||e.Name.Length==0||
      (!e.FullName.StartsWith("app/",StringComparison.Ordinal)&&!e.FullName.StartsWith("runtime/",StringComparison.Ordinal))||
      !names.Add(e.FullName))throw new InvalidDataException("资源清单无效。");
   foreach(var part in e.FullName.Split('/'))if(part==".."||part=="."||part.Length==0||part.TrimEnd(' ','.')!=part)throw new InvalidDataException("非法资源路径。");
  }
  foreach(string must in new[]{"app/Doulong.exe","app/Doulong.dll","app/Doulong.runtimeconfig.json","app/hostfxr.dll","app/coreclr.dll","app/PresentationFramework.dll","app/DotSubscription/edge/manifest.json","app/DotSubscription/host/DoulongCommunityBrowserHost.exe"})if(!names.Contains(must))throw new InvalidDataException("程序或运行环境缺失。");
 }
}