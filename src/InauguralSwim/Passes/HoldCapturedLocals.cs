namespace InauguralSwim;

/// <summary>
/// Holds each local that a lambda or a local function captures and that changes after it is declared in an array of one
/// element, for a target whose lambdas capture only a local that does not change, as Java's do. The local is the array
/// for its whole life, which no code assigns, and each read and write of it is of the array's element. A local of a type
/// that has no array in the target, a nullable value, an array or a tuple, is refused with the rule <c>lambda</c>.
/// </summary>
internal sealed class HoldCapturedLocals : Pass
{
	public override string Name => "hold-captured-locals";

	public override bool Selects(Profile profile) => !profile.MutableCaptures;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var holder = new Holder(problems);
		return [.. units.Select(holder.Rewrite)];
	}

	/// <summary>The array that holds a local of the type, or null when the target has none.</summary>
	private static IrType? HolderOf(IrType type) => type switch
	{
		{ IsNullableValue: true } => null,
		{ Kind: Kind.Int or Kind.Long or Kind.UInt or Kind.Double or Kind.Char or Kind.Bool or Kind.String } => IrType.ArrayOf(type.Kind),
		{ Kind: Kind.Object or Kind.Delegate, Reference: { } reference } => new IrType(Kind.Array, Kind.Object, reference),
		_ => null,
	};

	private sealed class Holder(List<Problem> problems) : Rewriter
	{
		public override Declare Rewrite(Declare node)
		{
			var declaration = base.Rewrite(node);
			if (node.Held is not { } place)
				return declaration;
			if (HolderOf(declaration.Type) is not { } holder)
			{
				problems.Add(Refuse(place, "lambda", $"A lambda or a local function captures {node.Identifier}, which changes, and Java holds such a local in an array, which a value of its type has none of."));
				return declaration;
			}

			Expr value = declaration.Value is { } initial ? new ArrayLiteral([initial], holder) : new NewArray(new Literal(1, IrType.Int), holder);
			return new Declare(declaration.Identifier, holder, value);
		}

		public override Expr Rewrite(Name node) =>
			node.Held && HolderOf(node.Type) is { } holder ? new Element(new Name(node.Identifier, holder), new Literal(0, IrType.Int), node.Type) : node;

		public override Stmt Rewrite(LocalFunction node)
		{
			var function = (LocalFunction)base.Rewrite(node);
			return function with
			{
				Captures = [.. function.Captures.Select(capture => capture.Held && HolderOf(capture.Type) is { } holder ? capture with { Type = holder } : capture)],
			};
		}
	}
}
