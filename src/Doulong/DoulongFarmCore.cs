using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using Doulong.NextEconomy;

namespace Doulong;

internal sealed class DoulongFarmCore
{
	internal static readonly FarmCrop[] Crops = new FarmCrop[5]
	{
		new FarmCrop("carrot", "萝卜", 0, 7, 120, "\ud83e\udd55"),
		new FarmCrop("strawberry", "草莓", 6, 13, 300, "\ud83c\udf53"),
		new FarmCrop("sunflower", "向日葵", 10, 24, 600, "\ud83c\udf3b"),
		new FarmCrop("corn", "玉米", 4, 11, 240, "\ud83c\udf3d"),
		new FarmCrop("blueberry", "蓝莓", 8, 19, 450, "\ud83e\uded0")
	};

	internal const int Fields = 5;

	private const int WalletSaveLimit = 32000;

	private readonly string _file;

	internal const int CropInventoryCap = 9999;

	internal static readonly ToyShopProduct[] ToyShopCatalog = new ToyShopProduct[4]
	{
		new ToyShopProduct("slide", "滑梯", 60, 1),
		new ToyShopProduct("swing", "秋千", 90, 2),
		new ToyShopProduct("seesaw", "跷跷板", 120, 4),
		new ToyShopProduct("feeder", "自动喂食器", 100, 8)
	};

	internal const int WorkMinuteCoins = 12;

	internal const int WorkFood = 3;

	internal const int WorkMood = 1;

	internal const int WorkEnergy = 4;

	internal CapsuleSave CapsuleCollection => State.Capsules ?? CapsuleCatalog.Empty;

	internal FarmSave State { get; private set; } = new FarmSave(15, new FarmPlot[5]);

	internal bool Ready { get; private set; } = true;

	internal int ShopShelfSlots => State.ShopSlots;

	internal int? ShopNextExpansionCost => SupplyShop.ExpansionCost(ShopShelfSlots);

	internal bool ShopAutoPurchase => State.ShopAutoPurchase;

	internal FeederSave Feeder
	{
		get
		{
			FeederSave feeder = State.Feeder;
			if ((object)feeder == null || !feeder.Valid)
			{
				return FeederSave.Empty;
			}
			return feeder;
		}
	}

	internal WardrobeSave Wardrobe => (WardrobeSave)StageBridge.NormalizeWardrobe(CapsuleCollection.Wardrobe ?? OutfitCatalog.Empty);

	internal bool WardrobeTravelLocked => (object)State.Travel?.Active != null;

	internal static int CheckAutoSupplyShop()
	{
		string text = Path.Combine(Path.GetTempPath(), "Doulong-auto-supply-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "farm.json");
		DateTimeOffset dateTimeOffset = new DateTimeOffset(2026, 12, 15, 4, 1, 0, TimeSpan.Zero);
		long num = SupplyShop.WindowAt(dateTimeOffset);
		Guid seed = Guid.Parse("728e0066-b641-4fa2-ab27-ef8b5822538c");
		ShopStock shop = SupplyShop.Generate(seed, num);
		try
		{
			File.WriteAllText(text2, JsonSerializer.Serialize(new FarmSave(1100, new FarmPlot[5], null, null, null, null, null, shop)));
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text2);
			ShopOffer[] array = doulongFarmCore.ShopView(dateTimeOffset);
			if (doulongFarmCore.ShopAutoPurchase || !doulongFarmCore.SetShopAutoPurchase(enabled: true, dateTimeOffset) || doulongFarmCore.State.Coins != 1100 || !doulongFarmCore.ShopView(dateTimeOffset).SequenceEqual(array) || doulongFarmCore.State.Supplies != null)
			{
				return 295;
			}
			DoulongFarmCore restarted = new DoulongFarmCore(text2);
			if (!restarted.ShopAutoPurchase || restarted.State.Coins != 1100 || !restarted.ShopView(dateTimeOffset).SequenceEqual(array))
			{
				return 296;
			}
			if (!restarted.TryExpandShop(4, dateTimeOffset, out string message) || restarted.ShopShelfSlots != 5 || restarted.State.Coins != 1020 || restarted.State.Supplies != null || restarted.ShopView(dateTimeOffset).Length != 5)
			{
				return 297;
			}
			DateTimeOffset now = dateTimeOffset.AddMinutes(30.0);
			ShopStock shopStock = SupplyShop.Generate(seed, num + 1, 3, 5);
			int num2 = shopStock.Remaining.Sum<KeyValuePair<string, int>>((KeyValuePair<string, int> x) => x.Value * SupplyShop.Find(x.Key).Price);
			if (!restarted.EnsureShopStock(now) || restarted.State.Coins != 1020 - num2 || restarted.ShopShelfSlots != 5 || shopStock.Remaining.Any<KeyValuePair<string, int>>((KeyValuePair<string, int> x) => restarted.SupplyCount(x.Key) != x.Value) || restarted.ShopView(now).Any((ShopOffer x) => x.Stock != 0))
			{
				return 298;
			}
			restarted = new DoulongFarmCore(text2);
			int coins = restarted.State.Coins;
			if (!restarted.EnsureShopStock(now.AddMinutes(3.0)) || !restarted.EnsureShopStock(dateTimeOffset) || restarted.State.Coins != coins || restarted.BuyShopItem("carrot", now, out message))
			{
				return 299;
			}
			DateTimeOffset now2 = now.AddMinutes(90.0);
			ShopStock shopStock2 = SupplyShop.Generate(seed, num + 4, 3, 5);
			if (!restarted.EnsureShopStock(now2) || restarted.State.Coins != coins - shopStock2.Remaining.Sum<KeyValuePair<string, int>>((KeyValuePair<string, int> x) => x.Value * SupplyShop.Find(x.Key).Price))
			{
				return 300;
			}
			int coins2 = restarted.State.Coins;
			if (!restarted.SetShopAutoPurchase(enabled: false, now2.AddMinutes(30.0)) || restarted.ShopAutoPurchase || restarted.State.Coins != coins2 || restarted.ShopView(now2.AddMinutes(60.0)).All((ShopOffer x) => x.Stock == 0))
			{
				return 301;
			}
			int num3 = 9999;
			File.WriteAllText(text2, JsonSerializer.Serialize(new FarmSave(3, new FarmPlot[5], null, null, null, null, null, SupplyShop.Generate(seed, num, 3, 8), new Dictionary<string, int> { ["carrot"] = num3 - 1 }, null, 0, 8, ShopAutoPurchase: true)));
			doulongFarmCore = new DoulongFarmCore(text2);
			if (!doulongFarmCore.EnsureShopStock(now) || doulongFarmCore.State.Coins != 1 || doulongFarmCore.SupplyCount("goldfish") != 1 || doulongFarmCore.SupplyCount("carrot") != num3 || doulongFarmCore.ShopShelfSlots != 8 || doulongFarmCore.ShopView(now).Single((ShopOffer x) => x.Key == "carrot").Stock < 2 || doulongFarmCore.SupplyCount("koi") != 0)
			{
				return 302;
			}
			FarmSave state = doulongFarmCore.State;
			File.Delete(text2);
			Directory.CreateDirectory(text2);
			if (doulongFarmCore.EnsureShopStock(now.AddMinutes(30.0)) || (object)state != doulongFarmCore.State)
			{
				return 303;
			}
			return 0;
		}
		finally
		{
			if (Directory.Exists(text2))
			{
				Directory.Delete(text2);
			}
			else
			{
				File.Delete(text2);
			}
			Directory.Delete(text);
		}
	}

	internal bool TryDrawCapsules(int count, Random random, out CapsuleDrop[] drops, out string message)
	{
		Array drops2;
		bool result = StageBridge.Draw(this, count, random, out drops2, out message);
		drops = (CapsuleDrop[])drops2;
		return result;
	}

	internal bool TryRedeemCapsule(string key, out string message)
	{
		message = "";
		FarmSave state = State;
		if (Ready && CapsuleCatalog.Valid(state.Capsules))
		{
			CapsuleCollectible capsuleCollectible = CapsuleCatalog.Find(key);
			if ((object)capsuleCollectible != null)
			{
				CapsuleSave capsuleCollection = CapsuleCollection;
				if (capsuleCollection.Owned.Contains<string>(key, StringComparer.Ordinal))
				{
					message = "已经拥有这枚收藏。";
					return false;
				}
				int num = CapsuleCatalog.RedeemCost(capsuleCollectible.Tier);
				if (capsuleCollection.Fragments < num)
				{
					message = "星星碎片还不够。";
					return false;
				}
				CapsuleSave obj = capsuleCollection with
				{
					Owned = capsuleCollection.Owned.Append(key).ToArray(),
					Fragments = capsuleCollection.Fragments - num
				};
				StageBridge.SyncStarRedeem(obj, key);
				CapsuleSave capsules = obj;
				if (!Save(state with
				{
					Capsules = capsules
				}))
				{
					message = "没有保存成功，碎片和收藏没变。";
					return false;
				}
				message = "已兑换「" + capsuleCollectible.Name + "」。";
				return true;
			}
		}
		message = "兑换暂时不可用，碎片没变。";
		return false;
	}

	internal bool TrySpendOnDaily(string? key, DoulongCareSave before, out DoulongCareSave after, out string error)
	{
		after = before;
		if (Ready && before.Valid)
		{
			DailyActivityOffer dailyActivityOffer = DailyActivityCatalog.Find(key);
			if ((object)dailyActivityOffer != null)
			{
				if (State.Coins < dailyActivityOffer.Price)
				{
					error = "金币还不够。";
					return false;
				}
				DoulongCareSave doulongCareSave = before.Change(dailyActivityOffer.Fullness, dailyActivityOffer.Mood, dailyActivityOffer.Energy);
				if (!SaveCare(doulongCareSave, dailyActivityOffer.Price))
				{
					error = "没存成功，金币没有扣。";
					return false;
				}
				after = doulongCareSave;
				error = "";
				return true;
			}
		}
		error = "今天暂时玩不了。";
		return false;
	}

	internal static int CheckDailyWallet()
	{
		string text = Path.Combine(Path.GetTempPath(), "Doulong-Daily-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		try
		{
			string file = Path.Combine(text, "farm.json");
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(file);
			DoulongCareSave doulongCareSave = new DoulongCareSave(91, 54, 3);
			if (doulongFarmCore.TrySpendOnDaily("bubble-bath", doulongCareSave, out DoulongCareSave after, out string error) || doulongFarmCore.State.Coins != 15)
			{
				return 31;
			}
			if (doulongFarmCore.TrySpendOnDaily("unknown", doulongCareSave, out after, out error) || doulongFarmCore.State.Coins != 15)
			{
				return 32;
			}
			if (!doulongFarmCore.SavePond(new PondSave(new PondCast[1]), 300))
			{
				return 33;
			}
			DailyActivityOffer[] all = DailyActivityCatalog.All;
			foreach (DailyActivityOffer dailyActivityOffer in all)
			{
				DoulongCareSave doulongCareSave2 = doulongCareSave.Change(dailyActivityOffer.Fullness, dailyActivityOffer.Mood, dailyActivityOffer.Energy);
				int coins = doulongFarmCore.State.Coins;
				if (!doulongFarmCore.TrySpendOnDaily(dailyActivityOffer.Key, doulongCareSave, out DoulongCareSave after2, out error) || after2 != doulongCareSave2 || doulongFarmCore.State.Coins != coins - dailyActivityOffer.Price || doulongFarmCore.State.Care != doulongCareSave2)
				{
					return 34;
				}
				doulongFarmCore = new DoulongFarmCore(file);
				if (!doulongFarmCore.Ready || doulongFarmCore.State.Coins != coins - dailyActivityOffer.Price || doulongFarmCore.State.Care != doulongCareSave2)
				{
					return 35;
				}
				doulongCareSave = doulongCareSave2;
			}
			if (doulongFarmCore.State.Coins != 75 || doulongCareSave != new DoulongCareSave(100, 100, 5))
			{
				return 36;
			}
			if (!doulongFarmCore.TrySpendOnDaily("bubble-bath", doulongCareSave, out after, out error) || doulongFarmCore.State.Coins != 55)
			{
				return 37;
			}
			string text2 = Path.Combine(text, "denied.json");
			DoulongFarmCore doulongFarmCore2 = new DoulongFarmCore(text2);
			if (!doulongFarmCore2.SavePond(new PondSave(new PondCast[1]), 50))
			{
				return 38;
			}
			File.Delete(text2);
			Directory.CreateDirectory(text2);
			if (doulongFarmCore2.TrySpendOnDaily("bubble-bath", doulongCareSave, out DoulongCareSave after3, out error) || after3 != doulongCareSave || doulongFarmCore2.State.Coins != 65)
			{
				return 39;
			}
			if (DailyActivityCatalog.All.Select((DailyActivityOffer o) => o.ArtFile).Distinct().Count() != 5 || DailyActivityCatalog.All.Any((DailyActivityOffer p) => p.HoldMs < 9000 || p.HoldMs > 16000 || DailyActivityCatalog.Cel(p, 0L) != 0 || DailyActivityCatalog.Cel(p, p.Milliseconds[0]) != 1 || DailyActivityCatalog.Cel(p, p.Milliseconds[0] + p.Milliseconds[1]) != 2 || DailyActivityCatalog.Cel(p, p.HoldMs - 1700) != 3))
			{
				return 40;
			}
			return 0;
		}
		finally
		{
			Directory.Delete(text, recursive: true);
		}
	}

	internal DoulongFarmCore(string file)
	{
		_file = file;
		try
		{
			FileInfo fileInfo = new FileInfo(file);
			if (!fileInfo.Exists)
			{
				return;
			}
			FarmSave farmSave = ((fileInfo.Length < 32000 && (fileInfo.Attributes & FileAttributes.ReparsePoint) == 0) ? JsonSerializer.Deserialize<FarmSave>(File.ReadAllText(file)) : null);
			bool flag = (object)farmSave == null;
			if (!flag)
			{
				int coins = farmSave.Coins;
				flag = ((coins < 0 || coins > 1000000) ? true : false);
			}
			if (!flag)
			{
				FarmPlot[] plots = farmSave.Plots;
				if (plots != null && plots.Length == 5 && !farmSave.Plots.Any((FarmPlot p) => (object)p != null && ((object)Crop(p.Key) == null || p.ReadyAt < p.Sown || p.ReadyAt - p.Sown > TimeSpan.FromMinutes(11L))))
				{
					if (!ValidCropInventory(farmSave.CropInventory) || !SupplyShop.ValidStock(farmSave.Shop, farmSave.ShopSlots) || !SupplyShop.ValidSupplies(farmSave.Supplies))
					{
						Ready = false;
						return;
					}
					FeederSave feeder = farmSave.Feeder;
					if (((object)feeder != null && !feeder.Valid) || (farmSave.ToyUnlocks & -16) != 0)
					{
						Ready = false;
					}
					else if (!ScratchCardSave.Valid(farmSave.ScratchCard) || !CapsuleCatalog.Valid(farmSave.Capsules))
					{
						Ready = false;
					}
					else
					{
						State = farmSave;
					}
					return;
				}
			}
			Ready = false;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			Ready = false;
		}
	}

	internal bool SaveTravel(TravelSave travel, int delta, DoulongCareSave? care = null)
	{
		if (!Ready || !TravelJournal.IsValid(travel) || !TravelJournal.IsValid(State.Travel) || delta > 0 || ((object)care != null && !care.Valid))
		{
			return false;
		}
		long num = (long)State.Coins + (long)delta;
		if (num >= 0)
		{
			return Save(State with
			{
				Coins = (int)num,
				Travel = travel,
				Care = (care ?? State.Care)
			});
		}
		return false;
	}

	internal bool SavePond(PondSave pond, int delta)
	{
		long num = (long)State.Coins + (long)delta;
		if (num >= 0 && num <= 1000000)
		{
			return Save(State with
			{
				Coins = (int)num,
				Pond = pond
			});
		}
		return false;
	}

	internal bool SaveBowl(DoulongBowlServing? bowl, int delta, DoulongCareSave? care, DoulongBowlServing? expected)
	{
		long num = (long)State.Coins + (long)delta;
		bool flag = !Ready;
		if (!flag)
		{
			flag = ((num < 0 || num > 1000000) ? true : false);
		}
		if (flag || ((object)bowl != null && !bowl.Valid) || ((object)care != null && !care.Valid) || State.Bowl != expected)
		{
			return false;
		}
		return Save(State with
		{
			Coins = (int)num,
			Bowl = bowl,
			Care = (care ?? State.Care)
		});
	}

	internal bool SaveCare(DoulongCareSave care, int price)
	{
		if (!care.Valid || price < 0 || State.Coins < price)
		{
			return false;
		}
		return Save(State with
		{
			Coins = State.Coins - price,
			Care = care
		});
	}

	internal static bool ValidCropInventory(Dictionary<string, int>? items)
	{
		if (items != null)
		{
			if (items.Count <= Crops.Length)
			{
				return items.All<KeyValuePair<string, int>>(delegate(KeyValuePair<string, int> pair)
				{
					if ((object)Crop(pair.Key) != null)
					{
						int value = pair.Value;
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

	internal int CropCount(string key)
	{
		return State.CropInventory?.GetValueOrDefault(key) ?? 0;
	}

	internal bool SellCropOne(string? key, out string status)
	{
		if (Ready)
		{
			FarmCrop farmCrop = Crop(key);
			if ((object)farmCrop != null && CropCount(farmCrop.Key) >= 1)
			{
				if (State.Coins > 1000000 - farmCrop.Yield)
				{
					status = "金币接近上限，收成继续留在仓库。";
					return false;
				}
				Dictionary<string, int> dictionary = new Dictionary<string, int>(State.CropInventory, StringComparer.Ordinal);
				if (dictionary[farmCrop.Key] == 1)
				{
					dictionary.Remove(farmCrop.Key);
				}
				else
				{
					dictionary[farmCrop.Key]--;
				}
				if (!Save(State with
				{
					Coins = State.Coins + farmCrop.Yield,
					CropInventory = dictionary
				}))
				{
					status = "保存失败，收成和金币都没变。";
					return false;
				}
				status = $"卖出 1 份{farmCrop.ProductName}，获得 {farmCrop.Yield} 金币";
				return true;
			}
		}
		status = "仓库里没有这份收成。";
		return false;
	}

	internal static FarmCrop? Crop(string? key)
	{
		return Crops.FirstOrDefault((FarmCrop c) => c.Key == key);
	}

	internal bool Save(FarmSave value)
	{
		if (!Ready)
		{
			return false;
		}
		string text = null;
		try
		{
			DirectoryInfo directoryInfo = Directory.CreateDirectory(Path.GetDirectoryName(_file));
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return false;
			}
			text = Path.Combine(directoryInfo.FullName, Guid.NewGuid().ToString("N") + ".farm.tmp");
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				JsonSerializer.Serialize(fileStream, value);
				if (fileStream.Length >= 32000)
				{
					return false;
				}
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, _file, overwrite: true);
			State = value;
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
		finally
		{
			if (text != null)
			{
				try
				{
					File.Delete(text);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	internal bool Work(int i, string seed, DateTimeOffset now, out string status)
	{
		status = "";
		if (!Ready)
		{
			status = "农场存档暂时打不开，原来的田地没有改动。";
			return false;
		}
		if (i < 0 || i >= 5)
		{
			return false;
		}
		FarmPlot[] array = (FarmPlot[])State.Plots.Clone();
		FarmPlot farmPlot = array[i];
		Dictionary<string, int> rest = State.Supplies;
		Dictionary<string, int> dictionary = State.CropInventory;
		if ((object)farmPlot == null)
		{
			FarmCrop farmCrop = Crop(seed);
			if ((object)farmCrop == null)
			{
				status = "先选一种种子。";
				return false;
			}
			if (!TravelJournal.TakeProvision(rest, farmCrop.Key, out rest))
			{
				status = "没有这类种子，先去商店补货。";
				return false;
			}
			array[i] = new FarmPlot(farmCrop.Key, now, now.AddSeconds(farmCrop.Seconds), Watered: false);
			status = "种下" + farmCrop.Name + "，用了 1 颗种子";
		}
		else
		{
			FarmCrop farmCrop2 = Crop(farmPlot.Key);
			if (now >= farmPlot.ReadyAt)
			{
				int num = CropCount(farmCrop2.Key);
				if (num >= 9999)
				{
					status = "这类收成库存已满，先卖出几份。";
					return false;
				}
				dictionary = ((dictionary == null) ? new Dictionary<string, int>(StringComparer.Ordinal) : new Dictionary<string, int>(dictionary, StringComparer.Ordinal));
				dictionary[farmCrop2.Key] = num + 1;
				array[i] = null;
				status = "收获" + farmCrop2.ProductName + "，已放进仓库";
			}
			else
			{
				if (farmPlot.Watered)
				{
					status = farmCrop2.Name + "浇过水啦，还要长一会儿。";
					return false;
				}
				long num2 = (long)((double)farmCrop2.Seconds * 0.28);
				DateTimeOffset dateTimeOffset = farmPlot.ReadyAt.AddSeconds(-num2);
				array[i] = farmPlot with
				{
					Watered = true,
					ReadyAt = ((dateTimeOffset < now) ? now : dateTimeOffset)
				};
				status = "给" + farmCrop2.Name + "浇了水，长得更快了";
			}
		}
		if (Save(State with
		{
			Plots = array,
			CropInventory = dictionary,
			Supplies = rest
		}))
		{
			return true;
		}
		status = "这次没有保存成功，田地和种子库存都没变。";
		return false;
	}

	internal FarmAction[] Allowed(DateTimeOffset now)
	{
		if (!Ready)
		{
			return Array.Empty<FarmAction>();
		}
		return State.Plots.SelectMany(delegate(FarmPlot p, int i)
		{
			if ((object)p == null)
			{
				return from c in Crops
					where SupplyCount(c.Key) > 0
					select new FarmAction("plant", i, c.Key);
			}
			if (now >= p.ReadyAt)
			{
				if (CropCount(p.Key) < 9999)
				{
					return new FarmAction[1]
					{
						new FarmAction("harvest", i, p.Key)
					};
				}
				return Array.Empty<FarmAction>();
			}
			return p.Watered ? ((IEnumerable<FarmAction>)Array.Empty<FarmAction>()) : ((IEnumerable<FarmAction>)new FarmAction[1]
			{
				new FarmAction("water", i, p.Key)
			});
		}).ToArray();
	}

	internal bool Apply(string operation, int plot, string? crop, DateTimeOffset now, out string label)
	{
		label = "";
		if (crop == null || !Allowed(now).Any((FarmAction a) => a.Operation == operation && a.Plot == plot && a.Crop == crop))
		{
			return false;
		}
		return Work(plot, crop, now, out label);
	}

	internal bool Auto(DateTimeOffset now, out string status)
	{
		status = "";
		int num = Array.FindIndex(State.Plots, (FarmPlot p) => (object)p != null && now >= p.ReadyAt);
		if (num >= 0)
		{
			return Work(num, "", now, out status);
		}
		int num2 = Array.FindIndex(State.Plots, (FarmPlot p) => (object)p != null && !p.Watered);
		if (num2 >= 0)
		{
			return Work(num2, "", now, out status);
		}
		int num3 = Array.FindIndex(State.Plots, (FarmPlot p) => (object)p == null);
		if (num3 < 0)
		{
			return false;
		}
		FarmCrop[] array = Crops.Where((FarmCrop c) => SupplyCount(c.Key) > 0).ToArray();
		if (array.Length == 0)
		{
			return false;
		}
		FarmCrop farmCrop = array.OrderBy((FarmCrop c) => State.Plots.Count((FarmPlot p) => p?.Key == c.Key)).First();
		return Work(num3, farmCrop.Key, now, out status);
	}

	internal int SupplyCount(string key)
	{
		return State.Supplies?.GetValueOrDefault(key) ?? 0;
	}

	internal bool SetShopAutoPurchase(bool enabled, DateTimeOffset now)
	{
		if (!Ready)
		{
			return false;
		}
		if (State.ShopAutoPurchase == enabled)
		{
			return true;
		}
		return Save(State with
		{
			ShopAutoPurchase = enabled,
			Shop = CurrentShop(now)
		});
	}

	internal bool TryExpandShop(int expectedSlots, DateTimeOffset now, out string message)
	{
		if (!Ready)
		{
			message = "商店存档打不开，没有扣金币。";
			return false;
		}
		if (expectedSlots != ShopShelfSlots)
		{
			message = "货架档位已变化，请重新确认。";
			return false;
		}
		int? shopNextExpansionCost = ShopNextExpansionCost;
		if (shopNextExpansionCost.HasValue)
		{
			int valueOrDefault = shopNextExpansionCost.GetValueOrDefault();
			if (EnsureShopStock(now))
			{
				ShopStock shop = State.Shop;
				if ((object)shop != null)
				{
					if (State.Coins < valueOrDefault)
					{
						message = $"扩充货架需要 {valueOrDefault} 金币。";
						return false;
					}
					int num = ShopShelfSlots + 1;
					ShopStock shopStock = SupplyShop.Generate(shop.Seed, shop.Window, shop.Generation, num);
					Dictionary<string, int> dictionary = new Dictionary<string, int>(shop.Remaining, StringComparer.Ordinal);
					foreach (KeyValuePair<string, int> item in shopStock.Remaining)
					{
						dictionary.TryAdd(item.Key, item.Value);
					}
					if (dictionary.Count != num || !Save(State with
					{
						Coins = State.Coins - valueOrDefault,
						ShopSlots = num,
						Shop = shop with
						{
							Remaining = dictionary
						}
					}))
					{
						message = "扩充没保存成功，金币和货架没变。";
						return false;
					}
					message = $"货架已永久扩到 {num} 格。";
					return true;
				}
			}
			message = "商店存档打不开，没有开格。";
			return false;
		}
		message = $"货架已经扩到 {SupplyShop.MaxSlots} 格。";
		return false;
	}

	private ShopStock CurrentShop(DateTimeOffset now)
	{
		long num = SupplyShop.WindowAt(now);
		ShopStock shop = State.Shop;
		if ((object)shop != null && shop.Window >= num)
		{
			return shop;
		}
		return SupplyShop.Generate(shop?.Seed ?? Guid.NewGuid(), num, 3, ShopShelfSlots);
	}

	internal bool EnsureShopStock(DateTimeOffset now)
	{
		if (!Ready)
		{
			return false;
		}
		ShopStock shopStock = CurrentShop(now);
		if ((object)shopStock == State.Shop)
		{
			return true;
		}
		FarmSave farmSave = State with
		{
			Shop = shopStock
		};
		if (State.ShopAutoPurchase)
		{
			ShopStock shop = State.Shop;
			if ((object)shop != null && shopStock.Window > shop.Window)
			{
				farmSave = BuyAvailableStock(farmSave, shopStock);
			}
		}
		return Save(farmSave);
	}

	private static FarmSave BuyAvailableStock(FarmSave next, ShopStock current)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(current.Remaining, StringComparer.Ordinal);
		Dictionary<string, int> supplies = next.Supplies;
		Dictionary<string, int> dictionary2 = ((supplies != null) ? new Dictionary<string, int>(supplies, StringComparer.Ordinal) : new Dictionary<string, int>(StringComparer.Ordinal));
		int num = next.Coins;
		foreach (SupplyShop.Item item in SupplyShop.Catalog.OrderBy((SupplyShop.Item item) => item.Price))
		{
			if (dictionary.TryGetValue(item.Key, out var value) && value > 0)
			{
				int num2 = Math.Min(value, 9999 - dictionary2.GetValueOrDefault(item.Key));
				if (item.Price > 0)
				{
					num2 = Math.Min(num2, num / item.Price);
				}
				if (num2 > 0)
				{
					dictionary2[item.Key] = dictionary2.GetValueOrDefault(item.Key) + num2;
					dictionary[item.Key] -= num2;
					num -= num2 * item.Price;
				}
			}
		}
		return next with
		{
			Coins = num,
			Shop = current with
			{
				Remaining = dictionary
			},
			Supplies = ((dictionary2.Count == 0) ? null : dictionary2)
		};
	}

	internal ShopOffer[] ShopView(DateTimeOffset now)
	{
		if (EnsureShopStock(now))
		{
			ShopStock current = State.Shop;
			if ((object)current != null)
			{
				Dictionary<string, int> baseKeys = SupplyShop.Generate(current.Seed, current.Window, current.Generation).Remaining;
				IEnumerable<string> first = from item in SupplyShop.Catalog
					where baseKeys.ContainsKey(item.Key)
					select item.Key;
				IEnumerable<string> second;
				if (ShopShelfSlots != 4)
				{
					second = SupplyShop.Generate(current.Seed, current.Window, current.Generation, ShopShelfSlots).Remaining.Keys.Where((string key) => !baseKeys.ContainsKey(key));
				}
				else
				{
					IEnumerable<string> enumerable = Enumerable.Empty<string>();
					second = enumerable;
				}
				return (from key in first.Concat(second)
					select SupplyShop.Find(key) into item
					select new ShopOffer(item.Key, item.Name, item.Price, current.Remaining[item.Key], SupplyCount(item.Key), item.Kind)).ToArray();
			}
		}
		return Array.Empty<ShopOffer>();
	}

	internal DateTimeOffset ShopNextRefresh(DateTimeOffset now)
	{
		return SupplyShop.End(Math.Max(SupplyShop.WindowAt(now), State.Shop?.Window ?? 0));
	}

	internal bool BuyShopItem(string key, DateTimeOffset now, out string error)
	{
		error = "";
		if (EnsureShopStock(now))
		{
			ShopStock shop = State.Shop;
			if ((object)shop != null)
			{
				SupplyShop.Item item = SupplyShop.Find(key);
				if ((object)item == null || !shop.Remaining.TryGetValue(key, out var value) || value <= 0)
				{
					error = "这件商品本轮没货啦。";
					return false;
				}
				if (State.Coins < item.Price)
				{
					error = "金币还不够。";
					return false;
				}
				int num = SupplyCount(key);
				if (num >= 9999)
				{
					error = "这种补给已达仓库上限。";
					return false;
				}
				Dictionary<string, int> remaining = new Dictionary<string, int>(shop.Remaining, StringComparer.Ordinal) { [key] = value - 1 };
				Dictionary<string, int> supplies = State.Supplies;
				Dictionary<string, int> dictionary = ((supplies != null) ? new Dictionary<string, int>(supplies, StringComparer.Ordinal) : new Dictionary<string, int>(StringComparer.Ordinal));
				dictionary[key] = num + 1;
				if (!Save(State with
				{
					Coins = State.Coins - item.Price,
					Shop = shop with
					{
						Remaining = remaining
					},
					Supplies = dictionary
				}))
				{
					error = "购买没保存成功，金币和库存没变。";
					return false;
				}
				return true;
			}
		}
		error = "商店存档打不开，没有扣金币。";
		return false;
	}

	internal bool SavePondCast(PondSave pond, string bait)
	{
		if (!Ready || SupplyShop.Find(bait)?.Kind != "bait" || !TravelJournal.TakeProvision(State.Supplies, bait, out Dictionary<string, int> rest))
		{
			return false;
		}
		return Save(State with
		{
			Pond = pond,
			Supplies = rest
		});
	}

	internal bool TravelPackStocked(TravelProvisions? bag)
	{
		FarmSave state = State;
		if (TravelJournal.ValidProvisions(bag))
		{
			string text = bag?.Fish;
			if (text != null)
			{
				PondSave? pond = state.Pond;
				if ((object)pond == null || !(pond.Inventory?.GetValueOrDefault(text) > 0))
				{
					goto IL_00b4;
				}
			}
			string text2 = bag?.Crop;
			if (text2 != null)
			{
				Dictionary<string, int>? cropInventory = state.CropInventory;
				if (cropInventory == null)
				{
					return false;
				}
				return cropInventory.GetValueOrDefault(text2) > 0;
			}
			return true;
		}
		goto IL_00b4;
		IL_00b4:
		return false;
	}

	internal int? PackedTravelValue(TravelProvisions? bag)
	{
		if (!TravelPackStocked(bag))
		{
			return null;
		}
		return (DoulongPondCore.Kind(bag?.Fish)?.Reward ?? 0) + (Crop(bag?.Crop)?.Yield ?? 0);
	}

	internal bool TryPrepareTravelPack(TravelProvisions? bag, out string issue)
	{
		issue = "";
		if ((object)bag != null && bag.Fish == null && bag.Crop == null)
		{
			bag = null;
		}
		if (!Ready || !TravelJournal.IsValid(State.Travel))
		{
			issue = "旅行手帐暂时打不开，行囊没有改动。";
			return false;
		}
		if (!TravelPackStocked(bag))
		{
			issue = "所选补给不在仓库，行囊没有改动。";
			return false;
		}
		if (!SaveTravel(TravelJournal.Read(State.Travel)with
		{
			Packed = bag
		}, 0))
		{
			issue = "行囊没有保存成功，原来的准备还在。";
			return false;
		}
		return true;
	}

	internal bool TryBookTravel(TravelDestination town, DoulongCareSave before, TravelProvisions? bag, DateTimeOffset now, Guid id, out DoulongCareSave after, out string issue, bool automatic = false)
	{
		after = before;
		issue = "";
		FarmSave state = State;
		if (!Ready || !before.Valid)
		{
			issue = "旅行手帐暂时打不开，金币和行囊都没变。";
			return false;
		}
		if (automatic)
		{
			bag = state.Travel?.Packed;
		}
		int? num = PackedTravelValue(bag);
		TravelSave result;
		Dictionary<string, int> rest2;
		DoulongCareSave doulongCareSave;
		object obj;
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			if (town.Distance != TravelJournal.DistanceForFood(valueOrDefault))
			{
				issue = "行囊已改变，请重新出发。";
				return false;
			}
			TravelOutfit outfit = TravelOutfit.FromWardrobe(state.Capsules?.Wardrobe);
			if (!TravelJournal.TryDepart(state.Travel, town.Key, now, id, out result, out issue, bag, outfit))
			{
				return false;
			}
			if (!TravelJournal.TakeProvision(state.Pond?.Inventory, bag?.Fish, out Dictionary<string, int> rest) || !TravelJournal.TakeProvision(state.CropInventory, bag?.Crop, out rest2))
			{
				issue = "选的补给已经不在仓库，金币和行囊都没变。";
				return false;
			}
			if (automatic || ((object)bag != null && state.Travel?.Packed == bag))
			{
				result = result with
				{
					Packed = null
				};
			}
			doulongCareSave = TravelJournal.ChargeTripCare(town, before, bag);
			if (bag?.Fish != null)
			{
				PondSave pond = state.Pond;
				if ((object)pond != null)
				{
					obj = pond with
					{
						Inventory = rest
					};
					goto IL_01c7;
				}
			}
			obj = state.Pond;
			goto IL_01c7;
		}
		issue = "选的补给已经不在仓库，行囊没变。";
		return false;
		IL_01c7:
		PondSave pond2 = (PondSave)obj;
		if (!Save(state with
		{
			Travel = result,
			Care = doulongCareSave,
			Pond = pond2,
			CropInventory = rest2
		}))
		{
			issue = "没有保存成功，状态和行囊都没变。";
			return false;
		}
		after = doulongCareSave;
		return true;
	}

	internal bool SelectFeederFood(int food)
	{
		if (new DoulongBowlServing(food).Valid && (Feeder.Stock == 0 || Feeder.Food == food))
		{
			if (Feeder.Food != food)
			{
				return Save(State with
				{
					Feeder = Feeder with
					{
						Food = food
					}
				});
			}
			return true;
		}
		return false;
	}

	internal bool LoadFeeder(int food, int price)
	{
		FeederSave feeder = Feeder;
		if (Ready && feeder.Food == food && price > 0 && State.Coins >= price && feeder.Stock < 12)
		{
			return Save(State with
			{
				Coins = State.Coins - price,
				Feeder = feeder with
				{
					Stock = feeder.Stock + 1
				}
			});
		}
		return false;
	}

	internal bool PlaceFeeder(bool placed, string? screen = null, double? ratio = null)
	{
		FeederSave feeder = Feeder;
		FeederSave feederSave = feeder with
		{
			Placed = placed,
			Screen = (screen ?? feeder.Screen),
			Ratio = (ratio ?? feeder.Ratio)
		};
		if (Ready && feederSave.Valid)
		{
			if (!(feeder == feederSave))
			{
				return Save(State with
				{
					Feeder = feederSave
				});
			}
			return true;
		}
		return false;
	}

	internal bool DispenseFeeder(int food)
	{
		FeederSave feeder = Feeder;
		if (Ready && (object)State.Bowl == null && feeder.Placed && feeder.Stock > 0 && feeder.Food == food)
		{
			return Save(State with
			{
				Bowl = new DoulongBowlServing(food),
				Feeder = feeder with
				{
					Stock = feeder.Stock - 1
				}
			});
		}
		return false;
	}

	internal bool BuyScratchCard(int denomination, out string message)
	{
		if (!Ready || !ScratchCardSave.Valid(State.ScratchCard))
		{
			message = "存档暂时不可用，金币没变。";
			return false;
		}
		ScratchCardSave scratchCard = State.ScratchCard;
		if ((object)scratchCard != null && !scratchCard.Paid)
		{
			message = "还有一张没刮完。";
			return false;
		}
		if (denomination != 0)
		{
			ScratchTier scratchTier = DoulongScratchOdds.Find(denomination);
			if ((object)scratchTier != null)
			{
				if (State.Coins < scratchTier.Price)
				{
					message = "金币不够。";
					return false;
				}
				ScratchCardSave scratchCard2 = new ScratchCardSave(Guid.NewGuid(), DoulongScratchOdds.Prize(scratchTier, RandomNumberGenerator.GetInt32(100)), Paid: false, scratchTier.Index, scratchTier.OddsVersion);
				if (!Save(State with
				{
					Coins = State.Coins - scratchTier.Price,
					ScratchCard = scratchCard2
				}))
				{
					message = "保存失败，金币没变。";
					return false;
				}
				message = "";
				return true;
			}
		}
		message = "没有这个档位。";
		return false;
	}

	internal bool FinishScratchCard(Guid id, out string message)
	{
		if (!Ready || !ScratchCardSave.Valid(State.ScratchCard))
		{
			message = "存档暂时不可用，金币没变。";
			return false;
		}
		ScratchCardSave scratchCard = State.ScratchCard;
		if ((object)scratchCard == null || scratchCard.Paid || scratchCard.Id != id)
		{
			message = "这张卡已结算或已不在手上。";
			return false;
		}
		if (State.Coins > 1000000 - scratchCard.Prize)
		{
			message = "金币余额接近上限，奖励还在这张卡上。";
			return false;
		}
		if (!Save(State with
		{
			Coins = State.Coins + scratchCard.Prize,
			ScratchCard = scratchCard with
			{
				Paid = true
			}
		}))
		{
			message = "保存失败，奖励还在这张卡上。";
			return false;
		}
		message = ((scratchCard.Prize == 0) ? "这张没有奖励。" : $"赢得 {scratchCard.Prize} 金币。");
		return true;
	}

	internal bool OwnsToy(string key)
	{
		if (Ready)
		{
			ToyShopProduct toyShopProduct = ToyShopCatalog.FirstOrDefault((ToyShopProduct x) => x.Key == key);
			if ((object)toyShopProduct != null)
			{
				return (State.ToyUnlocks & toyShopProduct.Bit) != 0;
			}
		}
		return false;
	}

	internal bool TryBuyToy(string key, out string status)
	{
		if (Ready)
		{
			ToyShopProduct toyShopProduct = ToyShopCatalog.FirstOrDefault((ToyShopProduct x) => x.Key == key);
			if ((object)toyShopProduct != null)
			{
				if (OwnsToy(key))
				{
					status = "已经买过了。";
					return false;
				}
				if (State.Coins < toyShopProduct.Price)
				{
					status = "金币还不够。";
					return false;
				}
				if (!Save(State with
				{
					Coins = State.Coins - toyShopProduct.Price,
					ToyUnlocks = (State.ToyUnlocks | toyShopProduct.Bit)
				}))
				{
					status = "没有保存成功，金币没扣。";
					return false;
				}
				status = "买到" + toyShopProduct.Name + "了。";
				return true;
			}
		}
		status = "暂时买不到这一件。";
		return false;
	}

	internal static int CheckToyShopWallet()
	{
		string text = Path.Combine(Path.GetTempPath(), "Doulong-Toy-Shop-Test-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "save.json");
		try
		{
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text2);
			if (doulongFarmCore.TryBuyToy("slide", out string status) || doulongFarmCore.State.Coins != 15)
			{
				return 261;
			}
			if (!doulongFarmCore.SavePond(new PondSave(new PondCast[1]), 500))
			{
				return 262;
			}
			ToyShopProduct[] toyShopCatalog = ToyShopCatalog;
			foreach (ToyShopProduct toyShopProduct in toyShopCatalog)
			{
				int coins = doulongFarmCore.State.Coins;
				if (!doulongFarmCore.TryBuyToy(toyShopProduct.Key, out status) || doulongFarmCore.State.Coins != coins - toyShopProduct.Price || doulongFarmCore.TryBuyToy(toyShopProduct.Key, out status) || !doulongFarmCore.OwnsToy(toyShopProduct.Key))
				{
					return 263;
				}
			}
			DoulongFarmCore b = new DoulongFarmCore(text2);
			if (!b.Ready || b.State.Coins != 145 || !ToyShopCatalog.All((ToyShopProduct x) => b.OwnsToy(x.Key)) || b.TryBuyToy("unknown", out status))
			{
				return 264;
			}
			if (!b.LoadFeeder(0, 3) || b.State.Coins != 142 || b.Feeder.Stock != 1 || b.DispenseFeeder(0) || !b.PlaceFeeder(placed: true, "sample", 0.61) || !b.DispenseFeeder(0) || b.State.Coins != 142 || b.Feeder.Stock != 0 || (object)b.State.Bowl == null || b.DispenseFeeder(0) || !b.PlaceFeeder(placed: false))
			{
				return 265;
			}
			b = new DoulongFarmCore(text2);
			if (b.Feeder.Screen != "sample" || b.Feeder.Placed || Math.Abs(b.Feeder.Ratio - 0.61) >= 0.001)
			{
				return 266;
			}
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			ShopOffer[] array = b.ShopView(utcNow);
			if (array.Length != 4 || !array.Any(delegate(ShopOffer p)
			{
				if (p.Key == "carrot" && p.Price == 0)
				{
					int stock = p.Stock;
					if (stock >= 3)
					{
						return stock <= 5;
					}
					return false;
				}
				return false;
			}))
			{
				return 267;
			}
			if (!b.TryExpandShop(4, utcNow, out status) || b.ShopShelfSlots != 5 || b.State.Coins != 62 || !b.ShopView(utcNow).Take(4).SequenceEqual(array) || b.TryExpandShop(4, utcNow, out status) || b.TryExpandShop(5, utcNow, out status))
			{
				return 268;
			}
			b = new DoulongFarmCore(text2);
			return (!b.Ready || b.ShopShelfSlots != 5 || b.State.Coins != 62 || b.ShopView(utcNow).Length != 5) ? 269 : 0;
		}
		finally
		{
			File.Delete(text2);
			Directory.Delete(text, recursive: false);
		}
	}

	internal bool TryRedeemOutfit(string key, out string message)
	{
		return StageBridge.RedeemOutfit(this, key, out message);
	}

	internal bool TryEquipOutfit(WardrobeSlot slot, string? key, out string message)
	{
		FarmSave state = State;
		CapsuleSave capsuleCollection = CapsuleCollection;
		WardrobeSave wardrobe = Wardrobe;
		bool flag = !Ready || !CapsuleCatalog.Valid(state.Capsules);
		if (!flag)
		{
			bool flag2 = (uint)slot <= 1u;
			flag = !flag2;
		}
		if (flag)
		{
			message = "衣柜暂时不可用。";
			return false;
		}
		if (WardrobeTravelLocked)
		{
			message = "豆龙旅行中，回来再换装。";
			return false;
		}
		if (key != null)
		{
			OutfitItem? outfitItem = OutfitCatalog.Find(StageBridge.Allowed(key));
			if ((object)outfitItem == null || outfitItem.Slot != slot || !wardrobe.Unlocked.Contains<string>(key, StringComparer.Ordinal))
			{
				message = "只能穿戴已获得的套装。";
				return false;
			}
		}
		WardrobeSave wardrobeSave = (WardrobeSave)StageBridge.Equip((slot == WardrobeSlot.Head) ? wardrobe with
		{
			Head = key
		} : wardrobe with
		{
			Body = key
		}, key);
		if (wardrobeSave != wardrobe && !Save(state with
		{
			Capsules = capsuleCollection with
			{
				Wardrobe = wardrobeSave
			}
		}))
		{
			message = "没有保存成功，穿戴没有改动。";
			return false;
		}
		message = ((key == null) ? "已卸下。" : ("已穿戴「" + OutfitCatalog.Find(key).Name + "」。"));
		return true;
	}

	internal static bool CanWorkMinute(DoulongCareSave care)
	{
		return care.Valid;
	}

	internal bool TryWorkMinute(DoulongCareSave before, out DoulongCareSave after)
	{
		after = before;
		if (!Ready || !CanWorkMinute(before) || State.Coins > 999988)
		{
			return false;
		}
		if (!Save(State with
		{
			Coins = State.Coins + 12,
			Care = before
		}))
		{
			return false;
		}
		after = before;
		return true;
	}

	internal static int CheckWorkWallet()
	{
		string text = Path.Combine(Path.GetTempPath(), "Doulong-work-wallet-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		string text2 = Path.Combine(text, "save.json");
		try
		{
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(text2);
			DoulongCareSave doulongCareSave = new DoulongCareSave(6, 2, 8);
			if (!doulongFarmCore.TryWorkMinute(doulongCareSave, out DoulongCareSave after) || after != new DoulongCareSave(6, 2, 8) || doulongFarmCore.State.Coins != 27)
			{
				return 230;
			}
			doulongFarmCore = new DoulongFarmCore(text2);
			if (doulongFarmCore.State.Care != after || !doulongFarmCore.TryWorkMinute(after, out DoulongCareSave after2) || after2 != new DoulongCareSave(6, 2, 8) || doulongFarmCore.State.Coins != 39)
			{
				return 231;
			}
			if (!doulongFarmCore.TryWorkMinute(after2, out DoulongCareSave after3) || after3 != after2 || doulongFarmCore.State.Coins != 51)
			{
				return 232;
			}
			if (!CanWorkMinute(new DoulongCareSave(2, 100, 100)) || !CanWorkMinute(new DoulongCareSave(100, 0, 100)) || !CanWorkMinute(new DoulongCareSave(100, 100, 3)))
			{
				return 233;
			}
			File.Delete(text2);
			Directory.CreateDirectory(text2);
			if (doulongFarmCore.TryWorkMinute(doulongCareSave, out after3) || after3 != doulongCareSave || doulongFarmCore.State.Coins != 51)
			{
				return 234;
			}
			Directory.Delete(text2);
			return 0;
		}
		finally
		{
			if (File.Exists(text2))
			{
				File.Delete(text2);
			}
			if (Directory.Exists(text2))
			{
				Directory.Delete(text2);
			}
			Directory.Delete(text);
		}
	}

	internal static int CheckTravelOutfit()
	{
		string text = Path.Combine(Path.GetTempPath(), "Doulong-Travel-Wardrobe-" + Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(text);
		try
		{
			string file = Path.Combine(text, "farm.json");
			DoulongFarmCore doulongFarmCore = new DoulongFarmCore(file);
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			string text2 = "sailor-hat";
			string text3 = "sailor-collar";
			WardrobeSave wardrobe = OutfitCatalog.Empty with
			{
				Unlocked = new string[2] { text2, text3 }
			};
			if (!doulongFarmCore.Save(doulongFarmCore.State with
			{
				Capsules = CapsuleCatalog.Empty with
				{
					Wardrobe = wardrobe
				}
			}))
			{
				return 90;
			}
			if (!doulongFarmCore.TryEquipOutfit(WardrobeSlot.Head, text2, out string message))
			{
				return 91;
			}
			int coins = doulongFarmCore.State.Coins;
			if (!doulongFarmCore.TryBookTravel(TravelJournal.Find("park"), new DoulongCareSave(90, 90, 90), null, utcNow, Guid.NewGuid(), out DoulongCareSave _, out message) || !doulongFarmCore.WardrobeTravelLocked || doulongFarmCore.State.Coins != coins)
			{
				return 92;
			}
			TravelTicket active = doulongFarmCore.State.Travel.Active;
			if (active?.Outfit != new TravelOutfit(text2, text3))
			{
				return 93;
			}
			doulongFarmCore = new DoulongFarmCore(file);
			if (!doulongFarmCore.WardrobeTravelLocked || doulongFarmCore.TryEquipOutfit(WardrobeSlot.Head, null, out message) || doulongFarmCore.TryEquipOutfit(WardrobeSlot.Body, null, out message) || doulongFarmCore.Wardrobe.Head != text2 || doulongFarmCore.Wardrobe.Body != text3 || doulongFarmCore.State.Travel?.Active?.Outfit != active.Outfit)
			{
				return 94;
			}
			if (TravelJournal.TryArrive(doulongFarmCore.State.Travel, active.DueUtc.AddMilliseconds(-1.0), out TravelSave _))
			{
				return 95;
			}
			if (!TravelJournal.TryArrive(doulongFarmCore.State.Travel, active.DueUtc, out TravelSave result2) || result2?.Latest?.Outfit != active.Outfit || !doulongFarmCore.SaveTravel(result2, 0) || doulongFarmCore.WardrobeTravelLocked || !doulongFarmCore.TryEquipOutfit(WardrobeSlot.Head, null, out message) || !doulongFarmCore.TryEquipOutfit(WardrobeSlot.Body, null, out message) || doulongFarmCore.State.Travel?.Latest?.Outfit != active.Outfit)
			{
				return 96;
			}
			return 0;
		}
		finally
		{
			Directory.Delete(text, recursive: true);
		}
	}
}
