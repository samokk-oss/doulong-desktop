using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed partial class PetWindow
{
    private static readonly int[] UpPounceRegistration={267,243,239,272,251,239};
    private const string UpPounceAtlas="Doulong-Up-Jump-Frames.png";
    // The six mouth positions in the original 512px cells. The six drawings
    // already contain the head lift, paw spread, pads and landing; do not transform those.
    private static readonly (int X,int Y)[] PounceMouths={
        (266,182),(249,168),(238,149),(270,136),(253,160),(237,184)
    };
    private Frame?[]? _sadPounceFrames;

    private static void DrawWorriedPounceMouth(DrawingContext dc,BitmapSource crop,int cellLeft,int cellTop,
        int slot,double left,double top,double scale)
    {
        var mouth=PounceMouths[slot];
        double cx=mouth.X-cellLeft,cy=mouth.Y-cellTop;
        if(cx<32||cy<16||cx+32>=crop.PixelWidth||cy+17>=crop.PixelHeight)return;
        var colors=new byte[4];
        crop.CopyPixels(new Int32Rect((int)cx,(int)cy+15,1,1),colors,4,0);
        if(colors[3]<245||colors[2]<220)return;
        var fur=Color.FromRgb(colors[2],colors[1],colors[0]);
        var softEdge=new RadialGradientBrush{
            MappingMode=BrushMappingMode.RelativeToBoundingBox,Center=new Point(.5,.5),GradientOrigin=new Point(.5,.5),
            RadiusX=.5,RadiusY=.5,GradientStops=new GradientStopCollection{new(fur,0),new(fur,.80),new(Color.FromArgb(0,fur.R,fur.G,fur.B),1)}
        };
        var ink=new SolidColorBrush(Color.FromRgb(62,47,59));
        var outline=new Pen(ink,3.0){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,left+cx*scale,top+cy*scale));
        dc.DrawEllipse(softEdge,null,new Point(0,0),33,12.8);
        // Low-to-high effort: a knitted pout, then a tiny open effort mouth, then a pout again.
        if(slot is 2 or 3 or 4)
        {
            double w=slot==3?9.0:7.3;
            var mouthShape=new StreamGeometry();
            using(var g=mouthShape.Open()){
                g.BeginFigure(new Point(-w,3),true,true);
                g.BezierTo(new Point(-w*.58,-5.5),new Point(w*.54,-6.8),new Point(w,2),true,false);
                g.QuadraticBezierTo(new Point(w*.14,8),new Point(-w,3),true,false);
            }
            dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(112,72,91)),outline,mouthShape);
        }
        else
        {
            var pout=new StreamGeometry();
            using(var g=pout.Open()){
                g.BeginFigure(new Point(-12,3.1),false,false);
                g.BezierTo(new Point(-8,-1.4),new Point(-3,-1.6),new Point(0,-.5),true,false);
                g.BezierTo(new Point(4,-1.8),new Point(8,-.9),new Point(12,3.1),true,false);
            }
            dc.DrawGeometry(null,outline,pout);
        }
        dc.Pop();
    }

    private static Frame?[] ReadPounceStrip(bool worried)=>
        ReadBodyStrip(UpPounceAtlas,registrationX:UpPounceRegistration,drawWorriedPounce:worried);

    private Frame PouncePose(int frame,bool worried)
    {
        var strip=worried?(_sadPounceFrames??=ReadPounceStrip(true)):_jumpFrames;
        return (frame>=0&&frame<strip.Length?strip[frame]:null)??_strips["look"][0];
    }

    internal static int CheckWorriedPounceArt()
    {
        var original=ReadPounceStrip(false);var worried=ReadPounceStrip(true);
        byte[] normal=new byte[192*208*4],sad=new byte[normal.Length];
        for(int i=0;i<6;i++)
        {
            if(original[i] is not Frame a||worried[i] is not Frame b||a.AlphaBottom!=b.AlphaBottom)return 232;
            a.Bitmap.CopyPixels(normal,192*4,0);b.Bitmap.CopyPixels(sad,192*4,0);
            int changes=0,loX=192,loY=208,hiX=-1,hiY=-1;
            for(int p=0;p<normal.Length;p+=4)
            {
                if(Math.Abs(normal[p+3]-sad[p+3])>18)return 233;
                if(normal[p]==sad[p]&&normal[p+1]==sad[p+1]&&normal[p+2]==sad[p+2])continue;
                int x=p/4%192,y=p/4/192;changes++;
                loX=Math.Min(loX,x);loY=Math.Min(loY,y);hiX=Math.Max(hiX,x);hiY=Math.Max(hiY,y);
            }
            if(changes is <35 or >550||hiX-loX>42||hiY-loY>20)return 234+i;
        }
        return 0;
    }
}
