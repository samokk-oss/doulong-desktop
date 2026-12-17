using System;

namespace Doulong;

internal sealed record TravelTicket(Guid Id, string Destination, DateTimeOffset DepartedUtc, DateTimeOffset DueUtc, TravelProvisions? Provisions = null, TravelOutfit? Outfit = null);
