using Doulong.WizardV3;
using Doulong03;

namespace Doulong;

internal sealed record TravelOutfit(string? Head = null, string? Body = null)
{
	internal static bool Valid(string? head, string? body)
	{
		if (head != null)
		{
			OutfitItem? outfitItem = OutfitCatalog.Find(head);
			if ((object)outfitItem == null || outfitItem.Slot != WardrobeSlot.Head)
			{
				return false;
			}
		}
		if (body != null)
		{
			OutfitItem? outfitItem2 = OutfitCatalog.Find(body);
			if ((object)outfitItem2 == null)
			{
				return false;
			}
			return outfitItem2.Slot == WardrobeSlot.Body;
		}
		return true;
	}

	internal static TravelOutfit? FromWardrobe(WardrobeSave? state)
	{
		if ((object)state != null && OutfitCatalog.Valid(state))
		{
			if (Runtime.Equipped(state.Head, state.Body))
			{
				return new TravelOutfit("wizard-v3", "wizard-cloak-v3");
			}
			if (state.Head == "postman-v1" && state.Body == "postman-jacket-v1" && Visual.PostmanReady())
			{
				return new TravelOutfit("postman-v1", "postman-jacket-v1");
			}
			if (state.Head == "moon-laurel-v1" && state.Body == "moon-laurel-cape-v1" && Visual.MoonReady())
			{
				return new TravelOutfit("moon-laurel-v1", "moon-laurel-cape-v1");
			}
			if (Visual.Active(state.Head) != null || Visual.Active(state.Body) != null)
			{
				return new TravelOutfit(Visual.Active(state.Head), Visual.Active(state.Body));
			}
		}
		return null;
	}
}
