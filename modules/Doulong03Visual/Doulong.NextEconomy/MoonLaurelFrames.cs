using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong.NextEconomy;

public sealed class MoonLaurelFrames
{
	private readonly MoonLaurelAssets.Verified package;

	private readonly Dictionary<string, BitmapSource[]> cache = new Dictionary<string, BitmapSource[]>(StringComparer.Ordinal);

	public MoonLaurelFrames(MoonLaurelAssets.Verified package)
	{
		this.package = package ?? throw new ArgumentNullException("package");
	}

	public bool TryInteraction(string baseFile, string? head, string? body, out IReadOnlyList<BitmapSource>? frames)
	{
		frames = null;
		if (!package.Matches(head, body) || !baseFile.StartsWith("Doulong-", StringComparison.Ordinal) || baseFile.IndexOfAny(new char[3] { '/', '\\', ':' }) != -1)
		{
			return false;
		}
		int length = "Doulong-".Length;
		string path = "Art/interactions/MoonLaurelFull-Doulong-" + baseFile.Substring(length, baseFile.Length - length);
		MoonLaurelAssets.Spec spec = MoonLaurelAssets.Required.SingleOrDefault((MoonLaurelAssets.Spec s) => s.Path == path);
		if ((object)spec == null)
		{
			return false;
		}
		frames = Read(spec);
		return true;
	}

	public BitmapSource[] Daily(string baseFile, string? head, string? body)
	{
		if (!baseFile.StartsWith("Doulong-Daily-", StringComparison.Ordinal) || !TryInteraction(baseFile, head, body, out IReadOnlyList<BitmapSource> frames) || frames.Count != 4)
		{
			return Array.Empty<BitmapSource>();
		}
		BitmapSource[] array = new BitmapSource[4];
		for (int i = 0; i < 4; i++)
		{
			BitmapSource bitmapSource = frames[i];
			int num = (int)Math.Round((double)bitmapSource.PixelWidth * 240.0 / 288.0);
			if (num < 1 || num > bitmapSource.PixelHeight)
			{
				throw new InvalidDataException("daily width/height");
			}
			CroppedBitmap frame = new CroppedBitmap(bitmapSource, new Int32Rect(0, (bitmapSource.PixelHeight - num) / 2, bitmapSource.PixelWidth, num));
			array[i] = Draw(frame, new Rect(0.0, 0.0, 288.0, 240.0), 288, 240);
		}
		return array;
	}

	public BitmapSource? CommonCell(int cell, string? head, string? body)
	{
		if (!package.Matches(head, body) || cell < 0 || cell >= 88)
		{
			return null;
		}
		MoonLaurelAssets.Spec spec = MoonLaurelAssets.Required.Single((MoonLaurelAssets.Spec x) => x.Path == "Art/WardrobeFull/moon-laurel.png");
		BitmapSource bitmapSource = Read(spec)[cell];
		if (!HasPixels(bitmapSource))
		{
			return null;
		}
		return bitmapSource;
	}

	public BitmapSource TravelPreview()
	{
		return Read(MoonLaurelAssets.Required.Single((MoonLaurelAssets.Spec x) => x.Path == "Art/WardrobeFull/moon-laurel-v1.png"))[0];
	}

	public BitmapSource? Portrait(string? head, string? body)
	{
		return CommonCell(0, head, body);
	}

	public BitmapSource? WorkPose(string stem, string? head, string? body)
	{
		if (!package.Matches(head, body))
		{
			return null;
		}
		MoonLaurelAssets.Spec spec = MoonLaurelAssets.Required.SingleOrDefault((MoonLaurelAssets.Spec x) => x.Path == "Art/WardrobeFull/moon-laurel-work/" + stem + ".png");
		if ((object)spec != null)
		{
			return Read(spec)[0];
		}
		return null;
	}

	public BitmapSource? FitRide(string baseFile, int slot, BitmapSource original, string? head, string? body, double swingFit = 1.0)
	{
		if (!baseFile.StartsWith("Doulong-Toy-Body-", StringComparison.Ordinal) || !TryInteraction(baseFile, head, body, out IReadOnlyList<BitmapSource> frames) || slot < 0 || slot >= frames.Count || !double.IsFinite(swingFit) || swingFit <= 0.0 || swingFit > 2.0)
		{
			return null;
		}
		BitmapSource bitmapSource = frames[slot];
		Int32Rect int32Rect = Bounds(bitmapSource);
		Int32Rect int32Rect2 = Bounds(original);
		if (int32Rect.IsEmpty || int32Rect2.IsEmpty)
		{
			return null;
		}
		double num = Math.Min((double)int32Rect2.Height / (double)int32Rect.Height, 188.0 / (double)int32Rect.Width);
		double x = (double)int32Rect2.X + (double)int32Rect2.Width * 0.5 - ((double)int32Rect.X + (double)int32Rect.Width * 0.5) * num;
		double y = (double)(int32Rect2.Y + int32Rect2.Height) - (double)(int32Rect.Y + int32Rect.Height) * num;
		BitmapSource bitmapSource2 = Draw(bitmapSource, new Rect(x, y, (double)bitmapSource.PixelWidth * num, (double)bitmapSource.PixelHeight * num), 192, 208);
		if (swingFit != 1.0)
		{
			return Draw(bitmapSource2, new Rect(96.0 * (1.0 - swingFit), 181.0 * (1.0 - swingFit), 192.0 * swingFit, 208.0 * swingFit), 192, 208);
		}
		return bitmapSource2;
	}

	private static bool HasPixels(BitmapSource source)
	{
		return !Bounds(source).IsEmpty;
	}

	private static Int32Rect Bounds(BitmapSource src)
	{
		int pixelWidth = src.PixelWidth;
		int pixelHeight = src.PixelHeight;
		byte[] array = new byte[pixelWidth * pixelHeight * 4];
		new FormatConvertedBitmap(src, PixelFormats.Bgra32, null, 0.0).CopyPixels(array, pixelWidth * 4, 0);
		int num = pixelWidth;
		int num2 = pixelHeight;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < pixelHeight; i++)
		{
			for (int j = 0; j < pixelWidth; j++)
			{
				if (array[(i * pixelWidth + j) * 4 + 3] >= 160)
				{
					num = Math.Min(num, j);
					num3 = Math.Max(num3, j);
					num2 = Math.Min(num2, i);
					num4 = Math.Max(num4, i);
				}
			}
		}
		if (num3 >= 0)
		{
			return new Int32Rect(num, num2, num3 - num + 1, num4 - num2 + 1);
		}
		return Int32Rect.Empty;
	}

	private static BitmapSource Draw(BitmapSource frame, Rect rect, int width, int height)
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(frame, rect);
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(width, height, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	private BitmapSource[] Read(MoonLaurelAssets.Spec spec)
	{
		lock (cache)
		{
			if (cache.TryGetValue(spec.Path, out BitmapSource[] value))
			{
				return value;
			}
			using MemoryStream bitmapStream = new MemoryStream(package.ReadVerified(spec), writable: false);
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			int num = spec.Width / spec.Columns;
			int num2 = spec.Height / spec.Rows;
			if (spec.Width == 0 || spec.Height == 0)
			{
				num = bitmapFrame.PixelWidth / spec.Columns;
				num2 = bitmapFrame.PixelHeight / spec.Rows;
			}
			BitmapSource[] array = new BitmapSource[spec.Columns * spec.Rows];
			for (int i = 0; i < array.Length; i++)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(i % spec.Columns * num, i / spec.Columns * num2, num, num2));
				croppedBitmap.Freeze();
				array[i] = croppedBitmap;
			}
			return cache[spec.Path] = array;
		}
	}
}
