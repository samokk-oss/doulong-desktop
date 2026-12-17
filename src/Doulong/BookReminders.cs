using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Doulong;

internal sealed class BookReminders
{
	internal const int Limit = 150;

	private readonly string _path;

	internal List<BookReminder> Rows { get; private set; } = new List<BookReminder>();

	internal bool Ready { get; private set; } = true;

	internal BookReminders(string path)
	{
		_path = path;
		try
		{
			FileInfo fileInfo = new FileInfo(path);
			if (fileInfo.Exists)
			{
				if (fileInfo.Length > 200000 || (fileInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
				{
					throw new IOException();
				}
				List<BookReminder> list = JsonSerializer.Deserialize<List<BookReminder>>(File.ReadAllText(path));
				if (list == null || list.Count > 150 || list.Any((BookReminder x) => (object)x == null || x.Id == Guid.Empty || string.IsNullOrWhiteSpace(x.Text) || x.Text.Length > 180) || list.Select((BookReminder x) => x.Id).Distinct().Count() != list.Count)
				{
					throw new IOException();
				}
				Rows = list;
			}
		}
		catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
		{
			Ready = false;
		}
	}

	internal bool Save(List<BookReminder> rows)
	{
		if (!Ready || rows.Count > 150)
		{
			return false;
		}
		string text = null;
		try
		{
			DirectoryInfo directoryInfo = Directory.CreateDirectory(Path.GetDirectoryName(_path));
			if ((directoryInfo.Attributes & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return false;
			}
			if (File.Exists(_path) && (File.GetAttributes(_path) & FileAttributes.ReparsePoint) != FileAttributes.None)
			{
				return false;
			}
			text = Path.Combine(directoryInfo.FullName, Guid.NewGuid().ToString("N") + ".rem.tmp");
			using (FileStream fileStream = new FileStream(text, FileMode.CreateNew, FileAccess.Write, FileShare.None))
			{
				JsonSerializer.Serialize(fileStream, rows);
				fileStream.Flush(flushToDisk: true);
			}
			File.Move(text, _path, overwrite: true);
			Rows = rows;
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
				try
				{
					File.Delete(text);
				}
				catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
				{
				}
			}
		}
	}

	internal BookReminder[] Due(DateTimeOffset now)
	{
		return (from r in Rows
			where !r.Shown && r.Due <= now
			orderby r.Due
			select r).ToArray();
	}

	internal BookSnoozeResult SnoozeShown(Guid id, DateTimeOffset now)
	{
		if (!Ready)
		{
			return BookSnoozeResult.Failed;
		}
		if ((object)Rows.Find((BookReminder r) => r.Id == id && r.Shown) == null)
		{
			return BookSnoozeResult.Missing;
		}
		Guid fresh = Guid.NewGuid();
		List<BookReminder> rows = Rows.Select((BookReminder r) => (r.Id == id) ? r with
		{
			Id = fresh,
			Due = now.AddMinutes(10.0),
			Shown = false
		} : r).ToList();
		if (!Save(rows))
		{
			return BookSnoozeResult.Failed;
		}
		return BookSnoozeResult.Saved;
	}

	internal static bool TryTime(DateTime date, string time, TimeZoneInfo zone, out DateTimeOffset due)
	{
		due = default(DateTimeOffset);
		if (!TimeSpan.TryParseExact(time.Trim(), new string[2] { "h\\:mm", "hh\\:mm" }, CultureInfo.InvariantCulture, out var result) || result < TimeSpan.Zero || result >= TimeSpan.FromDays(1))
		{
			return false;
		}
		DateTime dateTime = DateTime.SpecifyKind(date.Date + result, DateTimeKind.Unspecified);
		if (zone.IsInvalidTime(dateTime) || zone.IsAmbiguousTime(dateTime))
		{
			return false;
		}
		due = new DateTimeOffset(dateTime, zone.GetUtcOffset(dateTime));
		return true;
	}
}
