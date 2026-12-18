using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>Queue&lt;T&gt;</c>, <c>Stack&lt;T&gt;</c>, <c>ArrayBufferWriter&lt;byte&gt;</c>,
/// <c>Encoding</c> and <c>UTF8Encoding</c>, and <c>Ascii</c>, which the classes of the features <c>queue</c>,
/// <c>stack</c>, <c>array_buffer_writer</c>, <c>utf8_encoding</c> and <c>ascii</c>, C# of the subset, replace in every
/// target: their types, their creation, their members, which are the class's members of the same names, and
/// <c>foreach</c> over a queue or a stack. docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// The feature whose class replaces a type of .NET, <c>queue</c>, <c>stack</c>, <c>array_buffer_writer</c>,
	/// <c>utf8_encoding</c> or <c>ascii</c>, or null for another type. The buffer writer is of bytes only, because the subset
	/// has no span of a type parameter. Every encoding the class makes is UTF-8, so <c>Encoding</c> is the class too, and a
	/// member of another encoding, as <c>Encoding.ASCII</c>, is one the class does not declare.
	/// </summary>
	private static string? ReplacingFeature(ITypeSymbol? type) => type switch
	{
		INamedTypeSymbol { Arity: 1 } named => named.Name switch
		{
			"Queue" when IsCollectionsGeneric(named) => "queue",
			"Stack" when IsCollectionsGeneric(named) => "stack",
			"ArrayBufferWriter" when IsSystemBuffers(named) && named.TypeArguments[0].SpecialType == SpecialType.System_Byte => "array_buffer_writer",
			_ => null,
		},
		INamedTypeSymbol { Name: "Encoding" or "UTF8Encoding", Arity: 0, ContainingType: null } encoding when IsSystemText(encoding) => "utf8_encoding",
		INamedTypeSymbol { Name: "Ascii", Arity: 0, ContainingType: null } ascii when IsSystemText(ascii) => "ascii",
		_ => null,
	};

	private static bool IsSystemBuffers(INamedTypeSymbol type) =>
		type is { ContainingType: null, ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// Whether a type of .NET is one a class of a feature replaces, as <c>Queue&lt;T&gt;</c>.
	/// </summary>
	private static bool IsReplaced(ITypeSymbol? type) => ReplacingFeature(type) is not null;

	/// <summary>
	/// The class of the feature that replaces a type, of the type's type argument when the class is generic, or null when
	/// the run has no such feature. Its unit is the feature's, so <see cref="Owner"/> names it as a class of the feature.
	/// </summary>
	private INamedTypeSymbol? FeatureClass(INamedTypeSymbol replaced)
	{
		if (ReplacingFeature(replaced) is not { } name || !_featureUnits.ContainsKey(name))
			return null;
		var className = $"InauguralSwim.Features.{Feature.ClassName(name)}";
		return Compilation.GetTypeByMetadataName(className + "`1") is { } generic
			? generic.Construct(replaced.TypeArguments[0])
			: Compilation.GetTypeByMetadataName(className);
	}

	/// <summary>
	/// The member of the feature's class that replaces a member of a replaced type, the one of its name and kind, and of its
	/// parameters where the class declares more than one method of the name, or null for a member of another type and for
	/// one the class does not declare, which is refused as a member of .NET.
	/// </summary>
	private ISymbol? FeatureMember(ISymbol member)
	{
		if (IsReplacedStruct(member.ContainingType))
			return StructFeature(member.ContainingType) is { } replaced ? StructMember(member, replaced) : null;
		if (IsSearchValues(member.ContainingType))
			return member is IMethodSymbol { IsStatic: false } searched && SearchValuesFeature() is { } values
				? values.GetMembers(searched.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => !candidate.IsStatic && candidate.Parameters.Length == searched.Parameters.Length)
				: null;
		if (!IsReplaced(member.ContainingType) || FeatureClass(member.ContainingType) is not { } feature)
			return null;
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => feature.InstanceConstructors.FirstOrDefault(made => made.Parameters.Length == constructor.Parameters.Length),
			IMethodSymbol method => feature.GetMembers(method.Name).OfType<IMethodSymbol>().ToList() is [var only] ? only
				: feature.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => candidate.IsStatic == method.IsStatic && SameParameters(candidate, method, feature)),
			IPropertySymbol { IsIndexer: false } property => feature.GetMembers(property.Name).OfType<IPropertySymbol>().FirstOrDefault(),
			_ => null,
		};
	}

	/// <summary>
	/// <c>w.Write(bytes)</c>, <c>BuffersExtensions.Write</c> of a replaced buffer writer, as a call of the feature's
	/// <c>Write</c>, or null for another call.
	/// </summary>
	private Expr? LowerBufferWrite(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { MethodKind: MethodKind.ReducedExtension, Name: "Write", ContainingType: { Name: "BuffersExtensions" } extensions } || !IsSystemBuffers(extensions)
			|| invocation.Expression is not MemberAccessExpressionSyntax { Expression: var writer } || _model.GetTypeInfo(writer).Type is not INamedTypeSymbol type
			|| !IsReplaced(type) || FeatureClass(type)?.GetMembers("Write").OfType<IMethodSymbol>().FirstOrDefault() is not { } write)
			return null;
		return CallOf(invocation, write, IrType.Void);
	}

	/// <summary>The member of a feature that replaces a symbol, or the symbol itself.</summary>
	private ISymbol? FeatureSymbol(ISymbol? symbol) => symbol is not null && FeatureMember(symbol) is { } replaced ? replaced : symbol;

	/// <summary>The type of a replaced type, the feature's class, or a refusal when the run has no such feature.</summary>
	private IrType MapReplaced(INamedTypeSymbol collection, bool nullable, SyntaxNode at)
	{
		if (FeatureClass(collection) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", $"The type {Display(collection)} has no lowering, because the run has no feature {ReplacingFeature(collection)}.");
		return IrType.Int;
	}

	/// <summary>
	/// A call of a member of a replaced type, as a call of the feature's member. <c>TryDequeue</c>, <c>TryPop</c> and
	/// <c>TryPeek</c> take .NET's default of the element type after their out value, which the feature writes when the
	/// collection is empty, because the subset has no default of a type parameter.
	/// </summary>
	private Expr? LowerReplacedCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is { Name: "Add", IsStatic: false } && IsSystemType(method.ContainingType, "HashCode"))
			return LowerHashAdd(invocation, method);
		if (FeatureMember(method) is not IMethodSymbol member)
			return null;
		if (IsSpan(member.ReturnType))
		{
			if (invocation.Parent is ExpressionStatementSyntax)
				return CallOf(invocation, member, IrType.Packed);
			Report(invocation, "span-return", "A call that returns a span is a statement, or a span that the output reads into locals before its statement.");
			return Zero;
		}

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
