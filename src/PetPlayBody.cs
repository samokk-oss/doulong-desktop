using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal sealed partial class PetWindow
{
    private Frame?[][] _poseStrips=Array.Empty<Frame?[]>();
    private bool _playingBody;
    private Frame?[] _jumpFrames=Array.Empty<Frame?>();
    private int _lastPose=-1,_lastStrip=-1;

    private static readonly string[] BodyAtlases={
        "Doulong-Pat-Frames.png","Doulong-Yarn-Frames.png"
    };
    private readonly record struct PoseCue(int Until,int Frame);
    private static readonly PoseCue[][] BodyTiming={
        new PoseCue[]{new(100,0),new(240,1),new(420,2),new(780,3),new(1070,4),new(1430,5),new(1610,-1)},
        new PoseCue[]{new(120,0),new(255,1),new(490,2),new(720,3),new(890,4),new(1080,3),new(1250,4),new(1460,3),new(1650,4),new(2200,5),new(2350,-1)}
    };

    private static Frame?[] ReadBodyStrip(string file,bool faceRight=false,int[]? registrationX=null,int maxHeight=192,bool drawWorriedPounce=false)
    {
        var result=new Frame?[6];
        int[] cellLeft=new int[6];
        int[] cellTop=new int[6];
        var atlas=ReadBodyPoseCrops(file,cellLeft,cellTop);
        if(!atlas.Any(p=>p is not null))return result;
        // A single fixed, uniform pixel scale for the entire strip: drawings do the acting.
        const int w=192,h=208;
        var widths=atlas.OfType<BitmapSource>().Select(p=>p.PixelWidth);
        var heights=atlas.OfType<BitmapSource>().Select(p=>p.PixelHeight);
        double factor=Math.Min(178.0/widths.Max(),(double)maxHeight/heights.Max());
        for(int i=0;i<atlas.Length;i++){
            if(atlas[i] is not BitmapSource crop)continue;
            var drawing=new DrawingVisual();
            double width=crop.PixelWidth*factor,height=crop.PixelHeight*factor;
            using(var dc=drawing.RenderOpen()){
                if(faceRight)dc.PushTransform(new MatrixTransform(-1,0,0,1,w,0)); // orientation only
                double left=registrationX is null?(w-width)*.5:w*.51-(registrationX[i]-cellLeft[i])*factor;
                double top=h-5-height;
                dc.DrawImage(crop,new System.Windows.Rect(left,top,width,height));
                if(drawWorriedPounce)DrawWorriedPounceMouth(dc,crop,cellLeft[i],cellTop[i],i,left,top,factor);
                if(faceRight)dc.Pop();
            }
            var normalized=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
            normalized.Render(drawing);normalized.Freeze();
            result[i]=new Frame(normalized,100,AlphaBottom(normalized));
        }
        return result;
    }

    // Keep only the character's connected silhouette, not stray colored alpha flecks.
    private static BitmapSource?[] ReadBodyPoseCrops(string filename,int[] cellLeft,int[] cellTop)
    {
        var answer=new BitmapSource?[6];
        try{
            string file=Path.Combine(AppContext.BaseDirectory,"Art","interactions",filename);
            using var input=File.OpenRead(file);
            var atlas=new FormatConvertedBitmap(BitmapFrame.Create(input,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad),PixelFormats.Bgra32,null,0);
            int width=atlas.PixelWidth/3,height=atlas.PixelHeight/2;
            if(width<100 || height<100 || width>1100 || height>1100)return answer;
            int stride=width*4,count=width*height;
            for(int i=0;i<6;i++){
                byte[] pixels=new byte[count*4]; bool[] seen=new bool[count]; int[] queue=new int[count];
                int[] best=Array.Empty<int>();
                atlas.CopyPixels(new Int32Rect(i%3*width,i/3*height,width,height),pixels,stride,0);
                for(int j=0;j<count;j++){
                    if(seen[j] || pixels[j*4+3]<94)continue;
                    int read=0,write=0; queue[write++]=j;seen[j]=true;
                    while(read<write){
                        int k=queue[read++],x=k%width,y=k/width;
                        for(int yy=Math.Max(0,y-1);yy<=Math.Min(height-1,y+1);yy++)
                        for(int xx=Math.Max(0,x-1);xx<=Math.Min(width-1,x+1);xx++){
                            int n=yy*width+xx;
                            if(seen[n] || pixels[n*4+3]<94)continue;
                            seen[n]=true;queue[write++]=n;
                        }
                    }
                    if(write>best.Length)best=queue.AsSpan(0,write).ToArray();
                }
                if(best.Length<count*.13)continue;
                bool[] keep=new bool[count];
                int left=width-1,right=0,top=height-1,bottom=0;
                foreach(int k in best){
                    int x=k%width,y=k/width;
                    int x0=Math.Max(0,x-2),x1=Math.Min(width-1,x+2),y0=Math.Max(0,y-2),y1=Math.Min(height-1,y+2);
                    left=Math.Min(left,x0);right=Math.Max(right,x1);top=Math.Min(top,y0);bottom=Math.Max(bottom,y1);
                    for(int yy=y0;yy<=y1;yy++)for(int xx=x0;xx<=x1;xx++)keep[yy*width+xx]=true;
                }
                for(int j=0;j<count;j++)if(!keep[j])pixels[j*4+3]=0;
                var cleaned=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,pixels,stride);
                var snapshot=new CroppedBitmap(cleaned,new Int32Rect(left,top,right-left+1,bottom-top+1));
                snapshot.Freeze();answer[i]=snapshot;cellLeft[i]=left;cellTop[i]=top;
            }
        }catch(Exception e) when(e is IOException or UnauthorizedAccessException or NotSupportedException or FileFormatException){}
        return answer;
    }

    private static int FrameAt(PoseCue[] sequence,int elapsed)
    {
        foreach(var cue in sequence)if(elapsed<cue.Until)return cue.Frame;
        return -1;
    }

    internal static int CheckNewBodyArt()
    {
        const int n=192*208*4;
        byte[] pixels=new byte[n],mirrorPixels=new byte[n];
        for(int i=0;i<BodyAtlases.Length;i++){
            var strip=ReadBodyStrip(BodyAtlases[i]);
            var distinct=new HashSet<string>();
            foreach(var pose in strip){
                if(pose is not Frame f || f.AlphaBottom<197 || f.AlphaBottom>207 || !f.Bitmap.IsFrozen)return 28+i;
                f.Bitmap.CopyPixels(pixels,192*4,0);
                distinct.Add(Convert.ToHexString(SHA256.HashData(pixels)));
            }
            if(distinct.Count!=6)return 32+i;
            var frames=new HashSet<int>();
            for(int ms=0;ms<BodyTiming[i][^1].Until;ms+=32)frames.Add(FrameAt(BodyTiming[i],ms));
            if(!Enumerable.Range(0,6).All(frames.Contains) || FrameAt(BodyTiming[i],0)!=0 ||
               FrameAt(BodyTiming[i],BodyTiming[i][^1].Until)!=-1)return 36+i;
            if(i==1){
                var mirrored=ReadBodyStrip(BodyAtlases[i],true);
                for(int j=0;j<6;j++){
                    if(mirrored[j] is not Frame f || f.AlphaBottom!=strip[j]!.Value.AlphaBottom)return 40;
                    strip[j]!.Value.Bitmap.CopyPixels(pixels,192*4,0);
                    f.Bitmap.CopyPixels(mirrorPixels,192*4,0);
                    int diff=0;
                    for(int y=0;y<208;y++)for(int x=0;x<192;x++)
                        diff+=Math.Abs(pixels[(y*192+x)*4+3]-mirrorPixels[(y*192+191-x)*4+3]);
                    if(diff>n/2)return 41;
                }
            }
        }
        var jump=ReadBodyStrip("Doulong-Up-Jump-Frames.png",registrationX:new[]{267,243,239,272,251,239});
        var jumpUnique=new HashSet<string>();
        int[] pink=new int[6];
        for(int j=0;j<6;j++){
            if(jump[j] is not Frame frame || !frame.Bitmap.IsFrozen || frame.AlphaBottom<197 || frame.AlphaBottom>207)return 45;
            frame.Bitmap.CopyPixels(pixels,192*4,0);
            jumpUnique.Add(Convert.ToHexString(SHA256.HashData(pixels)));
            for(int i=0;i<pixels.Length;i+=4)
                if(pixels[i+3]>210 && pixels[i+2]>220 && pixels[i+1]<205 && pixels[i+2]-pixels[i]>29 && pixels[i+2]-pixels[i+1]>40)pink[j]++;
        }
        if(jumpUnique.Count!=6 || pink[3]<45 || pink[4]<45)return 46;

        return CheckWorriedPounceArt();
    }

    private void ConfigurePlayBody()
    {
        _poseStrips=new[]{ReadBodyStrip(BodyAtlases[0]),ReadBodyStrip(BodyAtlases[1]),ReadBodyStrip(BodyAtlases[1],true)};
        _jumpFrames=ReadPounceStrip(false);
        RenderOptions.SetBitmapScalingMode(_pet,BitmapScalingMode.HighQuality);
        _carryArt=ReadBodyStrip(CarryAtlas,maxHeight:178);
        _thinkFrames=ReadBodyStrip(ThinkAtlas);
        _pet.RenderTransform=_footShift;
    }

    private void PaintPlayBody(long now)
    {
        int strip=_play switch { Game.Pat=>0,Game.Caught=>_yarn?.Facing>0?2:1,_=>-1 };
        int elapsed=_play==Game.Caught?(int)((_yarn?.PlayTime??0)*1000):Math.Max(0,(int)(now-_playStart));
        int pose=strip>=0?FrameAt(BodyTiming[Math.Min(strip,1)],elapsed):-1;
        if(_playingBody && _lastPose==pose && _lastStrip==strip)return;
        _playingBody=true;_lastPose=pose;_lastStrip=strip;
        var frame=pose>=0?_poseStrips[strip][pose]:null;
        SetRenderedFrame(frame??_strips["idle"][0]);
    }

    private void ResetBodyPlay()
    {
        _playingBody=false;_lastPose=_lastStrip=-1;
    }
}
