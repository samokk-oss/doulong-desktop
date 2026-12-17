using System;
using System.Collections.Generic;

namespace Doulong;

internal readonly record struct WardrobeRig(WardrobeAnchor Head, WardrobeAnchor Body, bool Flip)
{
	internal static bool Locate(byte[] bgra, int w, int h, bool? explicitFlip, out WardrobeRig rig)
	{
		rig = default(WardrobeRig);
		if (w < 12 || h < 12 || bgra.Length < (long)w * (long)h * 4)
		{
			return false;
		}
		int l = w;
		int t = h;
		int r = -1;
		int b = -1;
		for (int i = 0; i < h; i++)
		{
			for (int j = 0; j < w; j++)
			{
				if (Alpha(j, i))
				{
					l = Math.Min(l, j);
					r = Math.Max(r, j);
					t = Math.Min(t, i);
					b = Math.Max(b, i);
				}
			}
		}
		int H = b - t + 1;
		int W = r - l + 1;
		if (H < 12 || W < 10)
		{
			return false;
		}
		(double, double) tuple = Band(0.18, 0.3);
		(double, double) tuple2 = Band(0.33, 0.49);
		(double, double) tuple3 = Band(0.56, 0.69);
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		for (int k = Y(0.6); k <= Y(0.86); k++)
		{
			for (int m = l; m <= r; m++)
			{
				int num4 = (k * w + m) * 4;
				int num5 = bgra[num4];
				int num6 = bgra[num4 + 1];
				int num7 = bgra[num4 + 2];
				if (bgra[num4 + 3] >= 190 && num7 >= 196 && num6 >= 190 && num5 >= 193 && Math.Max(num7, Math.Max(num6, num5)) - Math.Min(num7, Math.Min(num6, num5)) <= 36)
				{
					double num8 = 1.0 - Math.Min(0.75, Math.Abs((double)m - tuple2.Item1) / ((double)W * 0.9));
					num += (double)m * num8;
					num2 += (double)k * num8;
					num3 += num8;
				}
			}
		}
		double num9;
		if (!(num3 > (double)W * 0.3))
		{
			(num9, _) = tuple3;
		}
		else
		{
			num9 = num / num3;
		}
		double num10 = num9;
		double num11 = ((num3 > (double)W * 0.3) ? (num2 / num3) : ((double)Y(0.73)));
		num10 = num10 * 0.86 + tuple3.Item1 * 0.14;
		bool flip = explicitFlip ?? (tuple2.Item1 > num10 + (double)W * 0.035);
		double num12 = Math.Clamp((tuple.Item1 - tuple2.Item1) * 40.0 / (double)Math.Max(W, 1), -9.0, 9.0);
		rig = new WardrobeRig(new WardrobeAnchor(tuple.Item1 * 0.84 + tuple2.Item1 * 0.16, Y(0.25), Math.Min((double)W * 0.83, Math.Max(tuple.Item2, tuple2.Item2 * 0.84)), num12), new WardrobeAnchor(num10, Math.Clamp(num11 - (double)H * 0.065, Y(0.61), Y(0.76)), Math.Min((double)W * 0.69, Math.Max((double)W * 0.38, tuple3.Item2 * 0.92)), num12 * 0.65), flip);
		return true;
		bool Alpha(int x, int y)
		{
			return bgra[(y * w + x) * 4 + 3] >= 130;
		}
		(double Center, double Span) Band(double start, double end)
		{
			List<int> list = new List<int>();
			for (int n = Y(start); n <= Y(end); n++)
			{
				for (int num13 = l; num13 <= r; num13++)
				{
					if (Alpha(num13, n))
					{
						list.Add(num13);
					}
				}
			}
			if (list.Count == 0)
			{
				return (Center: (double)(l + r) * 0.5, Span: W);
			}
			list.Sort();
			int num14 = list[list.Count / 10];
			int num15 = list[list.Count * 9 / 10];
			return (Center: (double)(num14 + num15) * 0.5, Span: num15 - num14 + 1);
		}
		int Y(double v)
		{
			return Math.Clamp(t + (int)Math.Round((double)H * v), t, b);
		}
	}
}
