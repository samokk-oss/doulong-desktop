namespace Doulong;

internal static class ReplyTiming
{
	internal const int IdlePollMs = 2600;

	internal const int ActivePollMs = 1050;

	internal const int FastWindowMs = 23000;

	internal static int ReceiptDelay(long elapsed)
	{
		if (elapsed >= 12000)
		{
			if (elapsed >= 42000)
			{
				return 2500;
			}
			return 1450;
		}
		return 750;
	}

	internal static int SyncRetry(int failures)
	{
		if (failures > 1)
		{
			return failures switch
			{
				2 => 5000, 
				3 => 9000, 
				_ => 15000, 
			};
		}
		return 2400;
	}
}
