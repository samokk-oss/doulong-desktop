using System;
using System.Windows;

namespace Doulong;

internal sealed class WorkMouseMotion
{
	private Point? _last;

	internal double X { get; private set; }

	internal double Y { get; private set; }

	internal void Track(Point p)
	{
		Point? last = _last;
		if (last.HasValue)
		{
			Point valueOrDefault = last.GetValueOrDefault();
			X = Math.Clamp(X + (p.X - valueOrDefault.X) * 0.34, -34.0, 34.0);
			Y = Math.Clamp(Y + (p.Y - valueOrDefault.Y) * 0.34, -19.0, 19.0);
		}
		_last = p;
	}

	internal void ForgetPoint()
	{
		_last = null;
	}

	internal void Reset()
	{
		_last = null;
		double x = (Y = 0.0);
		X = x;
	}
}
