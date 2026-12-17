using System;
using System.Collections.Generic;
using System.Linq;

namespace Doulong.NextEconomy;

public static class Rules
{
	public record Outfit(string Key, string Body, string Name);

	public record State(int Gold, string[] Owned, int StarFragments, Dictionary<string, int>? CardCounts, Dictionary<string, int> Shards, string[] Unlocked, string? Head, string? Body);

	public record Reward(string Card, string? OutfitShard);

	public record Move(State State, bool Applied, string Message, Reward[]? Rewards = null);

	public const int RequiredShards = 6;

	public const int GoldForCardSet = 450;

	public const int MaximumBalance = 32000;

	public const int MaximumCopies = 1000000;

	public static readonly string[] Cards = new string[12]
	{
		"berry-milk", "carrot-cookie", "yarn-ball", "tea-cup", "moon-pillow", "sailboat", "sunflower-charm", "lilac-coat", "firefly-lantern", "cloud-swing",
		"star-tiara", "moon-music"
	};

	public static readonly Outfit[] Outfits = new Outfit[4]
	{
		new Outfit("sailor-hat", "sailor-collar", "水手服"),
		new Outfit("moon-laurel-v1", "moon-laurel-cape-v1", "睡衣"),
		new Outfit("postman-v1", "postman-jacket-v1", "邮差服"),
		new Outfit("wizard-v3", "wizard-cloak-v3", "巫师服")
	};

	public static int Price(int count)
	{
		return count switch
		{
			10 => 450, 
			1 => 50, 
			_ => -1, 
		};
	}

	public static string PickCard(Random random)
	{
		int num = random.Next(100);
		if (num >= 70)
		{
			if (num >= 94)
			{
				return Cards[random.Next(10, 12)];
			}
			return Cards[random.Next(6, 10)];
		}
		return Cards[random.Next(0, 6)];
	}

	public static Dictionary<string, int> Inventory(State s)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.Ordinal);
		if (s.CardCounts == null)
		{
			string[] owned = s.Owned;
			foreach (string text in owned)
			{
				if (Array.IndexOf(Cards, text) >= 0)
				{
					dictionary.TryAdd(text, 1);
				}
			}
		}
		else
		{
			string[] owned = Cards;
			foreach (string key in owned)
			{
				if (s.CardCounts.TryGetValue(key, out var value) && value > 0)
				{
					dictionary.Add(key, Math.Min(value, 1000000));
				}
			}
		}
		return dictionary;
	}

	public static int CompleteSets(State s)
	{
		Dictionary<string, int> inventory = Inventory(s);
		return Cards.Min((string key) => inventory.GetValueOrDefault(key));
	}

	private static string[] VisibleOwned(Dictionary<string, int> counts)
	{
		return Cards.Where(counts.ContainsKey).ToArray();
	}

	private static bool Owns(State s, Outfit set)
	{
		if (s.Unlocked.Contains<string>(set.Key, StringComparer.Ordinal))
		{
			return s.Unlocked.Contains<string>(set.Body, StringComparer.Ordinal);
		}
		return false;
	}

	private static Move No(State s, string message)
	{
		return new Move(s, Applied: false, message);
	}

	private static bool CanDrawSet(State s, Outfit set, Dictionary<string, int> shards)
	{
		if (!Owns(s, set))
		{
			return shards.GetValueOrDefault(set.Key) + ((!(set.Key != "sailor-hat")) ? shards.GetValueOrDefault(set.Body) : 0) < 6;
		}
		return false;
	}

	public static Move Draw(State s, int count, Random rng, ISet<string> releasedOutfitKeys)
	{
		int num = Price(count);
		if (num < 0)
		{
			return No(s, "无效扭蛋次数，没有扣金币。");
		}
		if (s.Gold < num)
		{
			return No(s, "游戏金币不够，没有扣金币。");
		}
		Dictionary<string, int> dictionary = Inventory(s);
		Dictionary<string, int> shards = new Dictionary<string, int>(s.Shards, StringComparer.Ordinal);
		Reward[] array = new Reward[count];
		for (int i = 0; i < count; i++)
		{
			string text = PickCard(rng);
			int valueOrDefault = dictionary.GetValueOrDefault(text);
			if (valueOrDefault >= 1000000)
			{
				return No(s, "卡片数量已达上限，没有扣金币。");
			}
			dictionary[text] = valueOrDefault + 1;
			Outfit[] array2 = Outfits.Where((Outfit a) => releasedOutfitKeys.Contains(a.Key) && CanDrawSet(s, a, shards)).ToArray();
			string text2 = null;
			if (array2.Length != 0)
			{
				text2 = array2[rng.Next(array2.Length)].Key;
				shards[text2] = shards.GetValueOrDefault(text2) + 1;
			}
			array[i] = new Reward(text, text2);
		}
		return new Move(s with
		{
			Gold = s.Gold - num,
			CardCounts = dictionary,
			Owned = VisibleOwned(dictionary),
			Shards = shards
		}, Applied: true, "扭蛋完成。", array);
	}

	public static Move RedeemCardSet(State s)
	{
		Dictionary<string, int> cards = Inventory(s);
		if (Cards.Any((string k) => !cards.ContainsKey(k)))
		{
			return No(s, "还有卡片没集齐，金币和卡片都未变。");
		}
		if (s.Gold > 31550)
		{
			return No(s, "金币余额将超过上限，未兑换。");
		}
		string[] cards2 = Cards;
		foreach (string key in cards2)
		{
			if (cards[key] == 1)
			{
				cards.Remove(key);
			}
			else
			{
				cards[key]--;
			}
		}
		return new Move(s with
		{
			Gold = s.Gold + 450,
			CardCounts = cards,
			Owned = VisibleOwned(cards)
		}, Applied: true, $"已消耗一套 12 张卡，获得 {450} 游戏金币。");
	}

	public static Move RedeemOutfit(State s, string key, ISet<string> releasedOutfitKeys)
	{
		Outfit outfit = Outfits.SingleOrDefault((Outfit x) => x.Key == key);
		if ((object)outfit == null || !releasedOutfitKeys.Contains(key))
		{
			return No(s, "套装尚未开放，碎片未变。");
		}
		if (Owns(s, outfit))
		{
			return No(s, "已拥有这套衣服，碎片未变。");
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>(s.Shards, StringComparer.Ordinal);
		int valueOrDefault = dictionary.GetValueOrDefault(key);
		int num = ((!(key != "sailor-hat")) ? dictionary.GetValueOrDefault(outfit.Body) : 0);
		if (valueOrDefault + num < 6)
		{
			return No(s, $"还需 {6 - valueOrDefault - num} 枚同款套装碎片。");
		}
		int num2 = Math.Min(valueOrDefault, 6);
		if (num2 == valueOrDefault)
		{
			dictionary.Remove(key);
		}
		else
		{
			dictionary[key] = valueOrDefault - num2;
		}
		int num3 = 6 - num2;
		if (num3 > 0 && num3 == num)
		{
			dictionary.Remove(outfit.Body);
		}
		else if (num3 > 0)
		{
			dictionary[outfit.Body] = num - num3;
		}
		return new Move(s with
		{
			Shards = dictionary,
			Unlocked = s.Unlocked.Union<string>(new string[2] { key, outfit.Body }, StringComparer.Ordinal).ToArray()
		}, Applied: true, "已兑换整套「" + outfit.Name + "」。");
	}

	public static Move Equip(State s, string? key, ISet<string> releasedOutfitKeys)
	{
		if (key == null)
		{
			return new Move(s with
			{
				Head = null,
				Body = null
			}, Applied: true, "已卸下套装。");
		}
		Outfit outfit = Outfits.SingleOrDefault((Outfit x) => x.Key == key);
		if ((object)outfit == null || !releasedOutfitKeys.Contains(key) || !Owns(s, outfit))
		{
			return No(s, "只可穿戴已兑换的整套衣服。");
		}
		return new Move(s with
		{
			Head = key,
			Body = outfit.Body
		}, Applied: true, "已穿上「" + outfit.Name + "」。");
	}
}
