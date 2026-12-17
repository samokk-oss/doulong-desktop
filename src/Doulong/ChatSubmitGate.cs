namespace Doulong;

internal sealed class ChatSubmitGate
{
	private int _version;

	private int _owner;

	internal bool IsBusy => _owner != 0;

	internal int TryStart()
	{
		if (IsBusy)
		{
			return 0;
		}
		if (++_version == 0)
		{
			_version++;
		}
		return _owner = _version;
	}

	internal bool Release(int lease)
	{
		if (lease == 0 || _owner != lease)
		{
			return false;
		}
		_owner = 0;
		return true;
	}
}
