using System;

namespace Doulong;

internal static class RoamGeometry
{
	internal static bool CanFit(WorkArea area, int width, int height)
	{
		if (width > 0 && height > 0 && area.Right - area.Left >= width)
		{
			return area.Bottom - area.Top >= height;
		}
		return false;
	}

	internal static (int x, int y) Clamp(WorkArea area, int x, int y, int width, int height)
	{
		if (!CanFit(area, width, height))
		{
			return (x: area.Left, y: area.Top);
		}
		return (x: Math.Clamp(x, area.Left, area.Right - width), y: Math.Clamp(y, area.Top, area.Bottom - height));
	}

	internal static int TargetX(WorkArea area, int x, int width, int direction, int distance)
	{
		int left = area.Left;
		int num = area.Right - width;
		if (num <= left)
		{
			return left;
		}
		x = Math.Clamp(x, left, num);
		direction = ((direction >= 0) ? 1 : (-1));
		if (((direction < 0) ? (x - left) : (num - x)) < 45)
		{
			direction = -direction;
		}
		return Math.Clamp(x + direction * Math.Clamp(distance, 1, 180), left, num);
	}

	internal static int Step(int x, int goal, int maxStep)
	{
		return x + Math.Clamp(goal - x, -maxStep, maxStep);
	}
}
