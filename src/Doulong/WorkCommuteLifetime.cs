using System;

namespace Doulong;

internal sealed class WorkCommuteLifetime(Action reachedDesk)
{
	private Action? _callback = reachedDesk ?? throw new ArgumentNullException("reachedDesk");

	internal bool Ended => _callback == null;

	internal Action? Take()
	{
		Action? callback = _callback;
		_callback = null;
		return callback;
	}
}
