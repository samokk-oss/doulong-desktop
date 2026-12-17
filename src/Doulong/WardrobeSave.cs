using System.Collections.Generic;

namespace Doulong;

internal sealed record WardrobeSave(Dictionary<string, int> Shards, string[] Unlocked, string? Head = null, string? Body = null);
