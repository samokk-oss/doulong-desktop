using System;
using System.Collections.Generic;

namespace Doulong;

internal sealed class MouseShake
{
	private readonly record struct Sample(long Time, double X, double Y);

	internal const int CooldownMs = 6500;

	private const int WindowMs = 1100;

	private readonly List<Sample> _trail = new List<Sample>(40);

	private long _armedAt;

	internal void Clear()
	{
		_trail.Clear();
	}

	internal bool Observe(long now, double x, double y, double radius)
	{
		if (now < _armedAt || !double.IsFinite(x) || !double.IsFinite(y) || x * x + y * y > radius * radius)
		{
			Clear();
			return false;
		}
		if (_trail.Count > 0)
		{
			long num = now;
			List<Sample> trail = _trail;
			if (num <= trail[trail.Count - 1].Time)
			{
				return false;
			}
		}
		_trail.Add(new Sample(now, x, y));
		_trail.RemoveAll((Sample sample) => now - sample.Time > 1100);
		if (_trail.Count < 9 || now - _trail[0].Time < 240)
		{
			return false;
		}
		if (!QuickCircle() && !QuickShake())
		{
			return false;
		}
		_armedAt = now + 6500;
		Clear();
		return true;
	}

	private bool QuickCircle()
	{
		double num = 0.0;
		double num2 = 0.0;
		double num3 = 0.0;
		int num4 = 0;
		bool flag = false;
		foreach (Sample item in _trail)
		{
			if (item.X * item.X + item.Y * item.Y < 625.0)
			{
				flag = false;
				continue;
			}
			double num5 = Math.Atan2(item.Y, item.X) * 180.0 / Math.PI;
			if (flag)
			{
				double num6 = (num5 - num3 + 540.0) % 360.0 - 180.0;
				if (Math.Abs(num6) <= 95.0)
				{
					num += num6;
					num2 += Math.Abs(num6);
					if (Math.Abs(num6) >= 6.0)
					{
						num4++;
					}
				}
			}
			num3 = num5;
			flag = true;
		}
		if (num4 >= 9 && Math.Abs(num) >= 312.0)
		{
			return Math.Abs(num) >= 0.86 * num2;
		}
		return false;
	}

	private bool QuickShake()
	{
		double num = _trail[0].X;
		double num2 = num;
		double num3 = 0.0;
		int num4 = 0;
		int num5 = 0;
		foreach (Sample item in _trail)
		{
			if (num4 == 0)
			{
				if (!(Math.Abs(item.X - num) < 22.0))
				{
					num4 = Math.Sign(item.X - num);
					num2 = item.X;
				}
				continue;
			}
			if ((item.X - num2) * (double)num4 > 0.0)
			{
				num2 = item.X;
			}
			if (!((num2 - item.X) * (double)num4 < 22.0))
			{
				double num6 = Math.Abs(num2 - num);
				if (num6 >= 44.0)
				{
					num5++;
					num3 += num6;
				}
				num = num2;
				num2 = item.X;
				num4 = -num4;
			}
		}
		if (num5 >= 4)
		{
			return num3 >= 215.0;
		}
		return false;
	}
}
