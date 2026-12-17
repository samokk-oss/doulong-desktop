using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly Image[] _playSprites={new(){IsHitTestVisible=false,Stretch=Stretch.Uniform},new(){IsHitTestVisible=false,Stretch=Stretch.Uniform}};
    private BitmapSource?[] _playArt=new BitmapSource?[4];
    private RotateTransform? _rollingYarn;

    private static BitmapSource?[] ReadPlayArt()=>ReadPlayAtlas("Doulong-Interaction-Art.png");
    private static BitmapSource?[] ReadPlayAtlas(string atlasName)
    {
        string file=Path.Combine(AppContext.BaseDirectory,"Art","interactions",atlasName);
        try
        {
            using var input=File.OpenRead(file);
            var atlas=new FormatConvertedBitmap(BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad),PixelFormats.Bgra32,null,0);
            int w=atlas.PixelWidth/2,h=atlas.PixelHeight/2;
            if(w<100||h<100||w>1100||h>1100)return new BitmapSource?[4];
            var answer=new BitmapSource?[4];
            int stride=w*4;
            var pixels=new byte[stride*h];
            foreach(int i in new[]{0,3}){
                int x0=(i%2)*w,y0=(i/2)*h,left=w,right=-1,top=h,bottom=-1;
                atlas.CopyPixels(new Int32Rect(x0,y0,w,h),pixels,stride,0);
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(pixels[y*stride+x*4+3]>35){
                    left=Math.Min(left,x);top=Math.Min(top,y);right=Math.Max(right,x);bottom=Math.Max(bottom,y);
                }
                if(right-left<45||bottom-top<45||left<4||top<4||right>w-5||bottom>h-5)continue;
                left-=3;top-=3;right+=3;bottom+=3;
                var crop=new CroppedBitmap(atlas,new Int32Rect(x0+left,y0+top,right-left+1,bottom-top+1));
                crop.Freeze();answer[i]=crop;
            }
            return answer;
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException){return new BitmapSource?[4];}
    }
    private void ConfigurePlayArt()
    {
        _playArt=ReadPlayArt();
        _playLayer.Children.Add(_playMarker);
        foreach(var img in _playSprites){
            img.RenderTransformOrigin=new Point(.5,.5);
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            _playLayer.Children.Add(img);
        }
    }

    private static double Smooth(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    private void Sprite(int slot,int asset,double cx,double cy,double size,double alpha,double angle)
    {
        var img=_playSprites[slot];img.Source=_playArt[asset];
        img.Width=size;img.Height=size;img.Opacity=Math.Clamp(alpha,0,1);img.Visibility=img.Source is null?Visibility.Collapsed:Visibility.Visible;
        img.RenderTransform=new RotateTransform(angle);
        Canvas.SetLeft(img,cx-size/2);Canvas.SetTop(img,cy-size/2);
    }

    private void PaintPlayArt(long now)
    {
        double f=Math.Clamp((now-_playStart)/(double)Math.Max(1,_playEnds-_playStart),0,1);
        double unit=Math.Clamp(ActualWidth*.30,19,55), x=ActualWidth, y=ActualHeight;
        _playSprites[0].Visibility=_playSprites[1].Visibility=Visibility.Collapsed;
        _playMarker.Visibility=Visibility.Collapsed;
        if(_play==Game.Caught){
            double t=_yarn?.PlayTime??0;
            double side=_yarn?.Facing>0?1:-1;
            double roll=0; for(int tap=0;tap<3;tap++){double contact=(t-(.72+tap*.36))/.26;if(contact>=0 && contact<=1)roll=Math.Sin(Math.PI*contact);}
            double px=x*(.50+side*.217)+side*roll*x*.10;
            double py=y-PlayBallSize*.55-6*Math.Abs(roll);
            double fade=1-Smooth((t-1.87)/.40);
            Sprite(0,3,px,py,PlayBallSize,fade,side*(20+100*roll));
            if(t>.25)Sprite(1,0,x*(.46-side*.06),y*(.31-.12*Smooth((t-.25)/1.5)),unit*.47,Math.Sin(Math.PI*Math.Clamp((t-.25)/1.8,0,1))*.84,-side*13);
            return;
        }
        double rise=Smooth(f),grow=1+0.14*Math.Sin(8*f)*Math.Exp(-2*f);
        Sprite(0,0,x*(.41-.075*rise),y*(.31-.22*rise),unit*grow,Math.Min(1,f*8)*(1-Smooth((f-.64)/.35)),-12+20*rise);
        if(f>.18)Sprite(1,0,x*(.60+.04*rise),y*(.34-.25*rise),unit*.53,Math.Sin(Math.PI*Math.Clamp((f-.18)/.82,0,1))*.8,16);
        if(_playArt[0] is null)
        {
            _playMarker.Visibility=Visibility.Visible;_playMarker.Text="♥";_playMarker.Foreground=Tone(211,75,141);
            _playMarker.FontSize=unit*.62;_playMarker.Opacity=1-f;
            Canvas.SetLeft(_playMarker,x*.4);Canvas.SetTop(_playMarker,y*(.24-.14*f));
        }
    }

    internal static int CheckPlayArt()
    {
        var icons=ReadPlayArt();
        foreach(int i in new[]{0,3})if(icons[i] is not BitmapSource icon||!icon.IsFrozen||icon.PixelWidth<75||icon.PixelHeight<75)return 25;
        return 0;
    }
}