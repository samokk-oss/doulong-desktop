using System.Collections.Generic;

namespace Doulong;

internal sealed class PendingThoughts
{
	private readonly HashSet<int> _inFlight = new HashSet<int>();

	private int _version;

	internal bool Any => _inFlight.Count != 0;

	internal int Start()
	{
		do
		{
			if (++_version == 0)
			{
				_version++;
			}
		}
		while (!_inFlight.Add(_version));
		return _version;
	}

	internal bool FinishAndWasLast(int request)
	{
		if (_inFlight.Remove(request))
		{
			return _inFlight.Count == 0;
		}
		return false;
	}
}
