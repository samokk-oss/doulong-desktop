using System;

namespace Doulong;

internal static class TaskbarLane
{
    // Require the pointer to move a few pixels past a seam before changing lanes.
    internal static bool PointerEntered(WorkArea screen, int x, int y) =>
        x >= screen.Left + 6 && x < screen.Right - 6 && y >= screen.Top + 6 && y < screen.Bottom - 6;

    internal static bool AreSideNeighbors(WorkArea a, WorkArea b, int direction)
    {
        int overlap = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        int sharedEdgeGap = direction < 0 ? a.Left - b.Right : b.Left - a.Right;
        return overlap >= 64 && Math.Abs(sharedEdgeGap) <= 2;
    }

    internal static bool AutoSwitchDue(int outingsRemaining, int availableScreens) =>
        outingsRemaining <= 0 && availableScreens >= 2;

    internal static bool CanBridge(WorkArea source, WorkArea destination, int sourceLane, int destinationLane, int direction) =>
        sourceLane == destinationLane &&
        (direction < 0 ? source.Left == destination.Right : source.Right == destination.Left);

    internal static int TransferEdgeX(WorkArea work, int width, int direction, bool entering) =>
        (direction > 0) == entering ? work.Left : Math.Max(work.Left, work.Right - width);

    internal static int DragX(WorkArea work, int mouseX, int offsetX, int width) =>
        Math.Clamp(mouseX - offsetX, work.Left, Math.Max(work.Left, work.Right - width));

    internal static double FootShift(int frameHeight, int alphaBottom, double displayHeight) =>
        Math.Max(0, frameHeight - alphaBottom) * displayHeight / Math.Max(1, frameHeight);

    internal static int? Top(WorkArea screen, WorkArea work, WorkArea? taskbar, int width, int height)
    {
        if (!RoamGeometry.CanFit(work, width, height)) return null;
        int edge = work.Bottom;
        if (taskbar is { } bar &&
            bar.Right - bar.Left > bar.Bottom - bar.Top &&
            Math.Min(bar.Right, screen.Right) - Math.Max(bar.Left, screen.Left) >= (screen.Right - screen.Left) / 2 &&
            bar.Bottom >= screen.Bottom - 2 && bar.Top > screen.Top &&
            screen.Bottom - bar.Top >= 8 && screen.Bottom - bar.Top <= (screen.Bottom - screen.Top) / 3)
            edge = Math.Min(edge, bar.Top);
        return edge - height >= work.Top ? edge - height : null;
    }
}
