using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Doulong;

internal sealed class TravelAlbumStore
{
	private sealed record Manifest([property: JsonPropertyName("id")] Guid Id, [property: JsonPropertyName("destination")] string Destination, [property: JsonPropertyName("arrivedUtc")] DateTimeOffset ArrivedUtc, [property: JsonPropertyName("story")] string Story);

	private const int ManifestLimit = 16384;

	private readonly string _directory;

	internal TravelAlbumStore(string directory)
	{
		_directory = Path.GetFullPath(directory);
	}

	private static bool Valid(Manifest item)
	{
		if (item.Id != Guid.Empty && (object)TravelJournal.Find(item.Destination) != null && item.ArrivedUtc.Offset == TimeSpan.Zero && item.ArrivedUtc > new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) && !string.IsNullOrWhiteSpace(item.Story) && item.Story.Length <= 1500)
		{
			return !item.Story.Any(delegate(char c)
			{
				bool flag = char.IsControl(c);
				if (flag)
				{
					bool flag2;
					switch (c)
					{
					case '\t':
					case '\n':
					case '\r':
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = !flag2;
				}
				return flag;
			});
		}
		return false;
	}

	private static bool IsFileError(Exception ex)
	{
		if (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
		{
			return true;
		}
		return false;
	}

	private static bool PlainDirectory(string name)
	{
		for (DirectoryInfo directoryInfo = new DirectoryInfo(name); directoryInfo != null; directoryInfo = directoryInfo.Parent)
		{
			try
			{
				if ((File.GetAttributes(directoryInfo.FullName) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != FileAttributes.Directory)
				{
					return false;
				}
			}
			catch (FileNotFoundException)
			{
			}
			catch (DirectoryNotFoundException)
			{
			}
		}
		return true;
	}

	private bool OpenDirectory(bool create)
	{
		if (!PlainDirectory(_directory))
		{
			return false;
		}
		if (create && !Directory.Exists(_directory))
		{
			Directory.CreateDirectory(_directory);
		}
		if (Directory.Exists(_directory))
		{
			return PlainDirectory(_directory);
		}
		return false;
	}

	private static bool PlainFile(string name)
	{
		try
		{
			return (File.GetAttributes(name) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) == 0;
		}
		catch (FileNotFoundException)
		{
			return false;
		}
		catch (DirectoryNotFoundException)
		{
			return false;
		}
	}

	private string Stem(Guid id)
	{
		return Path.Combine(_directory, id.ToString("N"));
	}

	private static byte[] Load(string name, int limit)
	{
		if (!PlainFile(name))
		{
			return Array.Empty<byte>();
		}
		using FileStream fileStream = new FileStream(name, FileMode.Open, FileAccess.Read, FileShare.Read);
		if (fileStream.Length <= 0 || fileStream.Length > limit)
		{
			return Array.Empty<byte>();
		}
		byte[] array = new byte[(int)fileStream.Length];
		fileStream.ReadExactly(array);
		return array;
	}

	private static bool WriteOnce(string name, byte[] data)
	{
		string text = name + "." + Guid.NewGuid().ToString("N") + ".tmp";
		try
		{
			if (!PlainDirectory(Path.GetDirectoryName(name)))
			{
				return false;
			}
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				fileStream.Write(data);
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, name, overwrite: false);
			return true;
		}
		catch (Exception ex) when (IsFileError(ex))
		{
			return false;
		}
		finally
		{
			try
			{
				if (PlainFile(text))
				{
					File.Delete(text);
				}
			}
			catch (Exception ex2) when (IsFileError(ex2))
			{
			}
		}
	}

	private Manifest? LoadManifest(string name, Guid id)
	{
		byte[] array = Load(name, 16384);
		if (array.Length == 0)
		{
			return null;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(array, new JsonDocumentOptions
			{
				MaxDepth = 3
			});
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(new string[4] { "id", "destination", "arrivedUtc", "story" }, StringComparer.Ordinal);
			foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
			{
				if (!hashSet.Remove(item.Name))
				{
					return null;
				}
			}
			if (hashSet.Count != 0 || jsonDocument.RootElement.GetProperty("id").ValueKind != JsonValueKind.String || jsonDocument.RootElement.GetProperty("id").GetString() != id.ToString("D"))
			{
				return null;
			}
			Manifest manifest = jsonDocument.RootElement.Deserialize<Manifest>();
			return ((object)manifest != null && Valid(manifest)) ? manifest : null;
		}
		catch (JsonException)
		{
			return null;
		}
	}

	private static bool IsPngFile(string path)
	{
		if (!PlainFile(path))
		{
			return false;
		}
		using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		if (fileStream.Length < 45 || fileStream.Length > 12582912)
		{
			return false;
		}
		Span<byte> span = stackalloc byte[45];
		fileStream.ReadExactly(span);
		return ReplyImageEnvelope.ValidPng(span);
	}

	internal bool Save(Guid id, string destination, DateTimeOffset arrivedUtc, string story, byte[] photo)
	{
		Manifest manifest = new Manifest(id, destination, arrivedUtc.ToUniversalTime(), story);
		if (!Valid(manifest) || !ReplyImageEnvelope.ValidPng(photo))
		{
			return false;
		}
		try
		{
			if (!OpenDirectory(create: true))
			{
				return false;
			}
			string text = Stem(id);
			if (PlainFile(text + ".deleted"))
			{
				return true;
			}
			Manifest manifest2 = LoadManifest(text + ".json", id);
			if ((object)manifest2 != null)
			{
				return manifest2 == manifest && IsPngFile(text + ".png");
			}
			byte[] array = JsonSerializer.SerializeToUtf8Bytes(manifest);
			if (array.Length > 16384)
			{
				return false;
			}
			string name = text + ".png";
			if (PlainFile(name))
			{
				if (!((ReadOnlySpan<byte>)Load(name, 12582912).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)photo))
				{
					return false;
				}
			}
			else if (!WriteOnce(name, photo) && !((ReadOnlySpan<byte>)Load(name, 12582912).AsSpan()).SequenceEqual((ReadOnlySpan<byte>)photo))
			{
				return false;
			}
			return WriteOnce(text + ".json", array) || LoadManifest(text + ".json", id) == manifest;
		}
		catch (Exception ex) when (IsFileError(ex))
		{
			return false;
		}
	}

	internal bool Knows(Guid id)
	{
		if (id == Guid.Empty)
		{
			return false;
		}
		try
		{
			if (!OpenDirectory(create: false))
			{
				return false;
			}
			string text = Stem(id);
			return PlainFile(text + ".deleted") || (object)LoadManifest(text + ".json", id) != null;
		}
		catch (Exception ex) when (IsFileError(ex))
		{
			return false;
		}
	}

	internal TravelAlbumEntry[] ReadAll()
	{
		List<TravelAlbumEntry> list = new List<TravelAlbumEntry>();
		try
		{
			if (!OpenDirectory(create: false))
			{
				return Array.Empty<TravelAlbumEntry>();
			}
			foreach (string item in Directory.EnumerateFiles(_directory, "*.json", SearchOption.TopDirectoryOnly))
			{
				try
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item);
					if (!Guid.TryParseExact(fileNameWithoutExtension, "N", out var result) || fileNameWithoutExtension != result.ToString("N") || result == Guid.Empty)
					{
						continue;
					}
					string text = Stem(result);
					string text2 = text + ".png";
					if (!PlainFile(text + ".deleted") && IsPngFile(text2))
					{
						Manifest manifest = LoadManifest(item, result);
						if ((object)manifest != null)
						{
							list.Add(new TravelAlbumEntry(manifest.Id, manifest.Destination, manifest.ArrivedUtc, manifest.Story, text2));
						}
					}
				}
				catch (Exception ex) when (IsFileError(ex))
				{
				}
			}
		}
		catch (Exception ex2) when (IsFileError(ex2))
		{
		}
		return (from x in list
			orderby x.ArrivedUtc, x.Id
			select x).ToArray();
	}

	internal byte[] LoadPhoto(TravelAlbumEntry item)
	{
		try
		{
			if (item.Id == Guid.Empty || !OpenDirectory(create: false))
			{
				return Array.Empty<byte>();
			}
			string text = Stem(item.Id);
			string text2 = text + ".png";
			if (!string.Equals(text2, item.PhotoPath, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) || PlainFile(text + ".deleted") || (object)LoadManifest(text + ".json", item.Id) == null)
			{
				return Array.Empty<byte>();
			}
			byte[] array = Load(text2, 12582912);
			return ReplyImageEnvelope.ValidPng(array) ? array : Array.Empty<byte>();
		}
		catch (Exception ex) when (IsFileError(ex))
		{
			return Array.Empty<byte>();
		}
	}

	internal bool Hide(Guid id)
	{
		try
		{
			if (id == Guid.Empty || !OpenDirectory(create: false))
			{
				return false;
			}
			string text = Stem(id);
			if ((object)LoadManifest(text + ".json", id) == null)
			{
				return false;
			}
			return PlainFile(text + ".deleted") || WriteOnce(text + ".deleted", new byte[1] { 1 });
		}
		catch (Exception ex) when (IsFileError(ex))
		{
			return false;
		}
	}
}
