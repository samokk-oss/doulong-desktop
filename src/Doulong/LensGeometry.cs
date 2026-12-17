using System;

namespace Doulong;

internal static class LensGeometry
{
	internal static bool Map(double x, double y, int left, int top, int w, int h, out (int X, int Y) p)
	{
		p = default((int, int));
		if (!double.IsFinite(x) || !double.IsFinite(y) || x < 0.02 || x > 0.98 || y < 0.02 || y > 0.98 || w < 128 || h < 80 || w > 8192 || h > 8192)
		{
			return false;
		}
		p = (X: left + (int)Math.Round(x * (double)(w - 1)), Y: top + (int)Math.Round(y * (double)(h - 1)));
		return true;
	}

	internal static bool ChooseGlance(bool enabled, bool supported, int coin)
	{
		if (enabled && supported)
		{
			return coin == 1;
		}
		return false;
	}

	internal static double Fade(long age)
	{
		if (age >= 0 && age < 6200)
		{
			if (age >= 180)
			{
				if (age > 5400)
				{
					return (double)(6200 - age) / 800.0;
				}
				return 1.0;
			}
			return 0.25 + 0.75 * (double)age / 180.0;
		}
		return 0.0;
	}
}
