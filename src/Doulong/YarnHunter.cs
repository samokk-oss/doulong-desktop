using System;

namespace Doulong;

internal sealed class YarnHunter
{
	internal const double HopSeconds = 0.63;

	private double _cooldown;

	private double _settle;

	private double _landingLift;

	private double _landingVelocity;

	private bool _aimHigh;

	private static readonly double[] PawHeight = new double[6] { 0.24, 0.43, 0.62, 0.71, 0.63, 0.28 };

	internal double Jump { get; private set; } = -1.0;

	internal int Facing { get; private set; } = -1;

	internal bool IsJumping => Jump >= 0.0;

	internal int Frame
	{
		get
		{
			if (!(Jump < 0.0))
			{
				return Math.Clamp((int)(Jump / 0.63 * 6.0), 0, 5);
			}
			return 5;
		}
	}

	internal void ResetJump()
	{
		Jump = -1.0;
		_cooldown = 0.25;
	}

	internal double Offset(int h)
	{
		if (!(Jump < 0.0))
		{
			return 4.0 * Math.Clamp(Jump / 0.63, 0.0, 1.0) * (1.0 - Math.Clamp(Jump / 0.63, 0.0, 1.0)) * Math.Clamp((double)h * 0.7, 49.0, 180.0);
		}
		return 0.0;
	}

	internal double Step(double dt, double px, int w, int h, YarnFlight.Arena a, YarnFlight b, bool chase)
	{
		_cooldown = Math.Max(0.0, _cooldown - dt);
		_settle = Math.Max(0.0, _settle - dt);
		if (IsJumping)
		{
			Jump += dt;
			if (Jump >= 0.63)
			{
				Jump = -1.0;
				_cooldown = 0.49;
				_settle = 0.17;
			}
			return px;
		}
		if (!chase || _settle > 0.0 || _landingLift > 0.0)
		{
			return px;
		}
		double num = px + (double)w * 0.5;
		double num2 = a.Floor - b.Y;
		_aimHigh = (_aimHigh ? (num2 > (double)h * 0.27) : (num2 > (double)h * 0.35));
		bool aimHigh = _aimHigh;
		if (Math.Abs(b.X - num) > (double)w * (aimHigh ? 0.21 : 0.23))
		{
			Facing = ((b.X >= num) ? 1 : (-1));
		}
		double num3 = Math.Clamp(b.X - (double)w * 0.5 - (aimHigh ? 0.0 : ((double)(Facing * w) * 0.29)), a.Left, a.Right - (double)w);
		double value = num3 - px;
		double num4 = Math.Abs(b.X - num);
		bool flag = num3 == a.Left || num3 == a.Right - (double)w;
		if (_cooldown <= 0.0 && aimHigh && (num4 <= (double)w * 0.125 || (flag && Math.Abs(value) < 1.0 && num4 <= a.Radius + (double)w * 0.28)))
		{
			Jump = 0.0;
			return px;
		}
		double num5 = (aimHigh ? ((double)w * 0.125) : Math.Max(2.0, (double)w * 0.048));
		if (Math.Abs(value) <= num5)
		{
			return px;
		}
		double val = (aimHigh ? Math.Max(0.0, Math.Abs(value) - num5 * 0.72) : Math.Abs(value));
		double num6 = (aimHigh ? Math.Clamp(125.0 + Math.Abs(value) * 1.05, 135.0, 375.0) : Math.Clamp(180.0 + (double)w * 0.65, 200.0, 410.0));
		return px + (double)Math.Sign(value) * Math.Min(val, dt * num6);
	}

	internal void CatchAtCurrentHeight(int height)
	{
		_landingLift = Offset(height);
		Jump = -1.0;
		_landingVelocity = 72.0;
		_settle = 0.17;
	}

	internal double AdvanceCaughtLanding(double dt)
	{
		if (_landingLift <= 0.0)
		{
			return 0.0;
		}
		_landingVelocity += Math.Clamp(dt, 0.0, 0.06) * 2200.0;
		_landingLift = Math.Max(0.0, _landingLift - _landingVelocity * dt);
		return _landingLift;
	}

	private double PawY(int height, double floor)
	{
		return floor - Offset(height) - (double)height * (IsJumping ? PawHeight[Frame] : 0.1);
	}

	internal bool Touches(double px, int w, int h, double floor, double x, double y, double radius)
	{
		double num = px + (double)w * 0.5;
		double py = PawY(h, floor);
		if (!IsJumping)
		{
			return TouchesPoint(num + (double)(Facing * w) * 0.29, py, x, y, radius + (double)w * 0.134, radius + (double)h * 0.145);
		}
		double rx = radius + (double)w * 0.115;
		double ry = radius + (double)h * 0.11;
		if (!TouchesPoint(num - (double)w * 0.165, py, x, y, rx, ry))
		{
			return TouchesPoint(num + (double)w * 0.165, py, x, y, rx, ry);
		}
		return true;
	}

	internal bool TouchesPath(double px, int w, int h, double floor, double x0, double y0, double x1, double y1, double radius)
	{
		double num = px + (double)w * 0.5;
		double py = PawY(h, floor);
		if (!IsJumping)
		{
			return TouchesSegment(num + (double)(Facing * w) * 0.29, py, x0, y0, x1, y1, radius + (double)w * 0.134, radius + (double)h * 0.145);
		}
		double rx = radius + (double)w * 0.115;
		double ry = radius + (double)h * 0.11;
		if (!TouchesSegment(num - (double)w * 0.165, py, x0, y0, x1, y1, rx, ry))
		{
			return TouchesSegment(num + (double)w * 0.165, py, x0, y0, x1, y1, rx, ry);
		}
		return true;
	}

	internal static bool TouchesSegment(double px, double py, double x0, double y0, double x1, double y1, double rx, double ry)
	{
		double num = (x0 - px) / rx;
		double num2 = (y0 - py) / ry;
		double num3 = (x1 - x0) / rx;
		double num4 = (y1 - y0) / ry;
		double num5 = num3 * num3 + num4 * num4;
		double num6 = ((num5 > 0.0) ? Math.Clamp((0.0 - (num * num3 + num2 * num4)) / num5, 0.0, 1.0) : 0.0);
		double num7 = num + num3 * num6;
		double num8 = num2 + num4 * num6;
		return num7 * num7 + num8 * num8 <= 1.0;
	}

	internal static bool TouchesPoint(double px, double py, double bx, double by, double rx, double ry)
	{
		double num = (bx - px) / rx;
		double num2 = (by - py) / ry;
		return num * num + num2 * num2 <= 1.0;
	}
}
