namespace InauguralSwim;

/// <summary>
/// Makes each assignment to an element of a list a call of the list's <c>set</c>, for a target that indexes a list with
/// methods. The assignment is a statement of its own or a part of a for statement's header, because <c>set</c> gives the
/// element it replaced. A compound assignment and <c>++</c> read the element with <c>get</c> and write it with
/// <c>set</c>, so the list and the index are written twice and are names, elements of arrays at names, as a local that an
/// array of one element holds is, or a length, a sum or a difference of those, as the index of <c>lines[^1]</c> is.
/// Anything else is refused.
/// </summary>
internal sealed class ListElementsAsCalls : Pass
{
	public override string Name => "list-elements-as-calls";

	public override bool Selects(Profile profile) => !profile.ListIndexer;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var writer = new Writer(problems);
		return [.. units.Select(writer.Rewrite)];
	}

	private sealed class Writer(List<Problem> problems) : Rewriter
	{
		public override Stmt Rewrite(Evaluate node) => new Evaluate(Statement(node.Expression));

		public override Stmt Rewrite(ForLoop node) => node with
		{
			Declarations = [.. node.Declarations.Select(Rewrite)],
			Initializers = [.. node.Initializers.Select(Statement)],
			Test = node.Test is null ? null : Expression(node.Test),
			Incrementors = [.. node.Incrementors.Select(Statement)],
			Body = Statement(node.Body),
		};

		public override Expr Rewrite(Assign node) =>
			Refused(node.Target, node.Place, "An assignment to an element of a list is a statement of its own in Java, whose set gives the element it replaced.")
			?? base.Rewrite(node);

		public override Expr Rewrite(CompoundAssign node) =>
			Refused(node.Target, node.Place, "A compound assignment of an element of a list whose value is read has no lowering to Java. Write it as a statement of its own.")
			?? base.Rewrite(node);

		public override Expr Rewrite(Step node) =>
			Refused(node.Target, node.Place, "++ and -- of an element of a list whose value is read have no lowering to Java. Write them as a statement of their own.")
			?? base.Rewrite(node);

		/// <summary>An expression whose value is not read: an assignment to an element of a list is a call of its set.</summary>
		private Expr Statement(Expr expression) => expression switch
		{
			Assign { Target: Element { Array.Type.Kind: Kind.List } element } assign => Set(element, Expression(assign.Value)),
			CompoundAssign { Target: Element { Array.Type.Kind: Kind.List } element } assign when Rereads(element, assign.Place) =>
				Set(element, new Binary(assign.Op, Read(element), Expression(assign.Value), false, element.Type)),
			Step { Target: Element { Array.Type.Kind: Kind.List } element } step when Rereads(element, step.Place) =>
				Set(element, new Binary(step.Increment ? BinaryOp.Add : BinaryOp.Subtract, Read(element), new Literal(1, IrType.Int), false, element.Type)),
			CompoundAssign or Step => expression,
			_ => Expression(expression),
		};

		private Intrinsic Set(Element element, Expr value) =>
			new(IntrinsicKind.ListSet, [Expression(element.Array), Expression(element.Index), value], IrType.Void);

		private Element Read(Element element) => new(Expression(element.Array), Expression(element.Index), element.Type);

		/// <summary>
		/// Whether a compound assignment or a step can read its element with get and write it with set: the list and the
		/// index give the same value read twice, as <see cref="IsName"/> says, and the element is a number or a bool, which
		/// Java's arithmetic gives back as the list's element type. Refuses it otherwise.
		/// </summary>
		private bool Rereads(Element element, Place? place)
		{
			if (place is null)
				return true;
			if (element.Type.Kind == Kind.Char)
			{
				problems.Add(Refuse(place, "list", "A compound assignment or ++ of an element of a list of chars has no lowering to Java, whose char arithmetic gives an int. Write the assignment in full."));
				return false;
			}

			if (IsName(element.Array) && IsName(element.Index))
				return true;
			problems.Add(Refuse(place, "list", "Java reads an element of a list with get and writes it with set, so the list and the index of a compound assignment or ++ are locals, parameters, fields, constants, elements of arrays at those, or a length, a sum or a difference of those."));
			return false;
		}

		/// <summary>Whether an expression runs no code of the sources and changes nothing, so it gives the same value read twice.</summary>
		private static bool IsName(Expr value) => value switch
		{
			Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
			NonNull nonNull => IsName(nonNull.Operand),
			FieldRef { Target: null } => true,
			FieldRef { Target: { } target } => IsName(target),
			Element { Array.Type.Kind: Kind.Array } read => IsName(read.Array) && IsName(read.Index),
			Length length => IsName(length.Operand),
			BoundCall { Member: "Count", Target: { Type.Kind: Kind.List } list, Arguments: [] } => IsName(list),
			Binary { Op: BinaryOp.Add or BinaryOp.Subtract, Type.Kind: Kind.Int } sum => IsName(sum.Left) && IsName(sum.Right),
			_ => false,
		};

		private Expr? Refused(Expr target, Place? place, string text)
		{
			if (target is not Element { Array.Type.Kind: Kind.List } || place is null)
				return null;
			problems.Add(Refuse(place, "list", text));
			return target;
		}
	}
}
