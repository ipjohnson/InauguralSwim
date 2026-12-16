using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>Queue&lt;T&gt;</c> and <c>Stack&lt;T&gt;</c>, which the classes <c>Queue&lt;T&gt;</c> and
/// <c>Stack&lt;T&gt;</c> of the features <c>queue</c> and <c>stack</c>, C# of the subset, replace in every target: their
/// types, their creation, their members, which are the class's members of the same names, and <c>foreach</c> over them.
/// docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>The feature whose class replaces a collection of .NET, <c>queue</c> or <c>stack</c>, or null for another type.</summary>
	private static string? ReplacingFeature(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 1 } named && IsCollectionsGeneric(named)
			? named.Name switch
			{
				"Queue" => "queue",
				"Stack" => "stack",
				_ => null,
			}
			: null;

	/// <summary>Whether a type is <c>Queue&lt;T&gt;</c> or <c>Stack&lt;T&gt;</c> of .NET, which a class of a feature replaces.</summary>
	private static bool IsReplaced(ITypeSymbol? type) => ReplacingFeature(type) is not null;

	/// <summary>
	/// The class of the feature that replaces a collection, of the collection's type argument, or null when the run has no
	/// such feature. Its unit is the feature's, so <see cref="Owner"/> names it as a class of the feature.
	/// </summary>
	private INamedTypeSymbol? FeatureClass(INamedTypeSymbol collection) =>
		ReplacingFeature(collection) is { } name && _featureUnits.ContainsKey(name)
		&& Compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(name)}`1") is { } feature
			? feature.Construct(collection.TypeArguments[0])
			: null;

	/// <summary>
	/// The member of the feature's class that replaces a member of a replaced collection, the one of its name and kind, or
	/// null for a member of another type and for one the class does not declare, which is refused as a member of .NET.
	/// </summary>
	private ISymbol? FeatureMember(ISymbol member)
	{
		if (IsTimeSpan(member.ContainingType))
			return TimeSpanFeature() is { } timeSpan ? TimeSpanMember(member, timeSpan) : null;
		if (!IsReplaced(member.ContainingType) || FeatureClass(member.ContainingType) is not { } feature)
			return null;
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => feature.InstanceConstructors.FirstOrDefault(made => made.Parameters.Length == constructor.Parameters.Length),
			IMethodSymbol method => feature.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(),
			IPropertySymbol { IsIndexer: false } property => feature.GetMembers(property.Name).OfType<IPropertySymbol>().FirstOrDefault(),
			_ => null,
		};
	}

	/// <summary>The type of a replaced collection, the feature's class, or a refusal when the run has no such feature.</summary>
	private IrType MapReplaced(INamedTypeSymbol collection, bool nullable, SyntaxNode at)
	{
		if (FeatureClass(collection) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", $"The type {Display(collection)} has no lowering, because the run has no feature {ReplacingFeature(collection)}.");
		return IrType.Int;
	}

	/// <summary>
	/// A call of a member of a replaced collection, as a call of the feature's member. <c>TryDequeue</c>, <c>TryPop</c> and
	/// <c>TryPeek</c> take .NET's default of the element type after their out value, which the feature writes when the
	/// collection is empty, because the subset has no default of a type parameter.
	/// </summary>
	private Expr? LowerReplacedCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (FeatureMember(method) is not IMethodSymbol member)
			return null;
		if (member.Parameters is not [{ RefKind: RefKind.Out }, _])
			return CallOf(invocation, member, ReturnType(member, invocation));
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var value }])
		{
			Report(invocation, "call", $"{member.Name} takes its out value without a name.");
			return Zero;
		}

		var receiver = Receiving(invocation.Expression, Receiver(invocation.Expression), member);
		var box = OutArgument(value, member.Parameters[0]);
		return new Call(receiver, Owner(member.ContainingType, invocation), member.Name, [box, AbsentOf(method.ContainingType.TypeArguments[0], invocation)], false, IrType.Bool, Signature(member));
	}

	/// <summary>
	/// <c>foreach</c> over a replaced collection, in .NET's order, as a <c>for</c> over the indexes of the feature's
	/// <c>At</c>: a queue from its head and a stack from its top. The collection is read into a local once, as C# reads it,
	/// and so is its count, because the body does not add or remove elements: .NET throws where it does.
	/// </summary>
	private void LowerReplacedForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol collection, List<Stmt> into)
	{
		if (FeatureClass(collection) is not { } feature)
		{
			MapReplaced(collection, false, loop.Expression);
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
