using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Media.Imaging;

namespace Doulong;

internal static class ManualScreenEnvelope
{
	internal const int MaxEdge = 1600;

	internal const int MaxBytes = 12582912;

	internal static readonly TimeSpan Retention = TimeSpan.FromMinutes(4L);

	internal static string Marker(Guid id)
	{
		return "@doulong/snapshot/v2:" + id.ToString("N");
	}

	internal static bool Stage(string folder, Guid id, DateTimeOffset now, BitmapSource image, string question)
	{
		bool flag = id == Guid.Empty || question.Length > 800;
		if (!flag)
		{
			int pixelWidth = image.PixelWidth;
			flag = ((pixelWidth < 1 || pixelWidth > 1600) ? true : false);
		}
		bool flag2 = flag;
		if (!flag2)
		{
			int pixelHeight = image.PixelHeight;
			flag2 = ((pixelHeight < 1 || pixelHeight > 1600) ? true : false);
		}
		if (flag2)
		{
			return false;
		}
		string text = id.ToString("N");
		string text2 = Path.Combine(folder, text + ".png");
		string text3 = Path.Combine(folder, text + ".json");
		string text4 = null;
		string text5 = null;
		string path = null;
		try
		{
			DirectoryInfo directoryInfo = Directory.CreateDirectory(folder);
			if (!Ordinary(directoryInfo))
			{
				goto IL_02c7;
			}
			DirectoryInfo parent = directoryInfo.Parent;
			if (parent == null || !Ordinary(parent))
			{
				goto IL_02c7;
			}
			DirectoryInfo parent2 = parent.Parent;
			if (parent2 == null || !Ordinary(parent2))
			{
				goto IL_02c7;
			}
			Cleanup(folder, now);
			if (Directory.EnumerateFiles(folder, "*.json", SearchOption.TopDirectoryOnly).Take(8).Count() >= 8)
			{
				flag2 = false;
			}
			else if (File.Exists(text2) || File.Exists(text3))
			{
				flag2 = false;
			}
			else
			{
				using MemoryStream memoryStream = new MemoryStream();
				PngBitmapEncoder pngBitmapEncoder = new PngBitmapEncoder();
				pngBitmapEncoder.Frames.Add(BitmapFrame.Create(image, null, null, null));
				pngBitmapEncoder.Save(memoryStream);
				long length = memoryStream.Length;
				if (length < 45 || length > 12582912 || false || !memoryStream.TryGetBuffer(out var buffer))
				{
					flag2 = false;
				}
				else
				{
					Span<byte> span = buffer.AsSpan(0, (int)memoryStream.Length);
					string sha = Convert.ToHexStringLower(SHA256.HashData(span));
					using (FileStream fileStream = new FileStream(text2 + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.None))
					{
						text4 = text2 + ".tmp";
						fileStream.Write(span);
						fileStream.Flush(flushToDisk: true);
					}
					using (FileStream fileStream2 = new FileStream(text3 + ".tmp", FileMode.CreateNew, FileAccess.Write, FileShare.None))
					{
						text5 = text3 + ".tmp";
						JsonSerializer.Serialize(fileStream2, new
						{
							id = id,
							requestedUtc = now,
							question = question,
							captureKind = "region",
							width = image.PixelWidth,
							height = image.PixelHeight,
							sha256 = sha
						});
						fileStream2.Flush(flushToDisk: true);
					}
					File.Move(text4, text2, overwrite: false);
					text4 = null;
					path = text2;
					File.Move(text5, text3, overwrite: false);
					text5 = null;
					path = null;
					flag2 = true;
				}
			}
			goto end_IL_00be;
			IL_02c7:
			flag2 = false;
			end_IL_00be:;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException || ex is NotSupportedException || ex is ArgumentException) ? 1 : 0) != 0)
		{
			flag2 = false;
		}
		finally
		{
			Delete(text4);
			Delete(text5);
			Delete(path);
		}
		return flag2;
	}

	private static bool Ordinary(FileSystemInfo f)
	{
		if (f.Exists)
		{
			return (f.Attributes & FileAttributes.ReparsePoint) == 0;
		}
		return false;
	}

	private static void Delete(string? path)
	{
		try
		{
			if (path != null && Ordinary(new FileInfo(path)))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	internal static void Remove(string folder, Guid id)
	{
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(folder);
			if (Ordinary(directoryInfo))
			{
				DirectoryInfo parent = directoryInfo.Parent;
				if (parent != null && Ordinary(parent))
				{
					string text = id.ToString("N");
					Delete(Path.Combine(folder, text + ".json"));
					Delete(Path.Combine(folder, text + ".png"));
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	internal static void Cleanup(string folder, DateTimeOffset now)
	{
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(folder);
			if (!Ordinary(directoryInfo))
			{
				return;
			}
			DirectoryInfo parent = directoryInfo.Parent;
			if (parent == null || !Ordinary(parent))
			{
				return;
			}
			foreach (FileInfo item in directoryInfo.EnumerateFiles("*", SearchOption.TopDirectoryOnly))
			{
				string[] array = item.Name.Split('.');
				int num = array.Length;
				Guid result;
				bool flag = num < 2 || num > 3 || !Guid.TryParseExact(array[0], "N", out result);
				if (!flag)
				{
					string text = array[1];
					flag = (!(text == "json") && !(text == "png")) || 1 == 0;
				}
				if (!flag && (array.Length != 3 || !(array[2] != "tmp")) && !(now.UtcDateTime - item.LastWriteTimeUtc < Retention) && Ordinary(item))
				{
					Delete(item.FullName);
				}
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}
}
