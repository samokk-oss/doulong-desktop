using System;
using System.Collections.Generic;

namespace Doulong;

internal sealed class MouseShake
{
    internal const int CooldownMs = 6500;
    private const int WindowMs = 1100;
    private readonly List<Sample> _trail = new(40);
    private long _armedAt;
    private readonly record struct Sample(long Time, double X, double Y);

    internal void Clear() => _trail.Clear();

    internal bool Observe(long now, double x, double y, double radius)
    {
        if (now < _armedAt || !double.IsFinite(x) || !double.IsFinite(y) || x*x + y*y > radius*radius)
        {
            Clear();
            return false;
        }
        if (_trail.Count > 0 && now <= _trail[^1].Time) return false;
        _trail.Add(new Sample(now,x,y));
        _trail.RemoveAll(sample => now - sample.Time > WindowMs);
        if (_trail.Count < 9 || now - _trail[0].Time < 240) return false;
        if (!QuickCircle() && !QuickShake()) return false;
        _armedAt = now + CooldownMs;
        Clear();
        return true;
    }

    private bool QuickCircle()
    {
        double signed=0, traveled=0, previous=0;
        int steps=0;
        bool hasPrevious=false;
        foreach(var p in _trail)
        {
            if (p.X*p.X+p.Y*p.Y < 25*25) { hasPrevious=false; continue; }
            double angle=Math.Atan2(p.Y,p.X)*180/Math.PI;
            if (hasPrevious)
            {
                double delta=(angle-previous+540)%360-180;
                if (Math.Abs(delta) <= 95) { signed+=delta; traveled+=Math.Abs(delta); if (Math.Abs(delta)>=6) steps++; }
            }
            previous=angle;
            hasPrevious=true;
        }
        return steps>=9 && Math.Abs(signed)>=312 && Math.Abs(signed)>=0.86*traveled;
    }

    private bool QuickShake()
    {
        double origin=_trail[0].X, extreme=origin, span=0;
        int direction=0, turns=0;
        foreach(var p in _trail)
        {
            if(direction==0)
            {
                if(Math.Abs(p.X-origin)<22) continue;
                direction=Math.Sign(p.X-origin); extreme=p.X;
                continue;
            }
            if ((p.X-extreme)*direction > 0) extreme=p.X;
            if ((extreme-p.X)*direction < 22) continue;
            double leg=Math.Abs(extreme-origin);
            if(leg>=44){turns++; span+=leg;}
            origin=extreme; extreme=p.X; direction=-direction;
        }
        return turns>=4 && span>=215;
    }
}
