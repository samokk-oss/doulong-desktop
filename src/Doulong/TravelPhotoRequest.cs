using System;
using System.Text.Json.Serialization;

namespace Doulong;

internal sealed record TravelPhotoRequest([property: JsonPropertyName("id")] Guid Id, [property: JsonPropertyName("destination")] string Destination, [property: JsonPropertyName("cardKey")] string? CardKey, [property: JsonPropertyName("arrivedUtc")] DateTimeOffset ArrivedUtc, [property: JsonPropertyName("keepsake")] bool Keepsake, [property: JsonPropertyName("fish")] string? Fish, [property: JsonPropertyName("crop")] string? Crop, [property: JsonPropertyName("head"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Head = null, [property: JsonPropertyName("body"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Body = null);
