using System;
using System.IO;
using System.Text.Json;

namespace Doulong;

internal static class RoomThoughtMarker
{
	internal static bool AnyActive(string folder, DateTimeOffset now)
	{
		try
		{
			DirectoryInfo directoryInfo = new DirectoryInfo(folder);
			if (!directoryInfo.Exists || directoryInfo.Parent == null || directoryInfo.Parent.Parent == null || ((directoryInfo.Attributes | directoryInfo.Parent.Attributes | directoryInfo.Parent.Parent.Attributes) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return false;
			}
			int num = 64;
			foreach (FileInfo item in directoryInfo.EnumerateFiles("*.json", SearchOption.TopDirectoryOnly))
			{
				if (num-- != 0)
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item.Name);
					Guid result;
					bool flag = item.Extension != ".json" || !Guid.TryParseExact(fileNameWithoutExtension, "N", out result) || fileNameWithoutExtension != result.ToString("N") || (item.Attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0;
					if (!flag)
					{
						long length = item.Length;
						flag = ((length < 20 || length > 256) ? true : false);
					}
					if (!flag && Read(item, now))
					{
						return true;
					}
					continue;
				}
				break;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
		return false;
	}

	private static bool Read(FileInfo file, DateTimeOffset now)
	{
		try
		{
			TimeSpan timeSpan = now.UtcDateTime - file.LastWriteTimeUtc;
			if (timeSpan < TimeSpan.FromSeconds(-15L) || timeSpan > TimeSpan.FromMinutes(20L))
			{
				return false;
			}
			using FileStream fileStream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			Span<byte> buffer = stackalloc byte[257];
			int num = fileStream.ReadAtLeast(buffer, 257, throwOnEndOfStream: false);
			if (num < 20 || num > 256)
			{
				return false;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(buffer.Slice(0, num).ToArray());
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement value;
			JsonElement value2;
			DateTimeOffset value3;
			return rootElement.ValueKind == JsonValueKind.Object && rootElement.TryGetProperty("active", out value) && value.ValueKind == JsonValueKind.True && rootElement.TryGetProperty("expiresUtc", out value2) && value2.ValueKind == JsonValueKind.String && value2.TryGetDateTimeOffset(out value3) && value3.Offset == TimeSpan.Zero && value3 > now && value3 <= now.AddMinutes(20.0);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return false;
		}
	}
}
