using System;

namespace Doulong;

internal sealed class DoulongCareClock
{
	private long _hunger;

	private long _bored;

	private long _awake;

	private long _asleep;

	internal DoulongCareSave State { get; set; }

	internal DoulongCareClock(DoulongCareSave initial)
	{
		State = initial;
	}

	private static int Steps(ref long ticks, long dt, long period)
	{
		ticks += dt;
		int result = (int)(ticks / period);
		ticks %= period;
		return result;
	}

	internal void Advance(long milliseconds, bool sleeping)
	{
		long num = Math.Clamp(milliseconds, 0L, 5000L);
		if (num != 0L)
		{
			if (sleeping)
			{
				State = State.Change(0, 0, Steps(ref _asleep, num, 3000L));
			}
			else
			{
				State = State.Change(-Steps(ref _hunger, num, 90000L), -Steps(ref _bored, num, 150000L), -Steps(ref _awake, num, 120000L));
			}
		}
	}
}
