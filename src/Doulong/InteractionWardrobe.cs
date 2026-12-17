using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class InteractionWardrobe
{
	private const int Width = 192;

	private const int Height = 208;

	private const int Stride = 768;

	private const int Count = 40;

	private static readonly string[] Items;

	private static readonly Dictionary<string, int> Known;

	private static readonly ConditionalWeakTable<BitmapSource, int[]> Identity;

	private static readonly BitmapSource[] Sheets;

	private static readonly long[] Retry;

	private static readonly byte[][] Tiles;

	private static readonly bool[] TileKnown;

	private static readonly BitmapSource[] Results;

	private static readonly int[] ResultOutfit;

	private static int generation;

	private static readonly BitmapSource[] ResultSources;

	private static readonly ConditionalWeakTable<BitmapSource, Tuple<BitmapSource, double>> SwingOriginal;

	private static readonly ConditionalWeakTable<BitmapSource, BitmapSource[]> SwingResults;

	private static readonly int[] ResultGeneration;

	static InteractionWardrobe()
	{
		Items = new string[6] { "sailor-hat", "berry-hat", "moon-hat", "sailor-collar", "lilac-cape", "star-vest" };
		Known = new Dictionary<string, int>(StringComparer.Ordinal);
		Identity = new ConditionalWeakTable<BitmapSource, int[]>();
		Sheets = new BitmapSource[12];
		Retry = new long[12];
		Tiles = new byte[480][];
		TileKnown = new bool[480];
		Results = new BitmapSource[40];
		ResultOutfit = new int[40];
		ResultSources = new BitmapSource[40];
		SwingOriginal = new ConditionalWeakTable<BitmapSource, Tuple<BitmapSource, double>>();
		SwingResults = new ConditionalWeakTable<BitmapSource, BitmapSource[]>();
		ResultGeneration = new int[40];
		Known.Add("0F7F0D600AF6D45EF7FD3325DC1C4AE7971E6E9400FBA0C46389F9D9FE204EA1", 0);
		Known.Add("5816D5AF01995306B18275619039CDDFFCF3E74C017219AEFA479062A832E69C", 1);
		Known.Add("B063FFA88F42EC727A4F328F19E1AF9F73BA8442BAAC2A85F46F54C77A316C4D", 2);
		Known.Add("9B3897670E64355A0F89EADA381406F7F63EB94F76DEE304840A1A7BBED76E84", 3);
		Known.Add("929958FAD95222D001E9AA414BBC6F147DDF90DCEFD0F00197785BC55480CA69", 4);
		Known.Add("2C6E8EDDB5A77CB59CD429A25DCF8187A9255A9DBC79C8CF82D31CA167CA1D48", 5);
		Known.Add("8DC6586556F9A7D38DC929D2597A28B266845F9A16EA57D2CDC396FF1AAF8778", 6);
		Known.Add("3F91D62BA423AD8DEC7833A5D249ADF12777B1E17A8889119B0322838A48FCD9", 7);
		Known.Add("D0AC8597E249F8ECED7C52D39CA6119E49AF550DAB93CA258498078E3720D4F8", 8);
		Known.Add("C93D19D5610B53F04EF116F06256F5DBD3A4CB3E9FFE126266B0758997B7A89B", 9);
		Known.Add("A389096785F895655C71BBBD9273CE0E36BD1D905FB409CFB64C5EC575370C31", 10);
		Known.Add("4F8081D12EF9CB2242E57BEF1FDE908CC861F7BB6BCA1A2FED58E721F4B5BA42", 11);
		Known.Add("3707D684C927B75E03CAB5F2C2D42D7281B014778C825C9DDE5F4A8CE84BA719", 12);
		Known.Add("A6D73C358E02D55690E33CAFF905E22B397CD89869954366A5005C0EAAE1E55E", 13);
		Known.Add("CF03C227D8FD600D1B8EC70C45CCD1DA66CD8D241751FD0A0B8CED534F9BFED1", 14);
		Known.Add("378621ADA54F601D6A2E18CE8E571A5D64757BD44327B1BE94709444C1147382", 15);
		Known.Add("74EA69555F6F7258E23EA6C807E75F9161A4FD6F60FFA7657ED49869318C668D", 16);
		Known.Add("C4EE6F467AA79B9C883C4C990ADEAA00C52E4C90584E2A4453A718316D5BE6EE", 17);
		Known.Add("3C0D3F5CBB960101CB08D6D6E13F06701DE6B1C16C8758F95A93A253D43760C8", 18);
		Known.Add("4CB848CC4DED9533F8F2BB1A8457F4338896BDB1AB48A049B5178AA82B56BAF4", 19);
		Known.Add("D5C489CC5E0C5A401FAF51340FCC740B98E2FDDDF08746458CF5EB4FBB58481C", 20);
		Known.Add("DF8263AA2BD951070ECA82A931414FDB4EBAFA532C8AAF6E76FC80B1B578AAF7", 21);
		Known.Add("E1EF823568A66828913F23D36E8369ADB7EA84C1A9282C27ADB97D9ECE9F4B37", 22);
		Known.Add("3E11CE415598446D768E3D089EC531A64BE4F3D83B880DDED83C275413D9F406", 23);
		Known.Add("46DBB68C881455FF53DE8B5B16F59FFFD7A1F4CED8399CD3786EBFB6F423BEAA", 24);
		Known.Add("95FAED18567C20CE75D22E6EC73AF66140E6D44CAA05583B3E2720AAEA5228C4", 25);
		Known.Add("4EE6B39854E0B39647D238152BCA6C4D5B89DD2E7D2FECDD3DC9672DD81DC643", 26);
		Known.Add("B8D8FC77E2330B13C6E1F2A77390F2095DEFB16922495611A42C0A0D4FCEE99C", 27);
		Known.Add("1287033F82A5C0504F73D165FB29466FB37F3AC1A1C5AFEC94055667AC7103A8", 28);
		Known.Add("F3355F9176294E79A3EC735A904FEFEAE04092F669674EFD0AC8F31703C6C441", 29);
		Known.Add("7580DAD07F2E26808E0FC96A5D9629DB4F082BC28E341A3A5EF00213924E4478", 30);
		Known.Add("321D89D05AF7889A788637695609169EE2ECC1F94D7663AE36FB9EE800993AF8", 31);
		Known.Add("A410F8B57E85EDF219304D86E2FEF86EFC939568A55B0206011E47E7A5E76C48", 32);
		Known.Add("DD62AF6A9DD8E24483A7820DC790F5364C5C02B0A51234F11CB4BA0FE3549B1C", 33);
		Known.Add("FBC0DED1A6C29742DF0FC156E90717D7874E13372ABDB863536F0BCED471C86A", 34);
		Known.Add("C159D91C084D2D0B369203DA9BB0B83987E300709466315D5AE11CB81F4A5049", 35);
		Known.Add("B1E4880088D123DB5591B13E8B1CB175428FD50D5442F1A6A85EEED04A9C6FF4", 36);
		Known.Add("DF709B9D096C315DF87E4C3B1BB4B6A6E1BFC5FA5A0D43C2E7610387F41CF59D", 37);
		Known.Add("DC17B8DC274EBEE82F660E71679A24BBF8D311F87348336E59924AEC05E6D3B1", 38);
		Known.Add("41C345D04591437D11AC8F2543DD180DF0FB2EEFF61D044D05AC4C306BFA0A91", 39);
	}

	internal static void MarkSwing(BitmapSource fitted, BitmapSource original, double scale)
	{
		SwingOriginal.Add(fitted, Tuple.Create(original, scale));
	}

	private static BitmapSource DrawSwing(BitmapSource source, double scale)
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(source, new Rect(96.0 * (1.0 - scale), 181.0 * (1.0 - scale), 192.0 * scale, 208.0 * scale));
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	[MethodImpl(MethodImplOptions.Synchronized)]
	internal static BitmapSource Resolve(BitmapSource source, string head, string body)
	{
		if ((head == null && body == null) || source.PixelWidth != 192 || source.PixelHeight != 208)
		{
			return null;
		}
		if (SwingOriginal.TryGetValue(source, out var value))
		{
			BitmapSource bitmapSource = Resolve(value.Item1, head, body);
			if (bitmapSource == null || bitmapSource == value.Item1)
			{
				return source;
			}
			if (SwingResults.TryGetValue(source, out var value2) && value2[0] == bitmapSource)
			{
				return value2[1];
			}
			BitmapSource bitmapSource2 = DrawSwing(bitmapSource, value.Item2);
			SwingResults.Remove(source);
			SwingResults.Add(source, new BitmapSource[2] { bitmapSource, bitmapSource2 });
			return bitmapSource2;
		}
		if (!Identity.TryGetValue(source, out var value3))
		{
			byte[] array = Pixels(source, premultiplied: false);
			for (int i = 0; i < array.Length; i += 4)
			{
				if (array[i + 3] == 0)
				{
					array[i] = (array[i + 1] = (array[i + 2] = 0));
				}
			}
			value3 = new int[1] { Known.TryGetValue(Convert.ToHexString(SHA256.HashData(array)), out var value4) ? value4 : (-1) };
			if (source.IsFrozen)
			{
				Identity.Add(source, value3);
			}
		}
		int num = value3[0];
		if (num < 0)
		{
			return null;
		}
		int num2 = Array.IndexOf(Items, head, 0, 3);
		int num3 = Array.IndexOf(Items, body, 3, 3);
		if (num2 < 0 && num3 < 0)
		{
			return source;
		}
		byte[] array2 = Tile(num3, 0, num);
		byte[] array3 = Tile(num2, 0, num);
		byte[] array4 = Tile(num3, 1, num);
		byte[] array5 = Tile(num2, 1, num);
		if (array2 == null && array3 == null && array4 == null && array5 == null)
		{
			return source;
		}
		int num4 = (num2 + 1) * 8 + (num3 + 1);
		if (source.IsFrozen && ResultSources[num] == source && ResultOutfit[num] == num4 && ResultGeneration[num] == generation)
		{
			BitmapSource bitmapSource3 = Results[num];
			if (bitmapSource3 != null)
			{
				return bitmapSource3;
			}
		}
		byte[] array6 = Pixels(source, premultiplied: true);
		if (array2 != null || array3 != null)
		{
			byte[] array7 = new byte[array6.Length];
			Over(array7, array2);
			Over(array7, array3);
			Over(array7, array6);
			array6 = array7;
		}
		Over(array6, array4);
		Over(array6, array5);
		BitmapSource bitmapSource4 = BitmapSource.Create(192, 208, source.DpiX, source.DpiY, PixelFormats.Pbgra32, null, array6, 768);
		bitmapSource4.Freeze();
		if (source.IsFrozen)
		{
			ResultSources[num] = source;
			ResultOutfit[num] = num4;
			ResultGeneration[num] = generation;
			Results[num] = bitmapSource4;
		}
		return bitmapSource4;
	}

	private static byte[] Pixels(BitmapSource bitmap, bool premultiplied)
	{
		PixelFormat pixelFormat = (premultiplied ? PixelFormats.Pbgra32 : PixelFormats.Bgra32);
		BitmapSource obj = ((bitmap.Format == pixelFormat) ? bitmap : new FormatConvertedBitmap(bitmap, pixelFormat, null, 0.0));
		byte[] array = new byte[159744];
		obj.CopyPixels(array, 768, 0);
		return array;
	}

	private static void Over(byte[] dest, byte[] src)
	{
		if (src == null)
		{
			return;
		}
		for (int i = 0; i < dest.Length; i += 4)
		{
			int num = 255 - src[i + 3];
			if (num != 255)
			{
				for (int j = 0; j < 4; j++)
				{
					dest[i + j] = (byte)Math.Min(255, src[i + j] + (dest[i + j] * num + 127) / 255);
				}
			}
		}
	}

	private static byte[] Tile(int item, int layer, int pose)
	{
		if (item < 0)
		{
			return null;
		}
		int num = item * 2 + layer;
		int num2 = num * 40 + pose;
		if (Sheets[num] == null)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount < Retry[num])
			{
				return null;
			}
			Retry[num] = tickCount + 5000;
			Sheets[num] = Load(item, layer);
			if (Sheets[num] == null)
			{
				return null;
			}
			generation++;
		}
		if (TileKnown[num2])
		{
			return Tiles[num2];
		}
		byte[] array = Pixels(new CroppedBitmap(Sheets[num], new Int32Rect(pose % 8 * 192, pose / 8 * 208, 192, 208)), premultiplied: true);
		for (int i = 3; i < array.Length; i += 4)
		{
			if (array[i] != 0)
			{
				Tiles[num2] = array;
				break;
			}
		}
		TileKnown[num2] = true;
		return Tiles[num2];
	}

	private static BitmapSource Load(int item, int layer)
	{
		try
		{
			string path = Path.Combine(AppContext.BaseDirectory, "Art", "WardrobeInteraction");
			string text = Items[item] + ((layer == 0) ? ".rear" : ".front");
			FileInfo fileInfo = new FileInfo(Path.Combine(path, text + ".png"));
			FileInfo fileInfo2 = new FileInfo(Path.Combine(path, text + ".sha256"));
			if (!fileInfo.Exists || !fileInfo2.Exists || fileInfo.Length < 33 || fileInfo.Length > 8000000 || fileInfo2.Length < 64 || fileInfo2.Length > 66 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || (fileInfo2.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return null;
			}
			for (DirectoryInfo directoryInfo = fileInfo.Directory; directoryInfo != null; directoryInfo = directoryInfo.Parent)
			{
				if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
				{
					return null;
				}
			}
			byte[] array = File.ReadAllBytes(fileInfo.FullName);
			if (array.Length < 33 || array.Length > 8000000 || array[0] != 137 || array[1] != 80 || array[2] != 78 || array[3] != 71 || array[4] != 13 || array[5] != 10 || array[6] != 26 || array[7] != 10 || array[12] != 73 || array[13] != 72 || array[14] != 68 || array[15] != 82 || array[16] != 0 || array[17] != 0 || array[18] != 6 || array[19] != 0 || array[20] != 0 || array[21] != 0 || array[22] != 4 || array[23] != 16 || array[24] != 8 || array[25] != 6)
			{
				return null;
			}
			if (!string.Equals(File.ReadAllText(fileInfo2.FullName).Trim(), Convert.ToHexString(SHA256.HashData(array)), StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			using MemoryStream bitmapStream = new MemoryStream(array, writable: false);
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth != 1536 || bitmapFrame.PixelHeight != 1040)
			{
				return null;
			}
			bitmapFrame.Freeze();
			return bitmapFrame;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}
}
