namespace Doulong;

internal static class DesktopToyBodyPolicy
{
	internal const int Width = 192;

	internal const int Height = 208;

	internal const int Cels = 4;

	internal const int SeatX = 96;

	internal const int SeatY = 181;

	internal const int ClimbX = 96;

	internal const int ClimbY = 197;

	internal static double UnitX(int width, int anchorX)
	{
		return (double)(width * anchorX) / 192.0;
	}

	internal static double UnitY(int height, int anchorY)
	{
		return (double)(height * (208 - anchorY)) / 208.0;
	}

	internal static DesktopToyBodyCue? Select(DesktopToyKind kind, long age, double angle, double velocity)
	{
		if (age < 0)
		{
			return null;
		}
		switch (kind)
		{
		case DesktopToyKind.Slide:
		{
			if (age < 900)
			{
				return new DesktopToyBodyCue(DesktopToyBodyStrip.Climb, (int)(age / 145 % 4), 96, 197, 0.0);
			}
			if (age >= 1720)
			{
				return null;
			}
			int num = ((age < 1280) ? ((age >= 1070) ? 1 : 0) : ((age >= 1540) ? 3 : 2));
			int cel2 = num;
			return new DesktopToyBodyCue(DesktopToyBodyStrip.Slide, cel2, 96, 181, 0.0);
		}
		case DesktopToyKind.Swing:
		{
			if (age < 280 || age >= 4900)
			{
				return null;
			}
			int num3;
			if (!(angle < -0.2))
			{
				if (!(angle > 0.2))
				{
					long num2 = age % 1530;
					num3 = ((num2 >= 1150 && num2 < 1290) ? 2 : 0);
				}
				else
				{
					num3 = 3;
				}
			}
			else
			{
				num3 = 1;
			}
			int cel3 = num3;
			return new DesktopToyBodyCue(DesktopToyBodyStrip.Swing, cel3, 96, 181, -2.0);
		}
		default:
		{
			if (age < 300 || age >= 3900)
			{
				return null;
			}
			int cel = ((angle > 0.13) ? 2 : ((angle < -0.13) ? 1 : ((velocity < -0.28) ? 3 : 0)));
			return new DesktopToyBodyCue(DesktopToyBodyStrip.Seesaw, cel, 96, 181, -3.0);
		}
		}
	}
}
