using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class DoulongFurnitureArt
{
	private sealed class Mask
	{
		internal readonly byte[] Alpha;

		internal Mask(BitmapSource source)
		{
			int num = source.PixelWidth * 4;
			byte[] array = new byte[num * source.PixelHeight];
			new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0).CopyPixels(array, num, 0);
			Alpha = new byte[source.PixelWidth * source.PixelHeight];
			for (int i = 0; i < Alpha.Length; i++)
			{
				Alpha[i] = array[i * 4 + 3];
			}
		}
	}

	internal static readonly Lazy<BitmapSource?> Slide = new Lazy<BitmapSource>(() => Load("Doulong-Toy-Slide.png"));

	internal static readonly Lazy<BitmapSource?> SwingFrame = new Lazy<BitmapSource>(() => Load("Doulong-Toy-Swing-Frame-Quarter.png"));

	internal static readonly Lazy<BitmapSource?> SwingSeat = new Lazy<BitmapSource>(() => Load("Doulong-Toy-Swing-Seat.png"));

	internal static readonly Lazy<BitmapSource?> SeesawBase = new Lazy<BitmapSource>(() => Load("Doulong-Toy-Seesaw-Base.png"));

	internal static readonly Lazy<BitmapSource?> SeesawBeam = new Lazy<BitmapSource>(() => Load("Doulong-Toy-Seesaw-Beam.png"));

	internal static readonly Lazy<BitmapSource?> YarnBasket = new Lazy<BitmapSource>(() => Load("Doulong-Yarn-Storage-Basket.png"));

	private static readonly ConditionalWeakTable<BitmapSource, Mask> Masks = new ConditionalWeakTable<BitmapSource, Mask>();

	internal static bool Hit(BitmapSource source, Rect draw, double x, double y)
	{
		if (x < draw.Left || x >= draw.Right || y < draw.Top || y >= draw.Bottom)
		{
			return false;
		}
		int num = (int)((x - draw.X) * (double)source.PixelWidth / draw.Width);
		int num2 = (int)((y - draw.Y) * (double)source.PixelHeight / draw.Height);
		return Masks.GetValue(source, (BitmapSource s) => new Mask(s)).Alpha[num2 * source.PixelWidth + num] >= 54;
	}

	private static BitmapSource? Load(string name)
	{
		try
		{
			using FileStream bitmapStream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Art", "interactions", name));
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth < 32 || bitmapFrame.PixelHeight < 16 || bitmapFrame.PixelWidth > 896 || bitmapFrame.PixelHeight > 896)
			{
				return null;
			}
			bitmapFrame.Freeze();
			return bitmapFrame;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}
}
