using System;

namespace Doulong;

internal sealed class YarnMotion
{
	internal enum Phase
	{
		Chase,
		Play,
		Finished
	}

	private double _air;

	private double _catchGrace = 0.33;

	private double _kickCooldown;

	internal Phase State { get; private set; }

	internal double X { get; private set; }

	internal double Velocity { get; private set; }

	internal double Angle { get; private set; }

	internal double Lift { get; private set; }

	internal double PlayTime { get; private set; }

	internal int Facing { get; private set; }

	internal YarnMotion(double x, int direction, double unit)
	{
		X = x;
		Facing = direction;
		Velocity = (double)(direction * 198) * unit;
		_air = 0.31;
	}

	internal bool Kick(double petCenter, double unit)
	{
		if (State != Phase.Chase || _kickCooldown > 0.0)
		{
			return false;
		}
		int num = ((Math.Abs(X - petCenter) < 1.0) ? Facing : Math.Sign(X - petCenter));
		Velocity = (double)(num * 430) * unit;
		_air = 0.48;
		_catchGrace = 0.37;
		_kickCooldown = 0.13;
		return true;
	}

	internal double Step(double dt, double petX, int petWidth, double trackLeft, double trackRight, double unit)
	{
		dt = Math.Clamp(dt, 0.0, 0.075);
		if (State == Phase.Play)
		{
			PlayTime += dt;
			if (PlayTime >= 2.35)
			{
				State = Phase.Finished;
			}
			return petX;
		}
		if (State != Phase.Chase)
		{
			return petX;
		}
		_catchGrace = Math.Max(0.0, _catchGrace - dt);
		_kickCooldown = Math.Max(0.0, _kickCooldown - dt);
		double num = 14.0 * unit;
		double num2 = trackLeft + num;
		double num3 = trackRight - num;
		double x = X;
		double num4 = X + Velocity * dt;
		if (num4 > num3 || num4 < num2)
		{
			if (num4 > num3)
			{
				num4 = num3 - (num4 - num3);
				Velocity = (0.0 - Math.Abs(Velocity)) * 0.49;
			}
			else
			{
				num4 = num2 + (num2 - num4);
				Velocity = Math.Abs(Velocity) * 0.49;
			}
			if (Math.Abs(Velocity) > 40.0 * unit)
			{
				_air = Math.Max(_air, 0.25);
			}
		}
		X = Math.Clamp(num4, num2, num3);
		Angle = (Angle + (X - x) / Math.Max(5.0, 11.0 * unit) * 180.0 / Math.PI) % 360.0;
		Velocity *= Math.Exp(-1.52 * dt);
		if (Math.Abs(Velocity) < 6.0 * unit)
		{
			Velocity = 0.0;
		}
		_air = Math.Max(0.0, _air - dt);
		Lift = unit * 24.0 * Math.Sin(Math.PI * Math.Min(1.0, _air / 0.48)) * Math.Min(1.0, _air / 0.3);
		double num5 = petX + (double)petWidth * 0.5;
		if (Math.Abs(X - num5) > (double)petWidth * 0.28)
		{
			Facing = ((!(X < num5)) ? 1 : (-1));
		}
		double num6 = (double)petWidth * 0.35;
		double num7 = Math.Clamp(X - (double)Facing * num6 - (double)petWidth * 0.5, trackLeft, trackRight - (double)petWidth);
		double value = num7 - petX;
		double num8 = Math.Min(Math.Abs(value), dt * Math.Clamp(193.0 * unit + Math.Abs(value) * 0.28, 157.0, 388.0));
		double num9 = petX + (double)Math.Sign(value) * num8;
		double num10 = num9 + (double)petWidth * 0.5 + (double)Facing * num6;
		bool flag = num7 == trackLeft || num7 == trackRight - (double)petWidth;
		if (_catchGrace <= 0.0 && Math.Abs(value) <= Math.Max(3.0, num8 + 2.0) && (Math.Abs(num10 - X) <= num + 4.0 * unit || (flag && X >= num9 && X <= num9 + (double)petWidth)) && (Math.Abs(Velocity) < 75.0 * unit || (Math.Abs(num10 - X) < num * 0.55 && Lift < 4.0 * unit)))
		{
			State = Phase.Play;
			PlayTime = 0.0;
			Velocity = 0.0;
			Lift = 0.0;
		}
		return num9;
	}
}
