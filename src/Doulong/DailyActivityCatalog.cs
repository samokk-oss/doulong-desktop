using System;
using System.Linq;

namespace Doulong;

internal static class DailyActivityCatalog
{
	internal const int Cels = 4;

	internal const int Width = 288;

	internal const int Height = 240;

	internal static readonly DailyActivityOffer[] All = new DailyActivityOffer[5]
	{
		new DailyActivityOffer("bubble-bath", "洗泡泡澡", 20, 0, 12, 6, "Doulong-Daily-Bath.png", "呼，今天的泡泡特别软。", new int[4] { 550, 720, 560, 640 }),
		new DailyActivityOffer("milk-tea", "喝奶茶", 30, 7, 16, 3, "Doulong-Daily-Tea.png", "吸到珍珠啦！", new int[4] { 520, 620, 870, 570 }),
		new DailyActivityOffer("cartoon", "看动画片", 40, 0, 24, 5, "Doulong-Daily-Cartoon.png", "那颗小星星怎么还会摔跤呀！", new int[4] { 700, 900, 830, 710 }),
		new DailyActivityOffer("fireworks", "看烟花", 50, 0, 33, -4, "Doulong-Daily-Fireworks.png", "最后那朵像不像一颗大星星？", new int[4] { 640, 710, 930, 820 }),
		new DailyActivityOffer("party", "开小派对", 100, 10, 48, -8, "Doulong-Daily-Party.png", "呼！我许了一个不能说的小愿望。", new int[4] { 720, 850, 790, 920 })
	};

	internal static DailyActivityOffer? Find(string? key)
	{
		return All.FirstOrDefault((DailyActivityOffer x) => x.Key == key);
	}

	internal static int Cel(DailyActivityOffer offer, long elapsed)
	{
		long num = Math.Max(0L, elapsed);
		int num2 = offer.Milliseconds[0];
		int num3 = 1700;
		if (num < num2)
		{
			return 0;
		}
		if (num >= offer.HoldMs - num3)
		{
			return 3;
		}
		int num4 = offer.Milliseconds[1];
		int num5 = offer.Milliseconds[2];
		if ((num - num2) % (num4 + num5) >= num4)
		{
			return 2;
		}
		return 1;
	}
}
