namespace Doulong;

internal sealed record CapsuleDrop(string Key, bool Duplicate, int Fragments, string? OutfitShard = null, bool OutfitShardStored = false);
