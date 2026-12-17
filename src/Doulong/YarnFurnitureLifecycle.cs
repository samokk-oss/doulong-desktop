using System;
using System.Drawing;

namespace Doulong;

internal static class YarnFurnitureLifecycle
{
	internal static bool ShouldResume(YarnFurnitureMode mode, long now, long retryAfter)
	{
		if (mode == YarnFurnitureMode.Ready)
		{
			return now >= retryAfter;
		}
		return false;
	}

	internal static bool CanLaunch(YarnFurnitureMode mode, long now, long retryAfter, bool explicitPlacement, bool physicalBlocked, bool backgroundBusy)
	{
		if (ShouldResume(mode, now, retryAfter) && !physicalBlocked)
		{
			if (!explicitPlacement)
			{
				return !backgroundBusy;
			}
			return true;
		}
		return false;
	}

	internal static long MouthRevealStart(long now)
	{
		return now - 840;
	}

	internal static (Point? Location, long ReadyAt) KeepLooseBall(YarnFlight? ball, Point? current, long now)
	{
		bool flag;
		if (ball != null)
		{
			YarnFlight.Phase state = ball.State;
			if ((uint)(state - 1) <= 2u)
			{
				flag = true;
				goto IL_001f;
			}
		}
		flag = false;
		goto IL_001f;
		IL_001f:
		return (Location: flag ? new Point?(new Point((int)Math.Round(ball.X), (int)Math.Round(ball.Y))) : current, ReadyAt: now + 250);
	}

	internal static int CheckRecovery()
	{
		YarnFlight.Arena a = new YarnFlight.Arena(0.0, 0.0, 1200.0, 900.0, 20.0);
		YarnFlight yarnFlight = new YarnFlight(840.0, 740.0, a);
		if (!yarnFlight.BeginHeld(100L, 840.0, 740.0, a))
		{
			return 289;
		}
		(Point?, long) tuple = KeepLooseBall(yarnFlight, null, 100L);
		Point? item = tuple.Item1;
		Point point = new Point(840, 740);
		if (!item.HasValue || item.GetValueOrDefault() != point || ShouldResume(YarnFurnitureMode.Ready, 349L, tuple.Item2) || !ShouldResume(YarnFurnitureMode.Ready, 350L, tuple.Item2))
		{
			return 290;
		}
		YarnFurnitureMode[] array = new YarnFurnitureMode[3]
		{
			YarnFurnitureMode.Stored,
			YarnFurnitureMode.Mouth,
			YarnFurnitureMode.Legacy
		};
		for (int i = 0; i < array.Length; i++)
		{
			if (ShouldResume(array[i], 1000L, tuple.Item2))
			{
				return 291;
			}
		}
		if (KeepLooseBall(null, tuple.Item1, 350L).Location != tuple.Item1)
		{
			return 292;
		}
		YarnFlight.Arena arena = new YarnFlight.Arena(-900.0, 0.0, 0.0, 650.0, 20.0);
		YarnFlight yarnFlight2 = YarnFlight.RestoreLoose(tuple.Item1.Value.X, tuple.Item1.Value.Y, arena);
		if (yarnFlight2.State != YarnFlight.Phase.Free || yarnFlight2.X != -20.0 || yarnFlight2.Y != 630.0 || yarnFlight2.CanCatch || yarnFlight2.DX != 0.0 || yarnFlight2.DY != 0.0)
		{
			return 293;
		}
		if (!CanLaunch(YarnFurnitureMode.Ready, 400L, 350L, explicitPlacement: true, physicalBlocked: false, backgroundBusy: true) || CanLaunch(YarnFurnitureMode.Ready, 400L, 350L, explicitPlacement: false, physicalBlocked: false, backgroundBusy: true) || CanLaunch(YarnFurnitureMode.Ready, 400L, 350L, explicitPlacement: true, physicalBlocked: true, backgroundBusy: false) || CanLaunch(YarnFurnitureMode.Ready, 340L, 350L, explicitPlacement: true, physicalBlocked: false, backgroundBusy: false) || CanLaunch(YarnFurnitureMode.Stored, 400L, 350L, explicitPlacement: true, physicalBlocked: false, backgroundBusy: false) || CanLaunch(YarnFurnitureMode.Mouth, 400L, 350L, explicitPlacement: true, physicalBlocked: false, backgroundBusy: false))
		{
			return 295;
		}
		YarnInvitationGate yarnInvitationGate = new YarnInvitationGate();
		yarnInvitationGate.Start(MouthRevealStart(5000L));
		if (!yarnInvitationGate.TargetReady(5000L) || yarnInvitationGate.Pressed || yarnInvitationGate.Age(5000L) != 840)
		{
			return 296;
		}
		for (int j = 0; j < 10; j++)
		{
			yarnFlight2.Step(0.06, arena, 1.0);
		}
		if (!yarnFlight2.Catch(-1) || yarnFlight2.Facing != -1 || yarnFlight2.State != YarnFlight.Phase.Caught)
		{
			return 294;
		}
		return 0;
	}
}
