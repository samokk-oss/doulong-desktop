using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Doulong;

internal sealed class DoulongPondCore(DoulongFarmCore wallet)
{
	internal static readonly PondSpecies[] Species = new PondSpecies[6]
	{
		new PondSpecies("goldfish", "金鱼", 2, 7, 0, "\ud83d\udc20"),
		new PondSpecies("koi", "锦鲤", 5, 14, 2, "\ud83c\udf8f"),
		new PondSpecies("bluefish", "蓝鳍鱼", 9, 22, 4, "\ud83d\udc1f"),
		new PondSpecies("moonkoi", "月光锦鲤", 0, 34, 2, "\ud83c\udf19", Rare: true),
		new PondSpecies("trout", "银纹鳟", 0, 12, 9, "\ud83d\udc1f"),
		new PondSpecies("glassfish", "琉璃鳉", 0, 19, 11, "\ud83d\udc20", Rare: true)
	};

	internal static readonly PondSpecies[] Baits = Species.Where((PondSpecies s) => s.BaitCost > 0).ToArray();

	internal const int HookAnimationMs = 1580;

	private static readonly PondSave Empty = new PondSave(new PondCast[4]);

	internal const int InventoryCap = 9999;

	private static readonly int[][] CatchWeights = new int[3][]
	{
		new int[6] { 61, 18, 5, 1, 12, 3 },
		new int[6] { 32, 31, 11, 3, 16, 7 },
		new int[6] { 13, 30, 23, 9, 13, 12 }
	};

	internal int ActiveSlot
	{
		get
		{
			int num = -1;
			PondCast[] cells = State.Cells;
			for (int i = 0; i < cells.Length; i++)
			{
				PondCast pondCast = cells[i];
				if ((object)pondCast != null && (num < 0 || pondCast.CastAt < cells[num].CastAt))
				{
					num = i;
				}
			}
			return num;
		}
	}

	internal PondCast? ActiveLine
	{
		get
		{
			int activeSlot = ActiveSlot;
			if (activeSlot < 0)
			{
				return null;
			}
			return State.Cells[activeSlot];
		}
	}

	internal int QueuedLines => Math.Max(0, State.Cells.Count((PondCast c) => (object)c != null) - 1);

	internal PondSave State
	{
		get
		{
			PondSave pond = wallet.State.Pond;
			if ((object)pond != null)
			{
				PondCast[] cells = pond.Cells;
				if (cells != null && cells.Length == 4)
				{
					return pond;
				}
			}
			return Empty;
		}
	}

	internal int Coins => wallet.State.Coins;

	internal bool Ready
	{
		get
		{
			if (wallet.Ready)
			{
				if ((object)wallet.State.Pond != null)
				{
					PondCast[] cells = wallet.State.Pond.Cells;
					if (cells != null && cells.Length == 4 && cells.All((PondCast f) => (object)f == null || ((object)Kind(f.Fish) != null && f.BiteAt >= f.CastAt && f.BiteAt - f.CastAt <= TimeSpan.FromMinutes(3L))))
					{
						int premiumCasts = wallet.State.Pond.PremiumCasts;
						if (premiumCasts >= 0 && premiumCasts <= 3)
						{
							if (wallet.State.Pond.Inventory != null)
							{
								if (wallet.State.Pond.Inventory.Count <= Species.Length)
								{
									return wallet.State.Pond.Inventory.All(delegate(KeyValuePair<string, int> kv)
									{
										if ((object)Kind(kv.Key) != null)
										{
											int value = kv.Value;
											if (value >= 1)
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
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal static (PondSpecies Fish, int Percent)[] CatchOdds(string bait)
	{
		int tier = Array.FindIndex(Baits, (PondSpecies s) => s.Key == bait);
		if (tier >= 0)
		{
			return Species.Select((PondSpecies s, int i) => (s: s, CatchWeights[tier][i])).ToArray();
		}
		return Array.Empty<(PondSpecies, int)>();
	}

	internal static string? CatchKey(string bait, int roll)
	{
		int num = Array.FindIndex(Baits, (PondSpecies s) => s.Key == bait);
		bool flag = num < 0;
		if (!flag)
		{
			bool flag2 = ((roll < 0 || roll >= 100) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return null;
		}
		for (int num2 = 0; num2 < Species.Length; num2++)
		{
			if (roll < CatchWeights[num][num2])
			{
				return Species[num2].Key;
			}
			roll -= CatchWeights[num][num2];
		}
		return null;
	}

	internal static string? CatchForCast(string bait, DateTimeOffset castAt)
	{
		if (!Baits.Any((PondSpecies s) => s.Key == bait))
		{
			return null;
		}
		byte[] array = SHA256.HashData(Encoding.ASCII.GetBytes("doulong/pond/v2/" + bait + "/" + castAt.UtcTicks.ToString(CultureInfo.InvariantCulture)));
		while (true)
		{
			byte[] array2 = array;
			foreach (byte b in array2)
			{
				if (b < 200)
				{
					return CatchKey(bait, b % 100);
				}
			}
			array = SHA256.HashData(array);
		}
	}

	internal static DateTimeOffset HookReady(PondCast line)
	{
		if (!(line.BiteAt < line.CastAt.AddMilliseconds(1580.0)))
		{
			return line.CastAt.AddMilliseconds(1580.0);
		}
		return line.BiteAt;
	}

	internal static double Meter(DateTimeOffset bite, DateTimeOffset now)
	{
		double num = Math.Max(0.0, (now - bite).TotalMilliseconds) % 2900.0 / 1450.0;
		if (!(num <= 1.0))
		{
			return 2.0 - num;
		}
		return num;
	}

	internal static double WindowStart(string fish)
	{
		if (fish == "glassfish")
		{
			return 0.43;
		}
		if (!(fish == "moonkoi"))
		{
			return 0.35;
		}
		return 0.51;
	}

	internal static double WindowEnd(string fish)
	{
		if (fish == "glassfish")
		{
			return 0.66;
		}
		if (!(fish == "moonkoi"))
		{
			return 0.71;
		}
		return 0.64;
	}

	internal static bool HitsWindow(string fish, double value)
	{
		if (double.IsFinite(value) && value >= WindowStart(fish))
		{
			return value <= WindowEnd(fish);
		}
		return false;
	}

	internal int FishCount(string fish)
	{
		Dictionary<string, int> inventory = State.Inventory;
		if (inventory == null || !inventory.TryGetValue(fish, out var value))
		{
			return 0;
		}
		return value;
	}

	internal static string Rarity(string fish)
	{
		return fish switch
		{
			"goldfish" => "普通", 
			"koi" => "少见", 
			"bluefish" => "稀有", 
			"moonkoi" => "极稀有", 
			"trout" => "少见", 
			"glassfish" => "稀有", 
			_ => "未知", 
		};
	}

	internal static PondSpecies? Kind(string? k)
	{
		return Species.FirstOrDefault((PondSpecies s) => s.Key == k);
	}

	internal PondAction[] Allowed(DateTimeOffset now)
	{
		if (!Ready)
		{
			return Array.Empty<PondAction>();
		}
		PondCast activeLine = ActiveLine;
		if ((object)activeLine == null)
		{
			if (Species.Any((PondSpecies s) => FishCount(s.Key) >= 9999))
			{
				return Array.Empty<PondAction>();
			}
			return (from s in Baits
				where wallet.SupplyCount(s.Key) > 0
				select new PondAction("cast", 0, s.Key)).ToArray();
		}
		if (!(now >= HookReady(activeLine)) || FishCount(activeLine.Fish) >= 9999)
		{
			return Array.Empty<PondAction>();
		}
		return new PondAction[1]
		{
			new PondAction("reel", 0, activeLine.Fish)
		};
	}

	internal bool Apply(string op, int i, string? fish, DateTimeOffset now, out string label, int deliveryDelayMs = 0)
	{
		label = "";
		if (!Allowed(now).Any((PondAction a) => a.Operation == op && a.Plot == i && a.Fish == fish))
		{
			return false;
		}
		PondSpecies pondSpecies = Kind(fish);
		PondCast[] array = (PondCast[])State.Cells.Clone();
		Dictionary<string, int> inventory = State.Inventory;
		if (op == "cast")
		{
			DateTimeOffset castAt = now.AddMilliseconds(deliveryDelayMs);
			string text = CatchForCast(pondSpecies.Key, castAt);
			if (text == null)
			{
				return false;
			}
			array[0] = new PondCast(text, castAt, castAt.AddMilliseconds(1580.0));
			if (!wallet.SavePondCast(State with
			{
				Cells = array
			}, pondSpecies.Key))
			{
				label = "抛竿没保存成功，鱼饵没扣。";
				return false;
			}
			label = "抛竿了，用了 1 份鱼饵";
			return true;
		}
		if (!(op == "reel"))
		{
			return false;
		}
		int activeSlot = ActiveSlot;
		if (activeSlot < 0)
		{
			return false;
		}
		array[activeSlot] = null;
		inventory = ((inventory == null) ? new Dictionary<string, int>(StringComparer.Ordinal) : new Dictionary<string, int>(inventory, StringComparer.Ordinal));
		inventory[pondSpecies.Key] = FishCount(pondSpecies.Key) + 1;
		label = $"钓起{pondSpecies.Name}（{Rarity(pondSpecies.Key)}），已放进仓库";
		if (wallet.SavePond(State with
		{
			Cells = array,
			Inventory = inventory
		}, 0))
		{
			return true;
		}
		label = "鱼塘没有保存成功，鱼和金币都没变。";
		return false;
	}

	internal bool MissReel(int i, PondCast expected, DateTimeOffset now, out string label)
	{
		label = "鱼塘没能保存，原样保留了这竿。";
		int activeSlot = ActiveSlot;
		if (!Ready || i != 0 || activeSlot < 0 || State.Cells[activeSlot] != expected || now < HookReady(expected))
		{
			return false;
		}
		PondCast[] array = (PondCast[])State.Cells.Clone();
		array[activeSlot] = null;
		if (!wallet.SavePond(State with
		{
			Cells = array
		}, 0))
		{
			return false;
		}
		label = "鱼跑掉了";
		return true;
	}

	internal static int CheckSharedPool()
	{
		if (Baits.Length != 3 || Species.Length != 6 || Baits[0].BaitCost != 2 || Baits[1].BaitCost != 5 || Baits[2].BaitCost != 9)
		{
			return 270;
		}
		int[] array = new int[Species.Length];
		for (int i = 0; i < Baits.Length; i++)
		{
			string bait = Baits[i].Key;
			(PondSpecies, int)[] array2 = CatchOdds(bait);
			if (array2.Length != Species.Length || array2.Sum(((PondSpecies Fish, int Percent) x) => x.Percent) != 100)
			{
				return 271;
			}
			for (int num = 0; num < Species.Length; num++)
			{
				PondSpecies species = Species[num];
				if (array2[num].Item1 != species || array2[num].Item2 <= 0 || Enumerable.Range(0, 100).Count((int r) => CatchKey(bait, r) == species.Key) != array2[num].Item2 || (i > 0 && array[num] == array2[num].Item2))
				{
					return 272;
				}
				bool flag = i > 0;
				if (flag)
				{
					bool flag2;
					switch (species.Key)
					{
					case "bluefish":
					case "moonkoi":
					case "glassfish":
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = flag2;
				}
				if (flag && array[num] >= array2[num].Item2)
				{
					return 273;
				}
				array[num] = array2[num].Item2;
			}
		}
		if (CatchKey("moonkoi", 0) == null && CatchKey("trout", 0) == null && CatchKey("glassfish", 0) == null && CatchKey("goldfish", -1) == null && CatchKey("goldfish", 100) == null)
		{
			PondSpecies? pondSpecies = Kind("trout");
			if ((object)pondSpecies != null && pondSpecies.Reward == 12)
			{
				PondSpecies? pondSpecies2 = Kind("glassfish");
				if ((object)pondSpecies2 != null && pondSpecies2.Reward == 19 && !(Rarity("trout") != "少见") && !(Rarity("glassfish") != "稀有") && !(WindowEnd("glassfish") - WindowStart("glassfish") >= WindowEnd("trout") - WindowStart("trout")))
				{
					string text = Path.Combine(Path.GetTempPath(), "Doulong-SharedPond-" + Guid.NewGuid().ToString("N"));
					Directory.CreateDirectory(text);
					string text2 = Path.Combine(text, "wallet.json");
					try
					{
						File.WriteAllText(text2, JsonSerializer.Serialize(new FarmSave(30, new FarmPlot[5], new PondSave(new PondCast[4], null, 3), null, null, null, null, null, new Dictionary<string, int>
						{
							["bluefish"] = 1,
							["koi"] = 1
						})));
						DoulongPondCore doulongPondCore = new DoulongPondCore(new DoulongFarmCore(text2));
						DateTimeOffset dateTimeOffset = new DateTimeOffset(2026, 12, 15, 1, 2, 3, TimeSpan.Zero);
						if (!doulongPondCore.Apply("cast", 0, "bluefish", dateTimeOffset, out string label) || doulongPondCore.Coins != 30 || doulongPondCore.ActiveLine?.Fish != CatchForCast("bluefish", dateTimeOffset) || doulongPondCore.State.PremiumCasts != 3)
						{
							return 275;
						}
						DoulongPondCore doulongPondCore2 = new DoulongPondCore(new DoulongFarmCore(text2));
						PondCast activeLine = doulongPondCore2.ActiveLine;
						if ((object)activeLine == null || activeLine != doulongPondCore.ActiveLine || !doulongPondCore2.MissReel(0, activeLine, activeLine.BiteAt, out label) || (object)doulongPondCore2.ActiveLine != null || doulongPondCore2.State.Inventory != null || doulongPondCore2.Coins != 30)
						{
							return 276;
						}
						DateTimeOffset now = dateTimeOffset.AddMinutes(1.0);
						if (doulongPondCore2.Apply("cast", 0, "koi", now, out label))
						{
							PondCast activeLine2 = doulongPondCore2.ActiveLine;
							if ((object)activeLine2 != null && doulongPondCore2.Apply("reel", 0, activeLine2.Fish, activeLine2.BiteAt, out label) && doulongPondCore2.FishCount(activeLine2.Fish) == 1 && !doulongPondCore2.Apply("reel", 0, activeLine2.Fish, activeLine2.BiteAt, out label) && doulongPondCore2.Coins == 30)
							{
								return 0;
							}
						}
						return 277;
					}
					finally
					{
						if (File.Exists(text2))
						{
							File.Delete(text2);
						}
						Directory.Delete(text, recursive: false);
					}
				}
			}
		}
		return 274;
	}

	internal bool SellOne(string? fish, out string label)
	{
		label = "";
		if (Ready)
		{
			PondSpecies pondSpecies = Kind(fish);
			if ((object)pondSpecies != null && FishCount(pondSpecies.Key) > 0)
			{
				if (Coins > 1000000 - pondSpecies.Reward)
				{
					label = "金币已接近上限，这条鱼先留在仓库。";
					return false;
				}
				Dictionary<string, int> dictionary = new Dictionary<string, int>(State.Inventory, StringComparer.Ordinal);
				int num = FishCount(pondSpecies.Key);
				if (num == 1)
				{
					dictionary.Remove(pondSpecies.Key);
				}
				else
				{
					dictionary[pondSpecies.Key] = num - 1;
				}
				if (!wallet.SavePond(State with
				{
					Inventory = dictionary
				}, pondSpecies.Reward))
				{
					label = "没有保存成功，鱼和金币都没变。";
					return false;
				}
				label = $"卖出 1 条{pondSpecies.Name}，获得 {pondSpecies.Reward} 金币";
				return true;
			}
		}
		label = "仓库里没有这条鱼。";
		return false;
	}
}
