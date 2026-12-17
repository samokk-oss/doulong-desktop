using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Doulong03;

namespace Doulong;

internal static class SailorSceneVisual
{
	private const BindingFlags Private = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly Array[] AlternateNest = new Array[2];

	private static readonly long[] NestRetry = new long[2];

	private static readonly Dictionary<string, ImageSource>[] PreparedWork = new Dictionary<string, ImageSource>[2];

	private static readonly long[] WorkRetry = new long[2];

	private static int Variant(string head, string body)
	{
		if (!(head != "sailor-hat"))
		{
			if (body != null)
			{
				if (!(body == "sailor-collar"))
				{
					return -1;
				}
				return 0;
			}
			return 1;
		}
		return -1;
	}

	internal static BitmapSource ResolveNest(object window, BitmapSource source, string head, string body)
	{
		int num = Variant(head, body);
		if (num < 0)
		{
			return null;
		}
		try
		{
			Type type = window.GetType();
			if (type.FullName != "Doulong.PetWindow")
			{
				return null;
			}
			if (!(type.GetField("_nestFrames", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(window) is Array { Length: 8 } array))
			{
				return null;
			}
			PropertyInfo propertyInfo = array.GetType().GetElementType()?.GetProperty("Bitmap", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			if ((object)propertyInfo == null)
			{
				return null;
			}
			int num2 = 0;
			for (int i = 1; i < 8; i++)
			{
				if (source == propertyInfo.GetValue(array.GetValue(i)))
				{
					num2 = i;
					break;
				}
			}
			if (num2 == 0)
			{
				return null;
			}
			Array array2 = AlternateNest[num];
			if (array2 == null)
			{
				long tickCount = Environment.TickCount64;
				if (tickCount < NestRetry[num])
				{
					return null;
				}
				NestRetry[num] = tickCount + 5000;
				string path = Path.Combine(AppContext.BaseDirectory, "Art", "interactions");
				if (!Valid(Path.Combine(path, "Doulong-Nest-Sleep-Atlas.png"), "74F7B17F5A628CDC75A91CDA3D32C546D235B37B414AAB4DD70379545B213C2A", 3000000) || !Valid(Path.Combine(path, (num == 0) ? "Doulong-Nest-Sailor-Atlas.png" : "Doulong-Nest-SailorHatOnly-Atlas.png"), (num == 0) ? "D6C1C2405EB94EB2D66F2C1FD0BCFDD83AB6E71CADB2714C7054DAA5678CED57" : "ADDDAEE21950030643C00D0A3AD7C9A8174DAC278EE2AAD011494D71F27312AD", 3000000))
				{
					return null;
				}
				if (!(type.GetMethod((num == 0) ? "LoadSailorNestFrames" : "LoadSailorHatOnlyNestFrames", BindingFlags.Static | BindingFlags.NonPublic)?.Invoke(null, null) is Array { Length: 8 } array3))
				{
					return null;
				}
				for (int j = 1; j < 8; j++)
				{
					if (!(propertyInfo.GetValue(array3.GetValue(j)) is BitmapSource { PixelWidth: 192, PixelHeight: 208, IsFrozen: not false }))
					{
						return null;
					}
				}
				array2 = (AlternateNest[num] = array3);
			}
			return propertyInfo.GetValue(array2.GetValue(num2)) as BitmapSource;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is TargetInvocationException || ex is NotSupportedException || ex is FormatException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	internal static void ApplyWork(Grid root, string head, string body)
	{
		int num = Variant(head, body);
		if (num < 0 || root.Children.Count == 0 || !(root.Children[0] is Canvas { Tag: { } tag }))
		{
			return;
		}
		try
		{
			Type type = tag.GetType();
			if (type.FullName != "DoulongStudio.Desk" || type.Assembly.GetName().Name != "Motion" || !(type.GetField("workFrames", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag) is Dictionary<string, ImageSource> dictionary) || !(type.GetField("workPose", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(tag) is Image image) || !image.CheckAccess() || dictionary.Count != 21)
			{
				return;
			}
			Dictionary<string, ImageSource> dictionary2 = PreparedWork[num];
			if (dictionary2 == null)
			{
				long tickCount = Environment.TickCount64;
				if (tickCount < WorkRetry[num])
				{
					return;
				}
				WorkRetry[num] = tickCount + 5000;
				dictionary2 = LoadWork(num);
				if (dictionary2 == null)
				{
					return;
				}
				PreparedWork[num] = dictionary2;
			}
			string text = null;
			foreach (string key in dictionary2.Keys)
			{
				if (!dictionary.TryGetValue(key, out var value) || value == null)
				{
					return;
				}
				if (image.Source == value)
				{
					text = key;
				}
			}
			if (text == null)
			{
				return;
			}
			image.Source = dictionary2[text];
			foreach (KeyValuePair<string, ImageSource> item in dictionary2)
			{
				dictionary[item.Key] = item.Value;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException || ex is NotSupportedException || ex is FormatException) ? 1 : 0) != 0)
		{
		}
	}

	private static Dictionary<string, ImageSource> LoadWork(int variant)
	{
		string baseDirectory = AppContext.BaseDirectory;
		if (!Valid(Path.Combine(baseDirectory, "Motion.dll"), "CCB8A687547786C918AF9E6AA1E023100BBE7416DA08DC55D00E5486CE35BFFD", 1000000))
		{
			return null;
		}
		string original = Path.Combine(baseDirectory, "Art", "WorkFramesV1", "frames");
		string fresh = Path.Combine(baseDirectory, "Art", "WardrobeFull", (variant == 0) ? "sailor-work" : "sailor-hat-only-work");
		Dictionary<string, ImageSource> dictionary = new Dictionary<string, ImageSource>(StringComparer.Ordinal);
		if (variant == 0)
		{
			if (!WorkFrame(dictionary, original, fresh, "A00", "53F2F06B9C1396A75986ECC08D1E6BA895D5036197DE76A713818F4163A1C2ED", "99ECCB866033FA83E0DB0C83579A280EC83998D7593F1CA03C7805BADC15A060"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A01", "8B09ECEF09CC25714D678902835B07AE66FF44062D43765993B2D4FB7631EFC2", "5DBAA95C9A399A735193303501794D4ACA46AE09A2A7869A4673080EA3A35601"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A02", "E2E9BE225FB14C9D0A2CA113E8F237642C7E1F8FBF61ABAF937FBE012286E7DE", "DC58A45150C9C2A681966AA46D4E53625EA7C0B499A58A6D46776D33CA42BF94"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A03", "8D25B1A22FB26DEEB352623E501714F094B6562CAA352920ACBC6CA327F25971", "2E99A842CD0798CAB8F55E5142E773214D3D46B3BF5FAC0E146F070A62B1ED29"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L01", "FDCCC66B4193A95D1745AF5CA651AEF5B07764D85DD579EF6D5E6F87B2329A06", "FCD9B8C25C1823AE15B6ADB3032E1E45FF543FE20736FA56D8C28D85ED1F7987"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L02", "45442ED09A2367CA52B92E545795FFE36E1A3533F087BCA96EED3963C7FF8C6F", "E0D7156FC614D31B06E5543CB260409E8693358EE2DBDA33E12238976A822EFE"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L03", "0638DEDAD56CB100B989884C0356D72561D1A49F16E1140812E11157A29D6D39", "01FC5BB71EE960C617191942EB47253B9F7B1460398D0ED862848349B5F4A9CF"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M01", "B18C30294A8508E658BA7178926E7F769D4CEAAE9C2AE4F16C3FF2AF811676A1", "9935A30F008EDC6E52219F8E41B7A47340164854F32092222D438753D984C612"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M02", "1EB4D54FB86B07C997DCD32B1C5816E039F75152F440B9DF0DDDC1DAC930BB45", "C465BD3CC1D9D0623C1F732E362545419A51F8E54BC8CCD20137805EC8149640"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M03", "26A45F918847067E46E480E8F6AF7D416F3D21C55A04AA0A5FDDB7D6DBD70253", "50EE6AA9D9200F542D01DB831B7B91B3D510751ADCD2EC40501CC1E8C092B713"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M04", "66A3CF36BFB6B8389D17FA6675DA108EA340EC3371C3175643FE4BB376D95EA4", "22C09C71E81E5647A8AA36BBB309202E1112ECDBF26F309B47B07561C6175E6F"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M05", "64812B99EDA287CE9FA52865FB17357D7C4651FC67DB0E1CC0BEBC23942E91BD", "6578711DAC55742999FB15ACB73091E1605F4D2CD270A29E8E97856A13066445"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M06", "592B5E77209B1449DFF45B3EF6532BE5364A22E675A2988214268FC03A7134EC", "1B312C699638CB9ECCE41A0E1FB5FB65FD7FCABE6801618D339817EF6ADED9A4"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R01", "1EC0E0DD06BF3260410AF38A026B126ACE67EB4F5119933E96231DE7B2B6A137", "F77E5FD6A46EC78DAB6C012D8F175571AB0E431CD7D7B8308CEC7074AB5CD388"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R02", "A912970E96CAE8260B035451B0B317C71BA1B179A69B86E69046CFCC7D86CBAA", "BCC31C6F41A762BE0C03334E50E551D20C666195A7CB65EC84C49DCB596590E3"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R03", "FE4288D5F6844C480DAAFC037C702254F6EAA4FC2C073E0BAD9DCE25201262BF", "45CC903CBA55BEB048C08487ECACB7E8EE0C183019066150327851674098FC4F"))
			{
				return null;
			}
		}
		else
		{
			if (!WorkFrame(dictionary, original, fresh, "A00", "53F2F06B9C1396A75986ECC08D1E6BA895D5036197DE76A713818F4163A1C2ED", "1E2EBF190A6D9DF1CBB9F1230A71148F6C1E912D9D8EDC0BDE22630E92B522EF"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A01", "8B09ECEF09CC25714D678902835B07AE66FF44062D43765993B2D4FB7631EFC2", "EF4AFAEF5EA228403226BD55D741AD5DF8488EDC77E5E7D04440F9F67AD59A22"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A02", "E2E9BE225FB14C9D0A2CA113E8F237642C7E1F8FBF61ABAF937FBE012286E7DE", "983CE4D71B4F0DD55804011DFA519AE5756EB0E61EF0EA6E609FCBE902104DDA"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "A03", "8D25B1A22FB26DEEB352623E501714F094B6562CAA352920ACBC6CA327F25971", "60D185B865E5198FCDDD690C5B907EEE631B148F3D1B9E7C2D38A1DF51040283"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L01", "FDCCC66B4193A95D1745AF5CA651AEF5B07764D85DD579EF6D5E6F87B2329A06", "ABF5C61C1ABB161B9099E05D48411E6E7F77B7EA64532139C82FDAF9E527859C"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L02", "45442ED09A2367CA52B92E545795FFE36E1A3533F087BCA96EED3963C7FF8C6F", "D71619307CC9348E75861095B33367216362514311673881E44A236ADEE80EC8"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "L03", "0638DEDAD56CB100B989884C0356D72561D1A49F16E1140812E11157A29D6D39", "3747B3E76750154283B58DDFBCEF5683FC0C974E5C226B127A721E8DB72AE773"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M01", "B18C30294A8508E658BA7178926E7F769D4CEAAE9C2AE4F16C3FF2AF811676A1", "01A7A73044105D6C4A5CA19B50D113C36743534E87D218E3838E45442E61E96F"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M02", "1EB4D54FB86B07C997DCD32B1C5816E039F75152F440B9DF0DDDC1DAC930BB45", "B300580C5B2528BF8C232B65978B3D73EBF445EE1862B490314023288DC0D6F8"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M03", "26A45F918847067E46E480E8F6AF7D416F3D21C55A04AA0A5FDDB7D6DBD70253", "973151B0BB226D2850646B9EC83DFCEBD0FE4CFB40F6092F65FCB769B7B34CE7"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M04", "66A3CF36BFB6B8389D17FA6675DA108EA340EC3371C3175643FE4BB376D95EA4", "8BDBB4E6D095AF522BC77259C426B23FBA87CF861E957259C47B3A2997613172"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M05", "64812B99EDA287CE9FA52865FB17357D7C4651FC67DB0E1CC0BEBC23942E91BD", "BACD79A02C033D6DEEE2CFAC99FAE59EC0DB1BB9954ADF97D6D581C710B312F2"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "M06", "592B5E77209B1449DFF45B3EF6532BE5364A22E675A2988214268FC03A7134EC", "99A4A013C899CCED1793E05406E91D8DC7893B428F7F40043EFB16A74DA17C99"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R01", "1EC0E0DD06BF3260410AF38A026B126ACE67EB4F5119933E96231DE7B2B6A137", "2AABABB05CCB71DFDFD9E0D8344B6C135059DCCAD189CE5D14EE76755CAE20B4"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R02", "A912970E96CAE8260B035451B0B317C71BA1B179A69B86E69046CFCC7D86CBAA", "ED59BF750069788E11CCABD22BC054CE00D5AE877DD325B9779D4964CCF7892F"))
			{
				return null;
			}
			if (!WorkFrame(dictionary, original, fresh, "R03", "FE4288D5F6844C480DAAFC037C702254F6EAA4FC2C073E0BAD9DCE25201262BF", "AB0E1D89E041AD907A8855E7A458FFE419078E34836B94BAF588DB52DEE1FCCC"))
			{
				return null;
			}
		}
		Chord(dictionary, "11");
		Chord(dictionary, "22");
		Chord(dictionary, "23");
		Chord(dictionary, "32");
		Chord(dictionary, "33");
		return dictionary;
	}

	private static bool WorkFrame(Dictionary<string, ImageSource> frames, string original, string fresh, string id, string sourceHash, string targetHash)
	{
		string path = id + ".png";
		if (!Valid(Path.Combine(original, path), sourceHash, 1000000))
		{
			return false;
		}
		string path2 = Path.Combine(fresh, path);
		if (!Valid(path2, targetHash, 1000000))
		{
			return false;
		}
		using FileStream bitmapStream = File.OpenRead(path2);
		BitmapFrame bitmapFrame = BitmapFrame.Create(bitmapStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
		if (bitmapFrame.PixelWidth != 724 || bitmapFrame.PixelHeight != 724)
		{
			return false;
		}
		bitmapFrame.Freeze();
		frames.Add(id, bitmapFrame);
		return true;
	}

	private static void Chord(Dictionary<string, ImageSource> frames, string phase)
	{
		DrawingGroup drawingGroup = new DrawingGroup();
		using (DrawingContext drawingContext = drawingGroup.Open())
		{
			drawingContext.PushClip(new RectangleGeometry(new Rect(0.0, 0.0, 295.0, 724.0)));
			drawingContext.DrawImage(frames["L0" + phase[0]], new Rect(0.0, 0.0, 724.0, 724.0));
			drawingContext.Pop();
			drawingContext.PushClip(new RectangleGeometry(new Rect(295.0, 0.0, 429.0, 724.0)));
			drawingContext.DrawImage(frames["R0" + phase[1]], new Rect(0.0, 0.0, 724.0, 724.0));
			drawingContext.Pop();
		}
		DrawingImage drawingImage = new DrawingImage(drawingGroup);
		drawingImage.Freeze();
		frames.Add("B" + phase, drawingImage);
	}

	private static bool Valid(string path, string digest, int limit)
	{
		FileInfo fileInfo = new FileInfo(path);
		if (!fileInfo.Exists || fileInfo.Length < 16 || fileInfo.Length > limit || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
		{
			return false;
		}
		for (DirectoryInfo directoryInfo = fileInfo.Directory; directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return false;
			}
		}
		using FileStream source = fileInfo.OpenRead();
		return string.Equals(Convert.ToHexString(SHA256.HashData(source)), digest, StringComparison.Ordinal);
	}

	internal static BitmapSource ResolveNestWithMoon(object window, BitmapSource source, string head, string body)
	{
		return Doulong03.Visual.MoonNest(window, source, head, body) ?? ResolveNest(window, source, head, body);
	}

	internal static void ApplyWorkWithMoon(Grid root, string head, string body)
	{
		Doulong03.Visual.MoonWork(root, head, body);
		ApplyWork(root, head, body);
	}
}
