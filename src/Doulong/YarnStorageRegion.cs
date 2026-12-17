using System;
using System.Drawing;

namespace Doulong;

internal static class YarnStorageRegion
{
	internal static Rectangle Place(Rectangle work, int width, int height)
	{
		width = Math.Clamp(width, 1, Math.Max(1, work.Width));
		height = Math.Clamp(height, 1, Math.Max(1, work.Height));
		int num = Math.Min(Math.Max(0, work.Width - width), Math.Max(10, width / 10));
		int num2 = Math.Min(Math.Max(0, work.Height - height), Math.Max(10, height / 7));
		return new Rectangle(work.Right - width - num, work.Bottom - height - num2, width, height);
	}

	internal static bool Accept(Rectangle shown, Point pointer, bool held)
	{
		if (held && !shown.IsEmpty)
		{
			return shown.Contains(pointer);
		}
		return false;
	}
}
