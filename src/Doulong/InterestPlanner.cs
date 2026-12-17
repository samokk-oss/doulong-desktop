using System;
using System.Collections.Generic;

namespace Doulong;

internal static class InterestPlanner
{
	internal static InterestPoint? Pick(WorkArea screen, int x, int y, int w, int h, WorkArea? foreground, int cursorX, int cursorY, InterestPoint? previous, int seed)
	{
		if (!RoamGeometry.CanFit(screen, w, h))
		{
			return null;
		}
		HashSet<(int, int)> points = new HashSet<(int, int)>();
		(InterestPoint point, int score)? best = null;
		Random random = new Random(seed);
		if (foreground.HasValue)
		{
			WorkArea valueOrDefault = foreground.GetValueOrDefault();
			int num = Math.Max(valueOrDefault.Left, screen.Left);
			int num2 = Math.Max(valueOrDefault.Top, screen.Top);
			int num3 = Math.Min(valueOrDefault.Right, screen.Right);
			int num4 = Math.Min(valueOrDefault.Bottom, screen.Bottom);
			if (num3 - num >= 80 && num4 - num2 >= 64)
			{
				int[] array = new int[3]
				{
					num2,
					(num2 + num4 - h) / 2,
					num4 - h
				};
				foreach (int y2 in array)
				{
					if (num - w - 14 >= screen.Left)
					{
						Add(num - w - 14, y2, InterestKind.WindowEdge, 500);
					}
					if (num3 + 14 + w <= screen.Right)
					{
						Add(num3 + 14, y2, InterestKind.WindowEdge, 500);
					}
				}
				array = new int[3]
				{
					num,
					(num + num3 - w) / 2,
					num3 - w
				};
				foreach (int x2 in array)
				{
					if (num2 - h - 14 >= screen.Top)
					{
						Add(x2, num2 - h - 14, InterestKind.WindowEdge, 500);
					}
					if (num4 + 14 + h <= screen.Bottom)
					{
						Add(x2, num4 + 14, InterestKind.WindowEdge, 500);
					}
				}
				Add(num + 16, num4 - h - 16, InterestKind.WindowEdge, 340);
				Add(num3 - w - 16, num4 - h - 16, InterestKind.WindowEdge, 340);
			}
		}
		int x3 = screen.Left + 18;
		int y3 = screen.Top + 18;
		int x4 = screen.Right - w - 18;
		int y4 = screen.Bottom - h - 18;
		Add(x3, y3, InterestKind.ScreenCorner, 260);
		Add(x4, y3, InterestKind.ScreenCorner, 260);
		Add(x3, y4, InterestKind.ScreenCorner, 260);
		Add(x4, y4, InterestKind.ScreenCorner, 260);
		(int, int)[] array2 = new(int, int)[8]
		{
			(-125, 0),
			(125, 0),
			(0, -116),
			(0, 116),
			(-134, -94),
			(134, -94),
			(-134, 94),
			(134, 94)
		};
		for (int j = 0; j < array2.Length; j++)
		{
			var (num5, num6) = array2[j];
			Add(x + num5, y + num6, InterestKind.Nearby, 120);
		}
		return best?.point;
		void Add(int x5, int y5, InterestKind kind, int rank)
		{
			var (num7, num8) = RoamGeometry.Clamp(screen, x5, y5, w, h);
			if (!points.Add((num7, num8)))
			{
				return;
			}
			int num9 = Math.Max(Math.Abs(num7 - x), Math.Abs(num8 - y));
			if (num9 < 40 || num9 > 460 || !ClearOfPointer(num7, num8, w, h, cursorX, cursorY))
			{
				return;
			}
			int num10;
			if (previous.HasValue)
			{
				InterestPoint valueOrDefault2 = previous.GetValueOrDefault();
				if (Math.Max(Math.Abs(num7 - valueOrDefault2.X), Math.Abs(num8 - valueOrDefault2.Y)) < 76)
				{
					num10 = 230;
					goto IL_00f4;
				}
			}
			num10 = 0;
			goto IL_00f4;
			IL_00f4:
			int num11 = num10;
			int num12 = rank - num11 - Math.Abs(num9 - 170) / 4 + random.Next(45);
			if (!best.HasValue || num12 > best.Value.score)
			{
				best = (new InterestPoint(num7, num8, kind), num12);
			}
		}
	}

	internal static bool ClearOfPointer(int x, int y, int w, int h, int pointerX, int pointerY)
	{
		if (pointerX >= x - 86 && pointerX < x + w + 86 && pointerY >= y - 86)
		{
			return pointerY >= y + h + 86;
		}
		return true;
	}
}
