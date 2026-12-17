using System;

namespace Doulong;

internal static class ReplyTailGeometry
{
	public static bool TryCreate(double windowWidth, double cardWidth, double desiredTip, out (double Left, double Right, double Tip) geometry)
	{
		geometry = default((double, double, double));
		if (!double.IsFinite(windowWidth) || !double.IsFinite(cardWidth) || !double.IsFinite(desiredTip) || windowWidth < 90.0 || cardWidth < 90.0 || cardWidth > windowWidth)
		{
			return false;
		}
		double num = Math.Clamp(desiredTip, 3.0, windowWidth - 3.0);
		double num2 = Math.Clamp(num, 45.0, cardWidth - 33.0 - 12.0);
		geometry = (Left: num2 - 12.0, Right: num2 + 12.0, Tip: num);
		return true;
	}
}
