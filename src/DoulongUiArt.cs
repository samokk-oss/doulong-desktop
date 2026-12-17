using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;
internal static class DoulongUiArt
{
    private static readonly Lazy<BitmapSource[]> Icons=new(LoadIcons);
    private static readonly Lazy<Brush> Paper=new(LoadPaper);
    private static BitmapSource? Load(string name)
    {
        try{
            string file=Path.Combine(AppContext.BaseDirectory,"Art","ui",name);
            if(!File.Exists(file))return null;
            using var stream=File.OpenRead(file);
            var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
            var frame=decoder.Frames[0];frame.Freeze();return frame;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException){return null;}
    }
    internal static BitmapSource? Icon(int index)=>index>=0&&index<Icons.Value.Length?Icons.Value[index]:null;
    private static BitmapSource[] LoadIcons(){
        var source=Load("Doulong-Toolbar-Icons.png");
        if(source is null||source.PixelWidth<300||source.PixelHeight<200)return Array.Empty<BitmapSource>();
        int w=source.PixelWidth/3,h=source.PixelHeight/2;
        var pixels=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        var icons=new BitmapSource[6];
        for(int i=0;i<icons.Length;i++){
            int x=i%3*w,y=i/3*h;int stride=w*4;var tile=new byte[stride*h];
            pixels.CopyPixels(new Int32Rect(x,y,w,h),tile,stride,0);
            int l=w,t=h,r=0,b=0;
            for(int v=0;v<h;v++)for(int u=0;u<w;u++){
                if(tile[v*stride+u*4+3]<225)continue;
                l=Math.Min(l,u);t=Math.Min(t,v);r=Math.Max(r,u);b=Math.Max(b,v);
            }
            if(r>=l&&b>=t){
                l=Math.Max(0,l-9);t=Math.Max(0,t-9);r=Math.Min(w-1,r+9);b=Math.Min(h-1,b+9);
            }else{l=0;t=0;r=w-1;b=h-1;}
            var crop=new CroppedBitmap(source,new Int32Rect(x+l,y+t,r-l+1,b-t+1));crop.Freeze();icons[i]=crop;
        }
        return icons;
    }
    internal static Brush Page=>Paper.Value;
    private static Brush LoadPaper(){
        var color=new SolidColorBrush(Color.FromRgb(255,249,236));color.Freeze();
        var paper=Load("Doulong-Notebook-Paper.png");if(paper is null)return color;
        var canvas=new DrawingGroup();
        using(var draw=canvas.Open()){
            var area=new Rect(0,0,500,333);
            draw.DrawRectangle(color,null,area);
            draw.PushOpacity(.64);draw.DrawImage(paper,area);draw.Pop();
        }
        canvas.Freeze();
        var brush=new DrawingBrush(canvas){Stretch=Stretch.Fill};
        brush.Freeze();return brush;
    }
}
