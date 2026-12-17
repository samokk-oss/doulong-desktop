using Doulong.NextEconomy;

static void Assert(bool okay, string label)
{
    if (!okay) throw new Exception(label);
}

var ready = Rules.Outfits.Select(x => x.Key).ToHashSet(StringComparer.Ordinal);
var blank = new Rules.State(5000, [], 0, null, new(StringComparer.Ordinal), [], null, null);
Assert(Rules.Outfits.Length == 4 && Rules.Cards.Length == 12, "released catalog");
Assert(Rules.Outfits[1].Name == "\u7761\u8863", "Chinese outfit name survives extraction");
Assert(Rules.Price(1) == 50 && Rules.Price(10) == 450 && Rules.Price(2) == -1, "capsule pricing");
var draw = Rules.Draw(blank, 10, new Random(20), ready);
Assert(draw.Applied && draw.State.Gold == 4550 && draw.Rewards?.Length == 10 && draw.Rewards.All(r => Rules.Cards.Contains(r.Card)), "ten paid draws");
var stack = blank with { CardCounts = Rules.Cards.ToDictionary(x => x, _ => 2) };
var cardSwap = Rules.RedeemCardSet(stack);
Assert(cardSwap.Applied && cardSwap.State.Gold == 5450 && Rules.CompleteSets(cardSwap.State) == 1, "450 gold consumes one set");
Assert(!Rules.RedeemCardSet(blank).Applied, "incomplete set cannot redeem");
foreach (var outfit in Rules.Outfits)
{
    var five = blank with { Shards = new() { [outfit.Key] = 5 } };
    Assert(!Rules.RedeemOutfit(five, outfit.Key, ready).Applied, $"five fragments {outfit.Key}");
    var six = blank with { Shards = new() { [outfit.Key] = 6 } };
    Assert(!Rules.RedeemOutfit(six, outfit.Key, new HashSet<string>()).Applied, $"unreleased set {outfit.Key}");
    var owned = Rules.RedeemOutfit(six, outfit.Key, ready);
    Assert(owned.Applied && owned.State.Unlocked.Contains(outfit.Key) && owned.State.Unlocked.Contains(outfit.Body) && !owned.State.Shards.ContainsKey(outfit.Key), $"full set {outfit.Key}");
    var equipped = Rules.Equip(owned.State, outfit.Key, ready);
    Assert(equipped.Applied && equipped.State.Head == outfit.Key && equipped.State.Body == outfit.Body, $"equip matching pair {outfit.Key}");
    var remove = Rules.Equip(equipped.State, null, ready);
    Assert(remove.Applied && remove.State.Head is null && remove.State.Body is null, $"remove matching pair {outfit.Key}");
}
Console.WriteLine("ECONOMY_26_ASSERTIONS_PASS");