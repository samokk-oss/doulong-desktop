using System;

namespace Doulong;

internal readonly record struct YarnLaneCrossing(double FromX,double ToX,int FromTop,int ToTop,int Direction)
{
    internal static YarnLaneCrossing? Between(WorkArea fromScreen,WorkArea nextScreen,WorkArea fromWork,WorkArea nextWork,
        int fromTop,int nextTop,int width,int height)
    {
        int direction=nextScreen.Left>fromScreen.Left?1:-1;
        if(!TaskbarLane.AreSideNeighbors(fromScreen,nextScreen,direction))return null;
        int headroom=Math.Min(fromScreen.Bottom,nextScreen.Bottom)-Math.Max(fromScreen.Top,nextScreen.Top);
        int seamGap=direction>0?nextWork.Left-fromWork.Right:fromWork.Left-nextWork.Right;
        if(headroom<height*.66 || Math.Abs(seamGap)>24 || Math.Abs(fromTop-nextTop)>Math.Max(54,height*.76))return null;
        int leave=TaskbarLane.TransferEdgeX(fromWork,width,direction,false);
        int enter=TaskbarLane.TransferEdgeX(nextWork,width,direction,true);
        if(Math.Sign(enter-leave)!=direction)return null;
        return new YarnLaneCrossing(leave,enter,fromTop,nextTop,direction);
    }
    internal (double X,int Top,bool Arrived) Advance(double x,double dt,int width)
    {
        double speed=Math.Clamp(192+width*.43,205,337);
        double next=x+Math.Clamp(ToX-x,-speed*dt,speed*dt);
        double t=Math.Clamp((next-FromX)/(ToX-FromX),0,1);
        double easing=t*t*(3-2*t);
        return (next,(int)Math.Round(FromTop+(ToTop-FromTop)*easing),next==ToX);
    }
}
