namespace InauguralSwim;

/// <summary>
/// Marks each small member that the target's compiler is told to inline, for a target with
/// <see cref="Profile.InlineHints"/>, which no target has now. A member's size is the count of the expressions and the
/// statements of its body, a block not counted, and it is small up to <see cref="Longest"/>, or up to
/// <see cref="LongestLoop"/> when it holds a loop. docs/subset/what-was-measured-and-what-was-not.md gives how the two were chosen. The entry of a method with a
/// body per kind of its spans is small by its size, so it needs no rule of its own. A member that calls itself is not
/// marked, and neither is one with a <c>try</c> or a <c>stackalloc</c>, which Dart writes as a <c>try</c>, because Dart's
/// compiler inlines no member with one. It runs last, so it measures the bodies that the emitter writes.
/// </summary>
internal sealed class MarkInlined : Pass
{
	private const int Longest = 60;

	private const int LongestLoop = 40;

	public override string Name => "mark-inlined";

	public override bool Selects(Profile profile) => profile.InlineHints;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
	[
		.. units.Select(unit => unit with
		{
			Classes = [.. unit.Classes.Select(declaration => declaration with
			{
				Methods = [.. declaration.Methods.Select(method => method with { IsInlined = !method.IsAbstract && IsSmall(unit.Unit, declaration.Identifier, method) })],
			})],
		}),
	];

	private static bool IsSmall(string unit, string type, MethodDecl method)
	{
		var body = new Body(unit, type, method.Identifier);
		body.Walk(method.Body);
		return !body.CallsItself && !body.Tries && body.Size <= (body.Loops ? LongestLoop : Longest);
	}

	/// <summary>What the rule reads of a member's body.</summary>
	private sealed class Body(string unit, string type, string member) : Rewriter
	{
		public int Size { get; private set; }

		public bool Loops { get; private set; }

		public bool Tries { get; private set; }

		public bool CallsItself { get; private set; }

		public void Walk(IReadOnlyList<Stmt> statements) => Statements(statements);

		public override Stmt Statement(Stmt statement)
		{
			Size += statement is Block ? 0 : 1;
			Loops |= statement is WhileLoop or DoLoop or ForLoop or ForEachLoop;
			Tries |= statement is TryStatement or StackAllocate;
			return base.Statement(statement);
		}

		public override Expr Expression(Expr expression)
		{
			Size++;
			return base.Expression(expression);
		}

		public override Expr Rewrite(Call node)
		{
			CallsItself |= node.Owner.Unit == unit && node.Owner.Name == type && node.Method == member;
			return base.Rewrite(node);
		}
	}
}
