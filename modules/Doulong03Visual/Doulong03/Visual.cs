using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Doulong.NextEconomy;
using Doulong.WizardV3;

namespace Doulong03;

public static class Visual
{
	private record SpecBox(string File);

	private record PostmanSpecBox(string File);

	private record Strip(string File, bool Mirror, int[]? Anchor, int Height, bool Wet, bool Walking, bool Worried);

	private record Slot(Strip Strip, int Index);

	private record struct Face(int X, int Y, int R, int S, int M, int N);

	private const string MoonHead = "moon-laurel-v1";

	private const string MoonBody = "lilac-cape";

	private const string PersistedMoonBody = "moon-laurel-cape-v1";

	private static readonly Lazy<MoonLaurelAssets.Verified?> MoonPackage;

	private static readonly Lazy<MoonLaurelFrames?> MoonFrames;

	private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> MoonRiders;

	private static readonly ConditionalWeakTable<BitmapSource, int[]> MoonCommonIndices;

	private static readonly Dictionary<Strip, BitmapSource?[]> MoonStrips;

	private static readonly int[] MoonJumpAnchors;

	private static BitmapSource?[]? moonNest;

	private static Dictionary<string, ImageSource>? moonDeskArt;

	private static readonly string[] MoonDeskIds;

	private static readonly Dictionary<string, int> OriginalCells;

	private const string PostmanHead = "postman-v1";

	private const string PostmanBody = "postman-jacket-v1";

	private const string PersistedPostmanBody = "postman-jacket-v1";

	private static readonly Lazy<PostmanAssets.Verified?> PostmanPackage;

	private static readonly Lazy<PostmanFrames?> PostmanFrames;

	private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> PostmanRiders;

	private static readonly ConditionalWeakTable<BitmapSource, int[]> PostmanCommonIndices;

	private static readonly Dictionary<Strip, BitmapSource?[]> PostmanStrips;

	private static readonly int[] PostmanJumpAnchors;

	private static BitmapSource?[]? postmanNest;

	private static Dictionary<string, ImageSource>? postmanDeskArt;

	private static readonly string[] PostmanDeskIds;

	private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly ConditionalWeakTable<BitmapSource, Slot> Sources;

	private static readonly Dictionary<(Strip, string), BitmapSource?[]> Cache;

	private const string Hat = "sailor-hat";

	private const string Shirt = "sailor-collar";

	private static readonly ConditionalWeakTable<object, object> Normalized;

	private static readonly ConditionalWeakTable<BitmapSource, BitmapSource> Riders;

	private static readonly int[] JumpAnchors;

	private static readonly (int, int)[] JumpMouths;

	private static readonly Face[] Hold;

	private static readonly Face[] Walk;

	private static bool IsMoon(string? head, string? body)
	{
		if (head == "moon-laurel-v1")
		{
			return body == "moon-laurel-cape-v1";
		}
		return false;
	}

	public static bool MoonReady()
	{
		return MoonFrames.Value != null;
	}

	public static string? MoonScopedActive(string? value)
	{
		string? text = Runtime.Scoped(value);
		if (text != null)
		{
			return text;
		}
		if ((value == "postman-v1" || value == "postman-jacket-v1") && PostmanReady())
		{
			return value;
		}
		if ((!(value == "moon-laurel-v1") && !(value == "moon-laurel-cape-v1")) || !MoonReady())
		{
			return Active(value);
		}
		return value;
	}

	public static BitmapSource? MoonPreview()
	{
		return MoonFrames.Value?.TravelPreview();
	}

	private static SpecBox? MoonInteraction(string file)
	{
		if (!file.StartsWith("Doulong-", StringComparison.Ordinal))
		{
			return null;
		}
		int length = "Doulong-".Length;
		string key = "Art/interactions/MoonLaurelFull-Doulong-" + file.Substring(length, file.Length - length);
		MoonLaurelAssets.Spec spec = MoonLaurelAssets.Required.SingleOrDefault((MoonLaurelAssets.Spec x) => x.Path == key);
		if ((object)spec != null)
		{
			MoonLaurelAssets.Verified value = MoonPackage.Value;
			if (value != null)
			{
				value.ReadVerified(spec);
				return new SpecBox(Path.GetFileName(key));
			}
		}
		return null;
	}

	private static BitmapSource? ResolveMoon(object window, BitmapSource source)
	{
		MoonLaurelFrames value = MoonFrames.Value;
		if (value == null)
		{
			return null;
		}
		if (MoonRiders.TryGetValue(source, out BitmapSource value2))
		{
			return value2;
		}
		if (Sources.TryGetValue(source, out Slot value3))
		{
			Strip strip = value3.Strip;
			if (!MoonStrips.TryGetValue(strip, out BitmapSource[] value4))
			{
				SpecBox specBox = MoonInteraction(strip.Wet ? strip.File.Replace("-Frames.png", "-Wet-Frames.png", StringComparison.Ordinal) : strip.File);
				if ((object)specBox == null)
				{
					return null;
				}
				string name = ((strip.Height == 0) ? "LoadPetWorkAtlas" : "ReadBodyStrip");
				object[] parameters = ((strip.Height != 0) ? new object[5]
				{
					specBox.File,
					strip.Mirror,
					(strip.File == "Doulong-Up-Jump-Frames.png") ? ((object)MoonJumpAnchors) : ((object)strip.Anchor),
					strip.Height,
					false
				} : new object[1] { specBox.File });
				if (!(window.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, parameters) is Array array))
				{
					return null;
				}
				value4 = new BitmapSource[array.Length];
				for (int i = 0; i < value4.Length; i++)
				{
					value4[i] = Bitmap(array.GetValue(i));
				}
				if (value4.Contains(null, null))
				{
					return null;
				}
				MoonStrips[strip] = value4;
			}
			if (value3.Index >= value4.Length)
			{
				return null;
			}
			return value4[value3.Index];
		}
		if (source.PixelWidth != 192 || source.PixelHeight != 208)
		{
			return null;
		}
		if (!MoonCommonIndices.TryGetValue(source, out int[] value5))
		{
			byte[] array2 = new byte[159744];
			new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0).CopyPixels(array2, 768, 0);
			for (int j = 0; j < array2.Length; j += 4)
			{
				if (array2[j + 3] == 0)
				{
					array2[j] = (array2[j + 1] = (array2[j + 2] = 0));
				}
			}
			int value6;
			int num = (OriginalCells.TryGetValue(Convert.ToHexString(SHA256.HashData(array2)), out value6) ? value6 : (-1));
			value5 = new int[1] { num };
			MoonCommonIndices.Add(source, value5);
		}
		return value.CommonCell(value5[0], "moon-hat", "lilac-cape");
	}

	public static BitmapSource? MoonNest(object window, BitmapSource source, string? head, string? body)
	{
		BitmapSource? bitmapSource = Runtime.Nest(window, source, head, body);
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		BitmapSource source2 = source;
		if (IsPostman(head, body))
		{
			return PostmanNest(window, source2, head, body);
		}
		if (!IsMoon(head, body) || !MoonReady())
		{
			return null;
		}
		try
		{
			Type type = window.GetType();
			object obj = type.GetField("_nestFrames", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(window);
			Array current = obj as Array;
			if (current == null || current.Length != 8)
			{
				return null;
			}
			int num = Enumerable.Range(1, 7).FirstOrDefault((int i) => source2 == Bitmap(current.GetValue(i)));
			if (num == 0)
			{
				return null;
			}
			if (moonNest == null)
			{
				MoonLaurelFrames value = MoonFrames.Value;
				if (value == null || !value.TryInteraction("Doulong-Nest-Sleep-Atlas.png", "moon-hat", "lilac-cape", out IReadOnlyList<BitmapSource> frames) || frames == null || frames.Count != 8)
				{
					return null;
				}
				using FileStream bitmapStream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-Sleep-Atlas.png"));
				BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
				int num2 = bitmapFrame.PixelWidth / 4;
				int num3 = bitmapFrame.PixelHeight / 2;
				if (num2 != frames[0].PixelWidth || num3 != frames[0].PixelHeight)
				{
					return null;
				}
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, num2, num3));
				if (!(type.GetMethod("AlphaBottom", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[1] { croppedBitmap }) is int num4) || (double)num4 < (double)num3 * 0.45)
				{
					return null;
				}
				double num5 = Math.Min(190.0 / (double)num2, 203.0 / (double)num4);
				BitmapSource[] array = new BitmapSource[8];
				for (int num6 = 1; num6 < 8; num6++)
				{
					array[num6] = DrawRide(frames[num6], new Rect((192.0 - (double)num2 * num5) / 2.0, 203.0 - (double)num4 * num5, (double)num2 * num5, (double)num3 * num5));
				}
				moonNest = array;
			}
			return moonNest[num];
		}
		catch (Exception e) when (VisualFailure(e))
		{
			return null;
		}
	}

	public static void MoonWork(Grid root, string? head, string? body)
	{
		Runtime.Work(root, head, body);
		if (IsPostman(head, body))
		{
			PostmanWork(root, head, body);
		}
		else
		{
			if (!IsMoon(head, body))
			{
				return;
			}
			MoonLaurelFrames value = MoonFrames.Value;
			if (value == null || root.Children.Count == 0 || !(root.Children[0] is Canvas { Tag: { } tag }))
			{
				return;
			}
			try
			{
				Type type = tag.GetType();
				if (type.FullName != "DoulongStudio.Desk" || type.Assembly.GetName().Name != "Motion")
				{
					return;
				}
				object obj = type.GetField("workFrames", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag);
				Dictionary<string, ImageSource> map = obj as Dictionary<string, ImageSource>;
				if (map == null)
				{
					return;
				}
				obj = type.GetField("workPose", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag);
				Image image = obj as Image;
				if (image == null || !image.CheckAccess() || map.Count != MoonDeskIds.Length || MoonDeskIds.Any((string id) => !map.ContainsKey(id)))
				{
					return;
				}
				string text = MoonDeskIds.FirstOrDefault((string id) => map[id] == image.Source);
				if (text == null)
				{
					return;
				}
				if (moonDeskArt == null)
				{
					Dictionary<string, ImageSource> dictionary = new Dictionary<string, ImageSource>(StringComparer.Ordinal);
					string[] moonDeskIds = MoonDeskIds;
					foreach (string text2 in moonDeskIds)
					{
						BitmapSource bitmapSource = value.WorkPose(text2, "moon-hat", "lilac-cape");
						if (bitmapSource == null)
						{
							return;
						}
						dictionary.Add(text2, bitmapSource);
					}
					moonDeskArt = dictionary;
				}
				foreach (KeyValuePair<string, ImageSource> item in moonDeskArt)
				{
					map[item.Key] = item.Value;
				}
				image.Source = moonDeskArt[text];
			}
			catch (Exception e) when (VisualFailure(e))
			{
			}
		}
	}

	private static bool VisualFailure(Exception e)
	{
		if (e is ArgumentException || e is IOException || e is InvalidOperationException || e is FormatException || e is TargetInvocationException || e is NotSupportedException || e is UnauthorizedAccessException)
		{
			return true;
		}
		return false;
	}

	static Visual()
	{
		MoonPackage = new Lazy<MoonLaurelAssets.Verified>(() => (!MoonLaurelAssets.TryVerifyPinned(AppContext.BaseDirectory, "220C4E1D1D362840721109C881298C3EC2F69AF4A878184ECA9E63C192AC725F", "moon-laurel-paired-routes-v1", out MoonLaurelAssets.Verified accepted, out string _)) ? null : accepted);
		MoonFrames = new Lazy<MoonLaurelFrames>(delegate
		{
			MoonLaurelAssets.Verified value = MoonPackage.Value;
			return (value == null) ? null : new MoonLaurelFrames(value);
		});
		MoonRiders = new ConditionalWeakTable<BitmapSource, BitmapSource>();
		MoonCommonIndices = new ConditionalWeakTable<BitmapSource, int[]>();
		MoonStrips = new Dictionary<Strip, BitmapSource[]>();
		MoonJumpAnchors = new int[6] { 262, 242, 188, 264, 244, 195 };
		MoonDeskIds = new string[21]
		{
			"A00", "A01", "A02", "A03", "L01", "L02", "L03", "M01", "M02", "M03",
			"M04", "M05", "M06", "R01", "R02", "R03", "B11", "B22", "B23", "B32",
			"B33"
		};
		OriginalCells = new Dictionary<string, int>(StringComparer.Ordinal);
		PostmanPackage = new Lazy<PostmanAssets.Verified>(() => (!PostmanAssets.TryVerifyPinned(AppContext.BaseDirectory, "967CF1BD323F0EC48CE1127FD197CD829736F5DEBF958FBD4EF4CEB7E4D9B8B2", "postman-paired-routes-v1", out PostmanAssets.Verified accepted, out string _)) ? null : accepted);
		PostmanFrames = new Lazy<PostmanFrames>(delegate
		{
			PostmanAssets.Verified value = PostmanPackage.Value;
			return (value == null) ? null : new PostmanFrames(value);
		});
		PostmanRiders = new ConditionalWeakTable<BitmapSource, BitmapSource>();
		PostmanCommonIndices = new ConditionalWeakTable<BitmapSource, int[]>();
		PostmanStrips = new Dictionary<Strip, BitmapSource[]>();
		PostmanJumpAnchors = new int[6] { 258, 239, 182, 262, 240, 193 };
		PostmanDeskIds = new string[21]
		{
			"A00", "A01", "A02", "A03", "L01", "L02", "L03", "M01", "M02", "M03",
			"M04", "M05", "M06", "R01", "R02", "R03", "B11", "B22", "B23", "B32",
			"B33"
		};
		Sources = new ConditionalWeakTable<BitmapSource, Slot>();
		Cache = new Dictionary<(Strip, string), BitmapSource[]>();
		Normalized = new ConditionalWeakTable<object, object>();
		Riders = new ConditionalWeakTable<BitmapSource, BitmapSource>();
		JumpAnchors = new int[6] { 262, 245, 191, 264, 243, 197 };
		JumpMouths = new(int, int)[6]
		{
			(262, 184),
			(245, 171),
			(191, 158),
			(264, 145),
			(243, 158),
			(197, 178)
		};
		Hold = new Face[12]
		{
			new Face(50, 120, 94, 131, 68, 140),
			new Face(48, 125, 89, 136, 65, 144),
			new Face(47, 106, 90, 117, 63, 125),
			new Face(50, 92, 93, 106, 64, 111),
			new Face(50, 87, 95, 99, 65, 104),
			new Face(48, 95, 96, 108, 66, 111),
			new Face(51, 116, 94, 126, 67, 134),
			new Face(49, 118, 91, 129, 66, 138),
			new Face(50, 106, 92, 116, 64, 125),
			new Face(48, 98, 92, 112, 62, 117),
			new Face(49, 94, 91, 108, 62, 111),
			new Face(46, 103, 95, 115, 64, 119)
		};
		Walk = new Face[12]
		{
			new Face(45, 98, 90, 109, 59, 119),
			new Face(45, 98, 89, 109, 59, 119),
			new Face(46, 98, 90, 109, 59, 119),
			new Face(45, 101, 90, 113, 59, 123),
			new Face(45, 99, 89, 110, 58, 120),
			new Face(46, 98, 90, 109, 60, 119),
			new Face(49, 98, 91, 109, 62, 118),
			new Face(49, 97, 90, 108, 62, 117),
			new Face(50, 96, 91, 107, 62, 116),
			new Face(48, 104, 91, 116, 62, 124),
			new Face(50, 99, 94, 110, 63, 120),
			new Face(50, 99, 94, 110, 63, 120)
		};
		OriginalCells.Add("A6A2249F337A0C11ABBCD4D343DD9C133BF9B32E6951F142C38768B9E5951BC6", 0);
		OriginalCells.Add("A0BF9F64CD0A92F6C18160AE9F2B21D59595FA1C80D80B21C14C00301523A0C6", 1);
		OriginalCells.Add("03C4048477EAF24CC138020484305682A93EFA4B26A7F59377176387DF7FBF3C", 2);
		OriginalCells.Add("B0B16B36B91B46C3ED82D57A5937849FD5F7AA1DA99C8377FE4B12F8A99E8C2C", 3);
		OriginalCells.Add("59E58812FE19B575E3A4BD87A66AF1CED7F71254CE1BC5BD4989544648526919", 4);
		OriginalCells.Add("0E2BD430661AEA1C55C06E6C845BC34CCC778044141A5108890986B357D5EF5B", 5);
		OriginalCells.Add("4CF0D8363C60E579FD23074D340F09740B0F026B197D98CD2991824915BD2775", 8);
		OriginalCells.Add("BA1BF5422A26EEE167E542035606398AFEC265E268944A7A2F5A0E6C687523C8", 9);
		OriginalCells.Add("419ADFA1C4A343DD824F03844A2A739A85F8D72F4E22E30324890603ED6D58D7", 10);
		OriginalCells.Add("1FCB0344BF5EF73BD7574A6257C09093958557F897B45EE2DBE8F4EEA40669A1", 11);
		OriginalCells.Add("89C86C9C6C0F80E9366D25846B9C9104B22DA564A589F0DA941F288557B5427B", 12);
		OriginalCells.Add("9C212CEFAEF7233345B7B25AF8B422AAF83DF162515AA450F14FB2CA895194D6", 13);
		OriginalCells.Add("CABF87845EE268A24E579693C55D1990AB8FB64DC2B1F5A87693FE13DDD05BDC", 14);
		OriginalCells.Add("C0EE2615C48ADD0B517609217D6CDC210060E46DA6128A0A5E286B855FD38CDB", 15);
		OriginalCells.Add("3062BF3AF6D3C89B449C75E9A81AB1A430B568B2DCAA6968F4F1ECD39F1E5A8A", 16);
		OriginalCells.Add("C36B555B3A5AC2643B834D18B976FBC460A9E4D3549B141AF4227F0E10C1B966", 17);
		OriginalCells.Add("CF12500676B67B870756FB5656356474E3CE567EF557720486B7F97D58CAB6C1", 18);
		OriginalCells.Add("99105FEA0F2210CBF8CA5F401084B43255448E21A0843C9622AE4272E385C0FD", 19);
		OriginalCells.Add("30C0B2593B146CEB7C4ADC4F2B454289C7BD99A9B65B903667C45F31D2C2B26F", 20);
		OriginalCells.Add("0962B1F01BE8728A4DC459460CD490D73EE1DE4AEABFEB028A4860C3533FA0D7", 21);
		OriginalCells.Add("03945D27EA7D690DDE08E2CDDDBA78D5D36CC7EDF2A650E596C9F81C8BFF7179", 22);
		OriginalCells.Add("97B81C5B322674DA72D8F62837CB47A4F7B5F2A0F30FBFEB93848D19927680FC", 23);
		OriginalCells.Add("8E3E90DFA58A0A3C327A0E228878D2A57CC0A6247ED78FFB4BA7A84E6B55E478", 24);
		OriginalCells.Add("67F2ED908ED5299A5F2E4B1CDF3098D858619305E602434603F4C958D185D2B9", 25);
		OriginalCells.Add("053A0DBA0494B872D7F34BAEE44FD9EC6CD866E578EDC78318BCF343A9E9E8F7", 26);
		OriginalCells.Add("F3E97B871BC19ACAFD62923E1E22CE8D245CDD122DC3AC1C5B60050DFBB2619F", 27);
		OriginalCells.Add("BD1A25900CA1C13F19A80CD34447984B9A2948FD120C3285F89496EE40491CB9", 32);
		OriginalCells.Add("46F9DFCC0E756AAF7D15ECBA62FFF6FB8542D9636479C3205898893B8CAF283C", 33);
		OriginalCells.Add("A3CE946E8B60DBFDA93F8557BB626C633B9197BC0425899769558876DD2DB07B", 34);
		OriginalCells.Add("6966F3ACD217996F101AE60C2EB09E1FE021D29DE7B7E598581B5CB4154E06E6", 35);
		OriginalCells.Add("651A03049E821111EBC75BB85536855F9D165C350F13E37AF45ECF19D5B027FE", 36);
		OriginalCells.Add("86CA30EF7A6F771814BADA3654551913DEE788A207FA70F733A242286EA463EB", 40);
		OriginalCells.Add("F6905646FB11A41D6214D9E9084A5BE4044B61F1F84AB59CB3603764154770DB", 41);
		OriginalCells.Add("B86C5307D789019BCADC892E44FF0F51214F61B7BE513409945F0FDEA3F3A5D7", 42);
		OriginalCells.Add("2235E83AE1A2BBAF415DFFC107D2C867FEC00D1CC5B3B2819E102E53006F649E", 43);
		OriginalCells.Add("44DC9F08C6122C91BB68B7C0BAA20127EB6DA6B4D671109D5963F3D21688305E", 44);
		OriginalCells.Add("B1602B50D5C528D6E65609D91D459605AF17372BE8BC53FF9C2699D34553ECC2", 45);
		OriginalCells.Add("975D878777688B611351BE779E1311A9AFF2FEF3536B3E28ADBD7B010236C245", 46);
		OriginalCells.Add("E7D65DCDB0807A6826E446A48F14F50BC23947B06EA9EDB229945B9537E649B9", 47);
		OriginalCells.Add("A946721D32C3F3A131A223AD2426C9C154C6779321F73464032665D256C94922", 48);
		OriginalCells.Add("FC40CF26B10747323574AF7FAC63BCB34CF893382AF787541C51C9AAD2D07313", 49);
		OriginalCells.Add("3A2F1829C8D149986EC3C2F478950F848DC53F21FB36108A71360DD6766C959E", 50);
		OriginalCells.Add("1E7D75B9B44F42D21A71FCB0F98ACE652D7286C6FAFFBC2FB1BF8F177C1AD3BD", 51);
		OriginalCells.Add("5AD12EEA87A427E1894A7B1ECBFE3496A0222C76E4F0487668B41B2F310BFC53", 52);
		OriginalCells.Add("D74C17953447442BDE98EA0588677B0F82383F425EBC0793CC3E2F4227B87469", 53);
		OriginalCells.Add("FAD168D3F5E0AD789731AF9923C3FB56BF88F52A002F0AA572BD4991A0426AAA", 56);
		OriginalCells.Add("E3DE54D0E67D8B4765A347F3F5E34C5E5E8581FFBF19B6BB5223ACFEBE9406AA", 57);
		OriginalCells.Add("948F256E5CE47E68CC9B7E0EE92283D0C97C8E9BE3E3085E80712DBC90128F7D", 58);
		OriginalCells.Add("0FA94DD83C6F53FC6F5432A0952DDE20CBDA963AD9AF9B050B1CEC6A27D94F87", 59);
		OriginalCells.Add("AF791C51485006C30A77B31A6C3E62E40DA1FDD9BC3DE075679BD8986585F9FD", 60);
		OriginalCells.Add("156460507906F41623507907CBC038E91CD6DB844E0194F3B4BB9DD3F26BD5EA", 61);
		OriginalCells.Add("4BF00FAA803190C3B6917F3CC034B9AB7EB85E3D14C1E4233E046ACA7570CAFF", 64);
		OriginalCells.Add("690225EC04AA3740B37EEC4F01BDCB0017E3C3C8E38BBB015FFF96F784F6B7D4", 65);
		OriginalCells.Add("BE36048A6381617BB904D7A0E764F4164CA14B6AE5107EE75C4878D6A76BF627", 66);
		OriginalCells.Add("1A0C8055C455B27A2BD26678A21051DF119F8D781949CDFD761F8909DE064446", 67);
		OriginalCells.Add("6293E0D53628D260EFD85F6F54A37B14DE483F16FEAB81CACA32AB74730385A1", 68);
		OriginalCells.Add("EAFD33557E5AF5A6B478F94167D7EC516129D8364844BBD66300EE6923E8699F", 69);
		OriginalCells.Add("94A1A70C40424DA7A54CD1A33662D015E434866F9BF156EC7749CE5B0CEA2268", 72);
		OriginalCells.Add("412B4C5E3409E1ECEE57CA2722B838F0B5155E69442007DFABF2CE9E237C3809", 73);
		OriginalCells.Add("B23684E6490683283C82A0E39AB872493C3CFEC99843C4BB14944253B92F0E4D", 74);
		OriginalCells.Add("115936AA2EC27196134068A4CBD7E1DFCBC1B365E7EC15DF220F75F9DEC35B4A", 75);
		OriginalCells.Add("86C677F99AE59E3EA2A4ECFB9A0438EAEA2E015CA3D4933D275B167B204D0B24", 76);
		OriginalCells.Add("DEE28C80264A7A45E496DEC872C0E4C8680C9491C7C4E85DA2629C21931E37EA", 77);
		OriginalCells.Add("BDCBCCEB69152D038870E296620BE3D56CDBF40BD6B9833468831F30A77288C3", 78);
		OriginalCells.Add("974859541E1601208E084DC5C73EA687480B365429B565CA70D5902DA022D142", 79);
		OriginalCells.Add("C1A4EE024329D28B3B03690134CCFEEE29DE71D45E85EC8FD24082205C595DEA", 80);
		OriginalCells.Add("4CCAFD1ECD30729677709564FEB288B2FFA1CDD5AB3993512D3934FE81A3D5C0", 81);
		OriginalCells.Add("BD760E07456E1881CCFDD7399A16AE4B4C699AB1780ACB177F82F5EBCFD6F67C", 82);
		OriginalCells.Add("7A817C1089CE82D93DB044AFD282988ED912DEE384E5BCE523FD34F6D7978F31", 83);
		OriginalCells.Add("13BA94B8EB760EAF31FB0BBB3FB0A29B90E19DDED42B518B21880861885A95E9", 84);
		OriginalCells.Add("0649483A2DEED1685EA1521D9391EDB062256EE5FE51325358EEBEF308FD908A", 85);
		OriginalCells.Add("4A4F7C0FFFBE92750D27DFE952015BD04618387FBDD99227DABDD3AEB419454D", 86);
		OriginalCells.Add("DECCF3D4FFB1B71B0D2D9E89773EA41D490DDDF3D853F1AE5AED51B2D5E1A0E4", 87);
	}

	private static bool IsPostman(string? head, string? body)
	{
		if (head == "postman-v1")
		{
			return body == "postman-jacket-v1";
		}
		return false;
	}

	public static bool PostmanReady()
	{
		return PostmanFrames.Value != null;
	}

	public static BitmapSource? PostmanPreview()
	{
		return PostmanFrames.Value?.TravelPreview();
	}

	private static PostmanSpecBox? PostmanInteraction(string file)
	{
		if (!file.StartsWith("Doulong-", StringComparison.Ordinal))
		{
			return null;
		}
		int length = "Doulong-".Length;
		string key = "Art/interactions/PostmanFull-Doulong-" + file.Substring(length, file.Length - length);
		PostmanAssets.Spec spec = PostmanAssets.Required.SingleOrDefault((PostmanAssets.Spec x) => x.Path == key);
		if ((object)spec != null)
		{
			PostmanAssets.Verified value = PostmanPackage.Value;
			if (value != null)
			{
				value.ReadVerified(spec);
				return new PostmanSpecBox(Path.GetFileName(key));
			}
		}
		return null;
	}

	private static BitmapSource? ResolvePostman(object window, BitmapSource source)
	{
		PostmanFrames value = PostmanFrames.Value;
		if (value == null)
		{
			return null;
		}
		if (PostmanRiders.TryGetValue(source, out BitmapSource value2))
		{
			return value2;
		}
		if (Sources.TryGetValue(source, out Slot value3))
		{
			Strip strip = value3.Strip;
			if (!PostmanStrips.TryGetValue(strip, out BitmapSource[] value4))
			{
				PostmanSpecBox postmanSpecBox = PostmanInteraction(strip.Wet ? strip.File.Replace("-Frames.png", "-Wet-Frames.png", StringComparison.Ordinal) : strip.File);
				if ((object)postmanSpecBox == null)
				{
					return null;
				}
				string name = ((strip.Height == 0) ? "LoadPetWorkAtlas" : "ReadBodyStrip");
				object[] parameters = ((strip.Height != 0) ? new object[5]
				{
					postmanSpecBox.File,
					strip.Mirror,
					(strip.File == "Doulong-Up-Jump-Frames.png") ? ((object)PostmanJumpAnchors) : ((object)strip.Anchor),
					strip.Height,
					false
				} : new object[1] { postmanSpecBox.File });
				if (!(window.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, parameters) is Array array))
				{
					return null;
				}
				value4 = new BitmapSource[array.Length];
				for (int i = 0; i < value4.Length; i++)
				{
					value4[i] = Bitmap(array.GetValue(i));
				}
				if (value4.Contains(null, null))
				{
					return null;
				}
				PostmanStrips[strip] = value4;
			}
			if (value3.Index >= value4.Length)
			{
				return null;
			}
			return value4[value3.Index];
		}
		if (source.PixelWidth != 192 || source.PixelHeight != 208)
		{
			return null;
		}
		if (!PostmanCommonIndices.TryGetValue(source, out int[] value5))
		{
			byte[] array2 = new byte[159744];
			new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0).CopyPixels(array2, 768, 0);
			for (int j = 0; j < array2.Length; j += 4)
			{
				if (array2[j + 3] == 0)
				{
					array2[j] = (array2[j + 1] = (array2[j + 2] = 0));
				}
			}
			int value6;
			int num = (OriginalCells.TryGetValue(Convert.ToHexString(SHA256.HashData(array2)), out value6) ? value6 : (-1));
			value5 = new int[1] { num };
			PostmanCommonIndices.Add(source, value5);
		}
		return value.CommonCell(value5[0], "postman-v1", "postman-jacket-v1");
	}

	public static BitmapSource? PostmanNest(object window, BitmapSource source, string? head, string? body)
	{
		if (!IsPostman(head, body) || !PostmanReady())
		{
			return null;
		}
		try
		{
			Type type = window.GetType();
			object obj = type.GetField("_nestFrames", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(window);
			Array current = obj as Array;
			if (current == null || current.Length != 8)
			{
				return null;
			}
			int num = Enumerable.Range(1, 7).FirstOrDefault((int i) => source == Bitmap(current.GetValue(i)));
			if (num == 0)
			{
				return null;
			}
			if (postmanNest == null)
			{
				PostmanFrames value = PostmanFrames.Value;
				if (value == null || !value.TryInteraction("Doulong-Nest-Sleep-Atlas.png", "postman-v1", "postman-jacket-v1", out IReadOnlyList<BitmapSource> frames) || frames == null || frames.Count != 8)
				{
					return null;
				}
				using FileStream bitmapStream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Art", "interactions", "Doulong-Nest-Sleep-Atlas.png"));
				BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
				int num2 = bitmapFrame.PixelWidth / 4;
				int num3 = bitmapFrame.PixelHeight / 2;
				if (num2 != frames[0].PixelWidth || num3 != frames[0].PixelHeight)
				{
					return null;
				}
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, num2, num3));
				if (!(type.GetMethod("AlphaBottom", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[1] { croppedBitmap }) is int num4) || (double)num4 < (double)num3 * 0.45)
				{
					return null;
				}
				double num5 = Math.Min(190.0 / (double)num2, 203.0 / (double)num4);
				BitmapSource[] array = new BitmapSource[8];
				for (int num6 = 1; num6 < 8; num6++)
				{
					array[num6] = DrawRide(frames[num6], new Rect((192.0 - (double)num2 * num5) / 2.0, 203.0 - (double)num4 * num5, (double)num2 * num5, (double)num3 * num5));
				}
				postmanNest = array;
			}
			return postmanNest[num];
		}
		catch (Exception e) when (VisualFailure(e))
		{
			return null;
		}
	}

	public static void PostmanWork(Grid root, string? head, string? body)
	{
		if (!IsPostman(head, body))
		{
			return;
		}
		PostmanFrames value = PostmanFrames.Value;
		if (value == null || root.Children.Count == 0 || !(root.Children[0] is Canvas { Tag: { } tag }))
		{
			return;
		}
		try
		{
			Type type = tag.GetType();
			if (type.FullName != "DoulongStudio.Desk" || type.Assembly.GetName().Name != "Motion")
			{
				return;
			}
			object obj = type.GetField("workFrames", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag);
			Dictionary<string, ImageSource> map = obj as Dictionary<string, ImageSource>;
			if (map == null)
			{
				return;
			}
			obj = type.GetField("workPose", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag);
			Image image = obj as Image;
			if (image == null || !image.CheckAccess() || map.Count != PostmanDeskIds.Length || PostmanDeskIds.Any((string id) => !map.ContainsKey(id)))
			{
				return;
			}
			string text = PostmanDeskIds.FirstOrDefault((string id) => map[id] == image.Source);
			if (text == null)
			{
				return;
			}
			if (postmanDeskArt == null)
			{
				Dictionary<string, ImageSource> dictionary = new Dictionary<string, ImageSource>(StringComparer.Ordinal);
				string[] postmanDeskIds = PostmanDeskIds;
				foreach (string text2 in postmanDeskIds)
				{
					BitmapSource bitmapSource = value.WorkPose(text2, "postman-v1", "postman-jacket-v1");
					if (bitmapSource == null)
					{
						return;
					}
					dictionary.Add(text2, bitmapSource);
				}
				postmanDeskArt = dictionary;
			}
			foreach (KeyValuePair<string, ImageSource> item in postmanDeskArt)
			{
				map[item.Key] = item.Value;
			}
			image.Source = postmanDeskArt[text];
		}
		catch (Exception e) when (VisualFailure(e))
		{
		}
	}

	public static void MenuPortrait(Image target, BitmapSource original, object window)
	{
		Func<BitmapSource, BitmapSource> dress = (Func<BitmapSource, BitmapSource>)window.GetType().GetMethod("DressSceneTravel", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).CreateDelegate(typeof(Func<BitmapSource, BitmapSource>), window);
		target.Source = dress(original);
		target.Loaded += delegate
		{
			target.Source = dress(original);
		};
	}

	public static string? Active(string? key)
	{
		if ((!(key == "sailor-hat") && !(key == "sailor-collar")) || 1 == 0)
		{
			return null;
		}
		return key;
	}

	private static BitmapSource? Bitmap(object? frame)
	{
		return (frame as BitmapSource) ?? (frame?.GetType().GetProperty("Bitmap", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(frame) as BitmapSource);
	}

	public static void Track(Array? frames, string file, bool mirror, int[]? anchor, int height, bool wet, bool walking, bool worried)
	{
		if (frames != null && (file.EndsWith("Doulong-Yarn-Walk-Frames.png") || file.EndsWith("Doulong-Yarn-Invite-Frames.png")))
		{
			if (wet)
			{
				height = 187;
			}
			YarnMood(frames, mirror, file.Contains("-Walk-"), wet, file.StartsWith("V5Full-"));
		}
		if (frames == null || !file.StartsWith("Doulong-", StringComparison.Ordinal))
		{
			return;
		}
		Strip strip = new Strip(file, mirror, anchor, height, wet, walking, worried);
		for (int i = 0; i < frames.Length; i++)
		{
			BitmapSource bitmapSource = Bitmap(frames.GetValue(i));
			if (bitmapSource != null)
			{
				Sources.AddOrUpdate(bitmapSource, new Slot(strip, i));
			}
		}
	}

	private static string? Variant(string? head, string? body)
	{
		if (!(head == "sailor-hat") || !(body == "sailor-collar"))
		{
			return null;
		}
		return "Full";
	}

	public static object Wardrobe(object save)
	{
		return Normalized.GetValue(save, (object old) => Upgrade(old, drawing: false));
	}

	public static object Award(object draft)
	{
		return Upgrade(draft, drawing: true);
	}

	private static object Upgrade(object old, bool drawing)
	{
		Type type = old.GetType();
		string[] array = (string[])Prop("Unlocked").GetValue(old);
		Dictionary<string, int> dictionary = (Dictionary<string, int>)Prop("Shards").GetValue(old);
		string text = (string)Prop("Head").GetValue(old);
		string text2 = (string)Prop("Body").GetValue(old);
		bool flag = dictionary.ContainsKey("sailor-hat") || dictionary.ContainsKey("sailor-collar");
		bool flag2 = array.Contains("sailor-hat") || array.Contains("sailor-collar") || flag;
		bool flag3 = text == "sailor-hat" || text2 == "sailor-collar" || (drawing && flag);
		if (!flag && (!flag2 || (array.Contains("sailor-hat") && array.Contains("sailor-collar"))) && text == (flag3 ? "sailor-hat" : null) && text2 == (flag3 ? "sailor-collar" : null))
		{
			return old;
		}
		object obj = type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(old, null);
		if (flag2)
		{
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>(dictionary, StringComparer.Ordinal);
			dictionary2.Remove("sailor-hat");
			dictionary2.Remove("sailor-collar");
			Prop("Shards").SetValue(obj, dictionary2);
			Prop("Unlocked").SetValue(obj, array.Union(new string[2] { "sailor-hat", "sailor-collar" }).ToArray());
		}
		return Equip(obj, flag3 ? "sailor-hat" : null);
		PropertyInfo Prop(string name)
		{
			return type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		}
	}

	public static object Equip(object draft, string? key)
	{
		Type type = draft.GetType();
		type.GetProperty("Head", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(draft, (key == null) ? null : "sailor-hat");
		type.GetProperty("Body", BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).SetValue(draft, (key == null) ? null : "sailor-collar");
		return draft;
	}

	public static string? Allowed(string? key)
	{
		if (key != null && !(key == "sailor-hat"))
		{
			return "disabled";
		}
		return key;
	}

	public static Button Hide(Button button)
	{
		button.Visibility = Visibility.Collapsed;
		return button;
	}

	public static BitmapSource? Preview(BitmapSource? fallback)
	{
		string path = PathFor("V5Full-Doulong-Care-Poses.png");
		if (!File.Exists(path))
		{
			return fallback;
		}
		using FileStream bitmapStream = File.OpenRead(path);
		BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(0, 0, bitmapFrame.PixelWidth / 3, bitmapFrame.PixelHeight / 2));
		croppedBitmap.Freeze();
		return croppedBitmap;
	}

	private static Int32Rect Bounds(BitmapSource frame)
	{
		int pixelWidth = frame.PixelWidth;
		int pixelHeight = frame.PixelHeight;
		byte[] array = new byte[pixelWidth * pixelHeight * 4];
		new FormatConvertedBitmap(frame, PixelFormats.Bgra32, null, 0.0).CopyPixels(array, 4 * pixelWidth, 0);
		int num = pixelWidth;
		int num2 = pixelHeight;
		int num3 = -1;
		int num4 = -1;
		for (int i = 0; i < pixelHeight; i++)
		{
			for (int j = 0; j < pixelWidth; j++)
			{
				if (array[(i * pixelWidth + j) * 4 + 3] >= 150)
				{
					num = Math.Min(num, j);
					num2 = Math.Min(num2, i);
					num3 = Math.Max(num3, j);
					num4 = Math.Max(num4, i);
				}
			}
		}
		if (num3 >= num)
		{
			return new Int32Rect(num, num2, num3 - num + 1, num4 - num2 + 1);
		}
		return Int32Rect.Empty;
	}

	private static BitmapSource DrawRide(BitmapSource art, Rect rect)
	{
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			drawingContext.DrawImage(art, rect);
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}

	public static void RegisterRide(Array? frames, string file)
	{
		Runtime.RegisterRide(frames, file);
		if (frames != null && frames.Length == 4)
		{
			PostmanFrames value = PostmanFrames.Value;
			if (value != null)
			{
				for (int i = 0; i < 4; i++)
				{
					BitmapSource bitmapSource = Bitmap(frames.GetValue(i));
					if (bitmapSource == null)
					{
						continue;
					}
					try
					{
						BitmapSource bitmapSource2 = value.FitRide(file, i, bitmapSource, "postman-v1", "postman-jacket-v1");
						if (bitmapSource2 != null)
						{
							PostmanRiders.AddOrUpdate(bitmapSource, bitmapSource2);
						}
					}
					catch (Exception e) when (VisualFailure(e))
					{
					}
				}
			}
		}
		if (frames != null && frames.Length == 4)
		{
			MoonLaurelFrames value2 = MoonFrames.Value;
			if (value2 != null)
			{
				for (int j = 0; j < 4; j++)
				{
					BitmapSource bitmapSource3 = Bitmap(frames.GetValue(j));
					if (bitmapSource3 == null)
					{
						continue;
					}
					try
					{
						BitmapSource bitmapSource4 = value2.FitRide(file, j, bitmapSource3, "moon-hat", "lilac-cape");
						if (bitmapSource4 != null)
						{
							MoonRiders.AddOrUpdate(bitmapSource3, bitmapSource4);
						}
					}
					catch (Exception e2) when (VisualFailure(e2))
					{
					}
				}
			}
		}
		string path = PathFor("V5Full-" + file);
		if (frames == null || frames.Length != 4 || !File.Exists(path))
		{
			return;
		}
		using FileStream bitmapStream = File.OpenRead(path);
		BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		int num = bitmapFrame.PixelWidth / 4;
		for (int k = 0; k < 4; k++)
		{
			BitmapSource bitmapSource5 = Bitmap(frames.GetValue(k));
			if (bitmapSource5 != null)
			{
				CroppedBitmap croppedBitmap = new CroppedBitmap(bitmapFrame, new Int32Rect(k * num, 0, num, bitmapFrame.PixelHeight));
				Int32Rect int32Rect = Bounds(croppedBitmap);
				Int32Rect int32Rect2 = Bounds(bitmapSource5);
				if (!int32Rect.IsEmpty && !int32Rect2.IsEmpty)
				{
					double num2 = Math.Min((double)int32Rect2.Height / (double)int32Rect.Height, 188.0 / (double)int32Rect.Width);
					double x = (double)int32Rect2.X + (double)int32Rect2.Width * 0.5 - ((double)int32Rect.X + (double)int32Rect.Width * 0.5) * num2;
					double y = (double)(int32Rect2.Y + int32Rect2.Height) - (double)(int32Rect.Y + int32Rect.Height) * num2;
					Riders.AddOrUpdate(bitmapSource5, DrawRide(croppedBitmap, new Rect(x, y, (double)num * num2, (double)bitmapFrame.PixelHeight * num2)));
				}
			}
		}
	}

	public static void RegisterSwing(object fitted, object source, double scale)
	{
		Runtime.RegisterSwing(fitted, source, scale);
		BitmapSource bitmapSource = Bitmap(fitted);
		if (bitmapSource != null)
		{
			BitmapSource bitmapSource2 = Bitmap(source);
			if (bitmapSource2 != null && bitmapSource != bitmapSource2 && PostmanRiders.TryGetValue(bitmapSource2, out BitmapSource value))
			{
				PostmanRiders.AddOrUpdate(bitmapSource, DrawRide(value, new Rect(96.0 * (1.0 - scale), 181.0 * (1.0 - scale), 192.0 * scale, 208.0 * scale)));
			}
		}
		BitmapSource bitmapSource3 = Bitmap(fitted);
		if (bitmapSource3 != null)
		{
			BitmapSource bitmapSource4 = Bitmap(source);
			if (bitmapSource4 != null && bitmapSource3 != bitmapSource4 && MoonRiders.TryGetValue(bitmapSource4, out BitmapSource value2))
			{
				MoonRiders.AddOrUpdate(bitmapSource3, DrawRide(value2, new Rect(96.0 * (1.0 - scale), 181.0 * (1.0 - scale), 192.0 * scale, 208.0 * scale)));
			}
		}
		BitmapSource bitmapSource5 = Bitmap(fitted);
		if (bitmapSource5 != null)
		{
			BitmapSource bitmapSource6 = Bitmap(source);
			if (bitmapSource6 != null && bitmapSource6 != bitmapSource5 && Riders.TryGetValue(bitmapSource6, out BitmapSource value3))
			{
				Riders.AddOrUpdate(bitmapSource5, DrawRide(value3, new Rect(96.0 * (1.0 - scale), 181.0 * (1.0 - scale), 192.0 * scale, 208.0 * scale)));
			}
		}
	}

	public static (int, int)[] SelectMouths((int, int)[] original, string file)
	{
		if (!(file == "V5Full-Doulong-Up-Jump-Frames.png"))
		{
			return original;
		}
		return JumpMouths;
	}

	private static string PathFor(string file)
	{
		return Path.Combine(AppContext.BaseDirectory, "Art", "interactions", file);
	}

	public static BitmapSource? Resolve(object window, BitmapSource? source, string? head, string? body)
	{
		BitmapSource? bitmapSource = Runtime.Resolve(window, source, head, body);
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		if (source != null && IsPostman(head, body))
		{
			try
			{
				return ResolvePostman(window, source) ?? source;
			}
			catch (Exception e) when (VisualFailure(e))
			{
				return source;
			}
		}
		if (source != null && IsMoon(head, body))
		{
			try
			{
				return ResolveMoon(window, source) ?? source;
			}
			catch (Exception e2) when (VisualFailure(e2))
			{
				return source;
			}
		}
		if (source != null)
		{
			string text = Variant(head, body);
			if (text != null)
			{
				if (Riders.TryGetValue(source, out BitmapSource value))
				{
					return value;
				}
				if (!Sources.TryGetValue(source, out Slot value2))
				{
					return null;
				}
				Strip strip = value2.Strip;
				if (!Cache.TryGetValue((strip, text), out BitmapSource[] value3))
				{
					string text2 = "V5" + text + "-" + strip.File;
					if (!File.Exists(PathFor(text2)))
					{
						return null;
					}
					Type type = window.GetType();
					string name = ((strip.Height == 0) ? "LoadPetWorkAtlas" : (strip.Wet ? "ReadWetYarnInvitation" : "ReadBodyStrip"));
					object[] parameters = ((strip.Height != 0) ? ((!strip.Wet) ? new object[5]
					{
						text2,
						strip.Mirror,
						(strip.File == "Doulong-Up-Jump-Frames.png") ? ((object)JumpAnchors) : ((object)strip.Anchor),
						strip.Height,
						strip.Worried
					} : new object[3] { text2, strip.Mirror, strip.Walking }) : new object[1] { text2 });
					if (!(type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, parameters) is Array array))
					{
						return null;
					}
					value3 = new BitmapSource[array.Length];
					for (int i = 0; i < value3.Length; i++)
					{
						value3[i] = Bitmap(array.GetValue(i));
					}
					Cache[(strip, text)] = value3;
				}
				if (value2.Index >= value3.Length)
				{
					return null;
				}
				return value3[value2.Index];
			}
		}
		return null;
	}

	public static BitmapSource[] Daily(BitmapSource[] original, string name, string? head, string? body)
	{
		BitmapSource[]? array = Runtime.Daily(original, name, head, body);
		if (array != null)
		{
			return array;
		}
		if (IsPostman(head, body))
		{
			try
			{
				BitmapSource[] array2 = PostmanFrames.Value?.Daily(name, "postman-v1", "postman-jacket-v1");
				if (array2 != null && array2.Length == 4)
				{
					return array2;
				}
			}
			catch (Exception e) when (VisualFailure(e))
			{
			}
			return original;
		}
		if (IsMoon(head, body))
		{
			try
			{
				BitmapSource[] array3 = MoonFrames.Value?.Daily(name, "moon-hat", "lilac-cape");
				if (array3 != null && array3.Length == 4)
				{
					return array3;
				}
			}
			catch (Exception e2) when (VisualFailure(e2))
			{
			}
			return original;
		}
		string text = Variant(head, body);
		if (text == null)
		{
			return original;
		}
		string path = PathFor("V5" + text + "-" + name);
		if (!File.Exists(path))
		{
			return original;
		}
		using FileStream bitmapStream = File.OpenRead(path);
		BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		int num = bitmapFrame.PixelWidth / 4;
		int num2 = (int)Math.Round((double)num * 240.0 / 288.0);
		if (num < 1 || num2 > bitmapFrame.PixelHeight)
		{
			return original;
		}
		BitmapSource[] array4 = new BitmapSource[4];
		for (int i = 0; i < 4; i++)
		{
			CroppedBitmap imageSource = new CroppedBitmap(bitmapFrame, new Int32Rect(i * num, (bitmapFrame.PixelHeight - num2) / 2, num, num2));
			DrawingVisual drawingVisual = new DrawingVisual();
			using (DrawingContext drawingContext = drawingVisual.RenderOpen())
			{
				drawingContext.DrawImage(imageSource, new Rect(0.0, 0.0, 288.0, 240.0));
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(288, 240, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			array4[i] = renderTargetBitmap;
			array4[i].Freeze();
		}
		return array4;
	}

	private static SolidColorBrush Paint(byte r, byte g, byte b)
	{
		return new SolidColorBrush(Color.FromRgb(r, g, b));
	}

	private static void YarnMood(Array frames, bool right, bool walking, bool sad, bool sailor)
	{
		SolidColorBrush skin = Paint(byte.MaxValue, 252, 250);
		SolidColorBrush ink = Paint(62, 39, 63);
		SolidColorBrush iris = Paint(204, 166, 217);
		SolidColorBrush tear = Paint(190, 224, 252);
		Pen outline = new Pen(Paint(122, 144, 197), 0.75);
		int i;
		for (i = 0; i < Math.Min(6, frames.Length); i++)
		{
			if (!walking && !sad)
			{
				continue;
			}
			object f = frames.GetValue(i);
			if (f == null)
			{
				continue;
			}
			BitmapSource bitmapSource = Bitmap(f);
			if (bitmapSource == null)
			{
				continue;
			}
			Face face = (walking ? Walk : Hold)[i + (sailor ? 6 : 0)];
			DrawingVisual drawingVisual = new DrawingVisual();
			DrawingContext d = drawingVisual.RenderOpen();
			try
			{
				d.DrawImage(bitmapSource, new Rect(0.0, 0.0, 192.0, 208.0));
				if (right)
				{
					d.PushTransform(new MatrixTransform(-1.0, 0.0, 0.0, 1.0, 192.0, 0.0));
				}
				Eye(face.X, face.Y, -1);
				Eye(face.R, face.S, 1);
				if (sad)
				{
					d.PushTransform(new RotateTransform(14.0, face.M, face.N));
					Oval(skin, face.M, face.N - 1, 11.5, 3.6);
					double num = (double)face.N + ((walking || i >= 2) ? 1.4 : 0.0);
					Arc(face.M - 8, num + 1.0, face.M, num - 4.6, face.M + 8, num + 1.0, 1.65);
					d.Pop();
				}
				if (right)
				{
					d.Pop();
				}
			}
			finally
			{
				if (d != null)
				{
					((IDisposable)d).Dispose();
				}
			}
			RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(192, 208, 96.0, 96.0, PixelFormats.Pbgra32);
			renderTargetBitmap.Render(drawingVisual);
			renderTargetBitmap.Freeze();
			frames.SetValue(Activator.CreateInstance(f.GetType(), renderTargetBitmap, Value("DurationMs"), Value("AlphaBottom")), i);
			void Arc(double x, double y, double u, double v, double a, double b, double width)
			{
				StreamGeometry streamGeometry = new StreamGeometry();
				using (StreamGeometryContext streamGeometryContext = streamGeometry.Open())
				{
					streamGeometryContext.BeginFigure(new Point(x, y), isFilled: false, isClosed: false);
					streamGeometryContext.QuadraticBezierTo(new Point(u, v), new Point(a, b), isStroked: true, isSmoothJoin: false);
				}
				d.DrawGeometry(null, new Pen(ink, width)
				{
					StartLineCap = PenLineCap.Round,
					EndLineCap = PenLineCap.Round
				}, streamGeometry);
			}
			void Eye(int x, int y, int side)
			{
				bool flag = !walking && i == 5;
				if (walking && !sad)
				{
					double x2 = x + side * 6;
					double y2 = y + ((side < 0) ? 8 : 12);
					Oval(new RadialGradientBrush(Color.FromRgb(byte.MaxValue, 251, 249), Color.FromRgb(byte.MaxValue, 235, 231)), x2, y2, 4.8, 3.5);
					Oval(new LinearGradientBrush(Color.FromRgb(182, 147, 203), iris.Color, 90.0), x, y + 5, (side < 0) ? 6 : 7, (side < 0) ? 5.0 : 5.8);
				}
				else
				{
					if (flag)
					{
						Oval(skin, x, y, 13.7, 7.2);
						Arc(x - 10, y - 2 * side, x, y + 6, x + 10, y + 2 * side, 2.6);
					}
					else
					{
						Arc(x - side * 8, y - 15, x, y - 10, x + side * 8, y - 10, 1.8);
					}
					double num2 = x + side * (flag ? 9 : 6);
					double num3 = y + (flag ? 2 : ((side < 0) ? 8 : 11));
					d.DrawEllipse(tear, outline, new Point(num2, num3), 4.6, 2.2);
					d.DrawEllipse(tear, outline, new Point(num2 + (double)(3 * side), num3 + 2.8), 1.9, 2.6);
					Oval(Brushes.White, num2 + (double)side, num3 - 0.4, 1.65, 0.85);
				}
			}
			void Oval(Brush brush, double x, double y, double w, double h)
			{
				d.DrawEllipse(brush, null, new Point(x, y), w, h);
			}
			object Value(string name)
			{
				return f.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(f);
			}
		}
	}
}
