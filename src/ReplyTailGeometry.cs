using System;

namespace Doulong;

internal static class ReplyTailGeometry
{
    // The base must stay on the flat border, outside both rounded corners and the scrollbar.
    // Both cubic sides use matching vertical coordinates. At every in-between height they are
    // separated by (right-left)*(1-t)^2*(1+2*t), so leaning toward either edge cannot fold the tail.
    public static bool TryCreate(double windowWidth,double cardWidth,double desiredTip,
        out (double Left,double Right,double Tip) geometry)
    {
        geometry=default;
        const double baseHalf=12, flatInset=33;
        if(!double.IsFinite(windowWidth)||!double.IsFinite(cardWidth)||!double.IsFinite(desiredTip)||
            windowWidth<2*(flatInset+baseHalf)||cardWidth<2*(flatInset+baseHalf)||cardWidth>windowWidth)return false;
        double tip=Math.Clamp(desiredTip,3,windowWidth-3);
        double center=Math.Clamp(tip,flatInset+baseHalf,cardWidth-flatInset-baseHalf);
        geometry=(center-baseHalf,center+baseHalf,tip);
        return true;
    }
}
