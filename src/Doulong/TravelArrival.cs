using System;

namespace Doulong;

internal sealed record TravelArrival(Guid Id, string Destination, bool FirstCard, bool NewKeepsake, int Story, DateTimeOffset ArrivedUtc, TravelProvisions? Provisions = null, string? CardKey = null, TravelOutfit? Outfit = null);
