using System;

namespace Doulong;

internal sealed record FarmPlot(string Key, DateTimeOffset Sown, DateTimeOffset ReadyAt, bool Watered);
