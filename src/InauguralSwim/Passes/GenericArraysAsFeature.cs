namespace InauguralSwim;

/// <summary>
/// Makes each new array of a type parameter or of a generic type, as of lists or of a generic class, an intrinsic of the
/// feature generic_array, for a target whose <c>new</c> makes no such array, as Java's does not. A new array of a count is
/// <see cref="IntrinsicKind.NewGenericArray"/>, an array with its elements is <see cref="IntrinsicKind.GenericArrayOf"/>,
/// <c>ToArray</c> of a list of such elements takes a <see cref="IntrinsicKind.NewGenericArray"/> of no elements, and the
/// empty array of such a span's <c>default</c> is one of no elements.
/// </summary>
internal sealed class GenericArraysAsFeature : Pass
{
	public override string Name => "generic-arrays-as-feature";

	public override bool Selects(Profile profile) => !profile.GenericArrays;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var rewriter = new Arrays();
		return [.. units.Select(rewriter.Rewrite)];
	}

	private sealed class Arrays : Rewriter
	{
		public override Expr Rewrite(NewArray node)
		{
			var rewritten = (NewArray)base.Rewrite(node);
			return rewritten.Type.IsGenericArray ? new Intrinsic(IntrinsicKind.NewGenericArray, [rewritten.Count], rewritten.Type) : rewritten;
		}

		public override Expr Rewrite(ArrayLiteral node)
		{
			var rewritten = (ArrayLiteral)base.Rewrite(node);
			return rewritten.Type.IsGenericArray ? new Intrinsic(IntrinsicKind.GenericArrayOf, rewritten.Elements, rewritten.Type) : rewritten;
		}

		public override Expr Rewrite(Intrinsic node)
		{
			var rewritten = (Intrinsic)base.Rewrite(node);
			return rewritten switch
			{
				{ Function: IntrinsicKind.ListToArray, Arguments: [var list], Type.IsGenericArray: true } =>
					rewritten with { Arguments = [list, new Intrinsic(IntrinsicKind.NewGenericArray, [new Literal(0, IrType.Int)], rewritten.Type)] },
				{ Function: IntrinsicKind.EmptyArray, Type.IsGenericArray: true } => new Intrinsic(IntrinsicKind.NewGenericArray, [new Literal(0, IrType.Int)], rewritten.Type),
				_ => rewritten,
			};
		}
	}
}
