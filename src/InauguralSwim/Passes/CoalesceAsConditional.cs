namespace InauguralSwim;

/// <summary>
/// Writes <c>a ?? b</c> as <c>a != null ? a : b</c>, for a target without <c>??</c>, as Java has none. The conditional
/// reads the left twice, so a left that may do something, such as a call, is refused with the rule <c>coalesce</c>. When
/// the result is not nullable, the left is read as its value, which Java unboxes.
/// </summary>
internal sealed class CoalesceAsConditional : Pass
{
	public override string Name => "coalesce-as-conditional";

	public override bool Selects(Profile profile) => !profile.Coalesce;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var rewriter = new Conditionals(problems);
		return [.. units.Select(rewriter.Rewrite)];
	}

	/// <summary>Whether reading the expression twice gives one value and does nothing else.</summary>
	private static bool IsPure(Expr expression) => expression switch
	{
		Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsPure(nonNull.Operand),
		FieldRef field => field.Target is null || IsPure(field.Target),
		Element element => IsPure(element.Array) && IsPure(element.Index),
		_ => false,
	};

	private sealed class Conditionals(List<Problem> problems) : Rewriter
	{
		public override Expr Rewrite(Coalesce node)
		{
			var left = Expression(node.Left);
			var right = Expression(node.Right);
			if (!IsPure(left))
				problems.Add(Refuse(node.Place, "coalesce", "The left of ?? is written twice in Java, which has no ??, so it is a local, a parameter or a field."));
			var test = new Binary(BinaryOp.NotEqual, left, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			Expr chosen = node.Type.Nullable ? left : new NonNull(left, left.Type with { Nullable = false });
			return new Conditional(test, chosen, right, node.Type);
		}
	}
}
