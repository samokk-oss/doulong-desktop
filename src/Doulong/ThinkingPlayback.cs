using System;

namespace Doulong;

internal static class ThinkingPlayback
{
	internal const int TrackMs = 1160;

	internal static readonly int[] FramesMs = new int[6] { 280, 220, 470, 150, 460, 510 };

	internal static bool YarnTakesPriority(bool playingOrCelebrating, bool invitationActive, bool mouthPickupPressed, bool carryingMouth = false)
	{
		return playingOrCelebrating || invitationActive || mouthPickupPressed || carryingMouth;
	}

	internal static double Dot(long elapsed, int index)
	{
		double num = ((Math.Max(0L, elapsed) - index * 142) % 1160 + 1160) % 1160;
		double value = ((num < 145.0) ? (num / 145.0) : ((num < 450.0) ? 1.0 : ((num < 720.0) ? ((720.0 - num) / 270.0) : 0.0)));
		value = Math.Clamp(value, 0.0, 1.0);
		return value * value * (3.0 - 2.0 * value);
	}

	internal static int Frame(long time)
	{
		long num = Math.Max(0L, time);
		int num2 = 0;
		int[] framesMs = FramesMs;
		foreach (int num3 in framesMs)
		{
			num2 += num3;
		}
		if (num >= num2)
		{
			num -= num2;
			int num4 = 0;
			for (int j = 2; j < FramesMs.Length; j++)
			{
				num4 += FramesMs[j];
			}
			num = FramesMs[0] + FramesMs[1] + num % num4;
		}
		for (int k = 0; k < FramesMs.Length; k++)
		{
			if (num < FramesMs[k])
			{
				return k;
			}
			num -= FramesMs[k];
		}
		return FramesMs.Length - 1;
	}

	internal static double TipX(double headX, double width)
	{
		if (!(width < 60.0))
		{
			return Math.Clamp(headX, 24.0, width - 24.0);
		}
		return Math.Max(0.0, width * 0.5);
	}
}
