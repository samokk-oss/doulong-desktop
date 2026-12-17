using System;

namespace Doulong;

internal static class CarryPlayback
{
	internal const int ReleaseMs = 208;

	private static readonly int[] IdleSway = new int[4] { 2, 3, 4, 3 };

	internal static int WhileHeld(long age)
	{
		if (age >= 105)
		{
			if (age >= 220)
			{
				return IdleSway[(int)((age - 220) / 159 % IdleSway.Length)];
			}
			return 1;
		}
		return 0;
	}

	internal static int WhileReleased(long age, int heldFrame)
	{
		if (age >= 68)
		{
			if (age >= 208)
			{
				return -1;
			}
			return 5;
		}
		return heldFrame;
	}

	internal static double Lift(int frame, double elementHeight)
	{
		int num;
		switch (frame)
		{
		case 0:
			num = 5;
			break;
		case 1:
			num = 11;
			break;
		case 2:
		case 3:
		case 4:
			num = 16;
			break;
		case 5:
			num = 4;
			break;
		default:
			num = 0;
			break;
		}
		int num2 = num;
		return Math.Max(0.0, elementHeight) * (double)num2 / 208.0;
	}
}
