using System;

namespace Doulong;

internal static class DailyCompletionEnvelope
{
	private const string Prefix = "@doulong/daily/v1:";

	internal static bool Allowed(string? key)
	{
		switch (key)
		{
		case "bubble-bath":
		case "milk-tea":
		case "cartoon":
		case "fireworks":
		case "party":
			return true;
		default:
			return false;
		}
	}

	internal static string? Marker(string key, Guid id)
	{
		if (!Allowed(key) || !(id != Guid.Empty))
		{
			return null;
		}
		return "@doulong/daily/v1:" + key + ":" + id.ToString("N");
	}

	internal static bool Valid(string? marker, Guid id)
	{
		if (id == Guid.Empty || marker == null || marker.Length > "@doulong/daily/v1:".Length + 14 + 1 + 32 || !marker.StartsWith("@doulong/daily/v1:", StringComparison.Ordinal))
		{
			return false;
		}
		int num = marker.IndexOf(':', "@doulong/daily/v1:".Length);
		if (num >= "@doulong/daily/v1:".Length)
		{
			int length = "@doulong/daily/v1:".Length;
			if (Allowed(marker.Substring(length, num - length)))
			{
				return marker.AsSpan(num + 1).SequenceEqual(id.ToString("N").AsSpan());
			}
		}
		return false;
	}

	internal static int Check()
	{
		Guid id = Guid.Parse("690183cb-b6e9-467a-ae65-27d6e433fab8");
		string[] array = new string[5] { "bubble-bath", "milk-tea", "cartoon", "fireworks", "party" };
		for (int i = 0; i < array.Length; i++)
		{
			string text = Marker(array[i], id);
			if (text == null || !Valid(text, id) || Valid(text, Guid.Empty) || Valid(text, Guid.NewGuid()) || Valid(text.ToUpperInvariant(), id) || Valid(text + " ", id))
			{
				return 1;
			}
		}
		if (Marker("party:extra", id) != null || Marker("coffee", id) != null || Marker("party", Guid.Empty) != null)
		{
			return 2;
		}
		DailyCompletionGate dailyCompletionGate = new DailyCompletionGate("party", id, 100L);
		if (dailyCompletionGate.Take(99L, out string marker) || !dailyCompletionGate.Take(100L, out string marker2) || !Valid(marker2, id) || dailyCompletionGate.Take(101L, out marker))
		{
			return 3;
		}
		DailyCompletionGate dailyCompletionGate2 = new DailyCompletionGate("party", id, 100L);
		dailyCompletionGate2.Cancel();
		if (dailyCompletionGate2.Take(300L, out marker))
		{
			return 4;
		}
		return 0;
	}
}
