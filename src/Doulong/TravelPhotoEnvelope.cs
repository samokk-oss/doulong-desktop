using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Doulong;

internal static class TravelPhotoEnvelope
{
	internal const int RequestByteLimit = 1024;

	internal const int ReadyByteLimit = 8192;

	internal const int CaptionLimit = 1500;

	private static readonly string[] RequestKeys = new string[7] { "id", "destination", "cardKey", "arrivedUtc", "keepsake", "fish", "crop" };

	private static readonly string[] PrepKeys = new string[8] { "id", "tripId", "dueUtc", "destination", "cardKey", "fish", "crop", "keepsake" };

	private static readonly string[] ReadyKeys = new string[4] { "id", "destination", "cardKey", "caption" };

	internal static string Marker(Guid id)
	{
		return "@doulong/travel-media/v1:" + id.ToString("N");
	}

	internal static string PrepMarker(Guid id)
	{
		return "@doulong/travel-prepare/v1:" + id.ToString("N");
	}

	internal static Guid PrepId(Guid tripId)
	{
		byte[] array = SHA256.HashData(Encoding.ASCII.GetBytes("doulong/travel-prepare/v1/" + tripId.ToString("N")));
		array[6] = (byte)((array[6] & 0xF) | 0x40);
		array[8] = (byte)((array[8] & 0x3F) | 0x80);
		Guid guid = Guid.ParseExact(Convert.ToHexString(array.AsSpan(0, 16)), "N");
		if (guid == tripId)
		{
			array[15] ^= 1;
			guid = Guid.ParseExact(Convert.ToHexString(array.AsSpan(0, 16)), "N");
		}
		return guid;
	}

	internal static bool TryPlanPrep(TravelSave? state, DateTimeOffset now, out TravelPhotoPrep? prep)
	{
		prep = null;
		TravelTicket travelTicket = state?.Active;
		if ((object)travelTicket != null && !(travelTicket.DueUtc <= now) && TravelJournal.TryArrive(state, travelTicket.DueUtc, out TravelSave result))
		{
			TravelArrival travelArrival = result?.Latest;
			if ((object)travelArrival != null && !(travelArrival.Id != travelTicket.Id) && !(travelArrival.ArrivedUtc != travelTicket.DueUtc))
			{
				TravelPhotoRequest travelPhotoRequest = ForArrival(travelArrival);
				if (!Valid(travelPhotoRequest))
				{
					return false;
				}
				prep = new TravelPhotoPrep(PrepId(travelTicket.Id), travelTicket.Id, travelTicket.DueUtc, travelPhotoRequest.Destination, travelPhotoRequest.CardKey, travelPhotoRequest.Fish, travelPhotoRequest.Crop, travelPhotoRequest.Keepsake, travelPhotoRequest.Head, travelPhotoRequest.Body);
				return true;
			}
		}
		return false;
	}

	internal static bool TryPrep(byte[] utf8, Guid expected, out TravelPhotoPrep? prep)
	{
		prep = null;
		if (utf8.Length == 0 || utf8.Length > 1024)
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(utf8, new JsonDocumentOptions
			{
				MaxDepth = 3
			});
			JsonElement rootElement = jsonDocument.RootElement;
			if (!Exact(rootElement, PrepKeys, allowOutfit: true) || !CanonicalId(rootElement, expected))
			{
				return false;
			}
			TravelPhotoPrep travelPhotoPrep = rootElement.Deserialize<TravelPhotoPrep>();
			if ((object)travelPhotoPrep == null || travelPhotoPrep.TripId == Guid.Empty || rootElement.GetProperty("tripId").GetString() != travelPhotoPrep.TripId.ToString("D") || travelPhotoPrep.Id != PrepId(travelPhotoPrep.TripId) || !Valid(new TravelPhotoRequest(travelPhotoPrep.TripId, travelPhotoPrep.Destination, travelPhotoPrep.CardKey, travelPhotoPrep.DueUtc, travelPhotoPrep.Keepsake, travelPhotoPrep.Fish, travelPhotoPrep.Crop, travelPhotoPrep.Head, travelPhotoPrep.Body)))
			{
				return false;
			}
			prep = travelPhotoPrep;
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	internal static bool AdvanceDue(TravelPhotoRequest actual, DateTimeOffset now)
	{
		if (Valid(actual))
		{
			return actual.ArrivedUtc <= now;
		}
		return false;
	}

	internal static TravelPhotoRequest ForArrival(TravelArrival a)
	{
		return new TravelPhotoRequest(a.Id, a.Destination, a.CardKey, a.ArrivedUtc.ToUniversalTime(), a.NewKeepsake, a.Provisions?.Fish, a.Provisions?.Crop, a.Outfit?.Head, a.Outfit?.Body);
	}

	internal static bool Valid(TravelPhotoRequest r)
	{
		if (r.Id != Guid.Empty && KnownCard(r.Destination, r.CardKey) && r.ArrivedUtc.Offset == TimeSpan.Zero && r.ArrivedUtc > new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) && TravelJournal.ValidProvisions(new TravelProvisions(r.Fish, r.Crop)))
		{
			return TravelOutfit.Valid(r.Head, r.Body);
		}
		return false;
	}

	private static bool Exact(JsonElement root, string[] shape, bool allowOutfit = false)
	{
		if (root.ValueKind != JsonValueKind.Object)
		{
			return false;
		}
		HashSet<string> hashSet = new HashSet<string>(shape, StringComparer.Ordinal);
		HashSet<string> hashSet2 = (allowOutfit ? new HashSet<string>(new string[2] { "head", "body" }, StringComparer.Ordinal) : null);
		foreach (JsonProperty item in root.EnumerateObject())
		{
			if (!hashSet.Remove(item.Name) && (hashSet2 == null || !hashSet2.Remove(item.Name) || item.Value.ValueKind != JsonValueKind.String))
			{
				return false;
			}
		}
		return hashSet.Count == 0;
	}

	private static bool KnownCard(string destination, string? card)
	{
		if ((object)TravelJournal.Find(destination) != null)
		{
			if (card != null)
			{
				return TravelAlbumCards.Find(card)?.Destination == destination;
			}
			return true;
		}
		return false;
	}

	private static bool CanonicalId(JsonElement root, Guid expected)
	{
		if (expected != Guid.Empty && root.GetProperty("id").ValueKind == JsonValueKind.String)
		{
			return root.GetProperty("id").GetString() == expected.ToString("D");
		}
		return false;
	}

	internal static bool TryRequest(byte[] utf8, Guid expected, out TravelPhotoRequest? request)
	{
		request = null;
		if (utf8.Length == 0 || utf8.Length > 1024)
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(utf8, new JsonDocumentOptions
			{
				MaxDepth = 3
			});
			JsonElement rootElement = jsonDocument.RootElement;
			if (!Exact(rootElement, RequestKeys, allowOutfit: true) || !CanonicalId(rootElement, expected))
			{
				return false;
			}
			TravelPhotoRequest travelPhotoRequest = rootElement.Deserialize<TravelPhotoRequest>();
			if ((object)travelPhotoRequest == null || !Valid(travelPhotoRequest))
			{
				return false;
			}
			request = travelPhotoRequest;
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}

	internal static bool TryReady(byte[] utf8, TravelPhotoRequest request, out TravelPhotoReady? ready)
	{
		ready = null;
		if (utf8.Length == 0 || utf8.Length > 8192)
		{
			return false;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(utf8, new JsonDocumentOptions
			{
				MaxDepth = 3
			});
			JsonElement rootElement = jsonDocument.RootElement;
			if (!Exact(rootElement, ReadyKeys) || !CanonicalId(rootElement, request.Id))
			{
				return false;
			}
			TravelPhotoReady travelPhotoReady = rootElement.Deserialize<TravelPhotoReady>();
			if ((object)travelPhotoReady == null || travelPhotoReady.Destination != request.Destination || travelPhotoReady.CardKey != request.CardKey || string.IsNullOrWhiteSpace(travelPhotoReady.Caption) || travelPhotoReady.Caption.Length > 1500 || travelPhotoReady.Caption.Any(delegate(char c)
			{
				bool flag = char.IsControl(c);
				if (flag)
				{
					bool flag2;
					switch (c)
					{
					case '\t':
					case '\n':
					case '\r':
						flag2 = true;
						break;
					default:
						flag2 = false;
						break;
					}
					flag = !flag2;
				}
				return flag;
			}))
			{
				return false;
			}
			ready = travelPhotoReady;
			return true;
		}
		catch (JsonException)
		{
			return false;
		}
	}
}
