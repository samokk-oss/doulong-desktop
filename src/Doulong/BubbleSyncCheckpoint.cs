using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Doulong;

internal static class BubbleSyncCheckpoint
{
	internal const int MaxFeedBytes = 98304;

	private const long MaxCursor = 999999999999L;

	internal static string Scope(string origin, string secret)
	{
		return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(origin + "\0" + secret)));
	}

	private static bool Ordinary(FileSystemInfo info)
	{
		if (info.Exists)
		{
			return (info.Attributes & FileAttributes.ReparsePoint) == 0;
		}
		return false;
	}

	private static bool NormalFolder(string path)
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(Path.GetDirectoryName(path));
		if (Ordinary(directoryInfo))
		{
			DirectoryInfo parent = directoryInfo.Parent;
			if (parent != null)
			{
				return Ordinary(parent);
			}
		}
		return false;
	}

	internal static long? Read(string path, string scope, DateTimeOffset now)
	{
		try
		{
			if (!NormalFolder(path))
			{
				return null;
			}
			FileInfo fileInfo = new FileInfo(path);
			bool flag = !Ordinary(fileInfo);
			if (!flag)
			{
				long length = fileInfo.Length;
				bool flag2 = ((length < 30 || length > 256) ? true : false);
				flag = flag2;
			}
			if (flag)
			{
				return null;
			}
			using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
			Span<byte> buffer = stackalloc byte[257];
			int num = fileStream.ReadAtLeast(buffer, 257, throwOnEndOfStream: false);
			if ((num < 30 || num > 256) ? true : false)
			{
				return null;
			}
			using JsonDocument jsonDocument = JsonDocument.Parse(buffer.Slice(0, num).ToArray());
			JsonElement rootElement = jsonDocument.RootElement;
			JsonElement value;
			JsonElement value2;
			long sequence;
			JsonElement value3;
			DateTimeOffset value4;
			return (rootElement.ValueKind == JsonValueKind.Object && rootElement.TryGetProperty("scope", out value) && value.ValueKind == JsonValueKind.String && value.ValueEquals(scope) && rootElement.TryGetProperty("cursor", out value2) && ReadSequence(value2, out sequence) && rootElement.TryGetProperty("savedUtc", out value3) && value3.ValueKind == JsonValueKind.String && value3.TryGetDateTimeOffset(out value4) && value4 <= now.AddSeconds(15.0) && value4 >= now.AddMinutes(-20.0)) ? new long?(sequence) : ((long?)null);
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			return null;
		}
	}

	internal static bool Write(string path, string scope, long cursor, DateTimeOffset now)
	{
		if (cursor < 0 || cursor > 999999999999L)
		{
			return false;
		}
		string text = null;
		try
		{
			if (!NormalFolder(path))
			{
				return false;
			}
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Exists && !Ordinary(fileInfo))
			{
				return false;
			}
			text = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				JsonSerializer.Serialize(fileStream, new
				{
					scope = scope,
					cursor = cursor,
					savedUtc = now
				});
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, path, overwrite: true);
			text = null;
			return true;
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
			return false;
		}
		finally
		{
			if (text != null)
			{
				Clear(text);
			}
		}
	}

	internal static void Clear(string path)
	{
		try
		{
			if (NormalFolder(path) && Ordinary(new FileInfo(path)))
			{
				File.Delete(path);
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
		{
		}
	}

	private static bool ReadSequence(JsonElement value, out long sequence)
	{
		sequence = 0L;
		if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out sequence) && sequence >= 0)
		{
			return sequence <= 999999999999L;
		}
		return false;
	}

	internal static bool TryFeed(JsonElement root, long? after, out long cursor, out List<string> texts)
	{
		cursor = 0L;
		texts = new List<string>(6);
		if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("cursor", out var value) || !ReadSequence(value, out cursor) || (after.HasValue && cursor < after.Value))
		{
			return false;
		}
		if (!after.HasValue)
		{
			return true;
		}
		if (!root.TryGetProperty("items", out var value2) || value2.ValueKind != JsonValueKind.Array || value2.GetArrayLength() > 6)
		{
			return false;
		}
		long num = after.Value;
		foreach (JsonElement item in value2.EnumerateArray())
		{
			if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("seq", out var value3) && ReadSequence(value3, out var sequence) && sequence > num && sequence <= cursor && item.TryGetProperty("text", out var value4) && value4.ValueKind == JsonValueKind.String)
			{
				string text = value4.GetString();
				if (!string.IsNullOrWhiteSpace(text) && text.Length <= 1800)
				{
					texts.Add(text);
					num = sequence;
				}
			}
		}
		return true;
	}
}
