using System;

namespace Doulong;

internal sealed class YarnInvitationGate
{
    internal const int LowMood=30, HoldMs=575, RevealMs=840;
    internal const int IgnoreCooldownMs=75000, AcceptedCooldownMs=110000, InterruptedCooldownMs=30000;
    private long? _startedAt,_pressAt;
    private long _eligibleAt;
    internal bool Active=>_startedAt.HasValue;
    internal bool Pressed=>_pressAt.HasValue;
    internal long Age(long now)=>_startedAt is long start?Math.Max(0,now-start):0;
    internal bool CanStart(long now,int mood,bool blocked)=>!Active&&now>=_eligibleAt&&mood<LowMood&&!blocked;
    internal void Start(long now){_startedAt=now;_pressAt=null;}
    internal bool TargetReady(long now)=>Active&&Age(now)>=RevealMs;

    internal bool Press(long now,bool target)
    {
        if(!target||!TargetReady(now)||Pressed)return false;
        _pressAt=now;return true;
    }
    internal void Release()=>_pressAt=null;
    internal double Progress(long now)=>_pressAt is long p?Math.Clamp((double)(now-p)/HoldMs,0,1):0;
    internal bool Poll(long now,bool target,bool mouseDown)
    {
        if(!Pressed)return false;
        if(!TargetReady(now)||!mouseDown){Release();return false;}
        if(Progress(now)<1)return false;
        Finish(now,AcceptedCooldownMs);
        return true;
    }
    internal void Finish(long now,int cooldown)
    {
        _startedAt=_pressAt=null;
        _eligibleAt=now+cooldown;
    }
    internal static int FollowX(int x,int width,int pointer,int left,int right,double elapsed,bool moving)
    {
        if(width<1||right-left<width||elapsed<=0)return x;
        double d=pointer-(x+width*.5),gap=Math.Max(32,width*.64);
        if(Math.Abs(d)<=gap+(moving?2:Math.Max(9,width*.08)))return x;
        int goal=Math.Clamp((int)Math.Round(pointer-width*.5-Math.Sign(d)*gap),left,right-width);
        return StepToward(x,goal,width,elapsed);
    }
    internal static int StepToward(int x,int goal,int width,double elapsed)
    {
        if(elapsed<=0)return x;
        int step=Math.Max(1,(int)Math.Round(Math.Clamp(118+width*.35,140,262)*Math.Min(elapsed,.065)));
        return x+Math.Clamp(goal-x,-step,step);
    }
    internal static bool InsideTarget(double x,double y,double cx,double cy,double radiusX,double radiusY)
    {
        if(!(radiusX>0)||!(radiusY>0))return false;
        double dx=(x-cx)/radiusX,dy=(y-cy)/radiusY;
        return dx*dx+dy*dy<=1;
    }
}
