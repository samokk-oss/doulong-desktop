using System;

namespace Doulong;

internal sealed record TravelAlbumEntry(Guid Id, string Destination, DateTimeOffset ArrivedUtc, string Story, string PhotoPath);
