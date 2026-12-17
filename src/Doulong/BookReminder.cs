using System;

namespace Doulong;

internal sealed record BookReminder(Guid Id, string Text, DateTimeOffset Due, bool Shared, bool Shown = false);
