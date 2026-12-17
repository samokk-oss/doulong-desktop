using System;

namespace Doulong;

internal sealed record DoulongCareSave(int Fullness, int Mood, int Energy)
{
	internal static DoulongCareSave Fresh => new DoulongCareSave(88, 84, 92);

	internal bool Valid
	{
		get
		{
			int fullness = Fullness;
			if (fullness >= 0 && fullness <= 100)
			{
				fullness = Mood;
				if (fullness >= 0 && fullness <= 100)
				{
					fullness = Energy;
					if (fullness >= 0)
					{
						return fullness <= 100;
					}
					return false;
				}
			}
			return false;
		}
	}

	internal bool CanVisit
	{
		get
		{
			if (Fullness >= 30 && Mood >= 30)
			{
				return Energy >= 25;
			}
			return false;
		}
	}

	internal DoulongCareSave Change(int fullness = 0, int mood = 0, int energy = 0)
	{
		return new DoulongCareSave(Math.Clamp(Fullness + fullness, 0, 100), Math.Clamp(Mood + mood, 0, 100), Math.Clamp(Energy + energy, 0, 100));
	}
}
