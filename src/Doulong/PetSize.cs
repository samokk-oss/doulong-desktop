using System;
using System.Globalization;
using System.IO;

namespace Doulong;

internal static class PetSize
{
	internal const int Minimum = 50;

	internal const int Maximum = 200;

	internal const int Default = 100;

	internal static int Clamp(int percent)
	{
		return Math.Clamp(percent, 50, 200);
	}

	internal static double Width(int percent)
	{
		return 144.0 * (double)Clamp(percent) / 100.0;
	}

	internal static double Height(int percent)
	{
		return Width(percent) * 208.0 / 192.0;
	}

	private static string PathForSize()
	{
		return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DoulongDesktopCommunity", "size.txt");
	}

	internal static int Read()
	{
		try
		{
			string path = PathForSize();
			int result;
			return (File.Exists(path) && int.TryParse(File.ReadAllText(path), NumberStyles.Integer, CultureInfo.InvariantCulture, out result)) ? Clamp(result) : 100;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return 100;
		}
	}

	internal static void Save(int percent)
	{
		try
		{
			string text = PathForSize();
			string text2 = text + "." + Guid.NewGuid().ToString("N") + ".tmp";
			Directory.CreateDirectory(Path.GetDirectoryName(text));
			try
			{
				File.WriteAllText(text2, Clamp(percent).ToString(CultureInfo.InvariantCulture));
				File.Move(text2, text, overwrite: true);
			}
			finally
			{
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}
}
