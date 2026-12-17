using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace Doulong;

internal sealed record CapsuleSave(string[] Owned, int Fragments, CapsuleDrop[]? Last = null, WardrobeSave? Wardrobe = null)
{
	public Dictionary<string, int> CardCounts { get; set; } = new(StringComparer.Ordinal);

	[CompilerGenerated]
	private bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Owned = ");
		builder.Append(Owned);
		builder.Append(", Fragments = ");
		builder.Append(Fragments.ToString());
		builder.Append(", Last = ");
		builder.Append(Last);
		builder.Append(", Wardrobe = ");
		builder.Append(Wardrobe);
		return true;
	}

	[CompilerGenerated]
	public override int GetHashCode()
	{
		return (((EqualityComparer<Type>.Default.GetHashCode(EqualityContract) * -1521134295 + EqualityComparer<string[]>.Default.GetHashCode(Owned)) * -1521134295 + EqualityComparer<int>.Default.GetHashCode(Fragments)) * -1521134295 + EqualityComparer<CapsuleDrop[]>.Default.GetHashCode(Last)) * -1521134295 + EqualityComparer<WardrobeSave>.Default.GetHashCode(Wardrobe);
	}

	[CompilerGenerated]
	public bool Equals(CapsuleSave? other)
	{
		if ((object)this != other)
		{
			if ((object)other != null && EqualityContract == other.EqualityContract && EqualityComparer<string[]>.Default.Equals(Owned, other.Owned) && EqualityComparer<int>.Default.Equals(Fragments, other.Fragments) && EqualityComparer<CapsuleDrop[]>.Default.Equals(Last, other.Last))
			{
				return EqualityComparer<WardrobeSave>.Default.Equals(Wardrobe, other.Wardrobe);
			}
			return false;
		}
		return true;
	}
}
