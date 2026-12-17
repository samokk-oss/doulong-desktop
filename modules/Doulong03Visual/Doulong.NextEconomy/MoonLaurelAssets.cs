using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong.NextEconomy;

public static class MoonLaurelAssets
{
	public record Spec(string Path, int Width, int Height, int Columns, int Rows, int? AlphaCells);

	public sealed class Verified
	{
		private readonly Dictionary<string, string?> verifiedHashes;

		public string Root { get; }

		public string ManifestDigest { get; }

		internal Verified(string root, string pinnedDigest, Dictionary<string, string?> hashes)
		{
			Root = root;
			ManifestDigest = pinnedDigest;
			verifiedHashes = new Dictionary<string, string>(hashes, StringComparer.Ordinal);
		}

		internal byte[] ReadVerified(Spec spec)
		{
			if (!Required.Contains(spec))
			{
				throw new InvalidOperationException("unlisted route");
			}
			string text = At(Root, spec.Path);
			long length = new FileInfo(text).Length;
			if ((length < 33 || length > 30000000) ? true : false)
			{
				throw new IOException("asset size changed");
			}
			byte[] array = File.ReadAllBytes(text);
			if (!SameHash(array, verifiedHashes[spec.Path]))
			{
				throw new IOException("asset changed since release validation");
			}
			return array;
		}

		public string PathFor(Spec spec)
		{
			if (!Required.Contains(spec))
			{
				throw new ArgumentOutOfRangeException("spec");
			}
			return Path.Combine(Root, spec.Path.Replace('/', Path.DirectorySeparatorChar));
		}

		public bool Matches(string? head, string? body)
		{
			if (head == "moon-hat")
			{
				return body == "lilac-cape";
			}
			return false;
		}
	}

	public const string OutfitId = "moon-laurel-v1";

	public const string Head = "moon-hat";

	public const string Body = "lilac-cape";

	public const string RouteRevision = "moon-laurel-paired-routes-v1";

	public const string Marker = "Art/WardrobeFull/moon-laurel-v1.release.json";

	public const string CommonAtlas = "Art/WardrobeFull/moon-laurel.png";

	public const string TravelReference = "Art/WardrobeFull/moon-laurel-v1.png";

	public const string WorkPrefix = "Art/WardrobeFull/moon-laurel-work/";

	public const string InteractionPrefix = "Art/interactions/MoonLaurelFull-Doulong-";

	public static IReadOnlyList<Spec> Required { get; } = Array.AsReadOnly(Describe().ToArray());

	private static Spec I(string name, int cols, int rows, int width = 1536, int height = 1024)
	{
		return new Spec("Art/interactions/MoonLaurelFull-Doulong-" + name + ".png", width, height, cols, rows, cols * rows);
	}

	private static IEnumerable<Spec> Describe()
	{
		string[] array = new string[15]
		{
			"Eat-Frames", "Think-Frames", "Sad-Think-Frames", "Sad-Walk-Frames", "Care-Poses", "Treat-Frames", "Yarn-Frames", "Yarn-Invite-Frames", "Yarn-Walk-Frames", "Yarn-Invite-Wet-Frames",
			"Yarn-Walk-Wet-Frames", "Pat-Frames", "Carry-Frames", "Sad-Carry-Frames", "Up-Jump-Frames"
		};
		foreach (string name in array)
		{
			yield return I(name, 3, 2);
		}
		yield return I("Farm-Chores-Atlas", 4, 3);
		yield return I("Pond-Chores-Atlas", 4, 3, 1448, 1086);
		array = new string[6] { "Daily-Tea", "Daily-Cartoon", "Daily-Fireworks", "Daily-Party", "Toy-Body-Climb", "Toy-Body-Seesaw" };
		foreach (string name2 in array)
		{
			yield return I(name2, 4, 1, 2172, 724);
		}
		array = new string[2] { "Toy-Body-Slide", "Toy-Body-Swing-ForeAft" };
		foreach (string name3 in array)
		{
			yield return I(name3, 4, 1, 2170, 725);
		}
		yield return new Spec("Art/interactions/MoonLaurelFull-Doulong-Nest-Sleep-Atlas.png", 1536, 1024, 4, 2, 7);
		yield return new Spec("Art/WardrobeFull/moon-laurel.png", 1536, 2288, 8, 11, null);
		array = new string[21]
		{
			"A00", "A01", "A02", "A03", "L01", "L02", "L03", "M01", "M02", "M03",
			"M04", "M05", "M06", "R01", "R02", "R03", "B11", "B22", "B23", "B32",
			"B33"
		};
		foreach (string text in array)
		{
			yield return new Spec("Art/WardrobeFull/moon-laurel-work/" + text + ".png", 724, 724, 1, 1, 1);
		}
		yield return new Spec("Art/WardrobeFull/moon-laurel-v1.png", 512, 512, 1, 1, 1);
	}

	private static bool Digest(string? h)
	{
		if (h != null && h.Length == 64)
		{
			return h.All(Uri.IsHexDigit);
		}
		return false;
	}

	private static bool SameHash(byte[] bytes, string hash)
	{
		return CryptographicOperations.FixedTimeEquals(SHA256.HashData(bytes), Convert.FromHexString(hash));
	}

	private static string At(string root, string path)
	{
		string text = root;
		string[] array = path.Split('/');
		foreach (string text2 in array)
		{
			bool flag = (((text2 != null && text2.Length == 0) || text2 == "." || text2 == "..") ? true : false);
			if (flag || text2.IndexOfAny(new char[3] { '\\', ':', '\0' }) != -1)
			{
				throw new IOException("non-canonical asset path");
			}
			text = Path.Combine(text, text2);
			if ((File.GetAttributes(text) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				throw new IOException("reparse point in outfit directory");
			}
		}
		return text;
	}

	private static void ValidateHeader(byte[] bytes, Spec spec)
	{
		if (bytes.Length < 33 || !((ReadOnlySpan<byte>)bytes.AsSpan(0, 8)).SequenceEqual((ReadOnlySpan<byte>)new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 }) || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(8, 4)) != 13 || !((ReadOnlySpan<byte>)bytes.AsSpan(12, 4)).SequenceEqual("IHDR"u8) || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(16, 4)) != spec.Width || BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(20, 4)) != spec.Height || bytes[24] != 8 || bytes[25] != 6)
		{
			throw new IOException("expected exact RGBA8 PNG dimensions");
		}
	}

	private static void ValidateShape(byte[] bytes, Spec spec)
	{
		ValidateHeader(bytes, spec);
		using MemoryStream bitmapStream = new MemoryStream(bytes, writable: false);
		PngBitmapDecoder pngBitmapDecoder = new PngBitmapDecoder(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		if (pngBitmapDecoder.Frames.Count != 1)
		{
			throw new IOException("expected one atlas");
		}
		FormatConvertedBitmap formatConvertedBitmap = new FormatConvertedBitmap(pngBitmapDecoder.Frames[0], PixelFormats.Bgra32, null, 0.0);
		int width = spec.Width;
		int height = spec.Height;
		byte[] array = new byte[checked(width * height * 4)];
		formatConvertedBitmap.CopyPixels(array, width * 4, 0);
		int num = 0;
		for (int i = 0; i < spec.Rows; i++)
		{
			for (int j = 0; j < spec.Columns; j++)
			{
				int num2 = j * (width / spec.Columns);
				int num3 = (j + 1) * (width / spec.Columns);
				int num4 = i * (height / spec.Rows);
				int num5 = (i + 1) * (height / spec.Rows);
				int num6 = 0;
				int num7 = 0;
				for (int k = num4; k < num5; k++)
				{
					for (int l = num2; l < num3; l++)
					{
						byte b = array[(k * width + l) * 4 + 3];
						if (b == 0)
						{
							num6++;
						}
						else if (b >= 160)
						{
							num7++;
						}
					}
				}
				if (num6 < 16)
				{
					throw new IOException("a cell is opaque or has insufficient transparent margin");
				}
				if (spec.Path.EndsWith("Nest-Sleep-Atlas.png", StringComparison.Ordinal) && (j == 0 && i == 0) != num7 < 16)
				{
					throw new IOException("incorrect nest occupancy");
				}
				if (num7 >= 16)
				{
					num++;
				}
			}
		}
		if (num < (spec.AlphaCells ?? 44))
		{
			throw new IOException("required cells are missing");
		}
	}

	public static bool TryVerify(string installRoot, string? trustedManifestDigest, string? liveRouteRevision, out Verified? accepted, out string reason)
	{
		return VerifyCore(installRoot, trustedManifestDigest, liveRouteRevision, fullDecode: true, out accepted, out reason);
	}

	internal static bool TryVerifyPinned(string installRoot, string? trustedManifestDigest, string? liveRouteRevision, out Verified? accepted, out string reason)
	{
		return VerifyCore(installRoot, trustedManifestDigest, liveRouteRevision, fullDecode: false, out accepted, out reason);
	}

	private static bool VerifyCore(string installRoot, string? trustedManifestDigest, string? liveRouteRevision, bool fullDecode, out Verified? accepted, out string reason)
	{
		accepted = null;
		reason = "";
		if (!Digest(trustedManifestDigest) || liveRouteRevision != "moon-laurel-paired-routes-v1")
		{
			reason = "睡衣正式资源或完整动作路由未确认。";
			return false;
		}
		bool flag;
		try
		{
			string fullPath = Path.GetFullPath(installRoot);
			if ((File.GetAttributes(fullPath) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				throw new IOException("non-canonical install root");
			}
			string text = At(fullPath, "Art/WardrobeFull/moon-laurel-v1.release.json");
			if (new FileInfo(text).Length > 65536)
			{
				throw new IOException("release manifest too large");
			}
			byte[] array = File.ReadAllBytes(text);
			if (!SameHash(array, trustedManifestDigest))
			{
				throw new IOException("release manifest hash mismatch");
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(array, new JsonDocumentOptions
			{
				MaxDepth = 6
			});
			JsonElement rootElement = jsonDocument.RootElement;
			if (rootElement.GetProperty("schema").GetInt32() != 1 || rootElement.GetProperty("outfit").GetString() != "moon-laurel-v1" || rootElement.GetProperty("head").GetString() != "moon-hat" || rootElement.GetProperty("body").GetString() != "lilac-cape" || rootElement.GetProperty("route").GetString() != "moon-laurel-paired-routes-v1")
			{
				throw new IOException("release manifest identity mismatch");
			}
			Dictionary<string, string> all = rootElement.GetProperty("files").EnumerateObject().ToDictionary<JsonProperty, string, string>((JsonProperty x) => x.Name, (JsonProperty x) => x.Value.GetString(), StringComparer.Ordinal);
			if (all.Count != Required.Count || Required.Any((Spec h) => !all.ContainsKey(h.Path)))
			{
				throw new IOException("release manifest is not exhaustive");
			}
			foreach (Spec item in Required)
			{
				string text2 = all[item.Path];
				if (!Digest(text2))
				{
					throw new IOException("malformed asset digest");
				}
				string text3 = At(fullPath, item.Path);
				long length = new FileInfo(text3).Length;
				flag = ((length < 33 || length > 30000000) ? true : false);
				if (flag)
				{
					throw new IOException("invalid outfit asset size");
				}
				byte[] bytes = File.ReadAllBytes(text3);
				if (!SameHash(bytes, text2))
				{
					throw new IOException("asset hash mismatch");
				}
				if (fullDecode)
				{
					ValidateShape(bytes, item);
				}
				else
				{
					ValidateHeader(bytes, item);
				}
			}
			accepted = new Verified(fullPath, trustedManifestDigest, all);
			flag = true;
		}
		catch (Exception ex) when (((ex is ArgumentException || ex is IOException || ex is FormatException || ex is UnauthorizedAccessException || ex is NotSupportedException || ex is JsonException || ex is KeyNotFoundException || ex is InvalidOperationException) ? 1 : 0) != 0)
		{
			reason = "睡衣完整资源未通过校验，未开放。";
			flag = false;
		}
		return flag;
	}
}
