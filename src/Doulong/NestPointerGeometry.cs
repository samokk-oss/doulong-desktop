using System;

namespace Doulong;

internal static class NestPointerGeometry
{
	internal static bool TryProject(int width, int height, int imageWidth, int imageHeight, int alphaBottom, int x, int y, out int pixelX, out int pixelY)
	{
		pixelX = (pixelY = -1);
		if (width <= 0 || height <= 0 || imageWidth <= 0 || imageHeight <= 0 || (uint)x >= width || (uint)y >= height)
		{
			return false;
		}
		double num = Math.Min((double)width / (double)imageWidth, (double)height / (double)imageHeight);
		double num2 = ((double)width - (double)imageWidth * num) * 0.5;
		double num3 = ((double)height - (double)imageHeight * num) * 0.5 + (double)Math.Max(0, imageHeight - alphaBottom) * num;
		pixelX = (int)Math.Floor(((double)x - num2) / num);
		pixelY = (int)Math.Floor(((double)y - num3) / num);
		if ((uint)pixelX < imageWidth)
		{
			return (uint)pixelY < imageHeight;
		}
		return false;
	}
}
