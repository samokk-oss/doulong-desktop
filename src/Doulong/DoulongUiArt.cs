using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class DoulongUiArt
{
	private static readonly Lazy<BitmapSource[]> Icons = new Lazy<BitmapSource[]>(LoadIcons);

	private static readonly Lazy<Brush> Paper = new Lazy<Brush>(LoadPaper);

	internal static Brush Page => Paper.Value;

	private static BitmapSource? Load(string name)
	{
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "Art", "ui", name);
			if (!File.Exists(path))
			{
				return null;
			}
			using FileStream bitmapStream = File.OpenRead(path);
			BitmapFrame bitmapFrame = BitmapDecoder.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
			bitmapFrame.Freeze();
			return bitmapFrame;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is FileFormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	internal static BitmapSource? Icon(int index)
	{
		if (index < 0 || index >= Icons.Value.Length)
		{
			return null;
		}
		return Icons.Value[index];
	}

	private static BitmapSource[] LoadIcons()
	{
		BitmapSource bitmapSource = Load("Doulong-Toolbar-Icons.png");
		if (bitmapSource == null || bitmapSource.PixelWidth < 300 || bitmapSource.PixelHeight < 200)
		{
			return Array.Empty<BitmapSource>();
		}
		int num = bitmapSource.PixelWidth / 3;
		int num2 = bitmapSource.PixelHeight / 2;
		FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(bitmapSource, PixelFormats.Bgra32, null, 0.0);
		BitmapSource[] array = new BitmapSource[6];
		for (int i = 0; i < array.Length; i++)
		{
			int num3 = i % 3 * num;
			int num4 = i / 3 * num2;
			int num5 = num * 4;
			byte[] array2 = new byte[num5 * num2];
			formatConvertedBitmap.CopyPixels(new Int32Rect(num3, num4, num, num2), array2, num5, 0);
			int num6 = num;
			int num7 = num2;
			int num8 = 0;
			int num9 = 0;
			for (int j = 0; j < num2; j++)
			{
				for (int k = 0; k < num; k++)
				{
					if (array2[j * num5 + k * 4 + 3] >= 225)
					{
						num6 = Math.Min(num6, k);
						num7 = Math.Min(num7, j);
						num8 = Math.Max(num8, k);
						num9 = Math.Max(num9, j);
					}
				}
			}
			if (num8 >= num6 && num9 >= num7)
			{
				num6 = Math.Max(0, num6 - 9);
				num7 = Math.Max(0, num7 - 9);
				num8 = Math.Min(num - 1, num8 + 9);
				num9 = Math.Min(num2 - 1, num9 + 9);
			}
			else
			{
				num6 = 0;
				num7 = 0;
				num8 = num - 1;
				num9 = num2 - 1;
			}
			CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapSource, new Int32Rect(num3 + num6, num4 + num7, num8 - num6 + 1, num9 - num7 + 1));
			croppedBitmap.Freeze();
			array[i] = croppedBitmap;
		}
		return array;
	}

	private static Brush LoadPaper()
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(Color.FromRgb(byte.MaxValue, 249, 236));
		solidColorBrush.Freeze();
		BitmapSource bitmapSource = Load("Doulong-Notebook-Paper.png");
		if (bitmapSource == null)
		{
			return solidColorBrush;
		}
		DrawingGroup drawingGroup = new DrawingGroup();
		using (DrawingContext drawingContext = drawingGroup.Open())
		{
			Rect rectangle = new Rect(0.0, 0.0, 500.0, 333.0);
			drawingContext.DrawRectangle(solidColorBrush, null, rectangle);
			drawingContext.PushOpacity(0.64);
			drawingContext.DrawImage(bitmapSource, rectangle);
			drawingContext.Pop();
		}
		drawingGroup.Freeze();
		DrawingBrush drawingBrush = new DrawingBrush(drawingGroup);
		drawingBrush.Stretch = Stretch.Fill;
		drawingBrush.Freeze();
		return drawingBrush;
	}
}
