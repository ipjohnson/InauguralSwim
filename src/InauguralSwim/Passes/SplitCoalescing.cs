namespace InauguralSwim;

/// <summary>
/// Writes each <c>a ?? b</c> as <c>a != null ? a : b</c> for a target without <c>??</c>, which writes the left twice, so
/// the left has no side effect and its value does not change between the reads: it is a local, a parameter,
/// <c>this</c>, a constant, a field, a property or an element of those, or a <c>?.</c> of those. A left that is not is
/// kept, and the emitter writes it once, as Java's <c>Objects.requireNonNullElse(a, b)</c>, which evaluates the right
/// first, so the right is such a value too and is not null. Anything else is refused with the rule <c>expression</c>.
/// </summary>
internal sealed class SplitCoalescing : Pass
{
	public override string Name => "split-coalescing";

	public override bool Selects(Profile profile) => !profile.Coalescing;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var splitter = new Splitter(problems);
		return [.. units.Select(splitter.Rewrite)];
	}

	/// <summary>Whether reading the value again gives it again and does nothing else, as the front end's names and slices are.</summary>
	internal static bool IsPure(Expr value) => value switch
	{
		Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsPure(nonNull.Operand),
		FieldRef field => field.Target is null || IsPure(field.Target),
		Call { IsGetter: true } getter => getter.Target is null || IsPure(getter.Target),
		Length length => IsPure(length.Operand),
		CharAt at => IsPure(at.Text) && IsPure(at.Index),
		Element element => IsPure(element.Array) && IsPure(element.Index),
		Binary binary => IsPure(binary.Left) && IsPure(binary.Right),
		Unary unary => IsPure(unary.Operand),
		Convert conversion => IsPure(conversion.Operand),
		Conditional conditional => IsPure(conditional.Test) && IsPure(conditional.WhenTrue) && IsPure(conditional.WhenFalse),
		_ => false,
	};

	private sealed class Splitter(List<Problem> problems) : Rewriter
	{
		public override Expr Rewrite(Coalesce node)
		{
			var left = Expression(node.Left);
			var right = Expression(node.Right);
			if (!IsPure(left))
			{
				if (!IsPure(right) || right.Type.Nullable)
				{
					if (node.Place is { } place)
						problems.Add(Refuse(place, "expression", "Java has no ??, so the output writes its left twice or evaluates its right first. The left or the right is a name or a constant, and such a right is not null. Assign one to a local first."));
				}

				return node with { Left = left, Right = right };
			}

			var test = new Binary(BinaryOp.NotEqual, left, new NullLiteral(left.Type with { Nullable = true }), false, IrType.Bool);
			return new Conditional(test, new NonNull(left, left.Type with { Nullable = false }), right, node.Type);
		}
	}
}
