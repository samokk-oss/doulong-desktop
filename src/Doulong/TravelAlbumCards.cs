using System;
using System.Collections.Generic;
using System.Linq;

namespace Doulong;

internal static class TravelAlbumCards
{
	internal static readonly TravelCard[] All = new TravelCard[32]
	{
		new TravelCard("park-bench", "park", "暮色里的公园", 0),
		new TravelCard("park-petals", "park", "花瓣铺的小路", 1),
		new TravelCard("park-clover", "park", "四叶草上的露珠", 2),
		new TravelCard("park-fountain", "park", "午后的小喷泉", 3),
		new TravelCard("park-autumn", "park", "金叶落满小径", 4),
		new TravelCard("park-fireflies", "park", "萤火虫的凉亭", 5),
		new TravelCard("beach-tide", "beach", "潮声寄来的信", 6),
		new TravelCard("beach-tracks", "beach", "被浪追着的小爪印", 7),
		new TravelCard("beach-shell", "beach", "沙滩上的微光", 8),
		new TravelCard("beach-light", "beach", "海边的灯塔", 9),
		new TravelCard("beach-pool", "beach", "潮池里的小星星", 10),
		new TravelCard("beach-pier", "beach", "月光下的栈桥", 11),
		new TravelCard("river-stones", "river", "踩着石头过河", 12),
		new TravelCard("river-reeds", "river", "芦苇边的晨光", 13),
		new TravelCard("clover-hill", "clover", "四叶草原的坡顶", 14),
		new TravelCard("clover-butterfly", "clover", "蝴蝶绕过草叶", 15),
		new TravelCard("sakura-street", "sakura", "樱花小巷", 16),
		new TravelCard("sakura-bridge", "sakura", "桥下漂着花瓣", 17),
		new TravelCard("firefly-grove", "firefly", "萤火森林的路标", 18),
		new TravelCard("firefly-trail", "firefly", "跟着小灯走", 19),
		new TravelCard("lake-dawn", "lake", "山间湖的第一缕光", 20),
		new TravelCard("lake-reeds", "lake", "湖面倒着一座山", 21),
		new TravelCard("windmill-hill", "windmill", "追着风跑的山坡", 22),
		new TravelCard("windmill-orchard", "windmill", "风车下的果园", 23),
		new TravelCard("moon-shore", "moon", "月牙形的沙滩", 24),
		new TravelCard("moon-pier", "moon", "月亮岛的灯笼", 25),
		new TravelCard("mushroom-rain", "mushroom", "蘑菇帽上的雨珠", 26),
		new TravelCard("mushroom-cap", "mushroom", "红伞旁的小爪印", 27),
		new TravelCard("bellvalley-chime", "bellvalley", "木廊下的风铃", 28),
		new TravelCard("bellvalley-ridge", "bellvalley", "山谷的回声", 29),
		new TravelCard("stargazer-dome", "stargazer", "圆顶旁的星光", 30),
		new TravelCard("stargazer-meteor", "stargazer", "从观星台划过的流星", 31)
	};

	internal static TravelCard? Find(string? key)
	{
		return All.FirstOrDefault((TravelCard x) => x.Key == key);
	}

	internal static string[] ForVisit(TravelVisit visit)
	{
		return visit.CardKeys ?? (from card in All.Where((TravelCard card) => card.Destination == visit.Destination).Take(1)
			select card.Key).ToArray();
	}

	internal static HashSet<string> Owned(TravelSave? save)
	{
		return new HashSet<string>((save?.Visits ?? Array.Empty<TravelVisit>()).SelectMany(ForVisit), StringComparer.Ordinal);
	}

	internal static bool IsValid(TravelVisit visit)
	{
		if (visit.CardKeys != null)
		{
			if (visit.CardKeys.Length >= 1 && visit.CardKeys.Length <= Math.Min(6, visit.Trips) && visit.CardKeys.Distinct<string>(StringComparer.Ordinal).Count() == visit.CardKeys.Length && visit.CardKeys.All((string key) => Find(key)?.Destination == visit.Destination))
			{
				return visit.CardKeys.Contains<string>(All.First((TravelCard card) => card.Destination == visit.Destination).Key, StringComparer.Ordinal);
			}
			return false;
		}
		return true;
	}

	internal static TravelCard? Award(string destination, TravelVisit? previous, byte draw)
	{
		string[] owned = (((object)previous == null) ? Array.Empty<string>() : ForVisit(previous));
		TravelCard[] array = All.Where((TravelCard card) => card.Destination == destination && !owned.Contains<string>(card.Key, StringComparer.Ordinal)).ToArray();
		if (array.Length == 0)
		{
			return null;
		}
		if ((object)previous != null)
		{
			return array[draw % array.Length];
		}
		return array[0];
	}
}
