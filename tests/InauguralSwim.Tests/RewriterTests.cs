namespace InauguralSwim.Tests;

/// <summary>Holds the rewriter of the tree of Ir.cs, which a pass derives from to change only the nodes it overrides.</summary>
public sealed class RewriterTests
{
	[VerifyTest]
	public void ARewriterChangesTheNodesItOverridesAtAnyDepthAndLeavesTheTreeItRead()
	{
		var other = new IrType(Kind.Object, Name: "Other");
		var made = new New("Other", ["Int"], [new Literal(1, IrType.Int)], other);
		var body = new Stmt[] { new IfElse(new Literal(true, IrType.Bool), new Block([new Declare("made", other, made)]), new ReturnValue(null)) };
		var method = new MethodDecl("Make", [], IrType.Void, true, false, false, body);
		var unit = new LoweredUnit("code", [new ClassDecl("Sample", true, [], [], [method])], [], new Dictionary<string, IReadOnlyList<Import>> { ["Sample"] = [] });

		var rewritten = new NameEveryNew().Rewrite(unit);

		(rewritten.Classes[0].Methods[0].Body is [IfElse { Then: Block { Statements: [Declare { Value: New { Constructor: "made", Arguments: [Literal { Value: 1 }] } }] }, Else: ReturnValue { Value: null } }])
			.Should().BeTrue();
		rewritten.Classes[0].Identifier.Should().Be("Sample");
		ReferenceEquals(rewritten.Imports, unit.Imports).Should().BeTrue();
		made.Constructor.Should().BeNull();
		ReferenceEquals(unit.Classes[0].Methods[0].Body, body).Should().BeTrue();
	}

	private sealed class NameEveryNew : Rewriter
	{
		public override Expr Rewrite(New node) => base.Rewrite(node with { Constructor = "made" });
	}
}
