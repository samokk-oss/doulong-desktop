using System;

namespace Doulong;

internal static class DesktopToyMotion
{
	internal const double Width = 156.0;

	internal const double Height = 112.0;

	internal static double SeesawPressedVelocity(double x)
	{
		if (!(x < 78.0))
		{
			return 3.4;
		}
		return -3.4;
	}

	internal static double PressedSeesaw(double previous, double x)
	{
		double num = SeesawPressedVelocity(x);
		if (!(num < 0.0))
		{
			return Math.Max(previous, num);
		}
		return Math.Min(previous, num);
	}

	internal static (double X, double Y, double Depth) SwingArc(double angle)
	{
		double num = Math.Sin(angle);
		return (X: 78.0 - 25.0 * num, Y: 29.0 + 54.0 * Math.Cos(angle) + 15.0 * num, Depth: num);
	}

	internal static double Entry(DesktopToyKind kind)
	{
		return kind switch
		{
			DesktopToyKind.Slide => 28, 
			DesktopToyKind.Swing => 78, 
			_ => 47, 
		};
	}

	internal static DesktopToySample Sample(DesktopToyKind kind, long age, double angle)
	{
		switch (kind)
		{
		case DesktopToyKind.Slide:
		{
			double num;
			if (age < 900)
			{
				num = Math.Clamp((double)age / 900.0, 0.0, 1.0);
				return new DesktopToySample(28.0 + 25.0 * num, 110.0 - 58.0 * num, 0.0, DesktopToyPose.WalkRight);
			}
			if (age < 1720)
			{
				num = (double)(age - 900) / 820.0;
				num *= num;
				double num3 = 1.0 - num;
				return new DesktopToySample(num3 * num3 * num3 * 53.0 + 3.0 * num3 * num3 * num * 94.0 + 3.0 * num3 * num * num * 81.0 + num * num * num * 135.0, num3 * num3 * num3 * 52.0 + 3.0 * num3 * num3 * num * 52.0 + 3.0 * num3 * num * num * 102.0 + num * num * num * 105.0, 0.0, DesktopToyPose.Jump);
			}
			num = Math.Clamp((double)(age - 1720) / 360.0, 0.0, 1.0);
			return new DesktopToySample(135.0 + 7.0 * num, 105.0 + 5.0 * num, 0.0, DesktopToyPose.WalkRight, age >= 2080);
		}
		case DesktopToyKind.Swing:
		{
			if (age < 280)
			{
				return new DesktopToySample(78.0, 110.0 - 27.0 * Math.Clamp((double)age / 280.0, 0.0, 1.0), 0.0, DesktopToyPose.Jump);
			}
			double num = Math.Clamp((double)(age - 4900) / 310.0, 0.0, 1.0);
			(double, double, double) tuple = SwingArc(angle);
			return new DesktopToySample(tuple.Item1, tuple.Item2 + 27.0 * num, angle, (num > 0.0) ? DesktopToyPose.Jump : DesktopToyPose.Stand, age >= 5210);
		}
		default:
		{
			double num = Math.Clamp((double)age / 300.0, 0.0, 1.0);
			double num2 = Math.Clamp((double)(age - 3900) / 250.0, 0.0, 1.0);
			return new DesktopToySample(78.0 - Math.Cos(angle) * 31.0, 84.0 - Math.Sin(angle) * 31.0 + (1.0 - num + num2) * 26.0, angle, (num < 1.0 || num2 > 0.0) ? DesktopToyPose.Jump : DesktopToyPose.Stand, age >= 4150);
		}
		}
	}

	internal static void Advance(DesktopToyKind kind, ref double angle, ref double velocity, double seconds, bool ending)
	{
		if (kind == DesktopToyKind.Slide)
		{
			return;
		}
		double num = Math.Clamp(seconds, 0.0, 0.08);
		double num2 = ((kind == DesktopToyKind.Swing) ? 12 : 21);
		double num3 = (ending ? 11.0 : ((kind == DesktopToyKind.Swing) ? 1.05 : 2.5));
		double num4 = ((kind == DesktopToyKind.Swing) ? 0.66 : 0.48);
		while (num > 1E-05)
		{
			double num5 = Math.Min(num, 0.008);
			velocity += ((0.0 - angle) * num2 - velocity * num3) * num5;
			angle += velocity * num5;
			if (Math.Abs(angle) > num4)
			{
				angle = Math.Clamp(angle, 0.0 - num4, num4);
				velocity *= -0.3;
			}
			num -= num5;
		}
	}
}
