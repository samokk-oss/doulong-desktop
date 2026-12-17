using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed partial class PetWindow
{
    private readonly record struct YarnWetPair(Point Far,Point Near);
    // Coordinates measured on the normalized 192 × 208 frame, not the overlay/window.
    // The first two standing frames are still picking the ball up.
    private static readonly YarnWetPair[] HoldingWetEyes={
        new(new Point(46,126),new Point(95,136)),
        new(new Point(47,130),new Point(89,141)),
        new(new Point(43,115),new Point(91,122)),
        new(new Point(46,99),new Point(93,113)),
        new(new Point(49,93),new Point(94,109)),
        new(new Point(45,100),new Point(106,110))
    };
    private static readonly YarnWetPair[] WalkingWetEyes={
        new(new Point(45,102),new Point(89,117)),
        new(new Point(45,102),new Point(88,117)),
        new(new Point(46,104),new Point(88,117)),
        new(new Point(45,108),new Point(89,121)),
        new(new Point(47,105),new Point(93,118)),
        new(new Point(46,105),new Point(92,118))
    };

    private static Frame?[] ReadWetYarnInvitation(string atlas,bool right=false,bool walking=false)
    {
        var frames=ReadBodyStrip(atlas,right,maxHeight:187);
        for(int i=0;i<frames.Length;i++){
            if((!walking&&i<2)||frames[i] is not Frame raw)continue;
            var pair=(walking?WalkingWetEyes:HoldingWetEyes)[i];
            var layer=new DrawingVisual();
            using(var d=layer.RenderOpen()){
                d.DrawImage(raw.Bitmap,new System.Windows.Rect(0,0,192,208));
                if(right)d.PushTransform(new MatrixTransform(-1,0,0,1,192,0));
                if(!walking&&i==5){
                    // Eyes are closed on the final stand pose: keep them closed.
                    YarnTearDrop(d,pair.Far,-1,.85);
                    YarnTearDrop(d,pair.Near,1,.90);
                }else{
                    YarnEyePool(d,pair.Far,7,-1);
                    YarnEyePool(d,pair.Near,8,1);
                }
                if(right)d.Pop();
            }
            var bitmap=new RenderTargetBitmap(192,208,96,96,PixelFormats.Pbgra32);
            bitmap.Render(layer);bitmap.Freeze();
            frames[i]=new Frame(bitmap,raw.DurationMs,raw.AlphaBottom);
        }
        return frames;
    }

    private static void YarnEyePool(DrawingContext d,Point at,double w,int outer)
    {
        // Pale-blue meniscus within the lower iris plus a small glassy bead.
        var shape=new StreamGeometry();
        using(var s=shape.Open()){
            s.BeginFigure(new Point(at.X-w,at.Y-2.1),true,true);
            s.QuadraticBezierTo(new Point(at.X-1,at.Y+1.6),new Point(at.X+w,at.Y-3.2),true,false);
            s.QuadraticBezierTo(new Point(at.X+w-.1,at.Y+.8),new Point(at.X+2.1,at.Y+2.2),true,false);
            s.QuadraticBezierTo(new Point(at.X-w+1.7,at.Y+3.1),new Point(at.X-w,at.Y-2.1),true,false);
        }
        shape.Freeze();
        var fill=new LinearGradientBrush(Color.FromArgb(230,249,253,255),Color.FromArgb(225,129,203,255),90);
        fill.Freeze();
        d.DrawGeometry(fill,new Pen(new SolidColorBrush(Color.FromArgb(178,117,91,159)),.72),shape);
        d.DrawEllipse(Brushes.White,null,new Point(at.X+outer*(w-2.2),at.Y-.8),1.35,1.05);
        YarnTearDrop(d,new Point(at.X+outer*(w-.65),at.Y+1.4),outer,.65);
    }

    private static void YarnTearDrop(DrawingContext d,Point p,int outward,double scale)
    {
        var shape=new StreamGeometry();
        using(var c=shape.Open()){
            c.BeginFigure(p,true,true);
            c.BezierTo(new Point(p.X+outward*1.4*scale,p.Y-.25*scale),new Point(p.X+outward*5.5*scale,p.Y+3.5*scale),
                new Point(p.X+outward*4.0*scale,p.Y+5.9*scale),true,false);
            c.BezierTo(new Point(p.X+outward*2.3*scale,p.Y+7.4*scale),new Point(p.X-outward*.8*scale,p.Y+4.1*scale),p,true,false);
        }
        shape.Freeze();
        d.DrawGeometry(new SolidColorBrush(Color.FromArgb(228,172,221,255)),
            new Pen(new SolidColorBrush(Color.FromArgb(180,125,106,169)),.70),shape);
        d.DrawEllipse(Brushes.White,null,new Point(p.X+outward*2.2*scale,p.Y+2.5*scale),.8*scale,1.15*scale);
    }
}
