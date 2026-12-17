using System;

namespace Doulong;

internal static class ThinkingPlayback
{
    internal const int TrackMs=1160;
    internal static readonly int[] FramesMs={280,220,470,150,460,510};
    internal static double Dot(long elapsed,int index)
    {
        double age=((Math.Max(0,elapsed)-index*142)%TrackMs+TrackMs)%TrackMs;
        double f=age<145?age/145:age<450?1:age<720?(720-age)/270:0;
        f=Math.Clamp(f,0,1);
        return f*f*(3-2*f);
    }
    internal static int Frame(long time)
    {
        long t=Math.Max(0,time);
        int pass=0;foreach(int d in FramesMs)pass+=d;
        if(t>=pass){
            t-=pass;int loop=0;for(int i=2;i<FramesMs.Length;i++)loop+=FramesMs[i];
            t=FramesMs[0]+FramesMs[1]+t%loop;
        }
        for(int i=0;i<FramesMs.Length;i++){if(t<FramesMs[i])return i;t-=FramesMs[i];}
        return FramesMs.Length-1;
    }
    internal static double TipX(double headX,double width)=>
        width<60?Math.Max(0,width*.5):Math.Clamp(headX,24,width-24);
}
