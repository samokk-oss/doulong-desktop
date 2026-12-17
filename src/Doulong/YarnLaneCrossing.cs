using System;

namespace Doulong;

internal readonly record struct YarnLaneCrossing(double FromX, double ToX, int FromTop, int ToTop, int Direction)
{
	internal static YarnLaneCrossing? Between(WorkArea fromScreen, WorkArea nextScreen, WorkArea fromWork, WorkArea nextWork, int fromTop, int nextTop, int width, int height)
	{
		int num = ((nextScreen.Left > fromScreen.Left) ? 1 : (-1));
		if (!TaskbarLane.AreSideNeighbors(fromScreen, nextScreen, num))
		{
			return null;
		}
		int num2 = Math.Min(fromScreen.Bottom, nextScreen.Bottom) - Math.Max(fromScreen.Top, nextScreen.Top);
		int value = ((num > 0) ? (nextWork.Left - fromWork.Right) : (fromWork.Left - nextWork.Right));
		if ((double)num2 < (double)height * 0.66 || Math.Abs(value) > 24 || (double)Math.Abs(fromTop - nextTop) > Math.Max(54.0, (double)height * 0.76))
		{
			return null;
		}
		int num3 = TaskbarLane.TransferEdgeX(fromWork, width, num, entering: false);
		int num4 = TaskbarLane.TransferEdgeX(nextWork, width, num, entering: true);
		if (Math.Sign(num4 - num3) != num)
		{
			return null;
		}
		return new YarnLaneCrossing(num3, num4, fromTop, nextTop, num);
	}

	internal (double X, int Top, bool Arrived) Advance(double x, double dt, int width)
	{
		double num = Math.Clamp(192.0 + (double)width * 0.43, 205.0, 337.0);
		double num2 = x + Math.Clamp(ToX - x, (0.0 - num) * dt, num * dt);
		double num3 = Math.Clamp((num2 - FromX) / (ToX - FromX), 0.0, 1.0);
		double num4 = num3 * num3 * (3.0 - 2.0 * num3);
		return (X: num2, Top: (int)Math.Round((double)FromTop + (double)(ToTop - FromTop) * num4), Arrived: num2 == ToX);
	}
}
