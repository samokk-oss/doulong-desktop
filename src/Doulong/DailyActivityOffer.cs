namespace Doulong;

internal sealed record DailyActivityOffer(string Key, string Name, int Price, int Fullness, int Mood, int Energy, string ArtFile, string Reaction, int[] Milliseconds)
{
	internal int HoldMs => Key switch
	{
		"bubble-bath" => 10500, 
		"milk-tea" => 9800, 
		"cartoon" => 13200, 
		"fireworks" => 12800, 
		"party" => 14900, 
		_ => 10400, 
	};
}
