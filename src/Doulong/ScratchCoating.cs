using System;

namespace Doulong;

internal sealed class ScratchCoating
{
	internal readonly int Width;

	internal readonly int Height;

	internal readonly int[] Pixels;

	internal int Cleared { get; private set; }

	internal bool Enough => 100L * (long)Cleared >= 54L * (long)Pixels.Length;

	internal ScratchCoating(int width, int height)
	{
		Width = width;
		Height = height;
		Pixels = new int[width * height];
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				int num = (int)(Math.Pow(Math.Sin((double)(j + i) * 0.05), 2.0) * 17.0 + 10.0 * Math.Sin(Math.PI * (double)i / (double)height));
				Pixels[i * width + j] = -16777216 | (174 + num << 16) | (159 + num << 8) | (192 + num);
			}
		}
	}

	internal (int X, int Y, int W, int H) Erase(double fromX, double fromY, double toX, double toY, double radius)
	{
		int num = Math.Clamp((int)Math.Floor(Math.Min(fromX, toX) - radius), 0, Width);
		int num2 = Math.Clamp((int)Math.Floor(Math.Min(fromY, toY) - radius), 0, Height);
		int num3 = Math.Clamp((int)Math.Ceiling(Math.Max(fromX, toX) + radius + 1.0), 0, Width);
		int num4 = Math.Clamp((int)Math.Ceiling(Math.Max(fromY, toY) + radius + 1.0), 0, Height);
		double num5 = toX - fromX;
		double num6 = toY - fromY;
		double num7 = num5 * num5 + num6 * num6;
		double num8 = radius * radius;
		for (int i = num2; i < num4; i++)
		{
			for (int j = num; j < num3; j++)
			{
				int num9 = i * Width + j;
				if (Pixels[num9] != 0)
				{
					double num10 = ((num7 == 0.0) ? 0.0 : Math.Clamp((((double)j + 0.5 - fromX) * num5 + ((double)i + 0.5 - fromY) * num6) / num7, 0.0, 1.0));
					double num11 = (double)j + 0.5 - (fromX + num10 * num5);
					double num12 = (double)i + 0.5 - (fromY + num10 * num6);
					if (!(num11 * num11 + num12 * num12 > num8))
					{
						Pixels[num9] = 0;
						Cleared++;
					}
				}
			}
		}
		return (X: num, Y: num2, W: num3 - num, H: num4 - num2);
	}
}
