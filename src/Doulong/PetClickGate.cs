using System;

namespace Doulong;

internal sealed class PetClickGate
{
	private long _patAt;

	private int _startX;

	private int _startY;

	private int _patX;

	private int _patY;

	private bool _pending;

	internal bool IsPressed { get; private set; }

	internal int StartX => _startX;

	internal bool Press(long now, int x, int y, int doubleMs, int doubleWidth, int doubleHeight)
	{
		if (_pending && now <= _patAt && Math.Abs(x - _patX) <= Math.Max(2, doubleWidth / 2) && Math.Abs(y - _patY) <= Math.Max(2, doubleHeight / 2))
		{
			Clear();
			return true;
		}
		Clear();
		IsPressed = true;
		_startX = x;
		_startY = y;
		_patAt = now + Math.Max(100, doubleMs);
		return false;
	}

	internal bool DragStarted(int x, int y, int width, int height)
	{
		if (!IsPressed || (Math.Abs(x - _startX) < Math.Max(2, width) && Math.Abs(y - _startY) < Math.Max(2, height)))
		{
			return false;
		}
		Clear();
		return true;
	}

	internal bool Release(int x, int y, int dragWidth, int dragHeight)
	{
		if (!IsPressed)
		{
			return false;
		}
		IsPressed = false;
		if (Math.Abs(x - _startX) >= Math.Max(2, dragWidth) || Math.Abs(y - _startY) >= Math.Max(2, dragHeight))
		{
			return false;
		}
		_pending = true;
		_patX = _startX;
		_patY = _startY;
		return true;
	}

	internal bool Pop(long now)
	{
		if (!_pending || IsPressed || now <= _patAt)
		{
			return false;
		}
		_pending = false;
		return true;
	}

	internal void LostPress()
	{
		if (IsPressed)
		{
			Clear();
		}
	}

	internal void Clear()
	{
		IsPressed = false;
		_pending = false;
	}
}
