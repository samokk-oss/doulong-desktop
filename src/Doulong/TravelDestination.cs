namespace Doulong;

internal sealed record TravelDestination(string Key, string Name, TravelDistance Distance, int Minutes, string Card, string Keepsake, string[] Lines, bool Rare = false);
