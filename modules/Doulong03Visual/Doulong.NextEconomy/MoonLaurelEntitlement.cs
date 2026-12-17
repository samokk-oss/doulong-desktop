using System;
using System.Collections.Generic;
using System.Linq;

namespace Doulong.NextEconomy;

public static class MoonLaurelEntitlement
{
	public record WardrobeState(string[] Entitlements, Dictionary<string, int> SetShards, string[] LegacyUnlocked, Dictionary<string, int> LegacyShards, string? Head, string? Body);

	public record Move(WardrobeState State, bool Applied, string Message);

	public const int Need = 6;

	private static bool CanWear(WardrobeState s)
	{
		return s.Entitlements.Contains<string>("moon-laurel-v1", StringComparer.Ordinal);
	}

	public static Move StoreShard(WardrobeState s, MoonLaurelAssets.Verified? verified)
	{
		if (verified == null || CanWear(s))
		{
			return new Move(s, Applied: false, "套装未开放或已收集。");
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(s.SetShards, StringComparer.Ordinal);
		string key = "moon-laurel-v1";
		if (dictionary.GetValueOrDefault(key) >= 6)
		{
			return new Move(s, Applied: false, "可兑换整套，无需继续收集。");
		}
		dictionary[key] = dictionary.GetValueOrDefault(key) + 1;
		return new Move(s with
		{
			SetShards = dictionary
		}, Applied: true, "获得睡衣碎片一枚。");
	}

	public static Move Redeem(WardrobeState s, MoonLaurelAssets.Verified? verified)
	{
		string text = "moon-laurel-v1";
		int valueOrDefault = s.SetShards.GetValueOrDefault(text);
		if (verified == null || CanWear(s) || valueOrDefault < 6)
		{
			return new Move(s, Applied: false, "套装未开放、已兑换或同款碎片不足。");
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(s.SetShards, StringComparer.Ordinal);
		if (valueOrDefault == 6)
		{
			dictionary.Remove(text);
		}
		else
		{
			dictionary[text] = valueOrDefault - 6;
		}
		return new Move(s with
		{
			SetShards = dictionary,
			Entitlements = s.Entitlements.Append(text).ToArray()
		}, Applied: true, "已兑换整套睡衣。");
	}

	public static Move Equip(WardrobeState s, MoonLaurelAssets.Verified? verified)
	{
		if (verified == null || !CanWear(s))
		{
			return new Move(s, Applied: false, "套装未开放或尚未兑换。");
		}
		return new Move(s with
		{
			Head = "moon-hat",
			Body = "lilac-cape"
		}, Applied: true, "已穿上整套睡衣。");
	}
}
