using System;

namespace Doulong;

internal static class ProactiveEventPolicy
{
	internal const long PeriodMs = 60000L;

	internal static ProactiveEvent Roll(ProactiveEventPrefs prefs, bool farm, bool pond, bool travel, Random rng)
	{
		if (!prefs.Enabled)
		{
			return ProactiveEvent.None;
		}
		Span<ProactiveEvent> span = stackalloc ProactiveEvent[3];
		int num = 0;
		if (farm && prefs.FarmChance > 0 && rng.Next(100) < prefs.FarmChance)
		{
			span[num++] = ProactiveEvent.Farm;
		}
		if (pond && prefs.PondChance > 0 && rng.Next(100) < prefs.PondChance)
		{
			span[num++] = ProactiveEvent.Pond;
		}
		if (travel && prefs.TravelChance > 0 && rng.Next(100) < prefs.TravelChance)
		{
			span[num++] = ProactiveEvent.Travel;
		}
		return num switch
		{
			0 => ProactiveEvent.None, 
			1 => span[0], 
			_ => span[rng.Next(num)], 
		};
	}
}
