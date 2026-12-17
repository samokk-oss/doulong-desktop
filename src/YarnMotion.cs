using System;

namespace Doulong;

internal sealed class YarnMotion
{
    internal enum Phase { Chase, Play, Finished }
    internal Phase State { get; private set; }
    internal double X { get; private set; }
    internal double Velocity { get; private set; }
    internal double Angle { get; private set; }
    internal double Lift { get; private set; }
    internal double PlayTime { get; private set; }
    internal int Facing { get; private set; }
    private double _air;
    private double _catchGrace = .33;
    private double _kickCooldown;

    internal YarnMotion(double x, int direction, double unit)
    {
        X=x; Facing=direction; Velocity=direction*198*unit; _air=.31;
    }

    internal bool Kick(double petCenter, double unit)
    {
        if(State!=Phase.Chase || _kickCooldown>0)return false;
        int away=Math.Abs(X-petCenter)<1 ? Facing : Math.Sign(X-petCenter);
        Velocity=away*430*unit;
        _air=.48; _catchGrace=.37; _kickCooldown=.13;
        return true;
    }

    internal double Step(double dt, double petX, int petWidth, double trackLeft, double trackRight, double unit)
    {
        dt=Math.Clamp(dt,0,.075);
        if(State==Phase.Play){
            PlayTime+=dt;
            if(PlayTime>=2.35)State=Phase.Finished;
            return petX;
        }
        if(State!=Phase.Chase)return petX;
        _catchGrace=Math.Max(0,_catchGrace-dt); _kickCooldown=Math.Max(0,_kickCooldown-dt);
        double radius=14*unit, lo=trackLeft+radius, hi=trackRight-radius;
        double old=X, proposed=X+Velocity*dt;
        if(proposed>hi || proposed<lo){
            if(proposed>hi){proposed=hi-(proposed-hi);Velocity=-Math.Abs(Velocity)*.49;}
            else{proposed=lo+(lo-proposed);Velocity=Math.Abs(Velocity)*.49;}
            if(Math.Abs(Velocity)>40*unit)_air=Math.Max(_air,.25);
        }
        X=Math.Clamp(proposed,lo,hi);
        Angle=(Angle+(X-old)/Math.Max(5,11*unit)*180/Math.PI)%360;
        Velocity*=Math.Exp(-1.52*dt);
        if(Math.Abs(Velocity)<6*unit)Velocity=0;
        _air=Math.Max(0,_air-dt);
        Lift=unit*24*Math.Sin(Math.PI*Math.Min(1,_air/.48))*Math.Min(1,_air/.3);
        double center=petX+petWidth*.5;
        if(Math.Abs(X-center)>petWidth*.28)Facing=X<center?-1:1;
        double reach=petWidth*.35;
        double goal=Math.Clamp(X-Facing*reach-petWidth*.5,trackLeft,trackRight-petWidth);
        double distance=goal-petX;
        double step=Math.Min(Math.Abs(distance),dt*Math.Clamp(193*unit+Math.Abs(distance)*.28,157,388));
        double next=petX+Math.Sign(distance)*step;
        // Catch the actual, visible ball, not a pre-computed destination.
        double paw=next+petWidth*.5+Facing*reach;
        bool atWall=goal==trackLeft || goal==trackRight-petWidth;
        if(_catchGrace<=0 && Math.Abs(distance)<=Math.Max(3,step+2) &&
           (Math.Abs(paw-X)<=radius+4*unit || atWall && X>=next && X<=next+petWidth) &&
           (Math.Abs(Velocity)<75*unit || Math.Abs(paw-X)<radius*.55 && Lift<4*unit))
        {
            State=Phase.Play; PlayTime=0; Velocity=0; Lift=0;
        }
        return next;
    }
}
