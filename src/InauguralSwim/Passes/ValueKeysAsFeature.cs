namespace InauguralSwim;

/// <summary>
/// Makes each new map and set whose keys C# compares by value an object of the feature value_keys, for a target whose
/// own map and set compare an object by its reference, as TypeScript's do. A key is compared by value when it is a tuple,
/// a record or a readonly struct, or an object of a class that overrides Equals and GetHashCode. <c>ValueMap</c> and
/// <c>ValueSet</c> extend the target's Map and Set, so the rest of the output, its helpers and its loops take them as
/// they are.
/// </summary>
internal sealed class ValueKeysAsFeature : Pass
{
	public override string Name => "value-keys-as-feature";

	public override bool Selects(Profile profile) => !profile.KeyEquality;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var rewriter = new Collections();
		return [.. units.Select(rewriter.Rewrite)];
	}

	private sealed class Collections : Rewriter
	{
		public override Expr Rewrite(ArrayLiteral node)
		{
			var rewritten = (ArrayLiteral)base.Rewrite(node);
			if (Made(rewritten.Type) is not { } owner)
				return rewritten;
			List<Expr> arguments = rewritten.Elements.Count == 0 ? [] : [new ArrayLiteral(rewritten.Elements, IrType.ListOf(rewritten.Type.ElementType()))];
			return new New(owner, [], arguments, rewritten.Type);
		}

		/// <summary><c>new HashSet&lt;T&gt;(list)</c>, whose binding is TypeScript's own Set.</summary>
		public override Expr Rewrite(BoundCall node)
		{
			var rewritten = (BoundCall)base.Rewrite(node);
			return rewritten is { Member: "new HashSet", Target: null, Arguments: [var list] } && Made(rewritten.Type) is { } owner
				? new New(owner, [], [list], rewritten.Type)
				: rewritten;
		}

		/// <summary>A copy of a dictionary, which TypeScript's own Map makes.</summary>
		public override Expr Rewrite(Intrinsic node)
		{
			var rewritten = base.Rewrite(node);
			return rewritten is Intrinsic { Function: IntrinsicKind.DictionaryCopy, Arguments: [var map] } copy && Made(copy.Type) is { } owner
				? new New(owner, [], [map], copy.Type)
				: rewritten;
		}

		/// <summary>The class of value_keys that makes a map or a set of the type, or null when the target's own makes it.</summary>
		private static TypeReference? Made(IrType type) => type switch
		{
			{ Kind: Kind.Map } when type.KeyType().IsComparedByValue =>
				new TypeReference("ValueMap", "", false, Feature: Feature.ValueKeys) { Arguments = [type.KeyType(), type.ValueType()] },
			{ Kind: Kind.Set } when type.ElementType().IsComparedByValue =>
				new TypeReference("ValueSet", "", false, Feature: Feature.ValueKeys) { Arguments = [type.ElementType()] },
			_ => null,
		};
	}
}
