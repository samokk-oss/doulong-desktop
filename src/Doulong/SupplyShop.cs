using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace Doulong;

internal static class SupplyShop
{
	internal sealed record Item(string Key, string Name, int Price, int Min, int Max, string Kind, int Weight);

	internal const int WindowSeconds = 1800;

	internal const int InventoryLimit = 9999;

	internal const int BaseSlots = 4;

	internal static readonly Item[] Catalog = new Item[8]
	{
		new Item("carrot", "萝卜种子", 0, 3, 5, "seed", 100),
		new Item("goldfish", "普通鱼饵", 2, 4, 8, "bait", 90),
		new Item("strawberry", "草莓种子", 6, 2, 5, "seed", 72),
		new Item("sunflower", "向日葵种子", 10, 1, 4, "seed", 50),
		new Item("koi", "进阶鱼饵", 5, 2, 5, "bait", 64),
		new Item("bluefish", "高级鱼饵", 9, 1, 3, "bait", 18),
		new Item("corn", "玉米种子", 4, 2, 5, "seed", 80),
		new Item("blueberry", "蓝莓种子", 8, 1, 4, "seed", 55)
	};

	internal static int MaxSlots => Catalog.Select((Item item) => item.Key).Distinct<string>(StringComparer.Ordinal).Count();

	internal static int? ExpansionCost(int slots)
	{
		return (slots >= 4 && slots < MaxSlots) ? new int?(slots switch
		{
			4 => 80, 
			5 => 160, 
			6 => 260, 
			7 => 400, 
			_ => 400 + 180 * (slots - 7), 
		}) : ((int?)null);
	}

	internal static Item? Find(string? key)
	{
		return Catalog.FirstOrDefault((Item x) => x.Key == key);
	}

	internal static long WindowAt(DateTimeOffset when)
	{
		return Math.Max(0L, when.ToUnixTimeSeconds() / 1800);
	}

	internal static DateTimeOffset End(long window)
	{
		return DateTimeOffset.FromUnixTimeSeconds(Math.Min(DateTimeOffset.MaxValue.ToUnixTimeSeconds(), (window + 1) * 1800));
	}

	internal static bool ValidSupplies(Dictionary<string, int>? values)
	{
		if (values != null)
		{
			if (values.Count <= Catalog.Length)
			{
				return values.All<KeyValuePair<string, int>>(delegate(KeyValuePair<string, int> pair)
				{
					if ((object)Find(pair.Key) != null)
					{
						int value = pair.Value;
						if (value > 0)
						{
							return value <= 9999;
						}
						return false;
					}
					return false;
				});
			}
			return false;
		}
		return true;
	}

	internal static bool ValidStock(ShopStock? stock, int slots = 4)
	{
		if (slots < 4 || slots > MaxSlots)
		{
			return false;
		}
		if ((object)stock == null)
		{
			return slots == 4;
		}
		bool flag = stock.Seed == Guid.Empty || stock.Window < 0 || stock.Window > WindowAt(DateTimeOffset.MaxValue) || stock.Remaining == null || stock.Remaining.Count != slots;
		if (!flag)
		{
			int generation = stock.Generation;
			bool flag2 = (uint)(generation - 1) <= 2u;
			flag = !flag2;
		}
		if (flag)
		{
			return false;
		}
		Dictionary<string, int> initial = Generate(stock.Seed, stock.Window, stock.Generation, slots).Remaining;
		if (stock.Remaining.Count == initial.Count)
		{
			return stock.Remaining.All<KeyValuePair<string, int>>((KeyValuePair<string, int> kv) => kv.Value >= 0 && initial.TryGetValue(kv.Key, out var value) && kv.Value <= value);
		}
		return false;
	}

	internal static ShopStock Generate(Guid seed, long window, int generation = 3, int slots = 4)
	{
		Span<byte> span = stackalloc byte[24];
		seed.TryWriteBytes(span);
		BinaryPrimitives.WriteInt64LittleEndian(span.Slice(16), window);
		byte[] roll = SHA256.HashData(span);
		Dictionary<string, int> remaining = new Dictionary<string, int>(StringComparer.Ordinal);
		int[] array = (from item2 in Catalog.Take(generation switch
			{
				2 => 8, 
				1 => 6, 
				_ => Catalog.Length, 
			})
			select item2.Weight).ToArray();
		int num = 4;
		if (generation == 3)
		{
			Add(Catalog[0], 24);
			array[0] = 0;
			num = 3;
		}
		for (int num2 = 0; num2 < num; num2++)
		{
			uint num3 = BinaryPrimitives.ReadUInt32LittleEndian(roll.AsSpan(num2 * 4, 4)) % (uint)array.Sum();
			int num4;
			for (num4 = 0; num3 >= array[num4]; num4++)
			{
				num3 -= (uint)array[num4];
			}
			array[num4] = 0;
			Add(Catalog[num4], 20 + num2);
		}
		slots = Math.Clamp(slots, 4, MaxSlots);
		if (slots > 4)
		{
			byte[] array2 = SHA256.HashData(roll);
			int[] array3 = Catalog.Select((Item item2) => item2.Weight).ToArray();
			for (int num5 = 0; num5 < Catalog.Length; num5++)
			{
				if (remaining.ContainsKey(Catalog[num5].Key))
				{
					array3[num5] = 0;
				}
			}
			for (int num6 = 0; num6 < slots - 4; num6++)
			{
				if (num6 > 0 && num6 % 8 == 0)
				{
					array2 = SHA256.HashData(array2);
				}
				int num7 = num6 % 8;
				uint num8 = BinaryPrimitives.ReadUInt32LittleEndian(array2.AsSpan(num7 * 4, 4)) % (uint)array3.Sum();
				int num9;
				for (num9 = 0; num8 >= array3[num9]; num9++)
				{
					num8 -= (uint)array3[num9];
				}
				array3[num9] = 0;
				Item item = Catalog[num9];
				remaining[item.Key] = item.Min + array2[20 + num7] % (item.Max - item.Min + 1);
			}
		}
		return new ShopStock(seed, window, remaining, generation);
		void Add(Item item2, int at)
		{
			remaining.Add(item2.Key, item2.Min + roll[at] % (item2.Max - item2.Min + 1));
		}
	}
}
