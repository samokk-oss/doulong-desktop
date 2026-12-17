using System;

namespace Doulong;

internal sealed class YarnInvitationGate
{
	internal const int LowMood = 30;

	internal const int HoldMs = 575;

	internal const int RevealMs = 840;

	internal const int IgnoreCooldownMs = 75000;

	internal const int AcceptedCooldownMs = 110000;

	internal const int InterruptedCooldownMs = 30000;

	private long? _startedAt;

	private long? _pressAt;

	private long _eligibleAt;

	internal bool Active => _startedAt.HasValue;

	internal bool Pressed => _pressAt.HasValue;

	internal long Age(long now)
	{
		long? startedAt = _startedAt;
		if (startedAt.HasValue)
		{
			long valueOrDefault = startedAt.GetValueOrDefault();
			return Math.Max(0L, now - valueOrDefault);
		}
		return 0L;
	}

	internal bool CanStart(long now, int mood, bool blocked)
	{
		if (!Active && now >= _eligibleAt && mood < 30)
		{
			return !blocked;
		}
		return false;
	}

	internal void Start(long now)
	{
		_startedAt = now;
		_pressAt = null;
	}

	internal bool TargetReady(long now)
	{
		if (Active)
		{
			return Age(now) >= 840;
		}
		return false;
	}

	internal bool Press(long now, bool target)
	{
		if (!target || !TargetReady(now) || Pressed)
		{
			return false;
		}
		_pressAt = now;
		return true;
	}

	internal void Release()
	{
		_pressAt = null;
	}

	internal double Progress(long now)
	{
		long? pressAt = _pressAt;
		if (pressAt.HasValue)
		{
			long valueOrDefault = pressAt.GetValueOrDefault();
			return Math.Clamp((double)(now - valueOrDefault) / 575.0, 0.0, 1.0);
		}
		return 0.0;
	}

	internal bool Poll(long now, bool target, bool mouseDown)
	{
		if (!Pressed)
		{
			return false;
		}
		if (!TargetReady(now) || !mouseDown)
		{
			Release();
			return false;
		}
		if (Progress(now) < 1.0)
		{
			return false;
		}
		Finish(now, 110000);
		return true;
	}

	internal void Finish(long now, int cooldown)
	{
		_startedAt = (_pressAt = null);
		_eligibleAt = now + cooldown;
	}

	internal static int FollowX(int x, int width, int pointer, int left, int right, double elapsed, bool moving)
	{
		if (width < 1 || right - left < width || elapsed <= 0.0)
		{
			return x;
		}
		double value = (double)pointer - ((double)x + (double)width * 0.5);
		double num = Math.Max(32.0, (double)width * 0.64);
		if (Math.Abs(value) <= num + (moving ? 2.0 : Math.Max(9.0, (double)width * 0.08)))
		{
			return x;
		}
		int goal = Math.Clamp((int)Math.Round((double)pointer - (double)width * 0.5 - (double)Math.Sign(value) * num), left, right - width);
		return StepToward(x, goal, width, elapsed);
	}

	internal static int StepToward(int x, int goal, int width, double elapsed)
	{
		if (elapsed <= 0.0)
		{
			return x;
		}
		int num = Math.Max(1, (int)Math.Round(Math.Clamp(118.0 + (double)width * 0.35, 140.0, 262.0) * Math.Min(elapsed, 0.065)));
		return x + Math.Clamp(goal - x, -num, num);
	}

	internal static bool InsideTarget(double x, double y, double cx, double cy, double radiusX, double radiusY)
	{
		if (!(radiusX > 0.0) || !(radiusY > 0.0))
		{
			return false;
		}
		double num = (x - cx) / radiusX;
		double num2 = (y - cy) / radiusY;
		return num * num + num2 * num2 <= 1.0;
	}
}
