using System;
using System.Collections.Generic;

namespace Doulong;

internal sealed record ShopStock(Guid Seed, long Window, Dictionary<string, int> Remaining, int Generation = 1);
