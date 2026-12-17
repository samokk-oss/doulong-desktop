using System;
using System.Text.Json.Serialization;

namespace Doulong;

internal sealed record TravelPhotoPrep([property: JsonPropertyName("id")] Guid Id, [property: JsonPropertyName("tripId")] Guid TripId, [property: JsonPropertyName("dueUtc")] DateTimeOffset DueUtc, [property: JsonPropertyName("destination")] string Destination, [property: JsonPropertyName("cardKey")] string? CardKey, [property: JsonPropertyName("fish")] string? Fish, [property: JsonPropertyName("crop")] string? Crop, [property: JsonPropertyName("keepsake")] bool Keepsake, [property: JsonPropertyName("head"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Head = null, [property: JsonPropertyName("body"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Body = null);
