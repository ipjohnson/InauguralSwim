using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>Queue&lt;T&gt;</c>, which the class <c>Queue&lt;T&gt;</c> of the feature <c>queue</c>, C#
/// of the subset, replaces in every target: its type, its creation, its members, which are the class's members of the same
/// names, and <c>foreach</c> over it. docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private const string QueueFeature = "queue";

	/// <summary>Whether a type is <c>Queue&lt;T&gt;</c> of .NET.</summary>
	private static bool IsQueue(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 1, Name: "Queue" } named && IsCollectionsGeneric(named);

	/// <summary>
	/// The class of the feature <c>queue</c> of the queue's type argument, or null when the run has no such feature. Its
	/// unit is the feature's, so <see cref="Owner"/> names it as a class of the feature.
	/// </summary>
	private INamedTypeSymbol? QueueClass(INamedTypeSymbol queue) =>
		_featureUnits.ContainsKey(QueueFeature) && compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(QueueFeature)}`1") is { } feature
			? feature.Construct(queue.TypeArguments[0])
			: null;

	/// <summary>
	/// The member of the feature's class that replaces a member of <c>Queue&lt;T&gt;</c>, the one of its name and kind, or
	/// null for a member of another type and for one the class does not declare, which is refused as a member of .NET.
	/// </summary>
	private ISymbol? FeatureMember(ISymbol member)
	{
		if (!IsQueue(member.ContainingType) || QueueClass(member.ContainingType) is not { } feature)
			return null;
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => feature.InstanceConstructors.FirstOrDefault(made => made.Parameters.Length == constructor.Parameters.Length),
			IMethodSymbol method => feature.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(),
			IPropertySymbol { IsIndexer: false } property => feature.GetMembers(property.Name).OfType<IPropertySymbol>().FirstOrDefault(),
			_ => null,
		};
	}

	/// <summary>The type of a queue, the feature's class, or a refusal of <c>Queue&lt;T&gt;</c> when the run has no feature <c>queue</c>.</summary>
	private IrType MapQueue(INamedTypeSymbol queue, bool nullable, SyntaxNode at)
	{
		if (QueueClass(queue) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", $"The type {Display(queue)} has no lowering, because the run has no feature {QueueFeature}.");
		return IrType.Int;
	}

	/// <summary>
	/// A call of a member of a queue, as a call of the feature's member. <c>TryDequeue</c> takes .NET's default of the
	/// element type after its out value, which the feature writes when the queue is empty, because the subset has no
	/// default of a type parameter.
	/// </summary>
	private Expr? LowerQueueCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (FeatureMember(method) is not IMethodSymbol member)
			return null;
		if (member.Name != "TryDequeue")
			return CallOf(invocation, member, ReturnType(member, invocation));
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var value }])
		{
			Report(invocation, "call", "TryDequeue takes its out value without a name.");
			return Zero;
		}

		var receiver = Receiving(invocation.Expression, Receiver(invocation.Expression), member);
		var box = OutArgument(value, member.Parameters[0]);
		return new Call(receiver, Owner(member.ContainingType, invocation), member.Name, [box, AbsentOf(method.ContainingType.TypeArguments[0], invocation)], false, IrType.Bool, Signature(member));
	}

	/// <summary>
	/// <c>foreach</c> over a queue, from its head to its tail, as a <c>for</c> over the indexes of the feature's
	/// <c>At</c>. The queue is read into a local once, as C# reads it, and so is its count, because the body does not
	/// enqueue or dequeue: .NET throws where it does.
	/// </summary>
	private void LowerQueueForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol queue, List<Stmt> into)
	{
		if (QueueClass(queue) is not { } feature)
		{
			MapQueue(queue, false, loop.Expression);
			return;
		}

		var read = LowerValue(loop.Expression);
		var local = new Name(Fresh("q"), read.Type with { Nullable = false });
		into.Add(new Declare(local.Identifier, local.Type, read));
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		var counted = feature.GetMembers("Count").OfType<IPropertySymbol>().First();
		into.Add(new Declare(count.Identifier, IrType.Int, Member(local, counted, loop.Expression)));
		var at = feature.GetMembers("At").OfType<IMethodSymbol>().First();
		var itemType = LocalType(item, loop);
		var body = new List<Stmt>
		{
			new Declare(Rename(item.Name), itemType, new Call(local, Owner(feature, loop.Expression), at.Name, [index], false, Map(at.ReturnType, loop.Expression), Signature(at))),
		};
		LowerStatement(loop.Statement, body);
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block(body)));
	}
}
