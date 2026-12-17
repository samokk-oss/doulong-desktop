using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class RegisteredWardrobe
{
	internal const string Format = "DoulongWardrobeAtlas-v1";

	private static readonly Dictionary<string, int> OriginalCells;

	private static readonly ConditionalWeakTable<BitmapSource, byte[]> PoseCache;

	private static readonly BitmapSource[] Atlases;

	private static readonly BitmapSource[][] Frames;

	private static readonly long[] RetryAfter;

	static RegisteredWardrobe()
	{
		OriginalCells = new Dictionary<string, int>(StringComparer.Ordinal);
		PoseCache = new ConditionalWeakTable<BitmapSource, byte[]>();
		Atlases = new BitmapSource[9];
		Frames = new BitmapSource[9][];
		RetryAfter = new long[9];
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

	[MethodImpl(MethodImplOptions.Synchronized)]
	internal static BitmapSource Resolve(BitmapSource source, string head, string body)
	{
		BitmapSource bitmapSource = InteractionWardrobe.Resolve(source, head, body);
		if (bitmapSource != null)
		{
			return bitmapSource;
		}
		int num = -1;
		if (body == null)
		{
			switch (head)
			{
			case "sailor-hat":
				break;
			case "berry-hat":
				goto IL_0044;
			case "moon-hat":
				goto IL_0060;
			default:
				goto IL_00cb;
			}
			num = 3;
		}
		else
		{
			if (head != null)
			{
				goto IL_00cb;
			}
			switch (body)
			{
			case "sailor-collar":
				break;
			case "lilac-cape":
				goto IL_00a3;
			case "star-vest":
				goto IL_00bf;
			default:
				goto IL_00cb;
			}
			num = 6;
		}
		goto IL_013b;
		IL_00cb:
		if (head == "sailor-hat" && body == "sailor-collar")
		{
			num = 0;
		}
		else if (head == "berry-hat" && body == "lilac-cape")
		{
			num = 1;
		}
		else if (head == "moon-hat" && body == "star-vest")
		{
			num = 2;
		}
		goto IL_013b;
		IL_0060:
		num = 5;
		goto IL_013b;
		IL_0044:
		num = 4;
		goto IL_013b;
		IL_013b:
		if (num < 0 || source.PixelWidth != 192 || source.PixelHeight != 208)
		{
			return null;
		}
		if (!PoseCache.TryGetValue(source, out var value))
		{
			byte[] array = new byte[159744];
			((source.Format == PixelFormats.Bgra32) ? source : new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0.0)).CopyPixels(array, 768, 0);
			for (int i = 0; i < array.Length; i += 4)
			{
				if (array[i + 3] == 0)
				{
					array[i] = (array[i + 1] = (array[i + 2] = 0));
				}
			}
			int value2;
			byte b = (byte)(OriginalCells.TryGetValue(Convert.ToHexString(SHA256.HashData(array)), out value2) ? ((byte)(value2 + 1)) : 0);
			value = new byte[1] { b };
			PoseCache.Add(source, value);
		}
		if (value[0] == 0)
		{
			return null;
		}
		BitmapSource bitmapSource2 = Atlases[num];
		if (bitmapSource2 == null)
		{
			long tickCount = Environment.TickCount64;
			if (tickCount < RetryAfter[num])
			{
				return null;
			}
			RetryAfter[num] = tickCount + 5000;
			bitmapSource2 = Load(num);
			if (bitmapSource2 == null)
			{
				return null;
			}
			Atlases[num] = bitmapSource2;
			Frames[num] = new BitmapSource[88];
		}
		int num2 = value[0] - 1;
		BitmapSource bitmapSource3 = Frames[num][num2];
		if (bitmapSource3 == null)
		{
			bitmapSource3 = new CroppedBitmap(bitmapSource2, new Int32Rect(num2 % 8 * 192, num2 / 8 * 208, 192, 208));
			bitmapSource3.Freeze();
			Frames[num][num2] = bitmapSource3;
		}
		return bitmapSource3;
		IL_00a3:
		num = 7;
		goto IL_013b;
		IL_00bf:
		num = 8;
		goto IL_013b;
	}

	private static BitmapSource Load(int pair)
	{
		try
		{
			string text = pair switch
			{
				3 => "sailor-hat-only", 
				4 => "berry-hat-only", 
				5 => "moon-hat-only", 
				6 => "sailor-collar-only", 
				7 => "lilac-cape-only", 
				8 => "star-vest-only", 
				1 => "berry", 
				0 => "sailor", 
				_ => "moon", 
			};
			string path = Path.Combine(AppContext.BaseDirectory, "Art", "WardrobeFull");
			FileInfo fileInfo = new FileInfo(Path.Combine(path, text + ".png"));
			FileInfo fileInfo2 = new FileInfo(Path.Combine(path, text + ".sha256"));
			if (!fileInfo.Exists || !fileInfo2.Exists || fileInfo.Length < 33 || fileInfo.Length > 12000000 || fileInfo2.Length < 64 || fileInfo2.Length > 66 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None || (fileInfo2.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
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
			if (array.Length < 33 || array.Length > 12000000 || array[0] != 137 || array[1] != 80 || array[2] != 78 || array[3] != 71 || array[4] != 13 || array[5] != 10 || array[6] != 26 || array[7] != 10 || array[12] != 73 || array[13] != 72 || array[14] != 68 || array[15] != 82 || array[16] != 0 || array[17] != 0 || array[18] != 6 || array[19] != 0 || array[20] != 0 || array[21] != 0 || array[22] != 8 || array[23] != 240 || array[24] != 8 || array[25] != 6)
			{
				return null;
			}
			if (!string.Equals(File.ReadAllText(fileInfo2.FullName).Trim(), Convert.ToHexString(SHA256.HashData(array)), StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			using MemoryStream bitmapStream = new MemoryStream(array, writable: false);
			BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
			if (bitmapFrame.PixelWidth != 1536 || bitmapFrame.PixelHeight != 2288)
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
