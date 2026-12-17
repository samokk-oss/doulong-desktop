namespace Doulong;

internal sealed record DoulongBowlServing(int Food)
{
	internal bool Valid
	{
		get
		{
			int food = Food;
			if (food >= 0)
			{
				return food < 3;
			}
			return false;
		}
	}
}
