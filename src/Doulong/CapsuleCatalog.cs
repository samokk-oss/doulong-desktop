using System;
using System.Linq;

namespace Doulong;

internal static class CapsuleCatalog
{
	internal const int FragmentCap = 1000000;

	internal static readonly CapsuleSave Empty = new CapsuleSave(Array.Empty<string>(), 0);

	internal static readonly CapsuleCollectible[] Items = new CapsuleCollectible[12]
	{
		new CapsuleCollectible("berry-milk", "草莓牛奶", "\ud83e\udd5b", CapsuleTier.Common, 0),
		new CapsuleCollectible("carrot-cookie", "胡萝卜曲奇", "\ud83c\udf6a", CapsuleTier.Common, 1),
		new CapsuleCollectible("yarn-ball", "软绒毛球", "\ud83e\uddf6", CapsuleTier.Common, 2),
		new CapsuleCollectible("tea-cup", "迷你茶杯", "\ud83c\udf75", CapsuleTier.Common, 3),
		new CapsuleCollectible("moon-pillow", "月亮抱枕", "\ud83c\udf19", CapsuleTier.Common, 4),
		new CapsuleCollectible("sailboat", "小帆船", "⛵", CapsuleTier.Common, 5),
		new CapsuleCollectible("sunflower-charm", "向日葵挂件", "\ud83c\udf3b", CapsuleTier.Rare, 6),
		new CapsuleCollectible("lilac-coat", "丁香雨衣", "\ud83e\udde5", CapsuleTier.Rare, 7),
		new CapsuleCollectible("firefly-lantern", "萤火小灯", "\ud83c\udfee", CapsuleTier.Rare, 8),
		new CapsuleCollectible("cloud-swing", "云朵秋千", "☁", CapsuleTier.Rare, 9),
		new CapsuleCollectible("star-tiara", "星星冠冕", "\ud83d\udc51", CapsuleTier.Special, 10),
		new CapsuleCollectible("moon-music", "月光八音盒", "\ud83c\udfb5", CapsuleTier.Special, 11)
	};

	internal static CapsuleCollectible? Find(string? key)
	{
		return Items.FirstOrDefault((CapsuleCollectible x) => x.Key == key);
	}

	internal static int Price(int count)
	{
		return count switch
		{
			1 => 50, 
			10 => 450, 
			_ => -1, 
		};
	}

	internal static int DuplicateValue(CapsuleTier tier)
	{
		return tier switch
		{
			CapsuleTier.Common => 1, 
			CapsuleTier.Rare => 3, 
			_ => 8, 
		};
	}

	internal static int RedeemCost(CapsuleTier tier)
	{
		return tier switch
		{
			CapsuleTier.Common => 5, 
			CapsuleTier.Rare => 15, 
			_ => 40, 
		};
	}

	internal static string TierName(CapsuleTier tier)
	{
		return tier switch
		{
			CapsuleTier.Common => "普通", 
			CapsuleTier.Rare => "稀有", 
			_ => "特别", 
		};
	}

	internal static CapsuleTier TierAt(int roll)
	{
		if (roll < 94)
		{
			if (roll >= 0 && roll < 70)
			{
				return CapsuleTier.Common;
			}
			if (roll >= 70)
			{
				return CapsuleTier.Rare;
			}
		}
		else if (roll >= 100)
		{
			goto IL_0050;
		}
		if (roll >= 94)
		{
			return CapsuleTier.Special;
		}
		goto IL_0050;
		IL_0050:
		throw new ArgumentOutOfRangeException("roll");
	}

	internal static CapsuleCollectible Draw(Random random)
	{
		CapsuleTier tier = TierAt(random.Next(100));
		CapsuleCollectible[] array = Items.Where((CapsuleCollectible x) => x.Tier == tier).ToArray();
		return array[random.Next(array.Length)];
	}

	internal static bool Valid(CapsuleSave? state)
	{
		bool flag = (object)state == null;
		if (!flag)
		{
			int num;
			if (state.Owned != null && state.Owned.Length <= Items.Length && state.Owned.Distinct<string>(StringComparer.Ordinal).Count() == state.Owned.Length && state.Owned.All((string key) => (object)Find(key) != null) && OutfitCatalog.Valid(state.Wardrobe))
			{
				int fragments = state.Fragments;
				num = ((fragments >= 0 && fragments <= 1000000) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool flag2 = (byte)num != 0;
			if (flag2)
			{
				bool flag3 = state.Last == null;
				if (!flag3)
				{
					int fragments = state.Last.Length;
					bool flag4 = ((fragments == 1 || fragments == 10) ? true : false);
					flag3 = flag4 && state.Last.All(delegate(CapsuleDrop drop)
					{
						if ((object)drop != null)
						{
							CapsuleCollectible capsuleCollectible = Find(drop.Key);
							if ((object)capsuleCollectible != null && state.Owned.Contains<string>(drop.Key, StringComparer.Ordinal) && ((drop.OutfitShard == null) ? (!drop.OutfitShardStored) : ((object)OutfitCatalog.Find(drop.OutfitShard) != null)) && drop.Fragments >= 0)
							{
								return drop.Fragments <= (drop.Duplicate ? DuplicateValue(capsuleCollectible.Tier) : 0) + ((drop.OutfitShard != null && !drop.OutfitShardStored) ? 1 : 0);
							}
						}
						return false;
					});
				}
				flag2 = flag3;
			}
			flag = flag2;
		}
		return flag;
	}
}
