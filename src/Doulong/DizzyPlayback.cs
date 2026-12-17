namespace Doulong;

internal static class DizzyPlayback
{
	internal const int LyingFrame = 2;

	internal const int LieAt = 320;

	internal const int RiseAt = 1420;

	internal const int Duration = 1915;

	internal static int FrameAt(long elapsed)
	{
		if (elapsed < 1420)
		{
			if (elapsed >= 160)
			{
				if (elapsed < 320)
				{
					return 1;
				}
				return 2;
			}
			return 0;
		}
		if (elapsed < 1755)
		{
			if (elapsed < 1595)
			{
				return 3;
			}
			return 4;
		}
		if (elapsed < 1915)
		{
			return 5;
		}
		return -1;
	}
}
