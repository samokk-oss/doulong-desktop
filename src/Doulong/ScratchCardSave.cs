using System;

namespace Doulong;

internal sealed record ScratchCardSave(Guid Id, int Prize, bool Paid = false, int Tier = 0, int OddsVersion = 0)
{
	internal static bool Valid(ScratchCardSave? value)
	{
		if ((object)value != null)
		{
			if (value.Id != Guid.Empty)
			{
				ScratchTier scratchTier = DoulongScratchOdds.Find(value.Tier, value.OddsVersion);
				if ((object)scratchTier != null)
				{
					return Array.IndexOf(scratchTier.Prizes, value.Prize) >= 0;
				}
			}
			return false;
		}
		return true;
	}
}
