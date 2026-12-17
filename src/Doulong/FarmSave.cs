using System.Collections.Generic;

namespace Doulong;

internal sealed record FarmSave(int Coins, FarmPlot?[] Plots, PondSave? Pond = null, DoulongCareSave? Care = null, DoulongBowlServing? Bowl = null, TravelSave? Travel = null, Dictionary<string, int>? CropInventory = null, ShopStock? Shop = null, Dictionary<string, int>? Supplies = null, FeederSave? Feeder = null, int ToyUnlocks = 0, int ShopSlots = 4, bool ShopAutoPurchase = false, ScratchCardSave? ScratchCard = null, CapsuleSave? Capsules = null);
