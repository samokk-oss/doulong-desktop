using System;

namespace Doulong;

internal sealed class YarnFlight
{
    internal enum Phase { Follow, Pending, Held, Free, Caught }
    internal readonly record struct Arena(double Left,double Top,double Right,double Floor,double Radius)
    {
        internal double FitX(double x)=>Math.Clamp(x,Left+Radius,Right-Radius);
        internal double FitY(double y)=>Math.Clamp(y,Top+Radius,Floor-Radius);
    }
    internal Phase State { get; private set; }
    internal double X {get;private set;}
    internal double Y {get;private set;}
    internal double DX {get;private set;}
    internal double DY {get;private set;}
    internal double Angle {get;private set;}
    internal int Facing {get;private set;}=-1;
    internal double PlayTime {get;private set;}
    internal bool CanCatch=>(State is Phase.Held or Phase.Free) && _grace<=0;
    private readonly (long Time,double X,double Y)[] _samples=new (long,double,double)[16];
    private long _pressed,_lastSample;
    private double _downX,_downY,_grabX,_grabY;
    private int _samplesWritten;
    private double _grace;

    internal YarnFlight(double x,double y,Arena a){X=a.FitX(x);Y=a.FitY(y);}
    internal void Follow(double x,double y,Arena a)
    {
        if(State!=Phase.Follow)return;
        X=a.FitX(x);Y=a.FitY(y);
    }
    internal bool Press(long now,double x,double y)
    {
        if(State==Phase.Follow){State=Phase.Free;DX=DY=0;_grace=.24;return true;}
        if(State!=Phase.Free)return false;
        _pressed=now; _lastSample=long.MinValue;_downX=x;_downY=y;_grabX=X-x;_grabY=Y-y;
        _samplesWritten=0;DX=DY=0;State=Phase.Pending;Sample(now,x,y);
        return true;
    }
    internal void Track(long now,double x,double y,Arena a,double u)
    {
        if(State==Phase.Pending && (now-_pressed>=155 || Math.Sqrt((x-_downX)*(x-_downX)+(y-_downY)*(y-_downY))>=Math.Max(4,5*u)))
            State=Phase.Held;
        if(State is not (Phase.Pending or Phase.Held))return;
        Sample(now,x,y);
        if(State==Phase.Held){X=a.FitX(x+_grabX);Y=a.FitY(y+_grabY);}
    }
    private void Sample(long now,double x,double y)
    {
        if(_samplesWritten>0 && now<=_lastSample+6)return;
        _samples[_samplesWritten%_samples.Length]=(now,x,y);_samplesWritten++;_lastSample=now;
    }
    internal bool Release(long now,double x,double y,Arena a,double u,int tapDirection=1)
    {
        if(State is not (Phase.Pending or Phase.Held))return false;
        Track(now,x,y,a,u);
        double vx=0,vy=0;
        bool tap=State==Phase.Pending;
        if(tap){
            vy=-338*u;
            int roll=Math.Abs(x-X)>3*u?(x<X?1:-1):(tapDirection<0?-1:1);
            if((roll<0 && X<a.Left+a.Radius+22*u)||(roll>0 && X>a.Right-a.Radius-22*u))roll=-roll;
            vx=roll*148*u;
        }
        else {
            // Estimate from recent real mouse samples, not from a stale speed before the pointer stopped.
            for(int j=Math.Min(_samplesWritten,_samples.Length);j>0;j--){
                var s=_samples[(_samplesWritten-j)%_samples.Length]; long window=now-s.Time;
                if(window is < 24 or > 122)continue;
                vx=(x-s.X)/(window/1000.0);vy=(y-s.Y)/(window/1000.0);break;
            }
            double speed=Math.Sqrt(vx*vx+vy*vy), max=1450*u;
            if(speed>max){vx*=max/speed;vy*=max/speed;}
        }
        State=Phase.Free;DX=vx;DY=vy;_grace=tap?.15:.045;
        return tap;
    }
    internal void Step(double dt,Arena a,double u)
    {
        dt=Math.Clamp(dt,0,.06);
        _grace=Math.Max(0,_grace-dt);
        if(State!=Phase.Free)return;
        const double substep=.008;
        while(dt>1e-7){
            double d=Math.Min(dt,substep);dt-=d;
            double oldX=X;
            bool onFloor=Y>=a.Floor-a.Radius-.4 && DY>=0 && DY<36*u;
            if(onFloor){Y=a.Floor-a.Radius;DY=0;DX=Math.Sign(DX)*Math.Max(0,Math.Abs(DX)-(128*u+1.08*Math.Abs(DX))*d);}
            else{DY=Math.Min(DY+1020*u*d,1550*u);DX*=Math.Exp(-.36*d);}
            double nextX=X+DX*d,nextY=Y+DY*d;
            X=a.FitX(nextX);Y=a.FitY(nextY);
            if(X!=nextX)DX=-DX*.68;
            if(Y!=nextY)DY=DY>0?(DY>92*u?-DY*.52:0):-DY*.54;
            if(Math.Abs(DX)<7*u && onFloor)DX=0;
            Angle=(Angle+(X-oldX)/a.Radius*180/Math.PI)%360;
        }
    }
    internal bool Catch(int facing)
    {
        if(!CanCatch)return false;
        State=Phase.Caught;Facing=facing;DX=DY=0;PlayTime=0;
        return true;
    }
    internal bool Play(double dt){PlayTime+=dt;return PlayTime>=2.35;}
}

internal sealed class YarnHunter
{
    internal const double HopSeconds=.63;
    internal double Jump {get;private set;}=-1;
    internal int Facing {get;private set;}=-1;
    internal bool IsJumping=>Jump>=0;
    private double _cooldown,_settle,_landingLift,_landingVelocity;
    private bool _aimHigh;
    internal void ResetJump(){Jump=-1;_cooldown=.25;}
    internal double Offset(int h)=>Jump<0?0:4*Math.Clamp(Jump/HopSeconds,0,1)*(1-Math.Clamp(Jump/HopSeconds,0,1))*Math.Clamp(h*.70,49,180);
    internal int Frame => Jump<0?5:Math.Clamp((int)(Jump/HopSeconds*6),0,5);

    internal double Step(double dt,double px,int w,int h,YarnFlight.Arena a,YarnFlight b,bool chase)
    {
        _cooldown=Math.Max(0,_cooldown-dt);
        _settle=Math.Max(0,_settle-dt);
        if(IsJumping){
            Jump+=dt;
            if(Jump>=HopSeconds){Jump=-1;_cooldown=.49;_settle=.17;}
            return px;
        }
        if(!chase || _settle>0 || _landingLift>0)return px;
        double center=px+w*.5;
        double elevation=a.Floor-b.Y;
        _aimHigh=_aimHigh?elevation>h*.27:elevation>h*.35;
        bool high=_aimHigh;
        if(Math.Abs(b.X-center)>w*(high?.21:.23))Facing=b.X>=center?1:-1;
        double goal=Math.Clamp(b.X-w*.5-(high?0:Facing*w*.29),a.Left,a.Right-w);
        double gap=goal-px;
        double align=Math.Abs(b.X-center);
        bool atEdge=goal==a.Left || goal==a.Right-w;
        // Decide whether to take off *before* moving the last few pixels. The alignment tolerance
        // is wide enough to ignore hand tremor; the jump itself never moves horizontally.
        if(_cooldown<=0 && high && (align<=w*.125 || atEdge && Math.Abs(gap)<1 && align<=a.Radius+w*.28)){
            Jump=0;return px;
        }
        double deadband=high?w*.125:Math.Max(2,w*.048);
        if(Math.Abs(gap)<=deadband)return px;
        double remaining=high?Math.Max(0,Math.Abs(gap)-deadband*.72):Math.Abs(gap);
        double speed=high?Math.Clamp(125+Math.Abs(gap)*1.05,135,375):Math.Clamp(180+w*.65,200,410);
        return px+Math.Sign(gap)*Math.Min(remaining,dt*speed);
    }

    internal void CatchAtCurrentHeight(int height)
    {
        _landingLift=Offset(height);
        Jump=-1;
        _landingVelocity=72;
        _settle=.17;
    }

    internal double AdvanceCaughtLanding(double dt)
    {
        if(_landingLift<=0)return 0;
        _landingVelocity+=Math.Clamp(dt,0,.06)*2200;
        _landingLift=Math.Max(0,_landingLift-_landingVelocity*dt);
        return _landingLift;
    }

    private static readonly double[] PawHeight={.24,.43,.62,.71,.63,.28};
    private double PawY(int height,double floor)=>floor-Offset(height)-height*(IsJumping?PawHeight[Frame]:.10);
    internal bool Touches(double px,int w,int h,double floor,double x,double y,double radius)
    {
        double c=px+w*.5, pawY=PawY(h,floor);
        if(!IsJumping)return TouchesPoint(c+Facing*w*.29,pawY,x,y,radius+w*.134,radius+h*.145);
        double rx=radius+w*.115,ry=radius+h*.11;
        return TouchesPoint(c-w*.165,pawY,x,y,rx,ry) || TouchesPoint(c+w*.165,pawY,x,y,rx,ry);
    }
    internal bool TouchesPath(double px,int w,int h,double floor,double x0,double y0,double x1,double y1,double radius)
    {
        double c=px+w*.5, pawY=PawY(h,floor);
        if(!IsJumping)return TouchesSegment(c+Facing*w*.29,pawY,x0,y0,x1,y1,radius+w*.134,radius+h*.145);
        double rx=radius+w*.115,ry=radius+h*.11;
        return TouchesSegment(c-w*.165,pawY,x0,y0,x1,y1,rx,ry) || TouchesSegment(c+w*.165,pawY,x0,y0,x1,y1,rx,ry);
    }

    internal static bool TouchesSegment(double px,double py,double x0,double y0,double x1,double y1,double rx,double ry)
    {
        double x=(x0-px)/rx,y=(y0-py)/ry,dx=(x1-x0)/rx,dy=(y1-y0)/ry;
        double s=dx*dx+dy*dy;
        double t=s>0?Math.Clamp(-(x*dx+y*dy)/s,0,1):0;
        double tx=x+dx*t,ty=y+dy*t;
        return tx*tx+ty*ty<=1;
    }
    internal static bool TouchesPoint(double px,double py,double bx,double by,double rx,double ry)
    {
        double x=(bx-px)/rx,y=(by-py)/ry;return x*x+y*y<=1;
    }
}
