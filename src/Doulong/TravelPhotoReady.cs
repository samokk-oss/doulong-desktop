using System;
using System.Text.Json.Serialization;

namespace Doulong;

internal sealed record TravelPhotoReady([property: JsonPropertyName("id")] Guid Id, [property: JsonPropertyName("destination")] string Destination, [property: JsonPropertyName("cardKey")] string? CardKey, [property: JsonPropertyName("caption")] string Caption);
