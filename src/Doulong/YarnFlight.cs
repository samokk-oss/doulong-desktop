using System;

namespace Doulong;

internal sealed class YarnFlight
{
	internal enum Phase
	{
		Follow,
		Pending,
		Held,
		Free,
		Caught
	}

	internal readonly record struct Arena(double Left, double Top, double Right, double Floor, double Radius)
	{
		internal double FitX(double x)
		{
			return Math.Clamp(x, Left + Radius, Right - Radius);
		}

		internal double FitY(double y)
		{
			return Math.Clamp(y, Top + Radius, Floor - Radius);
		}
	}

	private readonly (long Time, double X, double Y)[] _samples = new(long, double, double)[16];

	private long _pressed;

	private long _lastSample;

	private double _downX;

	private double _downY;

	private double _grabX;

	private double _grabY;

	private int _samplesWritten;

	private double _grace;

	internal Phase State { get; private set; }

	internal double X { get; private set; }

	internal double Y { get; private set; }

	internal double DX { get; private set; }

	internal double DY { get; private set; }

	internal double Angle { get; private set; }

	internal int Facing { get; private set; } = -1;

	internal double PlayTime { get; private set; }

	internal bool CanCatch
	{
		get
		{
			if ((uint)(State - 2) <= 1u)
			{
				return _grace <= 0.0;
			}
			return false;
		}
	}

	internal YarnFlight(double x, double y, Arena a)
	{
		X = a.FitX(x);
		Y = a.FitY(y);
	}

	internal static YarnFlight RestoreLoose(double x, double y, Arena arena)
	{
		return new YarnFlight(x, y, arena)
		{
			State = Phase.Free,
			_grace = 0.45
		};
	}

	internal void Follow(double x, double y, Arena a)
	{
		if (State == Phase.Follow)
		{
			X = a.FitX(x);
			Y = a.FitY(y);
		}
	}

	internal bool Press(long now, double x, double y)
	{
		double num;
		double dX;
		if (State == Phase.Follow)
		{
			State = Phase.Free;
			num = (DY = 0.0);
			dX = num;
			DX = dX;
			_grace = 0.24;
			return true;
		}
		if (State != Phase.Free)
		{
			return false;
		}
		_pressed = now;
		_lastSample = long.MinValue;
		_downX = x;
		_downY = y;
		_grabX = X - x;
		_grabY = Y - y;
		_samplesWritten = 0;
		num = (DY = 0.0);
		dX = num;
		DX = dX;
		State = Phase.Pending;
		Sample(now, x, y);
		return true;
	}

	internal bool BeginHeld(long now, double x, double y, Arena a)
	{
		if (State != Phase.Follow)
		{
			return false;
		}
		_pressed = now;
		_lastSample = long.MinValue;
		_downX = x;
		_downY = y;
		_grabX = (_grabY = 0.0);
		_samplesWritten = 0;
		_grace = 0.9;
		double dX = (DY = 0.0);
		DX = dX;
		X = a.FitX(x);
		Y = a.FitY(y);
		State = Phase.Held;
		Sample(now, x, y);
		return true;
	}

	internal void Track(long now, double x, double y, Arena a, double u)
	{
		if (State == Phase.Pending && (now - _pressed >= 155 || Math.Sqrt((x - _downX) * (x - _downX) + (y - _downY) * (y - _downY)) >= Math.Max(4.0, 5.0 * u)))
		{
			State = Phase.Held;
		}
		if ((uint)(State - 1) <= 1u)
		{
			Sample(now, x, y);
			if (State == Phase.Held)
			{
				X = a.FitX(x + _grabX);
				Y = a.FitY(y + _grabY);
			}
		}
	}

	private void Sample(long now, double x, double y)
	{
		if (_samplesWritten <= 0 || now > _lastSample + 6)
		{
			_samples[_samplesWritten % _samples.Length] = (Time: now, X: x, Y: y);
			_samplesWritten++;
			_lastSample = now;
		}
	}

	internal bool Release(long now, double x, double y, Arena a, double u, int tapDirection = 1)
	{
		if ((uint)(State - 1) > 1u)
		{
			return false;
		}
		Track(now, x, y, a, u);
		double num = 0.0;
		double num2 = 0.0;
		bool flag = State == Phase.Pending;
		if (flag)
		{
			num2 = -338.0 * u;
			int num3 = ((Math.Abs(x - X) > 3.0 * u) ? ((x < X) ? 1 : (-1)) : ((tapDirection >= 0) ? 1 : (-1)));
			if ((num3 < 0 && X < a.Left + a.Radius + 22.0 * u) || (num3 > 0 && X > a.Right - a.Radius - 22.0 * u))
			{
				num3 = -num3;
			}
			num = (double)(num3 * 148) * u;
		}
		else
		{
			for (int num4 = Math.Min(_samplesWritten, _samples.Length); num4 > 0; num4--)
			{
				(long, double, double) tuple = _samples[(_samplesWritten - num4) % _samples.Length];
				long num5 = now - tuple.Item1;
				if (num5 >= 24 && num5 <= 122)
				{
					num = (x - tuple.Item2) / ((double)num5 / 1000.0);
					num2 = (y - tuple.Item3) / ((double)num5 / 1000.0);
					break;
				}
			}
			double num6 = Math.Sqrt(num * num + num2 * num2);
			double num7 = 1450.0 * u;
			if (num6 > num7)
			{
				num *= num7 / num6;
				num2 *= num7 / num6;
			}
		}
		State = Phase.Free;
		DX = num;
		DY = num2;
		_grace = (flag ? 0.15 : 0.045);
		return flag;
	}

	internal void Step(double dt, Arena a, double u)
	{
		dt = Math.Clamp(dt, 0.0, 0.06);
		_grace = Math.Max(0.0, _grace - dt);
		if (State != Phase.Free)
		{
			return;
		}
		while (dt > 1E-07)
		{
			double num = Math.Min(dt, 0.008);
			dt -= num;
			double x = X;
			bool flag = Y >= a.Floor - a.Radius - 0.4 && DY >= 0.0 && DY < 36.0 * u;
			if (flag)
			{
				Y = a.Floor - a.Radius;
				DY = 0.0;
				DX = (double)Math.Sign(DX) * Math.Max(0.0, Math.Abs(DX) - (128.0 * u + 1.08 * Math.Abs(DX)) * num);
			}
			else
			{
				DY = Math.Min(DY + 1020.0 * u * num, 1550.0 * u);
				DX *= Math.Exp(-0.36 * num);
			}
			double num2 = X + DX * num;
			double num3 = Y + DY * num;
			X = a.FitX(num2);
			Y = a.FitY(num3);
			if (X != num2)
			{
				DX = (0.0 - DX) * 0.68;
			}
			if (Y != num3)
			{
				DY = ((!(DY > 0.0)) ? ((0.0 - DY) * 0.54) : ((DY > 92.0 * u) ? ((0.0 - DY) * 0.52) : 0.0));
			}
			if (Math.Abs(DX) < 7.0 * u && flag)
			{
				DX = 0.0;
			}
			Angle = (Angle + (X - x) / a.Radius * 180.0 / Math.PI) % 360.0;
		}
	}

	internal bool Catch(int facing)
	{
		if (!CanCatch)
		{
			return false;
		}
		State = Phase.Caught;
		Facing = facing;
		double num = (DY = 0.0);
		double dX = num;
		DX = dX;
		PlayTime = 0.0;
		return true;
	}

	internal static bool ShowMouthDuringCatch(double playTime)
	{
		return playTime >= 1.87;
	}

	internal bool Play(double dt)
	{
		PlayTime += dt;
		return PlayTime >= 2.35;
	}
}
