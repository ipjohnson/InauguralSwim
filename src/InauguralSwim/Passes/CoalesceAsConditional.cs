namespace InauguralSwim;

/// <summary>
/// Writes <c>a ?? b</c> as <c>a != null ? a : b</c>, for a target without <c>??</c>, as Java has none. The conditional
/// reads the left twice, so the left has no side effect and its value does not change between the reads: a local, a
/// parameter, <c>this</c>, a constant, a field, a property, a length or an element of those, a dictionary's
/// <c>GetValueOrDefault</c> of those, <c>Volatile.Read</c> of a field or an element of those, or a <c>?.</c> of those. A
/// left that is not is kept, and the emitter writes it once, as Java's <c>Objects.requireNonNullElse(a, b)</c>, which
/// evaluates the right first, so the right is such a value too and is not null. A right that throws a new exception made
/// of constants is kept too, and the emitter writes <c>Objects.requireNonNullElseGet</c> with a lambda that throws it,
/// which reads no local. Anything else is refused with the rule <c>coalesce</c>. When the result is not nullable, the left is read as its value, which Java unboxes.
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

	/// <summary>Whether reading the expression twice gives one value and does nothing else, as the front end's names and slices do.</summary>
	private static bool IsPure(Expr expression) => expression switch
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
		Intrinsic { Function: IntrinsicKind.DictionaryGetValueOrDefault } lookup => lookup.Arguments.All(IsPure),
		TupleNew tuple => tuple.Elements.All(IsPure),
		Atomic { Op: AtomicOp.Read } read => IsPure(read.Location),
		_ => false,
	};

	/// <summary>Whether the expression throws a new exception made of constants, which a lambda of Java holds without a local.</summary>
	private static bool ThrowsConstant(Expr expression) => expression is ThrowExpr { Thrown: var thrown } && thrown switch
	{
		Throw => true,
		ThrowValue { Value: New made } => made.Arguments.All(argument => argument is Literal or NullLiteral),
		ThrowValue { Value: BoundCall { Target: null } made } => made.Arguments.All(argument => argument is Literal or NullLiteral),
		_ => false,
	};

	private sealed class Conditionals(List<Problem> problems) : Rewriter
	{
		public override Expr Rewrite(Coalesce node)
		{
			var left = Expression(node.Left);
			var right = Expression(node.Right);
			if (!IsPure(left))
			{
				if (!ThrowsConstant(right) && (!IsPure(right) || right.Type.Nullable))
					problems.Add(Refuse(node.Place, "coalesce", "Java has no ??, so the output writes its left twice or evaluates its right first. The left or the right is a local, a parameter, a field or a constant, and such a right is not null."));
				return node with { Left = left, Right = right };
			}

			var test = new Binary(BinaryOp.NotEqual, left, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			Expr chosen = node.Type.Nullable ? left : new NonNull(left, left.Type with { Nullable = false });
			return new Conditional(test, chosen, right, node.Type);
		}
	}
}
