namespace Doulong;

internal readonly record struct WorkArea(int Left, int Top, int Right, int Bottom);

internal static class RoamGeometry
{
    internal static bool CanFit(WorkArea area, int width, int height) =>
        width > 0 && height > 0 && area.Right - area.Left >= width && area.Bottom - area.Top >= height;

    internal static (int x, int y) Clamp(WorkArea area, int x, int y, int width, int height)
    {
        if (!CanFit(area, width, height)) return (area.Left, area.Top);
        return (System.Math.Clamp(x, area.Left, area.Right - width),
                System.Math.Clamp(y, area.Top, area.Bottom - height));
    }

    internal static int TargetX(WorkArea area, int x, int width, int direction, int distance)
    {
        int left = area.Left, right = area.Right - width;
        if (right <= left) return left;
        x = System.Math.Clamp(x, left, right);
        direction = direction < 0 ? -1 : 1;
        if ((direction < 0 ? x - left : right - x) < 45) direction = -direction;
        return System.Math.Clamp(x + direction * System.Math.Clamp(distance, 1, 180), left, right);
    }

    internal static int Step(int x, int goal, int maxStep) =>
        x + System.Math.Clamp(goal - x, -maxStep, maxStep);
}
