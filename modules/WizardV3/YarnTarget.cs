using System;using System.Runtime.CompilerServices;using System.Windows;using System.Windows.Controls;using System.Windows.Media;using System.Windows.Media.Imaging;using System.Windows.Shapes;
namespace Doulong.WizardV3;
public static class YarnTarget{
 sealed record Marker(double X,double Y,double Rx,double Ry);
 static readonly ConditionalWeakTable<BitmapSource,Marker> Map=new();
 // Centers and silhouette half-extents on the post-fit, unmirrored 192x208 PNG cels (not source sheets).
 static readonly int[,,] Bounds={
 {{52,187,15,12},{248-192,185,16,13},{460-384,134,13,12},{644-576,127,13,12},{833-768,123,14,13},{1034-960,130,13,12}},
 {{61,183,16,14},{247-192,187,16,14},{460-384,137,14,13},{641-576,125,14,13},{833-768,120,14,13},{1030-960,141,13,12}},
 {{68,124,12,11},{263-192,123,12,11},{453-384,125,12,11},{644-576,123,12,11},{838-768,122,12,11},{1029-960,123,12,11}},
 {{67,127,12,11},{256-192,128,12,11},{447-384,127,12,11},{642-576,128,12,11},{834-768,127,12,11},{1028-960,128,12,11}}};
 internal static void Remember(BitmapSource img,string file,int index,bool mirror,bool wet){
  if(img.PixelWidth!=192||img.PixelHeight!=208||index<0||index>=6)return;
  int key=file=="Doulong-Yarn-Invite-Frames.png"?(wet?1:0):file=="Doulong-Yarn-Walk-Frames.png"?(wet?3:2):-1;if(key<0)return;
  Map.GetValue(img,_=>new Marker(mirror?192-Bounds[key,index,0]:Bounds[key,index,0],Bounds[key,index,1],Bounds[key,index,2],Bounds[key,index,3]));
 }
 static bool Geometry(Image image,out Point p,out Size radius){
  p=default;radius=default;
  if(image.Source is not BitmapSource img||!Map.TryGetValue(img,out var m)||image.ActualWidth<=0||image.ActualHeight<=0)return false;
  var s=Math.Min(image.ActualWidth/192,image.ActualHeight/208);
  p=new Point((image.ActualWidth-192*s)/2+m.X*s,(image.ActualHeight-208*s)/2+m.Y*s);
  radius=new Size(Math.Max(7,m.Rx*s+2.5),Math.Max(7,m.Ry*s+2.5));
  return true;
 }
 public static int Hit(Image image,System.Drawing.Point screen){
  if(!Geometry(image,out var c,out var r))return -1;
  if(PresentationSource.FromVisual(image)==null)return -1;
  var p=image.PointFromScreen(new Point(screen.X,screen.Y));
  var x=(p.X-c.X)/r.Width;var y=(p.Y-c.Y)/r.Height;
  return x*x+y*y<=1?1:0;
 }
 public static void Ring(Image image,Canvas overlay,Ellipse ring){
  if(!Geometry(image,out var c,out var r))return;
  var p=image.TranslatePoint(c,overlay);
  ring.Width=2*r.Width;ring.Height=2*r.Height;
  Canvas.SetLeft(ring,p.X-r.Width);Canvas.SetTop(ring,p.Y-r.Height);
 }
}
