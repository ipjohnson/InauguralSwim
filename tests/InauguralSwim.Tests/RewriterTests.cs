namespace InauguralSwim.Tests;

/// <summary>Holds the rewriter of the tree of Ir.cs, which a pass derives from to change only the nodes it overrides.</summary>
public sealed class RewriterTests
{
	[VerifyTest]
	public void ARewriterChangesTheNodesItOverridesAtAnyDepthAndLeavesTheTreeItRead()
	{
		var owner = new TypeReference("Other", "code", false);
		var other = new IrType(Kind.Object, Reference: owner);
		var made = new New(owner, ["Int"], [new Literal(1, IrType.Int)], other);
		var body = new Stmt[] { new IfElse(new Literal(true, IrType.Bool), new Block([new Declare("made", other, made)]), new ReturnValue(null)) };
		var method = new MethodDecl("Make", [], IrType.Void, true, false, false, body);
		var unit = new LoweredUnit("code", [new ClassDecl("Sample", true, [], [], [method])], []);

		var rewritten = new NameEveryNew().Rewrite(unit);

		(rewritten.Classes[0].Methods[0].Body is [IfElse { Then: Block { Statements: [Declare { Value: New { Constructor: "made", Arguments: [Literal { Value: 1 }] } }] }, Else: ReturnValue { Value: null } }])
			.Should().BeTrue();
		rewritten.Classes[0].Identifier.Should().Be("Sample");
		made.Constructor.Should().BeNull();
		ReferenceEquals(unit.Classes[0].Methods[0].Body, body).Should().BeTrue();
	}

	/// <summary>A pass may remove the one reference to a type, and the file that the emitter writes then does not import it.</summary>
	[VerifyTest]
	public void AFileImportsWhatItsTreeNamesAfterTheRewrite()
	{
		var owner = new TypeReference("Other", "below", false);
		var made = new New(owner, [], [], new IrType(Kind.Object, Reference: owner));
		var copy = new Intrinsic(IntrinsicKind.Copy, [], IrType.Void);
		var method = new MethodDecl("Make", [], IrType.Void, true, false, false, [new Evaluate(made), new Evaluate(copy)]);
		var unit = new LoweredUnit("code", [new ClassDecl("Sample", true, [], [], [method])], []);

		var before = new TypeScriptEmitter().Emit(unit.Files().Single());
		var after = new TypeScriptEmitter().Emit(new DropEveryNew().Rewrite(unit).Files().Single());

		before.Should().Contain("import { Other } from '../below/Other.ts';");
		before.Should().Contain("import { arrayCopy } from '../runtime/array_copy.ts';");
		after.Should().NotContain("Other");
		after.Should().Contain("import { arrayCopy } from '../runtime/array_copy.ts';");
	}

	private sealed class DropEveryNew : Rewriter
	{
		public override Expr Rewrite(New node) => new Literal(0, IrType.Int);
	}

	private sealed class NameEveryNew : Rewriter
	{
		public override Expr Rewrite(New node) => base.Rewrite(node with { Constructor = "made" });
	}
}
