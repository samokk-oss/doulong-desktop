using System;

namespace Doulong;

internal static class TaskbarLane
{
	internal static bool PointerEntered(WorkArea screen, int x, int y)
	{
		if (x >= screen.Left + 6 && x < screen.Right - 6 && y >= screen.Top + 6)
		{
			return y < screen.Bottom - 6;
		}
		return false;
	}

	internal static bool AreSideNeighbors(WorkArea a, WorkArea b, int direction)
	{
		int num = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
		int value = ((direction < 0) ? (a.Left - b.Right) : (b.Left - a.Right));
		if (num >= 64)
		{
			return Math.Abs(value) <= 2;
		}
		return false;
	}

	internal static bool AutoSwitchDue(int outingsRemaining, int availableScreens)
	{
		if (outingsRemaining <= 0)
		{
			return availableScreens >= 2;
		}
		return false;
	}

	internal static bool CanBridge(WorkArea source, WorkArea destination, int sourceLane, int destinationLane, int direction)
	{
		if (sourceLane == destinationLane)
		{
			if (direction >= 0)
			{
				return source.Right == destination.Left;
			}
			return source.Left == destination.Right;
		}
		return false;
	}

	internal static int TransferEdgeX(WorkArea work, int width, int direction, bool entering)
	{
		if (direction > 0 != entering)
		{
			return Math.Max(work.Left, work.Right - width);
		}
		return work.Left;
	}

	internal static int DragX(WorkArea work, int mouseX, int offsetX, int width)
	{
		return Math.Clamp(mouseX - offsetX, work.Left, Math.Max(work.Left, work.Right - width));
	}

	internal static double FootShift(int frameHeight, int alphaBottom, double displayHeight)
	{
		return (double)Math.Max(0, frameHeight - alphaBottom) * displayHeight / (double)Math.Max(1, frameHeight);
	}

	internal static int? Top(WorkArea screen, WorkArea work, WorkArea? taskbar, int width, int height)
	{
		if (!RoamGeometry.CanFit(work, width, height))
		{
			return null;
		}
		int num = work.Bottom;
		if (taskbar.HasValue)
		{
			WorkArea valueOrDefault = taskbar.GetValueOrDefault();
			if (valueOrDefault.Right - valueOrDefault.Left > valueOrDefault.Bottom - valueOrDefault.Top && Math.Min(valueOrDefault.Right, screen.Right) - Math.Max(valueOrDefault.Left, screen.Left) >= (screen.Right - screen.Left) / 2 && valueOrDefault.Bottom >= screen.Bottom - 2 && valueOrDefault.Top > screen.Top && screen.Bottom - valueOrDefault.Top >= 8 && screen.Bottom - valueOrDefault.Top <= (screen.Bottom - screen.Top) / 3)
			{
				num = Math.Min(num, valueOrDefault.Top);
			}
		}
		if (num - height < work.Top)
		{
			return null;
		}
		return num - height;
	}
}
