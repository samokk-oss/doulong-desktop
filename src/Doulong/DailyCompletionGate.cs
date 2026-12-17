using System;

namespace Doulong;

internal sealed class DailyCompletionGate(string key, Guid id, long due)
{
	private bool closed;

	internal Guid Id => id;

	internal void Cancel()
	{
		closed = true;
	}

	internal bool Take(long tick, out string? marker)
	{
		marker = null;
		if (closed || tick < due)
		{
			return false;
		}
		closed = true;
		marker = DailyCompletionEnvelope.Marker(key, id);
		return marker != null;
	}
}
