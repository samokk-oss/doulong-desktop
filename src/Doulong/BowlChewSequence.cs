using System;

namespace Doulong;

internal sealed class BowlChewSequence
{
	internal const int CommitAt = 1880;

	internal const int EndAt = 2230;

	internal bool Attempted { get; private set; }

	internal static int FrameAt(long age)
	{
		return Math.Clamp((int)(Math.Clamp(age, 0L, 2230L) / 340), 0, 5);
	}

	internal bool Commit(long age, Func<bool> consume)
	{
		if (Attempted || age < 1880)
		{
			return false;
		}
		Attempted = true;
		return consume();
	}
}
