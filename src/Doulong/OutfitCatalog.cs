using System;
using System.Collections.Generic;
using System.Linq;

namespace Doulong;

internal static class OutfitCatalog
{
	internal const int ShardsToRedeem = 6;

	internal static readonly WardrobeSave Empty = new WardrobeSave(new Dictionary<string, int>(StringComparer.Ordinal), Array.Empty<string>());

	internal static readonly OutfitItem[] Items = new OutfitItem[12]
	{
		new OutfitItem("berry-hat", "草莓贝雷帽", "\ud83c\udf53", WardrobeSlot.Head, 0),
		new OutfitItem("moon-hat", "月牙帽", "\ud83c\udf19", WardrobeSlot.Head, 1),
		new OutfitItem("sailor-hat", "水手服", "⚓", WardrobeSlot.Head, 2),
		new OutfitItem("lilac-cape", "丁香披肩", "\ud83d\udc9c", WardrobeSlot.Body, 3),
		new OutfitItem("sailor-collar", "水手领", "\ud83c\udf80", WardrobeSlot.Body, 4),
		new OutfitItem("star-vest", "星星背心", "⭐", WardrobeSlot.Body, 5),
		new OutfitItem("moon-laurel-v1", "睡衣", "☾", WardrobeSlot.Head, 1),
		new OutfitItem("moon-laurel-cape-v1", "睡衣", "☾", WardrobeSlot.Body, 1),
		new OutfitItem("postman-v1", "邮差服", "✉", WardrobeSlot.Head, 1),
		new OutfitItem("postman-jacket-v1", "邮差服", "✉", WardrobeSlot.Body, 1),
		new OutfitItem("wizard-v3", "巫师服", "✦", WardrobeSlot.Head, 1),
		new OutfitItem("wizard-cloak-v3", "巫师服", "✦", WardrobeSlot.Body, 1)
	};

	internal static readonly OutfitItem[] VisibleItems = new OutfitItem[4]
	{
		Items[2],
		Items[6],
		Items[8],
		Items[10]
	};

	internal static OutfitItem? Find(string? key)
	{
		return Items.FirstOrDefault((OutfitItem x) => x.Key == key);
	}

	internal static OutfitItem Draw(Random random)
	{
		return VisibleItems[random.Next(VisibleItems.Length)];
	}

	internal static bool Valid(WardrobeSave? wardrobe)
	{
		if ((object)wardrobe == null)
		{
			return true;
		}
		if (wardrobe.Shards == null || wardrobe.Unlocked == null || wardrobe.Shards.Count > Items.Length || wardrobe.Unlocked.Length > Items.Length || wardrobe.Unlocked.Distinct<string>(StringComparer.Ordinal).Count() != wardrobe.Unlocked.Length || wardrobe.Unlocked.Any((string k) => (object)Find(k) == null))
		{
			return false;
		}
		if (wardrobe.Shards.All<KeyValuePair<string, int>>(delegate(KeyValuePair<string, int> x)
		{
			if ((object)Find(x.Key) != null)
			{
				int value = x.Value;
				if (value > 0 && value <= 6)
				{
					return !wardrobe.Unlocked.Contains<string>(x.Key, StringComparer.Ordinal);
				}
			}
			return false;
		}) && Equipped(wardrobe.Head, WardrobeSlot.Head))
		{
			return Equipped(wardrobe.Body, WardrobeSlot.Body);
		}
		return false;
		bool Equipped(string? key, WardrobeSlot slot)
		{
			if (key != null)
			{
				OutfitItem? outfitItem = Find(key);
				if ((object)outfitItem != null && outfitItem.Slot == slot)
				{
					return wardrobe.Unlocked.Contains<string>(key, StringComparer.Ordinal);
				}
				return false;
			}
			return true;
		}
	}
}
