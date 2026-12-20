namespace InauguralSwim;

/// <summary>
/// Writes <c>&amp;</c>, <c>|</c> and <c>^</c> of bools without a bitwise operator, for a target whose bitwise operators
/// give a number, as TypeScript's do. Both sides are evaluated, the left first, as C# evaluates them. <c>a ^ b</c> is
/// <c>a != b</c>. <c>a | b</c> is <c>a || b</c> and <c>a &amp; b</c> is <c>a &amp;&amp; b</c> when the right has no side
/// effect and cannot throw. Otherwise <c>a | b</c> is <c>a ? (b || true) : b</c> and <c>a &amp; b</c> is
/// <c>a ? b : (b &amp;&amp; false)</c>, which evaluate <c>b</c> once on either branch. A compound assignment is written
/// in full, <c>a = a | b</c>, so its target is read twice. That target is a local, a parameter, or a field, a property
/// or an element whose object and index are locals, parameters, fields, <c>this</c>, constants or elements of arrays at
/// those, as a local that an array of one element holds is. Any other is refused with the rule <c>expression</c>.
/// </summary>
internal sealed class BoolOperatorsAsLogical : Pass
{
	public override string Name => "bool-operators-as-logical";

	public override bool Selects(Profile profile) => !profile.BoolOperators;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var rewriter = new Logical(problems);
		return [.. units.Select(rewriter.Rewrite)];
	}

	private static bool IsBoolOperator(BinaryOp op, IrType type) => type.Kind == Kind.Bool && op is BinaryOp.BitAnd or BinaryOp.BitOr or BinaryOp.BitXor;

	private static Expr Written(BinaryOp op, Expr left, Expr right) => op switch
	{
		BinaryOp.BitXor => new Binary(BinaryOp.NotEqual, left, right, false, IrType.Bool),
		BinaryOp.BitOr when IsQuiet(right) => new Binary(BinaryOp.Or, left, right, false, IrType.Bool),
		BinaryOp.BitOr => new Conditional(left, new Binary(BinaryOp.Or, right, new Literal(true, IrType.Bool), false, IrType.Bool), right, IrType.Bool),
		BinaryOp.BitAnd when IsQuiet(right) => new Binary(BinaryOp.And, left, right, false, IrType.Bool),
		_ => new Conditional(left, right, new Binary(BinaryOp.And, right, new Literal(false, IrType.Bool), false, IrType.Bool), IrType.Bool),
	};

	/// <summary>Whether evaluating the expression does nothing but give its value and cannot throw, so skipping it changes nothing.</summary>
	private static bool IsQuiet(Expr expression) => expression switch
	{
		Literal or InauguralSwim.Name or ThisRef => true,
		FieldRef field => field.Target is null or ThisRef,
		Unary unary => IsQuiet(unary.Operand),
		Binary binary => binary.Op is not (BinaryOp.Divide or BinaryOp.Remainder) && IsQuiet(binary.Left) && IsQuiet(binary.Right),
		_ => false,
	};

	/// <summary>Whether the target of an assignment gives the same place when it is written twice.</summary>
	private static bool Rereads(Expr target) => target switch
	{
		InauguralSwim.Name => true,
		FieldRef field => field.Target is null || IsName(field.Target),
		Call { IsGetter: true } getter => getter.Target is null || IsName(getter.Target),
		Element element => IsName(element.Array) && IsName(element.Index),
		_ => false,
	};

	private static bool IsName(Expr value) => value switch
	{
		Literal or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsName(nonNull.Operand),
		FieldRef field => field.Target is null || IsName(field.Target),
		Element { Array.Type.Kind: Kind.Array } read => IsName(read.Array) && IsName(read.Index),
		_ => false,
	};

	private sealed class Logical(List<Problem> problems) : Rewriter
	{
		public override Expr Rewrite(Binary node)
		{
			var left = Expression(node.Left);
			var right = Expression(node.Right);
			return IsBoolOperator(node.Op, node.Type) ? Written(node.Op, left, right) : node with { Left = left, Right = right };
		}

		public override Expr Rewrite(CompoundAssign node)
		{
			var target = Expression(node.Target);
			var value = Expression(node.Value);
			if (!IsBoolOperator(node.Op, node.Type))
				return node with { Target = target, Value = value };
			if (!Rereads(target))
			{
				problems.Add(Refuse(node.Place!, "expression", "TypeScript writes a compound assignment of a bool in full, so its target is read twice. The target is a local, a parameter, or a field, a property or an element whose object and index are locals, parameters, fields, constants or elements of arrays at those."));
				return node with { Target = target, Value = value };
			}

			return new Assign(target, Written(node.Op, target, value), node.Type, node.Place);
		}
	}
}
