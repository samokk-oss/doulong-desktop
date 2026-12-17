using System;

namespace Doulong;

/// <summary>Maps a screen-coordinate delta (x rightward, y downward) to the original clockwise sprite sequence.</summary>
internal static class CursorGaze
{
    internal const int DirectionCount = 16;
    private const double StepDegrees = 360.0 / DirectionCount;
    private const double HalfStep = StepDegrees / 2;

    /// <returns>Frame index 0–15 (up/right/down/left = 0/4/8/12), or null for neutral.</returns>
    internal static int? SelectFrame(double deltaX, double deltaY, int? previousFrame,
        double deadZone = 18.0, double hysteresisDegrees = 4.0)
    {
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY)) return null;
        deadZone = double.IsFinite(deadZone) ? Math.Max(0.0, deadZone) : 18.0;
        hysteresisDegrees = double.IsFinite(hysteresisDegrees) ? Math.Clamp(hysteresisDegrees, 0.0, HalfStep) : 4.0;
        bool hasPrevious = previousFrame is >= 0 and < DirectionCount;
        double threshold = deadZone * (hasPrevious ? 0.8 : 1.0);
        if (deltaX * deltaX + deltaY * deltaY <= threshold * threshold) return null;

        double angle = Math.Atan2(deltaX, -deltaY) * 180.0 / Math.PI;
        if (angle < 0.0) angle += 360.0;
        if (hasPrevious)
        {
            int old = previousFrame!.Value;
            double separation = Math.Abs(angle - old * StepDegrees);
            separation = Math.Min(separation, 360.0 - separation);
            if (separation <= HalfStep + hysteresisDegrees) return old;
        }
        return (int)Math.Floor((angle + HalfStep) / StepDegrees) % DirectionCount;
    }
}