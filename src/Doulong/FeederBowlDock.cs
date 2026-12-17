using System;
using System.Drawing;

namespace Doulong;

internal static class FeederBowlDock
{
	internal static (Rectangle Rect, bool OnLeft)? Locate(Rectangle work, Rectangle bowl, int width, int height, int margin, int returnThreshold, bool wasLeft)
	{
		if (width < 1 || height < 1 || bowl.Width < 1 || bowl.Height < 1 || work.IsEmpty || bowl.Left < work.Left || bowl.Right > work.Right || bowl.Bottom > work.Bottom || bowl.Bottom - height < work.Top)
		{
			return null;
		}
		int num = bowl.Left - work.Left;
		int num2 = work.Right - bowl.Right;
		if (Math.Max(num, num2) < width)
		{
			return null;
		}
		margin = Math.Max(0, margin);
		int num3 = width + margin;
		bool flag = num2 < width || (num >= width && ((num2 < num3 && num >= num3) || (wasLeft && num2 < num3 + Math.Max(0, returnThreshold))));
		int num4 = (flag ? num : num2);
		int num5 = Math.Min(margin, num4 - width);
		return (new Rectangle(flag ? (bowl.Left - num5 - width) : (bowl.Right + num5), bowl.Bottom - height, width, height), flag);
	}

	internal static int CheckDock()
	{
		Rectangle work = new Rectangle(0, 0, 1920, 1040);
		(Rectangle, bool)? tuple = Locate(work, new Rectangle(200, 1016, 60, 24), 76, 79, 6, 12, wasLeft: false);
		if (tuple.HasValue)
		{
			(Rectangle, bool) valueOrDefault = tuple.GetValueOrDefault();
			if (!valueOrDefault.Item2)
			{
				Rectangle rectangle;
				(rectangle, _) = valueOrDefault;
				if (rectangle.X == 266 && rectangle.Y == 961)
				{
					tuple = Locate(work, new Rectangle(1850, 1016, 60, 24), 76, 79, 6, 12, wasLeft: false);
					if (tuple.HasValue)
					{
						valueOrDefault = tuple.GetValueOrDefault();
						if (valueOrDefault.Item2)
						{
							(rectangle, _) = valueOrDefault;
							if (rectangle.X == 1768 && rectangle.Y == 961)
							{
								tuple = Locate(new Rectangle(-2560, -22, 2560, 1370), new Rectangle(-400, 1312, 90, 36), 114, 119, 9, 18, wasLeft: false);
								if (tuple.HasValue)
								{
									valueOrDefault = tuple.GetValueOrDefault();
									if (!valueOrDefault.Item2)
									{
										(rectangle, _) = valueOrDefault;
										if (rectangle.X == -301 && rectangle.Y == 1229)
										{
											if (Locate(new Rectangle(0, 0, 125, 100), new Rectangle(46, 80, 32, 20), 50, 79, 6, 12, wasLeft: false).HasValue)
											{
												return 284;
											}
											return 0;
										}
									}
								}
								return 283;
							}
						}
					}
					return 282;
				}
			}
		}
		return 281;
	}
}
