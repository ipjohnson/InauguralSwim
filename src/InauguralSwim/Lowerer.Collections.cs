using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for lists: <c>List&lt;T&gt;</c> and the interfaces of it that the subset takes, their creation,
/// their indexer, <c>foreach</c> over them and <c>ToArray</c>, and the refusals of what makes a list of another value or
/// of a member whose binding its element type does not suit. The other members of a list are bindings of the built-in
/// binding file. docs/subset/lists.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// Whether a type is <c>List&lt;T&gt;</c>, <c>IList&lt;T&gt;</c>, <c>IReadOnlyList&lt;T&gt;</c>,
	/// <c>ICollection&lt;T&gt;</c>, <c>IReadOnlyCollection&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c>,
	/// <c>ImmutableArray&lt;T&gt;</c> or <c>ReadOnlyCollection&lt;T&gt;</c>, which the output writes as the target's list.
	/// </summary>
	private static bool IsList(ITypeSymbol? type) =>
		(type is INamedTypeSymbol { Arity: 1, Name: "List" or "IList" or "IReadOnlyList" or "ICollection" or "IReadOnlyCollection" or "IEnumerable" } named && IsCollectionsGeneric(named))
		|| IsImmutableArray(type) || IsReadOnlyCollection(type);

	/// <summary>
	/// Whether a type is an interface of .NET that the output writes as its list, as <c>ICollection&lt;T&gt;</c>. Each
	/// value of a list type of the subset is a <c>List&lt;T&gt;</c>, an array, an <c>ImmutableArray&lt;T&gt;</c> or a
	/// <c>ReadOnlyCollection&lt;T&gt;</c>, and each of those implements every such interface of its element type.
	/// </summary>
	private static bool IsListInterface(ITypeSymbol? type) => type is INamedTypeSymbol { TypeKind: TypeKind.Interface } && IsList(type);

	/// <summary>
	/// Whether a type is <c>ReadOnlyCollection&lt;T&gt;</c>, which wraps a list without a copy, so the output writes it as
	/// the list it wraps.
	/// </summary>
	private static bool IsReadOnlyCollection(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 1, Name: "ReadOnlyCollection" } named
		&& named.ContainingNamespace is { Name: "ObjectModel", ContainingNamespace: { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// Whether a type is <c>ImmutableArray&lt;T&gt;</c>, a list that no member changes, so a static field may hold one. C#
	/// compares two by their arrays' references, as the output compares two lists.
	/// </summary>
	private static bool IsImmutableArray(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 1, Name: "ImmutableArray" } named
		&& named.ContainingNamespace is { Name: "Immutable", ContainingNamespace: { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// Whether a type is <c>ImmutableArray&lt;T&gt;.Builder</c>, which the output writes as its list of the array's element
	/// type, because the builder's members that the subset takes are those of a list.
	/// </summary>
	private static bool IsImmutableBuilder(ITypeSymbol? type) => type is INamedTypeSymbol { Name: "Builder", Arity: 0, ContainingType: { } array } && IsImmutableArray(array);

	/// <summary>
	/// <c>ImmutableArray.CreateBuilder&lt;T&gt;()</c>, an empty list, and <c>CreateBuilder&lt;T&gt;(capacity)</c>, which only
	/// Java keeps, as of <c>new List&lt;T&gt;(capacity)</c>. Null for another method.
	/// </summary>
	private Expr? LowerCreateBuilder(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "CreateBuilder", IsStatic: true, ContainingType: { Name: "ImmutableArray", Arity: 0 } owner, ReturnType: var builder }
			|| owner.ContainingNamespace?.ToDisplayString() != "System.Collections.Immutable")
			return null;
		var type = Map(builder, invocation) with { Nullable = false };
		if (invocation.ArgumentList.Arguments is [{ NameColon: null, Expression: var capacity }])
			return new NewArray(Capacity(capacity, "list"), type);
		return new ArrayLiteral([], type);
	}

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
		|| IsImmutableArray(member.ContainingType) || IsReadOnlyCollection(member.ContainingType);

	private IrType MapList(INamedTypeSymbol list, bool nullable, SyntaxNode at) => IrType.ListOf(Map(list.TypeArguments[0], at), nullable);

	/// <summary>
	/// <c>new List&lt;T&gt;()</c>, an empty list, and <c>new List&lt;T&gt;(capacity)</c>, which only Java keeps. A capacity
	/// with a side effect is read into a local before the statement, as <see cref="Capacity"/> gives. A collection
	/// initializer, as <c>new List&lt;T&gt; { a, b }</c>, adds its values in order, as the collection expression
	/// <c>[a, b]</c> does.
	/// </summary>
	private Expr LowerNewList(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var type = TypeOf(creation) with { Nullable = false };
		var capacity = constructor.Parameters.Length == 1 && creation.ArgumentList is { Arguments: [{ Expression: var given }] } ? Capacity(given, "list") : null;
		if (creation.Initializer is { } initializer)
			return new ArrayLiteral([.. Added(initializer).Select(LowerCopy)], type);
		return capacity is null ? new ArrayLiteral([], type) : new NewArray(capacity, type);
	}

	/// <summary>
	/// The capacity a list, a dictionary or a set is made with. The targets make a collection without it, but Java's list,
	/// so a capacity with a side effect is read into a local before the statement, where it runs in C#'s order, and the
	/// collection is made with the local. The rule <c>expression</c> refuses one where that would change what runs first.
	/// </summary>
	private Expr Capacity(ExpressionSyntax capacity, string collection)
	{
		var value = LowerValue(capacity);
		if (IsPure(capacity))
			return value;
		if (_before is null || !Hoists(capacity))
		{
			Report(capacity, "expression", $"The capacity of a {collection} with a side effect is read into a local before its statement, because the targets make it without its capacity, and here that would change what runs first. Read it into a local first.");
			return value;
		}

		var held = new Name(Fresh("c"), IrType.Int);
		_before.Add(new Declare(held.Identifier, IrType.Int, value));
		return held;
	}

	/// <summary>The values a collection initializer of a list or a set adds, each with one Add. Another initializer is refused.</summary>
	private List<ExpressionSyntax> Added(InitializerExpressionSyntax initializer)
	{
		if (initializer.IsKind(SyntaxKind.CollectionInitializerExpression) && initializer.Expressions.All(value => value is not (InitializerExpressionSyntax or AssignmentExpressionSyntax)))
			return [.. initializer.Expressions];
		Report(initializer, "initializer", "The collection initializer of a list or a set adds one value for each element, as { a, b }.");
		return [];
	}

	/// <summary>A list with its elements, of a collection expression whose type is a list.</summary>
	private ArrayLiteral LowerListData(ExpressionSyntax syntax, IReadOnlyList<ExpressionSyntax> elements, ITypeSymbol list)
	{
		return new ArrayLiteral([.. elements.Select(LowerCopy)], Map(list, syntax) with { Nullable = false });
	}

	/// <summary>
	/// A collection expression with a spread, as <c>[a, .. items]</c>, of a list, a set or an array. Its elements and
	/// spreads are read in their order, and a spread adds the elements of a list, a set or an array of the collection's
	/// element type. An array is made as a list, then copied as <c>ToArray</c> copies it. <paramref name="made"/> is the
	/// collection made of it when that is not the expression's own type, as the set <c>FrozenSet.Create</c> makes of a span.
	/// </summary>
	private Expr LowerSpreadData(CollectionExpressionSyntax collection, ITypeSymbol? made = null)
	{
		var target = made ?? MadeType(collection);
		if (ElementOf(target) is not { } element)
		{
			Report(collection, "expression", $"A collection expression with a spread makes a list, a set or an array. A collection of {target?.ToDisplayString() ?? "?"} has no lowering.");
			return Zero;
		}

		if (_arrayData)
			Report(collection, "expression", "A static readonly field's array with elements holds constants, and a spread is not one.");
		if (IsCopiedElement(element))
		{
			Report(collection, "struct-copy", $"A spread of {Display(element)} shares its structs with the collection it reads in the output, where C# copies them. Add the copies in a loop.");
			return Zero;
		}

		RefuseMadeKey(target, collection);
		var type = Map(target, collection) with { Nullable = false };
		var copied = type.Kind == Kind.Array && type.Element is Kind.Long or Kind.Char or Kind.Bool;
		if (copied && !IsCopiedByFeature(element))
		{
			Report(collection, "expression", $"An array of {Display(element)} made with a spread has no lowering, because Java has no stream of them. Make a list, or fill the array in a loop.");
			return Zero;
		}

		var elements = new List<Expr>();
		foreach (var item in collection.Elements)
		{
			if (item is ExpressionElementSyntax single)
			{
				elements.Add(LowerCopy(single.Expression));
				continue;
			}

			if (SpreadOf(((SpreadElementSyntax)item).Expression, item, element, type) is { } spread)
				elements.Add(spread);
		}

		if (copied)
			return PrimitiveListToArray(new ArrayLiteral(elements, IrType.ListOf(type.ElementType())), element, collection);
		return type.Kind == Kind.Array
			? new Intrinsic(IntrinsicKind.ListToArray, [new ArrayLiteral(elements, IrType.ListOf(type.ElementType()))], type)
			: new ArrayLiteral(elements, type);
	}

	/// <summary>
	/// The spread of <paramref name="expression"/> into a collection of <paramref name="type"/>, whose elements are of
	/// <paramref name="element"/>, as <see cref="LowerSpreadData"/> gives it, or null when it is refused.
	/// </summary>
	private Intrinsic? SpreadOf(ExpressionSyntax expression, SyntaxNode at, ITypeSymbol element, IrType type)
	{
		if (DictionarySpread(expression, element) is { } part)
			return new Intrinsic(IntrinsicKind.Spread, [part], part.Type);
		if (SortedSpread(expression, element) is { } sorted)
			return new Intrinsic(IntrinsicKind.Spread, [sorted], sorted.Type);
		var spreadType = _model.GetTypeInfo(expression).Type;
		Expr items;
		if (IsSpan(spreadType) && ((INamedTypeSymbol)spreadType!).TypeArguments[0] is var spanElement && KeepsElements(spanElement, element))
		{
			var span = SpanOf(expression);
			items = new Intrinsic(IntrinsicKind.CopyOfRange, [span.Array, span.Offset, span.Count], span.Array.Type with { Nullable = false });
		}
		else if (ElementOf(spreadType) is { } spreadElement && KeepsElements(spreadElement, element))
		{
			items = LowerValue(expression);
			if (items.Type.Nullable)
				items = new NonNull(items, items.Type with { Nullable = false });
		}
		else
		{
			Report(
				at, "expression",
				$"A spread is of a list, a set, an array, a span, a sorted set, or the keys or the values of a dictionary, whose elements are of {Display(element)}, the collection's element type, or of a class of the sources that derives from it or implements it.");
			return null;
		}

		// An array of objects or strings holds null in the output's type, so its spread is its view as a list of the
		// collection's element type, as C# types its elements.
		if (items.Type.Kind == Kind.Array && items.Type.ElementType().Nullable && !type.ElementType().Nullable)
			items = new Intrinsic(IntrinsicKind.ArrayAsList, [items], IrType.ListOf(type.ElementType()));
		return new Intrinsic(IntrinsicKind.Spread, [items], items.Type);
	}

	/// <summary>
	/// <c>new List&lt;T&gt;(items) { a, b }</c>, a list that copies a collection and then adds the values of its initializer,
	/// which is the list <c>[.. items, a, b]</c>, made in the same order.
	/// </summary>
	private Expr LowerListCopy(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor, ExpressionSyntax items, InitializerExpressionSyntax initializer)
	{
		var type = TypeOf(creation) with { Nullable = false };
		var element = constructor.ContainingType.TypeArguments[0];
		if (IsCopiedElement(element))
		{
			Report(creation, "struct-copy", $"A copy of a list of {Display(element)} shares its structs with the collection it reads in the output, where C# copies them. Add the copies in a loop.");
			return Zero;
		}

		return SpreadOf(items, items, element, type) is { } spread ? new ArrayLiteral([spread, .. Added(initializer).Select(LowerCopy)], type) : Zero;
	}

	/// <summary>
	/// What a spread of a sorted set, or of the keys or the values of a sorted dictionary, adds to a collection of
	/// <paramref name="element"/>: the list the feature's class holds them in, in the order of the keys. Null for another
	/// spread.
	/// </summary>
	private Expr? SortedSpread(ExpressionSyntax spread, ITypeSymbol element)
	{
		var (owner, name) = Unwrap(spread) is MemberAccessExpressionSyntax { Name.Identifier.Text: "Keys" or "Values" } access && IsSortedDictionary(_model.GetTypeInfo(access.Expression).Type)
			? (access.Expression, access.Name.Identifier.Text == "Keys" ? "KeyItems" : "ValueItems")
			: (spread, "Items");
		if (_model.GetTypeInfo(owner).Type is not INamedTypeSymbol collection || !IsSorted(collection) || (name == "Items") == IsSortedDictionary(collection)
			|| FeatureClass(collection) is not { } feature || feature.GetMembers(name).OfType<IPropertySymbol>().FirstOrDefault() is not { } items
			|| !KeepsElements(((INamedTypeSymbol)items.Type).TypeArguments[0], element))
			return null;
		var read = LowerValue(owner);
		if (read.Type.Nullable)
			read = new NonNull(read, read.Type with { Nullable = false });
		return Member(read, items, spread);
	}

	/// <summary>The element type of a list, a set or an array, or null for another type.</summary>
	private static ITypeSymbol? ElementOf(ITypeSymbol? type) => type switch
	{
		IArrayTypeSymbol array => array.ElementType,
		INamedTypeSymbol named when IsList(named) || IsSet(named) => named.TypeArguments[0],
		_ => null,
	};

	/// <summary>
	/// <c>list.ToArray()</c>, a new array of the list's elements. Java's lists hold boxes, and Java has no stream of chars or
	/// bools to unbox them into an array, so a list of chars, bools or longs is copied by the feature list_members. Another
	/// element of those kinds, as an enum of long, is refused.
	/// </summary>
	private Expr LowerListToArray(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var element = method.ContainingType.TypeArguments[0];
		if (Primitive(element) is Kind.Char or Kind.Bool or Kind.Long)
		{
			if (IsCopiedByFeature(element))
				return PrimitiveListToArray(Present(Receiver(invocation.Expression)), element, invocation);
			Report(invocation, "call", $"ToArray of a List<{Display(element)}> has no lowering, because Java has no stream of them. Copy the list into an array in a loop.");
			return Zero;
		}

		if (IsCopiedElement(element))
		{
			Report(invocation, "struct-copy", $"ToArray of a List<{Display(element)}> shares its structs with the list in the output, where C# copies them. Copy the list into an array in a loop.");
			return Zero;
		}

		return new Intrinsic(IntrinsicKind.ListToArray, [Receiver(invocation.Expression)], Map(method.ReturnType, invocation));
	}

	/// <summary>Whether the feature list_members copies a list of a type into an array: a char, a bool or a long.</summary>
	private static bool IsCopiedByFeature(ITypeSymbol element) => element.SpecialType is SpecialType.System_Char or SpecialType.System_Boolean or SpecialType.System_Int64;

	/// <summary>
	/// A new array of the elements of a list of chars, bools or longs, by <c>ToCharArray</c>, <c>ToBoolArray</c> or
	/// <c>ToLongArray</c> of the feature list_members, which copies each element in a loop.
	/// </summary>
	private Expr PrimitiveListToArray(Expr list, ITypeSymbol element, SyntaxNode at)
	{
		var listType = Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!.Construct(element);
		var name = element.SpecialType switch
		{
			SpecialType.System_Char => "ToCharArray",
			SpecialType.System_Boolean => "ToBoolArray",
			_ => "ToLongArray",
		};
		return FeatureMethod("list_members", "List.ToArray", name, Compilation.CreateArrayTypeSymbol(element), [listType], [list], at);
	}

	/// <summary>
	/// <c>Array.AsReadOnly(array)</c>, the array as a list, as C# converts an array to <c>IReadOnlyList&lt;T&gt;</c>: the
	/// array itself in TypeScript and Dart, and a view of it in Java. So it sees the array's later writes, as .NET's
	/// collection does.
	/// </summary>
	private Expr ArrayAsReadOnly(ExpressionSyntax array, IMethodSymbol method, InvocationExpressionSyntax invocation) =>
		new Intrinsic(IntrinsicKind.ArrayAsList, [LowerValue(array)], Map(method.ReturnType, invocation) with { Nullable = false });

	/// <summary>
	/// Whether a method is <c>CollectionExtensions.AddRange</c>, which adds the elements of a span to a list, or
	/// <c>CollectionExtensions.CopyTo</c>, which copies the elements of a list into a span.
	/// </summary>
	private static bool IsSpanListCall(IMethodSymbol method) =>
		method is { Name: "AddRange" or "CopyTo", ContainingType.Name: "CollectionExtensions" } && IsCollectionsGeneric(method.ContainingType)
		&& (method.ReducedFrom ?? method).Parameters is [{ Type: var list }, { Type: var span }] && IsListClass(list) && IsSpan(span);

	/// <summary>
	/// <c>list.AddRange(span)</c> or <c>list.CopyTo(span)</c> of <c>CollectionExtensions</c>, a statement of its own. AddRange
	/// is a loop that adds each element of the span in its order with the list's Add. CopyTo throws
	/// <c>ArgumentException</c> where the span is shorter than the list, as .NET does before it copies anything, and is
	/// then a loop that writes each element of the list to the span's array from its offset. The list, the span's array, its
	/// offset and its length are read into locals once, as C# reads them, before the loop. <paramref name="read"/> is the
	/// list of <c>list?.AddRange(span)</c>, which the <c>?.</c> has read.
	/// </summary>
	private void LowerSpanListCall(InvocationExpressionSyntax invocation, IMethodSymbol method, List<Stmt> into, Expr? read = null)
	{
		var plain = method.ReducedFrom?.Construct([.. method.TypeArguments]) ?? method;
		var arguments = invocation.ArgumentList.Arguments;
		List<ExpressionSyntax> given = [.. arguments.Select(argument => argument.Expression)];
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			given.Insert(0, access.Expression);
		if (given.Count != (read is null ? 2 : 1) || arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{method.Name} of a span takes the list and the span in order, without names.");
			return;
		}

		var element = plain.TypeArguments[0];
		var copies = method.Name == "CopyTo";
		if (IsCopiedStruct(element))
		{
			Report(
				invocation, "struct-copy",
				$"{method.Name} of a span of {Display(element)} shares its structs with the {(copies ? "list" : "span")} in the output, where C# copies them. {(copies ? "Write" : "Add")} the copies in a loop.");
			return;
		}

		var listType = (INamedTypeSymbol)plain.Parameters[0].Type;
		var add = listType.GetMembers("Add").OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == 1);
		if (!copies && bindings.Of(add) is null)
		{
			Report(invocation, "call", "AddRange of a span calls the list's Add, which has no binding.");
			return;
		}

		Expr Local(Expr value, string suffix)
		{
			if (IsName(value) || value is Literal)
				return value;
			var held = new Name(Fresh(suffix), value.Type with { Nullable = false });
			into.Add(new Declare(held.Identifier, held.Type, value));
			return held;
		}

		var lowered = read ?? LowerValue(given[0]);
		var list = Local(lowered.Type.Nullable ? new NonNull(lowered, lowered.Type with { Nullable = false }) : lowered, "l");
		var span = SpanOf(given[^1]);
		var array = Local(span.Array, "a");
		var offset = Local(span.Offset, "o");
		var count = Local(span.Count, "n");
		var index = new Name(Fresh("i"), IrType.Int);
		var elementType = list.Type.ElementType();
		Stmt body;
		Expr end;
		if (copies)
		{
			var length = new Name(Fresh("c"), IrType.Int);
			into.Add(new Declare(length.Identifier, IrType.Int, new Length(list)));
			var tooShort = Compilation.GetTypeByMetadataName("System.ArgumentException")!;
			into.Add(new IfElse(new Binary(BinaryOp.Greater, length, count, false, IrType.Bool), new Throw("ArgumentException: Destination is too short.", BoundError(tooShort)), null));
			var slotType = array.Type.ElementType();
			Expr item = new Element(list, index, elementType);
			if (MayHoldStruct(element))
				item = new Intrinsic(IntrinsicKind.CopyValue, [item], item.Type);
			body = new Evaluate(new Assign(new Element(array, Add(offset, index), slotType), item, slotType));
			end = length;
		}
		else
		{
			Expr value = new Element(array, Add(offset, index), array.Type.ElementType());
			if (value.Type.Nullable && !elementType.Nullable)
				value = new NonNull(value, elementType);
			if (MayHoldStruct(element))
				value = new Intrinsic(IntrinsicKind.CopyValue, [value], value.Type);
			body = new Evaluate(LowerBound(invocation, add, list, [value], bindings.Of(add)!, IrType.Void));
			end = count;
		}

		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, end, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block([body])));
	}

	/// <summary>
	/// <c>a?.AddRange(span);</c>, <c>a?.List.AddRange(span);</c> and <c>a?.CopyTo(span);</c>, a statement whose object may
	/// be null, as the loop of <see cref="LowerSpanListCall"/> in an <c>if</c> of the object not being null, which also holds
	/// the locals that a call of the span reads. The object is read twice, so it has no side effect. False for another
	/// statement.
	/// </summary>
	private bool LowerConditionalSpanListCall(ConditionalAccessExpressionSyntax access, List<Stmt> into)
	{
		if (access.WhenNotNull is not InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax or MemberAccessExpressionSyntax } invocation
			|| _model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method || !IsSpanListCall(method))
			return false;
		if (!IsPure(access.Expression))
			Report(access.Expression, "expression", "The object of ?. is written twice in the output, so it has no side effect.");
		var lowered = LowerValue(access.Expression);
		var receiver = lowered is NonNull { Operand: var operand } ? operand : lowered;
		var present = receiver.Type.Nullable ? new NonNull(receiver, receiver.Type with { Nullable = false }) : receiver;
		var body = new List<Stmt>();
		var (outer, outerType) = (_conditional, _conditionalType);
		(_conditional, _conditionalType) = (present, _model.GetTypeInfo(access.Expression).Type);
		Branch(invocation, body, _ =>
		{
			LowerSpanListCall(invocation, method, body, invocation.Expression is MemberBindingExpressionSyntax ? present : null);
			return true;
		});
		(_conditional, _conditionalType) = (outer, outerType);
		into.Add(new IfElse(new Binary(BinaryOp.NotEqual, receiver, new NullLiteral(receiver.Type with { Nullable = true }), false, IrType.Bool), new Block(body), null));
		return true;
	}

	/// <summary>
	/// <c>Contains</c> or <c>IndexOf</c> of a list of a record, a readonly struct or a class of the sources that overrides
	/// <c>Equals</c>, which .NET compares with the element's <c>Equals</c>: <c>FindIndex</c> of the feature list_members with
	/// a lambda that compares each element that is not null with the value, as its <c>equals</c>. A value with a side effect
	/// is read into a local before the statement, so it is read once. Null for another call.
	/// </summary>
	private Expr? LowerListValueSearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "Contains" or "IndexOf", Parameters.Length: 1 } || !IsListMember(method) || invocation.Expression is not MemberAccessExpressionSyntax access
			|| invocation.ArgumentList.Arguments is not [{ Expression: var value }])
			return null;
		var element = method.ContainingType.TypeArguments[0];
		if (!IsValueType(element) && !OverridesEquals(element))
			return null;
		if (_model.GetTypeInfo(value).Nullability.FlowState != NullableFlowState.NotNull)
		{
			Report(value, "call", $"{method.Name} of a list of {Display(element)} compares with the value's fields, so the value is not null here.");
			return Zero;
		}

		var list = LowerValue(access.Expression);
		var held = LowerValue(value);
		if (!IsPure(value))
		{
			if (_before is null || !Hoists(invocation))
			{
				Report(value, "call", $"The value that {method.Name} of a list of {Display(element)} finds has a side effect, so it is read into a local before the statement, and here that would change what runs first.");
				return Zero;
			}

			if (!IsPure(access.Expression))
			{
				var heldList = new Name(Fresh("l"), list.Type with { Nullable = false });
				_before.Add(new Declare(heldList.Identifier, heldList.Type, list));
				list = heldList;
			}

			var local = new Name(Fresh("v"), held.Type with { Nullable = false });
			_before.Add(new Declare(local.Identifier, local.Type, held));
			held = local;
		}

		var type = Map(element, invocation);
		var each = new Name(Fresh("e"), type);
		Expr test = new ValueEquals(type.Nullable ? new NonNull(each, type with { Nullable = false }) : each, held);
		if (type.Nullable)
			test = new Binary(BinaryOp.And, new Binary(BinaryOp.NotEqual, each, new NullLiteral(type), false, IrType.Bool), test, false, IrType.Bool);
		var predicate = Compilation.GetTypeByMetadataName("System.Predicate`1")!.Construct(element);
		var match = new Lambda([new Parameter(each.Identifier, type)], IrType.Bool, [new ReturnValue(test)], Map(predicate, invocation));
		var found = ListMembersCall("FindIndex", [list, match], type);
		return method.Name == "IndexOf" ? found : new Binary(BinaryOp.GreaterOrEqual, found, Zero, false, IrType.Bool);
	}

	/// <summary>
	/// A call of the generic method of the feature list_members of a name, of the list's element type, which gives an int,
	/// or <paramref name="returns"/>.
	/// </summary>
	private Call ListMembersCall(string name, List<Expr> arguments, IrType element, IrType? returns = null)
	{
		var feature = compilations.Features.GetSymbolsWithName(Feature.ClassName("list_members"), SymbolFilter.Type).OfType<INamedTypeSymbol>().First(found => found.ContainingType is null);
		var method = feature.GetMembers(name).OfType<IMethodSymbol>().First();
		return new Call(null, new TypeReference(Joined(feature), "list_members", false, Feature: "list_members"), method.Name, arguments, false, returns ?? IrType.Int, Signature(method))
		{
			TypeArguments = [element],
		};
	}

	/// <summary>
	/// <c>list.Capacity = value</c>, a call of <c>SetCapacity</c> of the feature list_members, which keeps nothing and throws
	/// where .NET's setter does, and gives the value, as the assignment does. A compound assignment reads the capacity, and
	/// the capacity of another collection or of a StringBuilder has no setter of the feature, so <see cref="RefuseCapacity"/>
	/// refuses them. Null for an assignment of another target.
	/// </summary>
	private Expr? LowerCapacityWrite(AssignmentExpressionSyntax assignment)
	{
		if (Unwrap(assignment.Left) is not MemberAccessExpressionSyntax access || _model.GetSymbolInfo(access).Symbol is not IPropertySymbol { Name: "Capacity" } property
			|| IsSource(property) || bindings.Of(property) is not null)
			return null;
		if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) || !IsListClass(property.ContainingType))
		{
			RefuseCapacity(assignment.Left, property);
			return Zero;
		}

		var list = LowerValue(access.Expression);
		if (list.Type.Nullable)
			list = new NonNull(list, list.Type with { Nullable = false });
		return ListMembersCall("SetCapacity", [list, LowerValue(assignment.Right)], Map(property.ContainingType.TypeArguments[0], assignment));
	}

	/// <summary>
	/// Refuses a read of the <c>Capacity</c> of a collection or a <c>StringBuilder</c> of .NET, which is the room .NET has
	/// allocated. It grows by .NET's own steps, and no target's list, map or builder has one, so no target gives .NET's value.
	/// </summary>
	private void RefuseCapacity(SyntaxNode at, IPropertySymbol capacity) =>
		Report(
			at, "member",
			$"{capacity.ContainingType.Name}.Capacity is the room .NET has allocated, which grows by .NET's own steps, and no target has one, so no target gives .NET's value. "
			+ "Count what it holds instead, as Count or Length, or leave the code that reads it out of the targets with [DotNetOnly].");

	/// <summary>
	/// <c>Contains</c>, <c>IndexOf</c> and <c>Remove</c> of a list of doubles, which .NET compares with <c>double.Equals</c>:
	/// <c>IndexOfDouble</c> and <c>RemoveDouble</c> of the feature list_members, which find NaN where NaN is and -0.0 where
	/// 0.0 is. TypeScript's <c>includes</c>, Dart's <c>contains</c> and Java's <c>contains</c> each differ from .NET on one
	/// of those. The list is the object of <c>d.Contains(v)</c> or of <c>d?.Contains(v)</c>, and the value may be named.
	/// Null for another call, which <see cref="RefuseListSearch"/> refuses.
	/// </summary>
	private Expr? LowerDoubleListSearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "Contains" or "IndexOf" or "Remove", Parameters.Length: 1 } || !IsListMember(method)
			|| method.ContainingType.TypeArguments[0].SpecialType != SpecialType.System_Double || (method.Name == "Remove" && method.ReturnType.SpecialType != SpecialType.System_Boolean)
			|| invocation.Expression is not (MemberAccessExpressionSyntax or MemberBindingExpressionSyntax) || invocation.ArgumentList.Arguments is not [{ Expression: var value }])
			return null;
		var number = Compilation.GetSpecialType(SpecialType.System_Double);
		var listType = Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!.Construct(number);
		List<Expr> arguments = [Present(Receiver(invocation.Expression)), LowerValue(value)];
		if (method.Name == "Remove")
			return FeatureMethod("list_members", "List.Remove", "RemoveDouble", Compilation.GetSpecialType(SpecialType.System_Boolean), [listType, number], arguments, invocation);
		var found = FeatureMethod("list_members", $"List.{method.Name}", "IndexOfDouble", Compilation.GetSpecialType(SpecialType.System_Int32), [listType, number], arguments, invocation);
		return method.Name == "IndexOf" ? found : new Binary(BinaryOp.GreaterOrEqual, found, Zero, false, IrType.Bool);
	}

	/// <summary>
	/// Refuses Contains, IndexOf and Remove of a list of tuples, of a value type of the sources or of a class that overrides
	/// Equals, which .NET compares with Equals, and TypeScript compares by its reference, and Remove of a list of records,
	/// readonly structs and such classes, whose Contains and IndexOf <see cref="LowerListValueSearch"/> lowers. Of a list of
	/// doubles, a form that <see cref="LowerDoubleListSearch"/> does not take is refused, because the targets' own search
	/// does not find NaN or -0.0 as .NET does.
	/// </summary>
	private bool RefuseListSearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Name is not ("Contains" or "IndexOf" or "Remove") || !IsListMember(method))
			return false;
		var element = method.ContainingType.TypeArguments[0];
		if (Primitive(element) != Kind.Double && !IsValueType(element) && !OverridesEquals(element) && !IsTuple(element) && !IsKeyValuePair(element))
			return false;
		Report(
			invocation, "call",
			$"{method.Name} of a list of {Display(element)} compares with .NET's Equals, which the targets do not share for a double's NaN and -0.0, a record or a tuple. Search with == in a loop.");
		return true;
	}

	/// <summary>
	/// <c>list.Sort()</c> of an element that <see cref="IsListSortKey"/> takes but an int, as <c>Sort</c> with the comparison
	/// of .NET's default comparer of it, and <c>list.Sort(comparer)</c> of strings by <c>StringComparer.Ordinal</c>, as
	/// <c>Sort</c> with the comparison of <c>CompareOrdinal</c>. The list's binding of <c>Sort(Comparison&lt;T&gt;)</c> writes
	/// the target's own sort. Each comparison finds two elements equal only when they are the same value, so the order that
	/// .NET's sort, which is not stable, gives elements that compare equal cannot be seen. Null for another call.
	/// </summary>
	private Expr? LowerListSort(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Name != "Sort" || !IsListClass(method.ContainingType) || invocation.Expression is not MemberAccessExpressionSyntax)
			return null;
		var list = method.ContainingType;
		var element = list.TypeArguments[0];
		var comparison = Compilation.GetTypeByMetadataName("System.Comparison`1")!.Construct(element);
		Lambda? compare;
		if (method.Parameters is [] && Primitive(element) != Kind.Int && IsListSortKey(element))
		{
			compare = SortedComparison(element, comparison, invocation);
		}
		else if (method.Parameters is [{ Type.Name: "IComparer" }] && invocation.ArgumentList.Arguments is [{ Expression: var comparer }])
		{
			if (element.NullableAnnotation == NullableAnnotation.Annotated)
			{
				Report(invocation, "call", $"Sort of a List<{Display(element)}?> by a comparer has no lowering, because the comparison the output writes takes no null.");
				return Zero;
			}

			// The target's own sort orders the elements that a comparer of the sources finds equal otherwise than .NET's.
			if (SourceCompare(_model.GetTypeInfo(comparer).Type, element) is not null)
			{
				Report(comparer, "call", $"Sort of a List<{Display(element)}> by a comparer of the sources has no lowering, because the target's own sort orders the elements it finds equal otherwise than .NET's. Sort an array of them with Array.Sort.");
				return Zero;
			}

			compare = ComparerComparison(comparer, element, comparison, invocation, [((MemberAccessExpressionSyntax)invocation.Expression).Expression]);
			if (compare is null)
				return Zero;
		}
		else
		{
			return null;
		}

		var sort = list.GetMembers("Sort").OfType<IMethodSymbol>().First(candidate => candidate.Parameters is [{ Type: INamedTypeSymbol { Name: "Comparison" } }]);
		if (bindings.Of(sort) is not { } bound)
		{
			Report(invocation, "call", "Sort of a list calls its Sort with a comparison, which has no binding.");
			return Zero;
		}

		return LowerBound(invocation, sort, Receiver(invocation.Expression), [compare], bound, IrType.Void);
	}

	/// <summary>
	/// Refuses the members of a list whose binding the element type does not suit: <c>Sort()</c> of elements other than
	/// ints that <see cref="LowerListSort"/> does not take, which .NET orders by its default comparer and no target's own sort
	/// orders a double's NaN and -0.0, a string or a record as it does; and <c>Find</c>, <c>FindLast</c>, <c>FindAll</c>, <c>GetRange</c>, <c>InsertRange</c> and <c>ConvertAll</c> of structs that are not
	/// readonly, which C# copies into what they give and the output shares.
	/// </summary>
	private bool RefuseListCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (!IsListClass(method.ContainingType))
			return false;
		var element = method.ContainingType.TypeArguments[0];
		if (method is { Name: "Sort", Parameters: [] } && Primitive(element) != Kind.Int)
		{
			Report(
				invocation, "call",
				element.SpecialType == SpecialType.System_String
					? "Sort() of a List<string> orders the strings by the current culture, which no target does. Pass StringComparer.Ordinal, as Sort(StringComparer.Ordinal)."
					: $"Sort() of a List<{Display(element)}> has no lowering, because .NET orders it by a comparer that the targets do not share, or moves elements that compare equal and differ, as -0.0 and 0.0, where the targets do not. Pass a comparison, as Sort((a, b) => a.CompareTo(b)).");
			return true;
		}

		if (method.Name is "Find" or "FindLast" or "FindAll" or "GetRange" or "InsertRange" or "ConvertAll" && IsCopiedElement(element))
		{
			Report(invocation, "struct-copy", $"{method.Name} of a List<{Display(element)}> shares its structs with the list in the output, where C# copies them. Copy the elements in a loop.");
			return true;
		}

		return false;
	}

	/// <summary>
	/// <c>Find</c> and <c>FindLast</c> of a list of values, which give .NET's default of the element type where nothing
	/// matches: <c>FindOr</c> and <c>FindLastOr</c> of the feature list_members, which give that default, as 0, false, the
	/// zero of a struct or a tuple of each element's default. A tuple or a KeyValuePair of a reference that is not null has no
	/// default in Dart, whose tuple type holds no null there, so it is refused. A struct that is not readonly is left to
	/// <see cref="RefuseListCall"/>. Null for another call.
	/// </summary>
	private Expr? LowerListFindValue(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "Find" or "FindLast", Parameters.Length: 1 } || !IsListClass(method.ContainingType)
			|| invocation.Expression is not MemberAccessExpressionSyntax || invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var match }])
			return null;
		var element = method.ContainingType.TypeArguments[0];
		if (element.IsReferenceType || IsCopiedElement(element))
			return null;
		if (FoundDefault(element, invocation) is not { } none)
		{
			Report(
				invocation, "call",
				$"{method.Name} of a List<{Display(element)}> gives .NET's default where nothing matches, which holds null in an element that is not null, and Dart's tuple holds no null there. "
				+ $"Search with {method.Name}Index, and read the element where the index is not -1.");
			return Zero;
		}

		var type = Map(element, invocation);
		return ListMembersCall(method.Name + "Or", [Present(Receiver(invocation.Expression)), LowerValue(match), none], type, type);
	}

	/// <summary>
	/// .NET's default of a value that <c>Find</c> gives where nothing matches: 0, false, <c>'\0'</c>, the zero of a struct,
	/// or a tuple or a KeyValuePair of each element's default. Null where the output has no form of it: a tuple or a pair
	/// of a reference that is not null, or a struct without a zero.
	/// </summary>
	private Expr? FoundDefault(ITypeSymbol type, SyntaxNode at) => type switch
	{
		INamedTypeSymbol { IsTupleType: true } tuple => TupleZero(tuple, at),
		INamedTypeSymbol pair when IsKeyValuePair(pair) => pair.TypeArguments.All(HoldsZero)
			? new TupleNew([.. pair.TypeArguments.Select(part => AbsentOf(part, at))], Map(pair, at) with { Nullable = false })
			: null,
		_ when type.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64 or SpecialType.System_Double or SpecialType.System_Char or SpecialType.System_Boolean
			|| type.TypeKind == TypeKind.Enum => AbsentOf(type, at),
		_ => ZeroOf(type, at),
	};

	/// <summary>
	/// <c>(List&lt;T&gt;)items</c> of a list interface of the same element type, as <c>IReadOnlyList&lt;T&gt;</c>: the value
	/// itself, because every target writes <c>List&lt;T&gt;</c> and its interfaces as one type. .NET throws
	/// <c>InvalidCastException</c> where the value is an array, an <c>ImmutableArray&lt;T&gt;</c> or a
	/// <c>ReadOnlyCollection&lt;T&gt;</c>, and the output does not check it. Null for another cast.
	/// </summary>
	private Expr? LowerListCast(CastExpressionSyntax cast, Expr operand) =>
		_model.GetTypeInfo(cast).Type is INamedTypeSymbol to && IsListClass(to) && _model.GetTypeInfo(cast.Expression).Type is INamedTypeSymbol from
		&& IsListInterface(from) && IsOneType(from.TypeArguments[0], to.TypeArguments[0])
			? operand
			: null;

	/// <summary>
	/// A set, or the keys, the values or the pairs of a dictionary, that C# converts to a list type where a constructor of a
	/// list or a set, or <c>AddRange</c> of a list, copies it at once, as <c>new List&lt;string&gt;(map.Keys)</c>: a new list
	/// of a spread of it, which the call copies, in the collection's order. Null for another value.
	/// </summary>
	private Expr? CopiedCollection(ExpressionSyntax syntax, TypeInfo info)
	{
		if (!IsList(info.ConvertedType) || info.Type is null or IErrorTypeSymbol or IArrayTypeSymbol || IsList(info.Type) || !IsCopiedAtOnce(syntax))
			return null;
		var to = (INamedTypeSymbol)info.ConvertedType!;
		var element = to.TypeArguments[0];
		Expr? items = DictionarySpread(syntax, element);
		if (items is null && IsSet(info.Type) && ElementOf(info.Type) is { } held && KeepsElements(held, element))
			items = Present(LowerCore(syntax));
		return items is null ? null : new ArrayLiteral([new Intrinsic(IntrinsicKind.Spread, [items], items.Type)], Map(to, syntax) with { Nullable = false });
	}

	/// <summary>
	/// Whether an expression is the first argument of a constructor of a list or a set, or of <c>AddRange</c> of a list, of
	/// a collection that the call copies when it runs.
	/// </summary>
	private bool IsCopiedAtOnce(ExpressionSyntax syntax) =>
		syntax.Parent is ArgumentSyntax { NameColon: null, Parent: ArgumentListSyntax list } argument && list.Arguments[0] == argument
		&& list.Parent switch
		{
			BaseObjectCreationExpressionSyntax creation => _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters: [{ Type: var first }, ..] } constructor
				&& (IsListClass(constructor.ContainingType) || IsSet(constructor.ContainingType)) && IsList(first),
			InvocationExpressionSyntax invocation => _model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "AddRange", Parameters: [{ Type: var first }] } method
				&& IsListClass(method.ContainingType) && IsList(first),
			_ => false,
		};

	/// <summary>
	/// <c>Array.Exists</c>, <c>Array.TrueForAll</c> and <c>Array.Reverse</c> of a whole array or of a run of it: the binding
	/// of the list's member of that name on the array's view as a list, which <see cref="ArrayAsReadOnly"/> gives. The view reads and writes the
	/// array, so Reverse reverses the array, and each member calls its predicate as the list's does.
	/// </summary>
	private Expr ArrayAsListCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var arguments = invocation.ArgumentList.Arguments;
		int[] counts = method.Name == "Reverse" ? [1, 3] : [2];
		if (method is not { IsGenericMethod: true, TypeArguments: [var element] } || !counts.Contains(arguments.Count) || arguments.Any(argument => argument.NameColon is not null))
		{
			Report(
				invocation, "call",
				method.Name == "Reverse"
					? "Array.Reverse reverses an array of one dimension, whole or a run of it, of its array, index and length in order, without names."
					: $"Array.{method.Name} takes the array and the predicate in order, without names.");
			return Zero;
		}

		var list = Compilation.GetTypeByMetadataName("System.Collections.Generic.List`1")!.Construct(element);
		var member = list.GetMembers(method.Name).OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == arguments.Count - 1);
		if (bindings.Of(member) is not { } bound)
		{
			Report(invocation, "call", $"Array.{method.Name} calls the list's {method.Name}, which has no binding.");
			return Zero;
		}

		var lowered = Arguments(invocation.ArgumentList, method, invocation);
		var view = new Intrinsic(IntrinsicKind.ArrayAsList, [Present(lowered[0])], IrType.ListOf(Map(element, invocation)));
		return LowerBound(invocation, member, view, [.. lowered.Skip(1)], bound, Map(method.ReturnType, invocation));
	}

	/// <summary>
	/// A value that C# converts to a list type: an array as a list of its elements, which sees the array's later writes, and
	/// a list as a list of a base type or an interface of its elements by variance. Each element is the same value in the
	/// list it becomes, so an array of arrays as a list of lists is refused, as is any other value that is not a list, such
	/// as a string as an <c>IEnumerable&lt;char&gt;</c>.
	/// </summary>
	private Expr ConvertToList(Expr value, TypeInfo info, ExpressionSyntax syntax)
	{
		if (!IsList(info.ConvertedType) || info.Type is null or IErrorTypeSymbol || IsCopiedByToFrozenDictionary(syntax)
			|| IsCopiedByDictionaryConstructor(syntax) || IsOneType(info.Type, info.ConvertedType!))
			return value;
		var to = (INamedTypeSymbol)info.ConvertedType!;
		if (info.Type is IArrayTypeSymbol { IsSZArray: true } array)
		{
			if (KeepsElements(array.ElementType, to.TypeArguments[0]))
				return new Intrinsic(IntrinsicKind.ArrayAsList, [value], Map(to, syntax) with { Nullable = value.Type.Nullable });
			Report(syntax, "type", $"{Display(info.Type)} becomes {Display(to)}, whose elements are not the array's: every target writes an array of arrays as an array, and a list type as its list. Make a List<T> of it.");
			return value;
		}

		if (ReadOnlyBaseOf(info.Type) is { } wrapping && IsReadOnlyCollection(wrapping))
		{
			if (IsOneType(wrapping.TypeArguments[0], to.TypeArguments[0]))
				return value;
			Report(syntax, "type", $"{Display(info.Type)} becomes {Display(to)}, a list of other elements than its own. A class that extends ReadOnlyCollection<T> converts to a list type of T.");
			return value;
		}

		if (!IsList(info.Type))
		{
			Report(
				syntax, "type",
				IsSet(info.Type) || IsDictionary(info.Type) || info.Type is INamedTypeSymbol { Name: "KeyCollection" or "ValueCollection" }
					? $"{Display(info.Type)} becomes {Display(to)}, a view in .NET that sees the collection's later changes, and every target writes {Display(to)} as its list, which would be a copy. "
						+ "Make a List<T> of it where it is read, as new List<T>(collection), which the output copies as .NET does."
					: $"{Display(info.Type)} becomes {Display(to)}, which every target writes as its list, and the value is not a list. Make a List<T> of it.");
			return value;
		}

		var from = (INamedTypeSymbol)info.Type;
		if (from.AllInterfaces.Any(type => IsOneType(type, to)))
			return value;
		if (KeepsElements(from.TypeArguments[0], to.TypeArguments[0]))
			return new Intrinsic(IntrinsicKind.ListAsBaseList, [value], Map(to, syntax) with { Nullable = value.Type.Nullable });
		Report(syntax, "type", $"{Display(from)} becomes {Display(to)} by variance, whose elements are not the list's: every target writes an array as an array, and a list type as its list. Make a List<T> of the elements.");
		return value;
	}

	/// <summary>
	/// Whether an element of one type is the same value as an element of another that C# converts it to by the covariance
	/// of an array or a list: the same type, a class or an interface of the sources that the type derives from or
	/// implements, or a list type that a list converts to.
	/// </summary>
	private static bool KeepsElements(ITypeSymbol from, ITypeSymbol to)
	{
		if (IsOneType(from, to))
			return true;
		if (IsList(from) && IsList(to))
			return KeepsElements(((INamedTypeSymbol)from).TypeArguments[0], ((INamedTypeSymbol)to).TypeArguments[0]);

		if (!from.IsReferenceType || from is IArrayTypeSymbol || !IsSource(to))
			return false;
		for (var extended = from.BaseType; extended is not null; extended = extended.BaseType)
		{
			if (IsOneType(extended, to))
				return true;
		}

		return from.AllInterfaces.Any(type => IsOneType(type, to));
	}

	/// <summary>
	/// Whether two types are one type to C#, which converts between them by identity: their tuples may name their
	/// elements differently, which the output does not write.
	/// </summary>
	private static bool IsOneType(ITypeSymbol first, ITypeSymbol second) => (first, second) switch
	{
		(INamedTypeSymbol { IsTupleType: true } one, INamedTypeSymbol { IsTupleType: true } other) =>
			one.TupleElements.Length == other.TupleElements.Length && one.TupleElements.Zip(other.TupleElements).All(pair => IsOneType(pair.First.Type, pair.Second.Type)),
		(INamedTypeSymbol { IsGenericType: true } one, INamedTypeSymbol { IsGenericType: true } other) =>
			SymbolEqualityComparer.Default.Equals(one.OriginalDefinition, other.OriginalDefinition)
			&& (one.ContainingType is null || IsOneType(one.ContainingType, other.ContainingType!))
			&& one.TypeArguments.Zip(other.TypeArguments).All(pair => IsOneType(pair.First, pair.Second)),
		(IArrayTypeSymbol one, IArrayTypeSymbol other) => one.Rank == other.Rank && IsOneType(one.ElementType, other.ElementType),
		_ => SymbolEqualityComparer.Default.Equals(first, second),
	};

	/// <summary>
	/// <c>foreach</c> over a list, as a <c>for</c> over its indexes. The list is read into a local once, as C# reads it,
	/// and so is its count, because the body does not add or remove elements: .NET throws where it does. An item that is a
	/// tuple is a local for each element, read from the element held in a local of its own.
	/// </summary>
	private void LowerListForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into)
	{
		var itemType = LocalType(item, loop);
		IndexedForEach(loop.Expression, (list, index) =>
		{
			var elementType = list.Type.ElementType();
			if (IsTuple(item.Type) && elementType.Kind == Kind.Tuple)
			{
				var held = new Name(Fresh("e"), elementType with { Nullable = false });
				List<Stmt> start = [new Declare(held.Identifier, held.Type, new Element(list, index, elementType))];
				TupleLocalOf(item, held, start);
				return start;
			}

			Expr element = new Element(list, index, elementType);
			if (elementType.Nullable && !itemType.Nullable)
				element = new NonNull(element, itemType);
			return [new Declare(Rename(item.Name), itemType, element)];
		}, loop.Statement, into);
	}

	private const string Deconstructs =
		"foreach deconstructs the pairs of a dictionary, the tuples of a set, a list or an array, the KeyValuePairs of a list or an array, or the positional records of a list or an array.";

	/// <summary><c>foreach</c> over a string, as a <c>for</c> over its indexes, of each char.</summary>
	private void LowerStringForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into) =>
		IndexedForEach(loop.Expression, (text, index) => [new Declare(Rename(item.Name), IrType.Char, new CharAt(text, index))], loop.Statement, into);

	/// <summary>
	/// <c>foreach (var (a, b) in list)</c> over a list or an array of tuples or of positional records, as a <c>for</c>
	/// over its indexes that deconstructs each element at the start of its body. A local the body does not read, or a
	/// discard, is not written.
	/// </summary>
	private void LowerDeconstructedForEach(ForEachVariableStatementSyntax loop, ITypeSymbol element, List<Stmt> into)
	{
		if (!IsTuple(element) && !IsKeyValuePair(element) && DeconstructedRecord(loop) is null)
		{
			Report(loop, "statement", Deconstructs);
			return;
		}

		IndexedForEach(loop.Expression, (collection, index) =>
		{
			var elementType = collection.Type.ElementType();
			var held = new Name(Fresh("e"), elementType with { Nullable = false });
			Expr value = new Element(collection, index, elementType);
			if (elementType.Nullable)
				value = new NonNull(value, held.Type);
			List<Stmt> start = [new Declare(held.Identifier, held.Type, value)];
			if (IsTuple(element) || IsKeyValuePair(element))
			{
				if (held.Type.Kind == Kind.Tuple)
					DeconstructItem(loop.Variable, held, start);
			}
			else
			{
				DeconstructRecord(loop.Variable, held, DeconstructedRecord(loop)!, start);
			}

			return start;
		}, loop.Statement, into);
	}

	/// <summary>The Deconstruct that C# writes for a positional record of the sources, which a foreach calls, or null for another.</summary>
	private IMethodSymbol? DeconstructedRecord(ForEachVariableStatementSyntax loop) =>
		_model.GetDeconstructionInfo(loop).Method is { IsImplicitlyDeclared: true, ContainingType.IsRecord: true } deconstruct && IsSource(deconstruct.ContainingType)
			? deconstruct
			: null;

	/// <summary>
	/// The locals of a deconstruction of a positional record, each read from the property of its parameter of the
	/// record's Deconstruct, as C# writes it. The deconstruction is not nested.
	/// </summary>
	private void DeconstructRecord(SyntaxNode variables, Expr record, IMethodSymbol deconstruct, List<Stmt> body)
	{
		var parts = DeconstructedParts(variables);
		if (parts is null || parts.Count != deconstruct.Parameters.Length)
		{
			Report(variables, "statement", "A deconstruction of a record that a foreach gives declares a local or a discard for each of its positional parameters.");
			return;
		}

		for (var i = 0; i < parts.Count; i++)
		{
			var part = parts[i] is DeclarationExpressionSyntax declaration ? declaration.Designation : parts[i];
			if (part is DiscardDesignationSyntax || (part is ExpressionSyntax discard && _model.GetSymbolInfo(discard).Symbol is IDiscardSymbol))
				continue;
			if (part is not SingleVariableDesignationSyntax single || _model.GetDeclaredSymbol(single) is not ILocalSymbol local)
			{
				Report(part, "statement", "A deconstruction of a record is not nested.");
				continue;
			}

			var property = deconstruct.ContainingType.GetMembers(deconstruct.Parameters[i].Name).OfType<IPropertySymbol>().First();
			if (IsRead(local))
				body.Add(new Declare(Rename(local.Name), Map(local.Type, single), Copied(property.Type, Member(record, property, single), single)));
		}
	}

	/// <summary>
	/// A <c>for</c> over the indexes of a list, an array or a string, which is read into a local once, as C# reads it, and
	/// so is its count. Its body starts with what <paramref name="start"/> makes of the local and the index.
	/// </summary>
	private void IndexedForEach(ExpressionSyntax collection, Func<Name, Name, List<Stmt>> start, StatementSyntax statement, List<Stmt> into)
	{
		var read = LowerValue(collection);
		var held = new Name(Fresh("l"), read.Type with { Nullable = false });
		into.Add(new Declare(held.Identifier, held.Type, read));
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(count.Identifier, IrType.Int, new Length(held)));
		var body = start(held, index);
		LowerStatement(statement, body);
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block(body)));
	}
}
