namespace Doulong;

internal static class WorkCommuteTimeline
{
	internal const int Columns = 4;

	internal const int Rows = 2;

	internal const int FrameCount = 8;

	internal const int TotalMs = 5400;

	internal static WorkCommuteStage At(long elapsedMs)
	{
		if (elapsedMs < 2540)
		{
			if (elapsedMs < 1360)
			{
				if (elapsedMs < 780)
				{
					return WorkCommuteStage.Approach;
				}
				return WorkCommuteStage.DoorsOpen;
			}
			if (elapsedMs < 2040)
			{
				return WorkCommuteStage.Board;
			}
			return WorkCommuteStage.DoorsClose;
		}
		if (elapsedMs < 3980)
		{
			if (elapsedMs < 3340)
			{
				return WorkCommuteStage.Destination;
			}
			return WorkCommuteStage.StepOff;
		}
		if (elapsedMs < 4710)
		{
			return WorkCommuteStage.WalkToDesk;
		}
		return WorkCommuteStage.Sit;
	}

	internal static bool Complete(long elapsedMs)
	{
		return elapsedMs >= 5400;
	}
}
