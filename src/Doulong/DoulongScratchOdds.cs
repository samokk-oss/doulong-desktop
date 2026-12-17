using System;
using System.Linq;

namespace Doulong;

internal static class DoulongScratchOdds
{
	private const int CurrentVersion = 1;

	private static readonly int[] OldChances = new int[5] { 48, 30, 15, 6, 1 };

	private static readonly ScratchTier Legacy = new ScratchTier(0, "经典卡", 15, new int[5] { 0, 10, 25, 60, 180 }, OldChances, 0);

	internal static readonly ScratchTier[] Tiers = new ScratchTier[3]
	{
		new ScratchTier(1, "轻巧卡", 10, new int[5] { 0, 5, 15, 35, 100 }, new int[5] { 48, 30, 15, 6, 1 }, 1),
		new ScratchTier(2, "闪亮卡", 25, new int[5] { 0, 15, 40, 90, 290 }, new int[5] { 42, 23, 29, 5, 1 }, 1),
		new ScratchTier(3, "星光卡", 60, new int[5] { 0, 35, 95, 210, 660 }, new int[5] { 36, 14, 48, 1, 1 }, 1)
	};

	internal static ScratchTier? Find(int tier, int oddsVersion = 1)
	{
		if (tier == 0)
		{
			if (oddsVersion != 0)
			{
				return null;
			}
			return Legacy;
		}
		ScratchTier scratchTier = Tiers.FirstOrDefault((ScratchTier option) => option.Index == tier);
		switch (oddsVersion)
		{
		case 0:
			if ((object)scratchTier != null)
			{
				return scratchTier with
				{
					Chances = OldChances,
					OddsVersion = 0
				};
			}
			break;
		case 1:
			return scratchTier;
		}
		return null;
	}

	internal static int Prize(ScratchTier tier, int roll)
	{
		if (roll < 0 || roll >= 100)
		{
			throw new ArgumentOutOfRangeException("roll");
		}
		int i;
		for (i = 0; roll >= tier.Chances[i]; i++)
		{
			roll -= tier.Chances[i];
		}
		return tier.Prizes[i];
	}
}
