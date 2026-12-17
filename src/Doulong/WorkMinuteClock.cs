using System;

namespace Doulong;

internal sealed class WorkMinuteClock
{
	private long _activeSince = -1L;

	private long _settled;

	internal void Focus(long tick, bool active)
	{
		if (active)
		{
			if (_activeSince < 0)
			{
				_activeSince = tick;
			}
		}
		else if (_activeSince >= 0)
		{
			_settled += Math.Max(0L, tick - _activeSince);
			_activeSince = -1L;
		}
	}

	internal long At(long tick)
	{
		return _settled + ((_activeSince < 0) ? 0 : Math.Max(0L, tick - _activeSince));
	}
}
