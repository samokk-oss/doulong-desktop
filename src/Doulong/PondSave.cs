using System.Collections.Generic;

namespace Doulong;

internal sealed record PondSave(PondCast?[] Cells, Dictionary<string, int>? Inventory = null, int PremiumCasts = 0);
