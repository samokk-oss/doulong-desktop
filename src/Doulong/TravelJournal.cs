using System;
using System.Collections.Generic;
using System.Linq;

namespace Doulong;

internal static class TravelJournal
{
	private sealed class SampleTravelRng(params int[] values) : Random
	{
		private int offset;

		public override int Next(int maxValue)
		{
			return values[offset++] % maxValue;
		}
	}

	internal static readonly TravelDestination[] Destinations = new TravelDestination[12]
	{
		new TravelDestination("park", "附近公园", TravelDistance.Near, 5, "暮色里的公园", "四叶草书签", new string[3] { "我在公园长椅底下找到一片四叶草！我没有全摘走，留了一片给下一个好运气的人。", "那张绿长椅晒得暖呼呼的，我坐了一会儿，尾巴尖还沾了两片花瓣。", "我沿着小路绕了一圈，最后跟着花香找到了回来的路。" }),
		new TravelDestination("river", "河畔小路", TravelDistance.Near, 5, "河面上的微光", "圆河石", new string[2] { "我顺着河走了一小段，水面晃着碎碎的光。", "河边的草轻轻拂过我的爪子，我在那里坐了一会儿。" }),
		new TravelDestination("clover", "四叶草原", TravelDistance.Near, 5, "风穿过草原", "幸运草环", new string[2] { "草原上亮起好多小露珠，我找到一片四叶草。", "风把草吹成一层一层的波浪，我差点以为走到了海边。" }, Rare: true),
		new TravelDestination("beach", "海边", TravelDistance.Mid, 20, "潮声寄来的信", "微光贝壳", new string[3] { "潮水退下去时，我发现一枚小贝壳，里面像藏了一点晚霞。", "我在沙滩上踩了一排小爪印，结果一朵浪比我跑得还快，全给擦掉了。", "海边的风吹得我头发乱糟糟的，回来的时候尾巴还带着一点咸味。" }),
		new TravelDestination("sakura", "樱花小镇", TravelDistance.Mid, 20, "花瓣落在石板路", "樱花信笺", new string[2] { "我跟着飘落的花瓣走过石板街，尾巴捎回了一点香气。", "小镇的屋檐底下挂了风铃，花瓣飞过的时候，它刚好响了一声。" }),
		new TravelDestination("firefly", "萤火森林", TravelDistance.Mid, 20, "树间的小灯", "萤火灯饰", new string[2] { "林子里没有路灯，是萤火虫一盏盏把小路照亮的。", "我在树根边安静地坐住，过了一会儿，萤火虫也不怕我啦。" }, Rare: true),
		new TravelDestination("lake", "山间湖", TravelDistance.Far, 35, "湖里睡着一座山", "山湖玻璃珠", new string[2] { "山影倒在湖里，我伸出爪子碰了碰，整座山就轻轻晃了一下。", "湖边凉凉的，我看着云的倒影慢慢漂过。" }),
		new TravelDestination("windmill", "风车山坡", TravelDistance.Far, 35, "风把叶片转起来", "小风车木坠", new string[2] { "爬上山坡时，风车的影子正绕着我画圈。", "坡上的风很大，我扶着刘海看风车慢慢转。" }),
		new TravelDestination("moon", "月亮岛", TravelDistance.Far, 35, "月光落在海面", "月纹石", new string[2] { "月亮岛的沙滩亮亮的，像是月亮掉下了一小块。", "我听了一会儿小浪拍岸，才舍得从月光里走出来。" }, Rare: true),
		new TravelDestination("mushroom", "蘑菇林", TravelDistance.Near, 5, "雨后的蘑菇林", "小伞蘑菇别针", new string[2] { "雨刚停，几朵蘑菇举着水珠。我蹲下来数到第三朵，头顶也滴了一滴。", "林子里闻起来像湿木头，我沿着一串红伞走到长满青苔的树根旁。" }),
		new TravelDestination("bellvalley", "风铃谷", TravelDistance.Mid, 20, "风铃响过山谷", "铜风铃挂件", new string[2] { "山谷里的风没影子，木廊下一排风铃替它打招呼。", "我站在谷口听了好一会儿，最远的那串铃比别的都慢半拍。" }),
		new TravelDestination("stargazer", "观星台", TravelDistance.Far, 35, "望远镜里的夜空", "星轨书签", new string[2] { "我把爪子搭在望远镜旁，等了一会儿，才看见视野里一粒细细的光慢慢移过去。", "观星台的栏杆很凉。我刚抬头，一道流星就从圆顶后边滑了过去。" }, Rare: true)
	};

	private static readonly TravelSave Empty = new TravelSave(null, Array.Empty<TravelVisit>(), null, null);

	internal static (int Fullness, int Energy, int ReturnMood) CareCost(TravelDestination town, TravelProvisions? bag = null)
	{
		var (num, num2, num3) = town.Distance switch
		{
			TravelDistance.Near => (5, 8, 4), 
			TravelDistance.Mid => (12, 18, 8), 
			TravelDistance.Far => (20, 30, 12), 
			_ => throw new ArgumentOutOfRangeException("town"), 
		};
		var (num4, num5, num6) = bag?.Crop switch
		{
			"carrot" => (3, 0, 0), 
			"strawberry" => (0, 0, 4), 
			"sunflower" => (0, 5, 0), 
			"corn" => (2, 2, 0), 
			"blueberry" => (0, 1, 3), 
			_ => (0, 0, 0), 
		};
		return (Fullness: Math.Max(0, num - num4), Energy: Math.Max(0, num2 - num5), ReturnMood: num3 + num6 + ((bag?.Fish != null) ? 2 : 0));
	}

	internal static DoulongCareSave ChargeTripCare(TravelDestination town, DoulongCareSave before, TravelProvisions? bag = null)
	{
		(int, int, int) tuple = CareCost(town, bag);
		return before.Change(-tuple.Item1, 0, -tuple.Item2);
	}

	internal static bool ValidProvisions(TravelProvisions? bag)
	{
		bool flag;
		switch (bag?.Fish)
		{
		case null:
		case "goldfish":
		case "koi":
		case "bluefish":
		case "moonkoi":
		case "trout":
		case "glassfish":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool flag2 = flag;
		if (flag2)
		{
			bool flag3;
			switch (bag?.Crop)
			{
			case null:
			case "carrot":
			case "strawberry":
			case "sunflower":
			case "corn":
			case "blueberry":
				flag3 = true;
				break;
			default:
				flag3 = false;
				break;
			}
			flag2 = flag3;
		}
		return flag2;
	}

	internal static bool TakeProvision(Dictionary<string, int>? stock, string? item, out Dictionary<string, int>? rest)
	{
		rest = stock;
		if (item == null)
		{
			return true;
		}
		if (stock == null || !stock.TryGetValue(item, out var value) || value < 1)
		{
			return false;
		}
		rest = new Dictionary<string, int>(stock, StringComparer.Ordinal);
		if (value == 1)
		{
			rest.Remove(item);
		}
		else
		{
			rest[item] = value - 1;
		}
		return true;
	}

	internal static TravelDistance DistanceForFood(int stockedFoodValue)
	{
		if (stockedFoodValue < 20)
		{
			if (stockedFoodValue < 10)
			{
				return TravelDistance.Near;
			}
			return TravelDistance.Mid;
		}
		return TravelDistance.Far;
	}

	internal static string DistanceName(TravelDistance distance)
	{
		return distance switch
		{
			TravelDistance.Near => "近程", 
			TravelDistance.Mid => "中程", 
			TravelDistance.Far => "远程", 
			_ => throw new ArgumentOutOfRangeException("distance"), 
		};
	}

	internal static TravelDestination PickDestination(int stockedFoodValue, Random random)
	{
		TravelDistance distance = DistanceForFood(stockedFoodValue);
		TravelDestination[] array = Destinations.Where((TravelDestination t) => t.Distance == distance).ToArray();
		return array[random.Next(array.Length)];
	}

	internal static TravelDestination? Find(string? key)
	{
		return Destinations.FirstOrDefault((TravelDestination d) => d.Key == key);
	}

	internal static TravelSave Read(TravelSave? value)
	{
		return value ?? Empty;
	}

	internal static bool IsValid(TravelSave? value)
	{
		if ((object)value == null)
		{
			return true;
		}
		if (!ValidProvisions(value.Packed))
		{
			return false;
		}
		if (value.Visits == null || value.Visits.Length > Destinations.Length || value.Visits.Any(delegate(TravelVisit x)
		{
			bool flag = (object)x == null || (object)Find(x.Destination) == null;
			if (!flag)
			{
				int trips = x.Trips;
				bool flag2 = ((trips < 1 || trips > 1000000) ? true : false);
				flag = flag2;
			}
			return flag || !TravelAlbumCards.IsValid(x);
		}) || value.Visits.Select((TravelVisit x) => x.Destination).Distinct<string>(StringComparer.Ordinal).Count() != value.Visits.Length)
		{
			return false;
		}
		if (!GoodArrival(value.Pending, value.Visits) || !GoodArrival(value.Latest, value.Visits) || ((object)value.Pending != null && value.Pending != value.Latest))
		{
			return false;
		}
		TravelTicket active = value.Active;
		if ((object)active == null)
		{
			return true;
		}
		if ((object)value.Pending == null && active.Id != Guid.Empty)
		{
			TravelDestination travelDestination = Find(active.Destination);
			if ((object)travelDestination != null && active.DepartedUtc.Offset == TimeSpan.Zero && active.DueUtc.Offset == TimeSpan.Zero && active.DueUtc - active.DepartedUtc == TimeSpan.FromMinutes(travelDestination.Minutes))
			{
				Guid id = active.Id;
				Guid? obj = value.Latest?.Id;
				if (id != obj && ValidProvisions(active.Provisions))
				{
					return TravelOutfit.Valid(active.Outfit?.Head, active.Outfit?.Body);
				}
			}
		}
		return false;
	}

	private static bool GoodArrival(TravelArrival? arrival, TravelVisit[] visits)
	{
		if ((object)arrival != null)
		{
			if (arrival.Id != Guid.Empty)
			{
				TravelDestination travelDestination = Find(arrival.Destination);
				if ((object)travelDestination != null && ValidProvisions(arrival.Provisions) && TravelOutfit.Valid(arrival.Outfit?.Head, arrival.Outfit?.Body) && arrival.Story >= 0 && arrival.Story < travelDestination.Lines.Length && arrival.ArrivedUtc.Offset == TimeSpan.Zero)
				{
					return visits.Any((TravelVisit v) => v.Destination == arrival.Destination && (!arrival.NewKeepsake || v.Keepsake) && (arrival.CardKey == null || TravelAlbumCards.ForVisit(v).Contains<string>(arrival.CardKey, StringComparer.Ordinal)));
				}
			}
			return false;
		}
		return true;
	}

	internal static bool TryDepart(TravelSave? current, string key, DateTimeOffset now, Guid id, out TravelSave? result, out string reason, TravelProvisions? bag = null, TravelOutfit? outfit = null)
	{
		result = null;
		reason = "";
		if (!IsValid(current))
		{
			reason = "旅行手帐暂时打不开，行囊没有变。";
			return false;
		}
		if (!ValidProvisions(bag))
		{
			reason = "无法识别所选补给。";
			return false;
		}
		if ((object)bag != null && bag.Fish == null && bag.Crop == null)
		{
			bag = null;
		}
		if (!TravelOutfit.Valid(outfit?.Head, outfit?.Body))
		{
			reason = "无法识别出发时穿戴的装扮。";
			return false;
		}
		if ((object)outfit != null && outfit.Head == null && outfit.Body == null)
		{
			outfit = null;
		}
		TravelSave travelSave = Read(current);
		if ((object)travelSave.Active != null)
		{
			reason = "豆龙已经在路上啦。";
			return false;
		}
		if ((object)travelSave.Pending != null)
		{
			reason = "先看这趟旅行带回来的东西吧。";
			return false;
		}
		TravelDestination travelDestination = Find(key);
		if ((object)travelDestination != null && !(id == Guid.Empty))
		{
			Guid? obj = travelSave.Latest?.Id;
			if (!(id == obj))
			{
				DateTimeOffset dateTimeOffset = now.ToUniversalTime();
				if (dateTimeOffset > DateTimeOffset.MaxValue.AddMinutes(-travelDestination.Minutes))
				{
					return false;
				}
				result = travelSave with
				{
					Active = new TravelTicket(id, key, dateTimeOffset, dateTimeOffset.AddMinutes(travelDestination.Minutes), bag, outfit)
				};
				return true;
			}
		}
		return false;
	}

	internal static bool TryArrive(TravelSave? current, DateTimeOffset now, out TravelSave? result)
	{
		result = null;
		if (IsValid(current))
		{
			TravelTicket travelTicket = current?.Active;
			if ((object)travelTicket != null && !(now < travelTicket.DueUtc))
			{
				TravelDestination town = Find(travelTicket.Destination);
				if ((object)town != null)
				{
					TravelVisit travelVisit = current.Visits.FirstOrDefault((TravelVisit x) => x.Destination == town.Key);
					bool firstCard = (object)travelVisit == null;
					byte[] array = travelTicket.Id.ToByteArray();
					bool flag = ((object)travelVisit == null || !travelVisit.Keepsake) && array[0] % 4 == 0;
					TravelCard travelCard = TravelAlbumCards.Award(town.Key, travelVisit, array[2]);
					string[] array2 = (((object)travelVisit == null) ? Array.Empty<string>() : TravelAlbumCards.ForVisit(travelVisit));
					if ((object)travelCard != null)
					{
						array2 = array2.Append(travelCard.Key).ToArray();
					}
					TravelVisit element = new TravelVisit(town.Key, Math.Min((travelVisit?.Trips ?? 0) + 1, 1000000), (travelVisit?.Keepsake ?? false) || flag, (array2.Length == 0) ? null : array2);
					TravelArrival travelArrival = new TravelArrival(travelTicket.Id, town.Key, firstCard, flag, array[1] % town.Lines.Length, travelTicket.DueUtc, travelTicket.Provisions, travelCard?.Key, travelTicket.Outfit);
					result = new TravelSave(null, current.Visits.Where((TravelVisit x) => x.Destination != town.Key).Append(element).ToArray(), travelArrival, travelArrival, current.Packed);
					return true;
				}
			}
		}
		return false;
	}

	internal static bool TryMarkRead(TravelSave? current, Guid id, out TravelSave? result)
	{
		result = null;
		if (!IsValid(current) || (object)current == null || current.Pending?.Id != id)
		{
			return false;
		}
		result = current with
		{
			Pending = null
		};
		return true;
	}

	internal static string Story(TravelArrival a)
	{
		TravelDestination travelDestination = Find(a.Destination);
		TravelCard travelCard = TravelAlbumCards.Find(a.CardKey);
		string text = (((object)travelCard != null) ? ("新收集卡「" + travelCard.Name + "」放进册子啦。") : (a.FirstCard ? "第一张明信片放进手帐啦。" : ""));
		string text2 = (a.NewKeepsake ? ("还给你带了" + travelDestination.Keepsake + "。") : "");
		return travelDestination.Lines[a.Story] + text + text2;
	}

	internal static int CheckAddedTravel()
	{
		if (Destinations.Length != 12 || PickDestination(0, new SampleTravelRng(3)).Key != "mushroom" || PickDestination(10, new SampleTravelRng(3)).Key != "bellvalley" || PickDestination(20, new SampleTravelRng(2)).Key != "moon" || PickDestination(20, new SampleTravelRng(3)).Key != "stargazer")
		{
			return 267;
		}
		TravelProvisions bag = new TravelProvisions("glassfish", "corn");
		string[] array = new string[5] { "park", "moon", "mushroom", "bellvalley", "stargazer" };
		foreach (string text in array)
		{
			DateTimeOffset utcNow = DateTimeOffset.UtcNow;
			if (!TryDepart(null, text, utcNow, Guid.NewGuid(), out TravelSave result, out string _, bag) || !IsValid(result) || !TryArrive(result, utcNow.AddHours(1.0), out TravelSave result2) || !IsValid(result2) || result2?.Latest?.Destination != text || TravelAlbumCards.ForVisit(result2.Visits.Single()).Length == 0)
			{
				return 268;
			}
		}
		return 0;
	}
}
