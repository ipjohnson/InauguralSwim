using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for lists: <c>List&lt;T&gt;</c> and the interfaces of it that the subset takes, their creation,
/// their indexer, <c>foreach</c> over them and <c>ToArray</c>, and the refusals of what makes a list of another value.
/// The other members of a list are bindings of the built-in binding file. docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// Whether a type is <c>List&lt;T&gt;</c>, <c>IList&lt;T&gt;</c>, <c>IReadOnlyList&lt;T&gt;</c>,
	/// <c>IEnumerable&lt;T&gt;</c> or <c>ImmutableArray&lt;T&gt;</c>, which the output writes as the target's list.
	/// </summary>
	private static bool IsList(ITypeSymbol? type) =>
		(type is INamedTypeSymbol { Arity: 1, Name: "List" or "IList" or "IReadOnlyList" or "IEnumerable" } named && IsCollectionsGeneric(named)) || IsImmutableArray(type);

	/// <summary>
	/// Whether a type is <c>ImmutableArray&lt;T&gt;</c>, a list that no member changes, so a static field may hold one. C#
	/// compares two by their arrays' references, as the output compares two lists.
	/// </summary>
	private static bool IsImmutableArray(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 1, Name: "ImmutableArray" } named
		&& named.ContainingNamespace is { Name: "Immutable", ContainingNamespace: { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>Whether a type is <c>List&lt;T&gt;</c> itself.</summary>
	private static bool IsListClass(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 1, Name: "List" } named && IsCollectionsGeneric(named);

	private static bool IsCollectionsGeneric(INamedTypeSymbol type) =>
		type.ContainingNamespace is { Name: "Generic", ContainingNamespace: { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// A member of <c>List&lt;T&gt;</c> or of the interfaces of it whose members a list's binding gives, whose element type
	/// is the type's argument.
	/// </summary>
	private static bool IsListMember(ISymbol member) =>
		(member.ContainingType is { Arity: 1, Name: "List" or "IList" or "ICollection" or "IReadOnlyList" or "IReadOnlyCollection" } owner && IsCollectionsGeneric(owner))
		|| IsImmutableArray(member.ContainingType);

	private IrType MapList(INamedTypeSymbol list, bool nullable, SyntaxNode at) => IrType.ListOf(Map(list.TypeArguments[0], at), nullable);

	/// <summary>
	/// <c>new List&lt;T&gt;()</c>, an empty list, and <c>new List&lt;T&gt;(capacity)</c>, which only Java keeps, so the
	/// capacity has no side effect. A collection initializer is refused: a list with elements is a collection expression.
	/// </summary>
	private Expr LowerNewList(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var type = TypeOf(creation) with { Nullable = false };
		if (creation.Initializer is not null)
		{
			Report(creation.Initializer, "initializer", "A collection initializer has no lowering. A list with elements is a collection expression, as [a, b].");
			return new ArrayLiteral([], type);
		}

		if (constructor.Parameters.Length == 0 || creation.ArgumentList is not { Arguments: [{ Expression: var capacity }] })
			return new ArrayLiteral([], type);
		if (!IsPure(capacity))
			Report(capacity, "expression", "TypeScript and Dart make a list without its capacity, so the capacity has no side effect.");
		return new NewArray(LowerValue(capacity), type);
	}

	/// <summary>A list with its elements, of a collection expression whose type is a list.</summary>
	private ArrayLiteral LowerListData(ExpressionSyntax syntax, IReadOnlyList<ExpressionSyntax> elements, ITypeSymbol list)
	{
		return new ArrayLiteral([.. elements.Select(LowerCopy)], Map(list, syntax) with { Nullable = false });
	}

	/// <summary>
	/// <c>list.ToArray()</c>, a new array of the list's elements. Java's lists hold boxes, and Java has no stream of chars or
	/// bools to unbox them into an array, so a list of chars or of bools is refused.
	/// </summary>
	private Expr LowerListToArray(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var element = method.ContainingType.TypeArguments[0];
		if (Primitive(element) is Kind.Char or Kind.Bool)
		{
			Report(invocation, "call", $"ToArray of a List<{Display(element)}> has no lowering, because Java has no stream of chars or bools. Copy the list into an array in a loop.");
			return Zero;
		}

		if (IsCopiedStruct(element))
		{
			Report(invocation, "struct-copy", $"ToArray of a List<{Display(element)}> shares its structs with the list in the output, where C# copies them. Copy the list into an array in a loop.");
			return Zero;
		}

		return new Intrinsic(IntrinsicKind.ListToArray, [Receiver(invocation.Expression)], Map(method.ReturnType, invocation));
	}

	/// <summary>
	/// Refuses Contains and IndexOf of a list of doubles, of a value type of the sources or of a class that overrides
	/// Equals, which .NET compares with Equals. The targets compare a double's NaN and -0.0 otherwise, and TypeScript
	/// compares a record and such an object by its reference.
	/// </summary>
	private bool RefuseListSearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Name is not ("Contains" or "IndexOf") || !IsListMember(method))
			return false;
		var element = method.ContainingType.TypeArguments[0];
		if (Primitive(element) != Kind.Double && !IsValueType(element) && !OverridesEquals(element))
			return false;
		Report(
			invocation, "call",
			$"{method.Name} of a list of {Display(element)} compares with .NET's Equals, which the targets do not share for a double's NaN and -0.0 or for a record. Search with == in a loop.");
		return true;
	}

	/// <summary>
	/// Refuses a value that C# converts to a list type and that is not a list, such as an array or a string as an
	/// <c>IEnumerable&lt;T&gt;</c>: every target writes a list type as its list, which the value is not.
	/// </summary>
	private void RefuseListConversion(TypeInfo info, ExpressionSyntax syntax)
	{
		if (!IsList(info.ConvertedType) || info.Type is null or IErrorTypeSymbol || IsList(info.Type))
			return;
		Report(syntax, "type", $"{Display(info.Type)} becomes {Display(info.ConvertedType!)}, which every target writes as its list, and the value is not a list. Make a List<T> of it.");
	}

	/// <summary>
	/// <c>foreach</c> over a list, as a <c>for</c> over its indexes. The list is read into a local once, as C# reads it,
	/// and so is its count, because the body does not add or remove elements: .NET throws where it does.
	/// </summary>
	private void LowerListForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into)
	{
		var read = LowerValue(loop.Expression);
		var list = new Name(Fresh("l"), read.Type with { Nullable = false });
		into.Add(new Declare(list.Identifier, list.Type, read));
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(count.Identifier, IrType.Int, new Length(list)));
		var elementType = list.Type.ElementType();
		var itemType = LocalType(item, loop);
		Expr element = new Element(list, index, elementType);
		if (elementType.Nullable && !itemType.Nullable)
			element = new NonNull(element, itemType);
		var body = new List<Stmt> { new Declare(Rename(item.Name), itemType, element) };
		LowerStatement(loop.Statement, body);
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block(body)));
	}
}
