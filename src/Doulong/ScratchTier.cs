using System.Linq;

namespace Doulong;

internal sealed record ScratchTier(int Index, string Title, int Price, int[] Prizes, int[] Chances, int OddsVersion)
{
	internal int BreakEvenPercent => Prizes.Select((int amount, int index) => (amount >= Price) ? Chances[index] : 0).Sum();

	internal string OddsLabel => $"回本或赚币 {BreakEvenPercent}%（奖励 ≥ 票价）\n" + string.Join("    ", Prizes.Select((int prize, int i) => $"{prize} 金 · {Chances[i]}%"));
}
