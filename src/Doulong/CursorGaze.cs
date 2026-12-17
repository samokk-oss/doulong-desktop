using System;

namespace Doulong;

internal static class CursorGaze
{
	internal const int DirectionCount = 16;

	private const double StepDegrees = 22.5;

	private const double HalfStep = 11.25;

	internal static int? SelectFrame(double deltaX, double deltaY, int? previousFrame, double deadZone = 18.0, double hysteresisDegrees = 4.0)
	{
		if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY))
		{
			return null;
		}
		deadZone = (double.IsFinite(deadZone) ? Math.Max(0.0, deadZone) : 18.0);
		hysteresisDegrees = (double.IsFinite(hysteresisDegrees) ? Math.Clamp(hysteresisDegrees, 0.0, 11.25) : 4.0);
		int num;
		if (previousFrame.HasValue)
		{
			int valueOrDefault = previousFrame.GetValueOrDefault();
			if (valueOrDefault >= 0)
			{
				num = ((valueOrDefault < 16) ? 1 : 0);
				goto IL_00ab;
			}
		}
		num = 0;
		goto IL_00ab;
		IL_00ab:
		bool flag = (byte)num != 0;
		double num2 = deadZone * (flag ? 0.8 : 1.0);
		if (deltaX * deltaX + deltaY * deltaY <= num2 * num2)
		{
			return null;
		}
		double num3 = Math.Atan2(deltaX, 0.0 - deltaY) * 180.0 / Math.PI;
		if (num3 < 0.0)
		{
			num3 += 360.0;
		}
		if (flag)
		{
			int value = previousFrame.Value;
			double num4 = Math.Abs(num3 - (double)value * 22.5);
			num4 = Math.Min(num4, 360.0 - num4);
			if (num4 <= 11.25 + hysteresisDegrees)
			{
				return value;
			}
		}
		return (int)Math.Floor((num3 + 11.25) / 22.5) % 16;
	}
}
