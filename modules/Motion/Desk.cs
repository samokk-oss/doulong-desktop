using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.IO;
using System.Windows.Automation;
using Shape=System.Windows.Shapes.Path;
namespace DoulongStudio;
public sealed class Desk {

 [StructLayout(LayoutKind.Sequential)] struct XY {public int x,y;}

 [DllImport("user32.dll")] static extern bool GetCursorPos(out XY p);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int button);
 static Brush B(string hex){var b=(Brush)new BrushConverter().ConvertFromString("#"+hex);b.Freeze();return b;}
 static Brush G(string a,string b){var g=new LinearGradientBrush(((SolidColorBrush)B(a)).Color,((SolidColorBrush)B(b)).Color,90);g.Freeze();return g;}
 static readonly Brush pressedColor=B("FF5995"),ink=B("664877"),white=B("FFFDF9"),pink=B("FF89AE"),lilac=B("CCADEE"),cap=G("FFFFFF","F6ECFF"),mint=G("E5FFFD","A2E5E0");
 Canvas c; Button pet;  Window window;
 DispatcherTimer timer=new(DispatcherPriority.Background);
 Dictionary<Key,Border> layout=new(); Border mouse; Shape leftClick,rightClick; long leftUntil,rightUntil; bool mouseHeld;
 Border queuedKey, activeKey, shownKey;
 long recent,lastMouse,lastTap,lastRedraw;
 double mx,my;
 XY prev;
 bool l,r,clickPending;
 TranslateTransform body=new();
 public static void Capture(Canvas scene,Action arrive)=>scene.Tag=arrive;
 public static void Commute(Window panel){
  var stage=(Grid)((Viewbox)panel.Content).Child;
  var host=(ContentControl)stage.Children[0];
  var arrive=(Action)((Canvas)host.Content).Tag;
  host.Content=null;
  var home=(Grid)panel.Owner.Content;
  var sheet=ReadArt("Commute8.png");
  var frames=Enumerable.Range(0,8).Select(i=>Cell(sheet,4,2,i)).ToArray();
  var picture=new Image{Source=frames[0],Stretch=Stretch.Uniform,VerticalAlignment=VerticalAlignment.Bottom,
    Height=home.ActualHeight>0?home.ActualHeight:panel.Owner.Height,IsHitTestVisible=false};
  RenderOptions.SetBitmapScalingMode(picture,BitmapScalingMode.HighQuality);
  HideFurniture(panel);
  home.Children.Add(picture);
  var trip=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(600)};
  int index=0;
  void Cleanup(){trip.Stop();home.Children.Remove(picture);}
  panel.Closed+=(_,_)=>Cleanup();
  trip.Tick+=(_,_)=>{
   if(++index<frames.Length){picture.Source=frames[index];return;}
   Cleanup();
   try{panel.Show();arrive();}
   catch{panel.Close();throw;}
  };
  trip.Start();
 }
 static void HideFurniture(Window panel){
  const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
  object Field(object o,string n)=>o?.GetType().GetField(n,flags)?.GetValue(o);
  var owner=panel.Owner;
  var saved=new HashSet<Window>();
  void Hide(object w){
   if(w is Window item && item.IsVisible && saved.Add(item))item.Hide();
  }
  panel.Closed+=(_,_)=>{
   foreach(var item in saved)
    if(owner.IsVisible&&!item.Dispatcher.HasShutdownStarted&&PresentationSource.FromVisual(item)!=null)item.Show();
   saved.Clear();
  };
  foreach(string name in new[]{"_foodBowlWindow","_emptyNest","_feederEntity","_feederLanding","_yarnBall","_yarnStorageZone","_milkPourWindow","_foodCursorWindow"})
   Hide(Field(owner,name));
  if(Field(owner,"_desktopToys") is System.Collections.IDictionary toys)
   foreach(var toy in toys.Values)Hide(Field(toy,"Window"));
 }
 public static void DisplayStats(TextBlock text,string original){
  var value=original.Replace(" · +","\n金币 +");
  if(text.Text!=value)text.Text=value;
 }
 public static void Attach(object data,Dictionary<Key,Border> map){
  if(data!=null)new Desk().Build(data,map);
 }
 static void At(FrameworkElement f,double x,double y){Canvas.SetLeft(f,x);Canvas.SetTop(f,y);}
 T Add<T>(T f,double x,double y,Canvas canvas=null)where T:FrameworkElement{At(f,x,y);(canvas??c).Children.Add(f);return f;}
 Border Box(double x,double y,double w,double h,double rad,Brush color,double line=0,Canvas par=null)=>Add(new Border{Width=w,Height=h,Background=color,CornerRadius=new(rad),BorderBrush=ink,BorderThickness=new(line),IsHitTestVisible=false},x,y,par);
 Shape PathOf(string path,Brush brush,double x,double y,double width=0,Canvas parent=null)=>Add(new Shape{Data=Geometry.Parse(path),Fill=brush,Stroke=ink,StrokeThickness=width,StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false},x,y,parent);
 static BitmapSource ReadArt(string file)
 {
  var path=System.IO.Path.Combine(AppContext.BaseDirectory,file);
  if(!File.Exists(path))path=System.IO.Path.Combine(Environment.CurrentDirectory,file);
  var bitmap=new BitmapImage();
  bitmap.BeginInit();
  bitmap.CacheOption=BitmapCacheOption.OnLoad;
  bitmap.UriSource=new Uri(path);
  bitmap.EndInit();
  bitmap.Freeze();
  return bitmap;
 }

 static BitmapSource Cell(BitmapSource sheet,int columns,int rows,int index)
 {
  int width=sheet.PixelWidth/columns,height=sheet.PixelHeight/rows;
  var crop=new CroppedBitmap(sheet,new Int32Rect(index%columns*width,index/columns*height,width,height));
  crop.Freeze();
  return crop;
 }

 Image workPose;
 readonly Dictionary<string,ImageSource> workFrames=new();
 readonly Dictionary<string,(string Frame,int Ms)[]> clips=new();
 readonly Dictionary<string,string> cues=new();
 string clip="idle", frameId;
 long clipStarted;
 const double FrameSize=290;
 const double AnchorX=501, AnchorY=351;
 const double Scale=FrameSize/724;

 void Character()
 {
  var folder=System.IO.Path.Combine(AppContext.BaseDirectory,"Art","WorkFramesV1");
  if(!Directory.Exists(folder))folder=System.IO.Path.GetFullPath("WorkFramesV1");
  using var manifest=JsonDocument.Parse(File.ReadAllText(System.IO.Path.Combine(folder,"frames.json")));
  var root=manifest.RootElement;
  foreach(var item in root.GetProperty("frames").EnumerateObject())
  {
   var bitmap=new BitmapImage();
   bitmap.BeginInit();
   bitmap.CacheOption=BitmapCacheOption.OnLoad;
   bitmap.UriSource=new Uri(System.IO.Path.Combine(folder,item.Value.GetProperty("file").GetString()));
   bitmap.EndInit();
   bitmap.Freeze();
   workFrames.Add(item.Name,bitmap);
  }
  // The wardrobe replaces these entries after the desk is created.
  foreach(var phase in new[]{"11","22","23","32","33"})
   workFrames.Add("B"+phase,workFrames["R0"+phase[1]]);
  foreach(var item in root.GetProperty("clips").EnumerateObject())
   clips.Add(item.Name,item.Value.GetProperty("sequence").EnumerateArray()
      .Select(f=>(f.GetProperty("frame").GetString(),f.GetProperty("ms").GetInt32())).ToArray());
  foreach(var item in root.GetProperty("cueFrames").EnumerateObject())
   cues.Add(item.Name,item.Value.GetString());
  workPose=Add(new Image{Source=workFrames["A00"],Width=FrameSize,Height=FrameSize,
     RenderTransform=body,IsHitTestVisible=false},AnchorX-362*Scale,AnchorY-704*Scale);
 }

 // Resolve the equipped frames after the wardrobe swap. Keep the entire head,
 // collar and right side on one drawing, including during asymmetric chords.
 readonly Dictionary<string,(ImageSource left,ImageSource right,ImageSource pose)> chords=new();
 ImageSource ChordPose(string id){
  var left=workFrames["L0"+id[1]];
  var right=workFrames["R0"+id[2]];
  if(id=="B11")return right;
  if(chords.TryGetValue(id,out var saved)&&saved.left==left&&saved.right==right)return saved.pose;
  var drawing=new DrawingGroup();
  using(var dc=drawing.Open()){
   var rect=new Rect(0,0,724,724);
   dc.PushClip(Geometry.Parse("M0 0H724V724H256V650L284 586L288 534L238 510L201 535L167 571H0Z"));
   dc.DrawImage(right,rect);
   dc.Pop();
   dc.PushClip(Geometry.Parse("M90 575L178 554L195 515L222 473L297 473L298 607L253 651L248 699H90Z"));
   var fade=new LinearGradientBrush(Colors.Transparent,Colors.Black,new Point(0,473),new Point(0,488)){MappingMode=BrushMappingMode.Absolute};
   dc.PushOpacityMask(fade);
   dc.DrawImage(left,rect);
   dc.Pop();dc.Pop();
  }
  var sprite=new DrawingImage(drawing);sprite.Freeze();
  chords[id]=(left,right,sprite);
  return sprite;
 }

 Geometry keyboardShape;
 readonly Geometry whole=new RectangleGeometry(new Rect(0,0,FrameSize,FrameSize));
 (string,double,double,double,double) lastMask;
 void MaskBody(){
  var state=(frameId,body.X,body.Y,Canvas.GetLeft(mouse),Canvas.GetTop(mouse));
  if(state==lastMask)return;
  lastMask=state;
  var outline=frameId[0] switch {
   'B'=>"M0 555 H100 V690 H229 L270 607 L280 548 H337 L305 684 H433 L446 571 H724 V724 H0 Z",
   'L'=>"M0 520 H136 L135 684 H227 L254 612 L272 559 H326 L367 633 H724 V724 H0 Z",
   'R'=>"M0 617 H254 L270 563 H314 L295 684 H431 L440 555 H724 V724 H0 Z",
   'M' when frameId=="M03"=>"M0 500 H40 V690 H165 L243 551 H325 L361 631 H724 V724 H0 Z",
   'M'=>"M0 520 H108 V690 H229 L269 557 H325 L361 631 H724 V724 H0 Z",
   _=>"M0 616 H251 L281 547 H322 L360 616 H724 V724 H0 Z"
  };
  var lower=Geometry.Parse(outline).Clone();
  lower.Transform=new ScaleTransform(Scale,Scale);
  var devices=new GeometryGroup{FillRule=FillRule.Nonzero};
  devices.Children.Add(keyboardShape);
  devices.Children.Add(new EllipseGeometry(new Point(Canvas.GetLeft(mouse)+41.5,Canvas.GetTop(mouse)+52),41.5,52));
  devices.Transform=new TranslateTransform(-Canvas.GetLeft(workPose)-body.X,-Canvas.GetTop(workPose)-body.Y);
  var mask=new CombinedGeometry(GeometryCombineMode.Exclude,whole,new CombinedGeometry(GeometryCombineMode.Intersect,devices,lower));
  mask.Freeze();workPose.Clip=mask;
 }

 void Play(string name,long now)
 {
  clip=name;
  clipStarted=now;
 }

 bool ClipFinished(long now)=>now-clipStarted>=clips[clip].Sum(frame=>frame.Ms);

 string FrameAt(long now)
 {
  var sequence=clips[clip];
  var elapsed=Math.Max(0,now-clipStarted);
  if(clip=="idle")elapsed%=sequence.Sum(frame=>frame.Ms);
  foreach(var entry in sequence)
  {
   if(elapsed<entry.Ms)return entry.Frame;
   elapsed-=entry.Ms;
  }
  return sequence[^1].Frame;
 }

 void Build(object d,Dictionary<Key,Border> map){
  T Get<T>(string n)=>(T)d.GetType().GetProperty(n).GetValue(d);
  c=(Canvas)Get<Grid>("Root").Children[0];pet=Get<Button>("PatTarget");var face=Get<Image>("Face");
  var heart=Get<TextBlock>("Touch");var board=Get<Border>("Keyboard");
  c.Children.Clear();
  pet.Width=face.Width=350;pet.Height=face.Height=350;pet.RenderTransformOrigin=new Point(.47,.64);
  Add(pet,346,6);
  face.Visibility=Visibility.Collapsed;pet.RenderTransform=body;
  board.RenderTransformOrigin=new Point(.5,.5);
  c.Children.Add(board);board.Opacity=0;
  var kb=Add(new Canvas{Width=338,Height=137,Background=Brushes.Transparent,RenderTransform=new MatrixTransform(-.97,-.153,.143,-.896,328,168)},306,275);
  board.RenderTransformOrigin=new Point(0,0);board.RenderTransform=new MatrixTransform(-.97,-.153,.143,-.896,328,168);board.Width=338;board.Height=137;board.CornerRadius=new(22);board.BorderBrush=ink;board.BorderThickness=new(4);board.Background=G("C99DE3","FFE0ED");At(board,306,275);
  PathOf("M15,0 H323 Q336,0 337,12 L324,125 Q322,137 310,137 H28 Q15,137 14,125 L1,12 Q0,0 15,0Z",G("825DAD","B98AD8"),0,-10,4,kb);
  PathOf("M15,0 H323 Q336,0 337,12 L324,125 Q322,137 310,137 H28 Q15,137 14,125 L1,12 Q0,0 15,0Z",G("C99DE3","FFE0ED"),0,0,4,kb);
  void Keycap(Key code,double x,int row,double width,bool accent=false){
   var k=map.TryGetValue(code,out var saved)?saved:new Border();
   k.RenderTransform=Transform.Identity;var depth=1-row*.018;k.Width=(width-3)*depth;k.Height=20;k.CornerRadius=new(5);
   k.BorderThickness=new(1.5,4.5,1.5,1.5);k.BorderBrush=ink;
   k.Background=accent?mint:cap;k.Tag=k.Background;
   string label=code switch {
    Key.Oem3=>"~",Key.OemMinus=>"-",Key.OemPlus=>"=",Key.Oem4=>"[",Key.Oem6=>"]",Key.Oem5=>"\\",
    Key.Oem1=>";",Key.Oem7=>"'",Key.OemComma=>",",Key.OemPeriod=>".",Key.Oem2=>"/",
    Key.CapsLock=>"Caps",Key.LeftShift or Key.RightShift=>"Shift",Key.Back=>"Bksp",
    Key.LeftAlt or Key.RightAlt=>"Alt",Key.LWin or Key.RWin=>"Win",
    Key.LeftCtrl or Key.RightCtrl=>"Ctrl",Key.Space=>"Space",
    _ when code>=Key.D0 && code<=Key.D9=>((int)code-(int)Key.D0).ToString(),
    _=>code.ToString()
   };
   k.Child=new TextBlock{Text=label,FontSize=label.Length>3?8:10,FontWeight=FontWeights.SemiBold,Foreground=ink,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
   Add(k,169+(10+x-169)*depth,11+row*23,kb);layout[code]=k;
  }
  string[] letters={"1234567890","QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
  double[] indent={23,32,39,51};
  for(int row=0;row<4;row++){
   var chars=letters[row];double x=indent[row];
   Keycap(new[]{Key.Oem3,Key.Tab,Key.CapsLock,Key.LeftShift}[row],0,row,x,true);
   foreach(char ch in chars){Keycap(Enum.Parse<Key>(char.IsDigit(ch)?"D"+ch:ch.ToString()),x,row,23);x+=23;}
   Key[][] extra={new[]{Key.OemMinus,Key.OemPlus},new[]{Key.Oem4,Key.Oem6},new[]{Key.Oem1,Key.Oem7},new[]{Key.OemComma,Key.OemPeriod,Key.Oem2}};
   foreach(var ch in extra[row]){Keycap(ch,x,row,20);x+=20;}
   Keycap(new[]{Key.Back,Key.Oem5,Key.Enter,Key.RightShift}[row],x,row,321-x,true);
  }
  double bottom=0;
  foreach(var k in new[]{Key.LeftCtrl,Key.LWin,Key.LeftAlt,Key.Space,Key.RightAlt,Key.RWin,Key.RightCtrl}){
   double w=k==Key.Space?141:30;Keycap(k,bottom,4,w,k==Key.Space);bottom+=w;
  }

  mouse=Box(0,0,83,104,38,Brushes.Transparent);
  var shell=new Canvas{Width=83,Height=104};
  mouse.Child=shell;
  var art=ReadArt("WorkMouse.png");
  var shellImage=Add(new Image{Source=art,Width=124,Height=104,Stretch=Stretch.Fill,IsHitTestVisible=false},-20.5,0,shell);
  RenderOptions.SetBitmapScalingMode(shellImage,BitmapScalingMode.HighQuality);
  mouse.RenderTransformOrigin=new Point(.5,.5);
  mouse.RenderTransform=new RotateTransform(189);
  leftClick=PathOf("M41,1 C17,1 2,14 2,35 Q2,52 41,52 V38 Q35,38 35,31 V21 Q35,15 41,15 Z",G("FFFF70AA","BBFF3890"),0,0,1.3,shell);
  rightClick=PathOf("M42,1 C66,1 81,14 81,35 Q81,52 42,52 V38 Q48,38 48,31 V21 Q48,15 42,15 Z",G("FF66FFE4","BB13C7C0"),0,0,1.3,shell);
  leftClick.Opacity=rightClick.Opacity=0;
  Character();
  var deck=kb.RenderTransform.Value;
  deck.Translate(Canvas.GetLeft(kb),Canvas.GetTop(kb));
  keyboardShape=Geometry.Parse("M15,-12 H323 Q339,-12 339,12 L326,125 Q324,139 310,139 H28 Q13,139 12,125 L-1,12 Q-2,-12 15,-12Z").Clone();
  keyboardShape.Transform=new MatrixTransform(deck);
  keyboardShape.Freeze();
  Add(heart,665,71);
  mouse.IsHitTestVisible=true;
  
  c.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler(BeginDrag),true);
  c.AddHandler(UIElement.PreviewMouseMoveEvent,new MouseEventHandler(Drag),true);
  c.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,new MouseButtonEventHandler(EndDrag),true);
  c.LostMouseCapture+=(_,_)=>{if(Mouse.Captured==null)pending=dragging=false;};
  c.Loaded+=Loaded;c.Unloaded+=(_,_)=>Stop();timer.Interval=TimeSpan.FromMilliseconds(20);timer.Tick+=(_,_)=>Tick();
  c.Tag=this;Draw(2000);
 }
 [StructLayout(LayoutKind.Sequential)] struct Bounds {public int left,top,right,bottom;}
 [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public int size; public Bounds screen,work; public int flags;}
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Bounds rect);
 [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetMonitorInfo(IntPtr m,ref MonitorInfo info);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(XY point,uint flags);
 bool pending,dragging;
 XY start; Bounds initial,work;IntPtr handle;
 void BeginDrag(object sender,MouseButtonEventArgs e){
  if(window==null)return;
  handle=new System.Windows.Interop.WindowInteropHelper(window).Handle;
  var info=new MonitorInfo{size=Marshal.SizeOf<MonitorInfo>()};
  if(!GetCursorPos(out start)||!GetWindowRect(handle,out initial)||!GetMonitorInfo(MonitorFromWindow(handle,2),ref info))return;
  work=info.work;
  dragging=false;
  pending=Mouse.Capture(c,CaptureMode.SubTree);
 }
 void Drag(object sender,MouseEventArgs e){
  if(!pending||e.LeftButton!=MouseButtonState.Pressed||!GetCursorPos(out var point))return;
  int dx=point.x-start.x;
  if(!dragging&&Math.Abs(dx)<5&&Math.Abs(point.y-start.y)<5)return;
  dragging=true;
  var info=new MonitorInfo{size=Marshal.SizeOf<MonitorInfo>()};
  if(GetMonitorInfo(MonitorFromPoint(point,2),ref info))work=info.work;
  Slide(dx);
  e.Handled=true;
 }
 void Slide(int dx){
  int x=Math.Clamp(initial.left+dx,work.left,Math.Max(work.left,work.right-(initial.right-initial.left)));
  SetWindowPos(handle,IntPtr.Zero,x,work.bottom-(initial.bottom-initial.top),0,0,0x215);
 }
 void EndDrag(object sender,MouseButtonEventArgs e){
  if(dragging)e.Handled=true;
  pending=dragging=false;if(c.IsMouseCaptured)c.ReleaseMouseCapture();
 }
 void Loaded(object sender,RoutedEventArgs e){
  window=Window.GetWindow(c);if(window==null)return;
  for(DependencyObject n=c;n!=null;n=VisualTreeHelper.GetParent(n)){
   if(n is Grid stage && stage.Children.Count==2 && stage.Children[1] is StackPanel s && s.Children[0] is Button exit && s.Children[1] is Border b){
    s.Orientation=Orientation.Vertical;s.Margin=new Thickness(8,14,0,0);
    exit.Content="下班";AutomationProperties.SetName(exit,"下班");exit.Width=104;exit.Height=45;exit.FontSize=23;exit.Background=G("FFF7FD","F3B0D8");exit.Foreground=ink;
    b.Margin=new Thickness(0,7,0,0);b.BorderBrush=ink;b.BorderThickness=new(3);b.Background=G("FFFFFD","FFE7AA");b.CornerRadius=new(22);
    b.Visibility=Visibility.Visible;
    if(b.Child is TextBlock stats){stats.FontSize=23;stats.LineHeight=27;stats.Margin=new Thickness(10,6,10,6);stats.Foreground=ink;}
   }
  }
  GetCursorPos(out prev);
  window.AddHandler(Keyboard.PreviewKeyDownEvent,new KeyEventHandler(KeyHit),true);timer.Start();
 }
 void Stop(){timer.Stop();window?.RemoveHandler(Keyboard.PreviewKeyDownEvent,new KeyEventHandler(KeyHit));window=null;}
 void KeyHit(object o,KeyEventArgs e){
  if(e.Key==Key.Escape||e.IsRepeat)return;
  var code=e.Key==Key.System?e.SystemKey:e.Key==Key.ImeProcessed?e.ImeProcessedKey:e.Key;
  if(code>=Key.NumPad0&&code<=Key.NumPad9)code=(Key)((int)Key.D0+(int)code-(int)Key.NumPad0);
  Tap(Environment.TickCount64,layout.GetValueOrDefault(code));
 }
 void Tap(long now,Border key)
 {
  if(key==null)return;
  queuedKey=key;
  pulse[key]=now+260;
  recent=lastTap=now;
 }

 // Poll only the mapped keys and keep their current state in memory.
 readonly HashSet<Border> pressed=new();
 readonly Dictionary<Border,long> pulse=new();
 void SyncCaps(long now)
 {
  foreach(var pair in layout)
  {
   var key=pair.Key;
   bool down=GetAsyncKeyState(KeyInterop.VirtualKeyFromKey(key))<0;
   if(key>=Key.D0&&key<=Key.D9)down|=GetAsyncKeyState(96+(int)key-(int)Key.D0)<0;
   if(down)
   {
    if(pressed.Add(pair.Value))Tap(now,pair.Value);
   }
   else if(pressed.Remove(pair.Value))recent=now;
  }
 }
 void Tick(){
  long now=Environment.TickCount64;if(!GetCursorPos(out var p))return;
  if(dragging){prev=p;return;}
  bool left=GetAsyncKeyState(1)<0,right=GetAsyncKeyState(2)<0;
  bool moving=p.x!=prev.x||p.y!=prev.y;
  bool mouseEvent=left!=l||right!=r;
  if(moving||mouseEvent){
   mx=Math.Clamp(mx+(p.x-prev.x)*.14,-16,17);my=Math.Clamp(my+(p.y-prev.y)*.12,-16,16);
   lastMouse=recent=now;
   if(left&&!l)leftUntil=now+155;
   if(right&&!r)rightUntil=now+155;
   if((left&&!l)||(right&&!r))clickPending=true;
  }
  SyncCaps(now);
  l=left;r=right;prev=p;
  var interval=TimeSpan.FromMilliseconds(now-recent>1200?20:16);if(timer.Interval!=interval)timer.Interval=interval;
  if(now-recent<1200||now-lastRedraw>=50){Draw(now);lastRedraw=now;}
 }
 Border leftKey,rightKey;
 long chordAt,changedAt;
 bool held;
 Point Center(Border k)=>k.TranslatePoint(new Point(k.Width/2,k.Height/2),c);
 void Draw(long now)
 {
  bool mouseActive=lastMouse>lastTap&&(now-lastMouse<540||l||r);
  if(pressed.Count>=2){
   var left=pressed.MinBy(k=>Center(k).X);
   var right=pressed.MaxBy(k=>Center(k).X);
   if(leftKey==null)chordAt=now;
   if(leftKey!=left||rightKey!=right||queuedKey!=null)changedAt=now;
   leftKey=left;rightKey=right;
   held=false;activeKey=queuedKey=null;clickPending=false;
   if(clip!="idle")Play("idle",now);
  }
  else if(leftKey!=null&&now-chordAt>=185){
   leftKey=rightKey=null;
   if(pressed.Count==1){
    activeKey=pressed.First();queuedKey=null;
    Play(Center(activeKey).X<479?"key_left":"key_right",now-160);
   }
  }
  bool chord=leftKey!=null;
  if(activeKey!=null&&pressed.Contains(activeKey)&&now-clipStarted>=160){
   clipStarted=now-160;held=true;
   if(queuedKey==activeKey)queuedKey=null;
  }else if(held){
   held=false;clipStarted=now-260;
  }
  if(!chord&&pressed.Count==1&&activeKey!=pressed.First()&&queuedKey!=null){
   activeKey=null;Play("idle",now);
  }
  bool keyClip=clip=="key_left"||clip=="key_right";
  if(keyClip&&ClipFinished(now))
  {
   activeKey=null;
   Play("idle",now);
   keyClip=false;
  }

  if(!chord&&!keyClip&&queuedKey!=null)
  {
   activeKey=queuedKey;
   queuedKey=null;
   var target=activeKey.TranslatePoint(new Point(activeKey.Width/2,activeKey.Height/2),c);
   Play(target.X<479?"key_left":"key_right",now);
   keyClip=true;
   clickPending=false;
  }

  if(!chord&&!keyClip)
  {
   if(mouseActive)
   {
    if(!clip.StartsWith("mouse_")||clip=="mouse_stow")Play("mouse_reach",now);
    else if(ClipFinished(now))
    {
     if(clickPending)
     {
      clickPending=false;
      Play("mouse_click",now);
     }
     else if(now-lastMouse<185)Play("mouse_move",now);
     else if(clip=="mouse_click"||clip=="mouse_move")Play("mouse_reach",now-300);
    }
   }
   else if(clip.StartsWith("mouse_"))
   {
    if(clip=="mouse_click"&&!ClipFinished(now)){}
    else if(clip!="mouse_stow")Play("mouse_stow",now);
    else if(ClipFinished(now))Play("idle",now);
   }
  }

  if(clip=="mouse_click"&&(l||r)&&now-clipStarted>=70){
   clipStarted=now-70;mouseHeld=true;
  }else if(mouseHeld){
   if(clip=="mouse_click")clipStarted=now-180;
   mouseHeld=false;
  }
  frameId=FrameAt(now);
  if(chord){
   var age=now-chordAt;
   frameId=age<45?"B11":age<100?"B22":now-changedAt<65?(changedAt%2==0?"B23":"B32"):"B33";
  }
  workPose.Source=chord?ChordPose(frameId):workFrames[frameId];
  var cue=cues.GetValueOrDefault(frameId);
  shownKey=cue=="key_down_viewer_left"||cue=="key_down_viewer_right"?activeKey:null;
  foreach(var key in layout.Values)
  {
   bool down=key==shownKey||pressed.Contains(key)||pulse.GetValueOrDefault(key)>now;
   if(down!=(key.RenderTransform is TranslateTransform)){
    key.RenderTransform=down?new TranslateTransform(0,-4):Transform.Identity;
    key.BorderThickness=down?new Thickness(1.5):new Thickness(1.5,4.5,1.5,1.5);
   }
   if(key.Child is TextBlock letter)letter.Foreground=ink;
   var brush=down?pressedColor:(Brush)key.Tag;
   if(key.Background!=brush)key.Background=brush;
  }

  var shift=new Vector();
  if(chord){
   var a=Center(leftKey);var b=Center(rightKey);
   var midpoint=new Point((a.X+b.X)/2,(a.Y+b.Y)/2);
   double weight=frameId=="B11"?.35:frameId=="B22"?.75:1;
   shift=(midpoint-new Point(AnchorX+(278-362)*Scale,AnchorY+(671-704)*Scale))*weight;
  }
  else if(activeKey!=null)
  {
   var target=activeKey.TranslatePoint(new Point(activeKey.Width/2,activeKey.Height/2),c);
   double pawX=clip=="key_left"?174:365;
   double weight=frameId.EndsWith("03")?1:frameId.EndsWith("02")?.72:frameId.EndsWith("01")?.35:0;
   shift=(target-new Point(AnchorX+(pawX-362)*Scale, AnchorY+(671-704)*Scale))*weight;
  }
  else if(frameId.StartsWith("M"))
  {
   double weight=frameId=="M01"||frameId=="M06"?.45:1;
   // Keep the paw anchored to the palm rest across the different reach poses.
   var (px,py)=frameId switch{
    "M03"=>(111,607),"M04"=>(174,636),"M05"=>(171,630),_=>(180,593)
   };
   var rest=new Point(229+mx,303+my);
   shift=(rest-new Point(AnchorX+(px-362)*Scale,AnchorY+(py-704)*Scale))*weight;
  }
  body.X=shift.X;
  body.Y=shift.Y;
  bool contact=cue=="mouse_button_down";
  bool downLeft=l||now<leftUntil||(contact&&leftUntil>rightUntil);
  bool downRight=r||now<rightUntil||(contact&&rightUntil>leftUntil);
  leftClick.Opacity=downLeft?.78:0;
  rightClick.Opacity=downRight?.78:0;
  double mousePress=downLeft||downRight||contact?4:0;
  if(frameId.StartsWith("M"))body.Y+=mousePress;
  At(mouse,184+mx,275+my+mousePress);

  MaskBody();
 }
}

