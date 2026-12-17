namespace Doulong;

internal sealed record FarmCrop(string Key, string Name, int Seed, int Yield, int Seconds, string Glyph)
{
	internal string ProductName
	{
		get
		{
			string key = Key;
			if (!(key == "sunflower"))
			{
				if (key == "corn")
				{
					return "玉米穗";
				}
				return Name;
			}
			return "瓜子";
		}
	}
}
