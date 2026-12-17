using System;
using System.Collections.Generic;

namespace Doulong;

internal enum InterestKind { WindowEdge, ScreenCorner, Nearby }
internal readonly record struct InterestPoint(int X, int Y, InterestKind Kind);

internal static class InterestPlanner
{
    internal static InterestPoint? Pick(WorkArea screen, int x, int y, int w, int h,
        WorkArea? foreground, int cursorX, int cursorY, InterestPoint? previous, int seed)
    {
        if (!RoamGeometry.CanFit(screen, w, h)) return null;
        var points = new HashSet<(int,int)>();
        (InterestPoint point, int score)? best = null;
        var random = new Random(seed);
        void Add(int cx, int cy, InterestKind kind, int rank)
        {
            var (px, py) = RoamGeometry.Clamp(screen, cx, cy, w, h);
            if (!points.Add((px, py))) return;
            int distance = Math.Max(Math.Abs(px - x), Math.Abs(py - y));
            if (distance < 40 || distance > 460 || !ClearOfPointer(px, py, w, h, cursorX, cursorY)) return;
            int revisit = previous is InterestPoint old &&
                Math.Max(Math.Abs(px-old.X), Math.Abs(py-old.Y)) < 76 ? 230 : 0;
            int score = rank - revisit - Math.Abs(distance-170)/4 + random.Next(45);
            if (best is null || score > best.Value.score) best = (new(px,py,kind),score);
        }

        if (foreground is WorkArea fw)
        {
            int l=Math.Max(fw.Left,screen.Left), t=Math.Max(fw.Top,screen.Top);
            int r=Math.Min(fw.Right,screen.Right), b=Math.Min(fw.Bottom,screen.Bottom);
            if(r-l>=80 && b-t>=64)
            {
                // Positions outside the active window, where there is room.
                foreach (int ey in new[]{t, (t+b-h)/2, b-h})
                {
                    if(l-w-14>=screen.Left) Add(l-w-14,ey,InterestKind.WindowEdge,500);
                    if(r+14+w<=screen.Right) Add(r+14,ey,InterestKind.WindowEdge,500);
                }
                foreach (int ex in new[]{l, (l+r-w)/2, r-w})
                {
                    if(t-h-14>=screen.Top) Add(ex,t-h-14,InterestKind.WindowEdge,500);
                    if(b+14+h<=screen.Bottom) Add(ex,b+14,InterestKind.WindowEdge,500);
                }
                // For a maximized window, prefer its quiet lower corners.
                Add(l+16,b-h-16,InterestKind.WindowEdge,340);
                Add(r-w-16,b-h-16,InterestKind.WindowEdge,340);
            }
        }

        int sx=screen.Left+18, sy=screen.Top+18, ex2=screen.Right-w-18, ey2=screen.Bottom-h-18;
        Add(sx,sy,InterestKind.ScreenCorner,260);
        Add(ex2,sy,InterestKind.ScreenCorner,260);
        Add(sx,ey2,InterestKind.ScreenCorner,260);
        Add(ex2,ey2,InterestKind.ScreenCorner,260);
        foreach(var (dx,dy) in new[]{(-125,0),(125,0),(0,-116),(0,116),(-134,-94),(134,-94),(-134,94),(134,94)})
            Add(x+dx,y+dy,InterestKind.Nearby,120);
        return best?.point;
    }

    internal static bool ClearOfPointer(int x, int y, int w, int h, int pointerX, int pointerY)
    {
        const int buffer=86;
        return pointerX < x-buffer || pointerX >= x+w+buffer ||
               pointerY < y-buffer || pointerY >= y+h+buffer;
    }
}