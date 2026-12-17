namespace Doulong;

internal sealed record FeederSave(int Food, int Stock, bool Placed, string? Screen, double Ratio)
{
	internal bool Valid
	{
		get
		{
			if (new DoulongBowlServing(Food).Valid)
			{
				int stock = Stock;
				if (stock >= 0 && stock <= 12)
				{
					if (Screen != null)
					{
						stock = Screen.Length;
						if (stock <= 0 || stock > 128)
						{
							goto IL_008c;
						}
					}
					if (double.IsFinite(Ratio))
					{
						double ratio = Ratio;
						if (ratio >= 0.0)
						{
							return ratio <= 1.0;
						}
						return false;
					}
				}
			}
			goto IL_008c;
			IL_008c:
			return false;
		}
	}

	internal const int Capacity = 12;

	internal static readonly FeederSave Empty = new FeederSave(0, 0, Placed: false, null, 0.28);
}
