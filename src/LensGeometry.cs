using System;
namespace Doulong;
internal static class LensGeometry {
    internal static bool Map(double x,double y,int left,int top,int w,int h,out (int X,int Y) p) {
        p=default;
        if(!double.IsFinite(x)||!double.IsFinite(y)||x<.02||x>.98||y<.02||y>.98||w<128||h<80||w>8192||h>8192)return false;
        p=(left+(int)Math.Round(x*(w-1)),top+(int)Math.Round(y*(h-1)));return true;
    }
    internal static bool ChooseGlance(bool enabled,bool supported,int coin)=>enabled&&supported&&coin==1;
    internal static double Fade(long age)=>age<0||age>=6200?0:age<180?.25+.75*age/180:age<=5400?1:(6200-age)/800d;
}
