using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>SortedSet&lt;T&gt;</c> and <c>SortedDictionary&lt;TKey, TValue&gt;</c>, which the classes of
/// the features <c>sorted_set</c> and <c>sorted_dictionary</c>, C# of the subset, replace: the keys they take, their
/// creation with the comparison of .NET's default comparer of the key type, and <c>foreach</c> over the pairs of a sorted
/// dictionary. Their members, their indexer and <c>foreach</c> over a sorted set are those of
/// <see cref="FeatureMember"/> and <see cref="LowerReplacedForEach"/>. docs/subset/sorted-sets-and-dictionaries.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private static bool IsSorted(ITypeSymbol? type) => ReplacingFeature(type) is "sorted_set" or "sorted_dictionary";

	private static bool IsSortedDictionary(ITypeSymbol? type) => ReplacingFeature(type) == "sorted_dictionary";

	/// <summary>
	/// Whether the comparison the transpiler writes orders a key as .NET's default comparer does: a number of the subset, a
	/// double ordered with NaN first as <c>double.CompareTo</c> does, a char, a bool, a TimeSpan by its ticks, or a tuple of
	/// those, in the order of its elements. A string is refused, because .NET's default comparer of strings is the current
	/// culture's.
	/// </summary>
	private static bool IsSortedKey(ITypeSymbol key) =>
		key.NullableAnnotation != NullableAnnotation.Annotated
		&& (IsSortedScalar(key) || (key is INamedTypeSymbol { IsTupleType: true } tuple && tuple.TupleElements.All(element => IsSortedScalar(element.Type))));

	private static bool IsSortedScalar(ITypeSymbol type) =>
		type.NullableAnnotation != NullableAnnotation.Annotated
		&& (type.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Byte
			or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_Char or SpecialType.System_Double or SpecialType.System_Boolean
			|| IsTimeSpan(type));

	private static bool IsTimeSpan(ITypeSymbol type) => ReplacingStructFeature(type) == "time_span";

	/// <summary>
	/// Whether <c>List&lt;T&gt;.Sort()</c> of an element is the target's sort with the comparison of
	/// <see cref="SortedComparison"/>: a sorted key without a double, which that comparison finds equal to another only when
	/// both are the same value. So the order of elements that compare equal, which .NET's sort does not keep, cannot be seen.
	/// A double is refused, because -0.0 equals 0.0 and the targets do not move them as .NET's introsort does.
	/// </summary>
	private static bool IsListSortKey(ITypeSymbol element) =>
		IsSortedKey(element) && (element is INamedTypeSymbol { IsTupleType: true } tuple ? tuple.TupleElements.Select(item => item.Type) : [element])
			.All(type => type.SpecialType != SpecialType.System_Double);

	/// <summary>Refuses a key of a sorted set or a sorted dictionary that the comparison does not order, once for each type.</summary>
	private void RefuseSortedKey(INamedTypeSymbol collection, SyntaxNode at)
	{
		var key = collection.TypeArguments[0];
		if (IsSortedKey(key) || !_refusedKeys.Add(key))
			return;
		Report(
			at, "key",
			$"{Display(key)}{(key.NullableAnnotation == NullableAnnotation.Annotated ? "?" : "")} is not a key of a {collection.Name}. "
			+ "A sorted key is an int, a short, a ushort, a byte, a uint, a long, a char, a double or a bool, or a tuple of those, which the output orders as .NET's default comparer does. "
			+ "A string is ordered by the current culture.");
	}

	/// <summary>
	/// <c>new SortedSet&lt;T&gt;()</c> or <c>new SortedDictionary&lt;TKey, TValue&gt;()</c>, the feature's class made with the
	/// comparison of .NET's default comparer of the key type. A comparer, a collection to copy and an initializer are refused.
	/// </summary>
	private Expr LowerNewSorted(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var collection = constructor.ContainingType;
		var type = MapReplaced(collection, false, creation);
		if (constructor.Parameters.Length > 0)
		{
			Report(creation, "call", $"A {collection.Name} is made with new(), which orders its keys with .NET's default comparer. A comparer or a collection to copy has no lowering.");
			return Zero;
		}

		if (creation.Initializer is not null)
			Report(creation, "initializer", $"A {collection.Name} is made without an initializer.");
		if (FeatureClass(collection) is not { } feature || !IsSortedKey(collection.TypeArguments[0]))
			return Zero;
		var made = feature.InstanceConstructors.First(candidate => candidate.Parameters.Length == 1);
		return new New(Owner(feature, creation), Signature(made), [SortedComparison(collection.TypeArguments[0], made.Parameters[0].Type, creation)], type);
	}

	/// <summary>
	/// The comparison of .NET's default comparer of a key: a lambda of two keys, which gives the order of the first element of
	/// a tuple that differs. A number, a char or a bool that is not in a tuple is unboxed, because Java's comparator takes boxes.
	/// </summary>
	private Lambda SortedComparison(ITypeSymbol key, ITypeSymbol comparison, SyntaxNode at)
	{
		var type = MapKey(key, at) with { Nullable = false };
		var left = new Name(Fresh("a"), type);
		var right = new Name(Fresh("b"), type);
		var body = new List<Stmt>();
		if (key is INamedTypeSymbol { IsTupleType: true } tuple && type.Elements is { } elements)
		{
			for (var i = 0; i < elements.Count - 1; i++)
			{
				var order = new Name(Fresh("c"), IrType.Int);
				body.Add(new Declare(order.Identifier, IrType.Int, Order(tuple.TupleElements[i].Type, new TupleItem(left, i, elements[i]), new TupleItem(right, i, elements[i]), at)));
				body.Add(new IfElse(new Binary(BinaryOp.NotEqual, order, Zero, false, IrType.Bool), new ReturnValue(order), null));
			}

			var last = elements.Count - 1;
			body.Add(new ReturnValue(Order(tuple.TupleElements[last].Type, new TupleItem(left, last, elements[last]), new TupleItem(right, last, elements[last]), at)));
		}
		else
		{
			body.Add(new ReturnValue(type.IsPrimitive ? Order(key, new Unbox(left, type), new Unbox(right, type), at) : Order(key, left, right, at)));
		}

		return new Lambda([new Parameter(left.Identifier, type), new Parameter(right.Identifier, type)], IrType.Int, body, Map(comparison, at));
	}

	/// <summary>
	/// The order of two values of a type as its <c>CompareTo</c> gives it: -1, 0 or 1. A double is ordered as
	/// <c>double.CompareTo</c> orders it, with NaN equal to NaN and before every other value, and -0.0 equal to 0.0. A bool
	/// is ordered false first, and a TimeSpan by the <c>CompareTo</c> of the feature time_span, of its ticks.
	/// </summary>
	private Expr Order(ITypeSymbol type, Expr left, Expr right, SyntaxNode at)
	{
		if (IsTimeSpan(type) && StructFeature(type) is { } feature)
		{
			var compareTo = feature.GetMembers("CompareTo").OfType<IMethodSymbol>().First(method => method.Parameters.Length == 1);
			return new Call(left, Owner(feature, at), compareTo.Name, [right], false, IrType.Int, Signature(compareTo));
		}

		var less = new Literal(-1, IrType.Int);
		var more = new Literal(1, IrType.Int);
		Expr Test(BinaryOp op, Expr a, Expr b) => new Binary(op, a, b, false, IrType.Bool);
		Expr Choose(Expr test, Expr then, Expr otherwise) => new Conditional(test, then, otherwise, IrType.Int);
		if (type.SpecialType == SpecialType.System_Boolean)
			return Choose(Test(BinaryOp.Equal, left, right), Zero, Choose(left, more, less));
		if (type.SpecialType == SpecialType.System_Double)
		{
			var unordered = Choose(Test(BinaryOp.NotEqual, left, left), Choose(Test(BinaryOp.NotEqual, right, right), Zero, less), more);
			return Choose(Test(BinaryOp.Less, left, right), less, Choose(Test(BinaryOp.Greater, left, right), more, Choose(Test(BinaryOp.Equal, left, right), Zero, unordered)));
		}

		return Choose(Test(BinaryOp.Less, left, right), less, Choose(Test(BinaryOp.Greater, left, right), more, Zero));
	}

	/// <summary>
	/// <c>foreach</c> over a sorted dictionary, in the order of its keys, as a <c>for</c> over the indexes of the feature's
	/// <c>KeyAt</c> and <c>ValueAt</c>, which <c>pair.Key</c> and <c>pair.Value</c> read. The dictionary and its count are read
	/// once, as of a queue.
	/// </summary>
	private void LowerSortedPairForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol dictionary, INamedTypeSymbol feature, List<Stmt> into)
	{
		var reads = loop.Statement.DescendantNodes().OfType<IdentifierNameSyntax>()
			.Where(name => SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(name).Symbol, item))
			.Select(name => name.Parent is MemberAccessExpressionSyntax read && read.Expression == name ? read.Name.Identifier.Text : null)
			.ToHashSet();
		var key = reads.Contains("Key") ? new Name(Fresh("k"), MapKey(dictionary.TypeArguments[0], loop)) : null;
		var value = reads.Contains("Value") ? new Name(Fresh("v"), Map(dictionary.TypeArguments[1], loop)) : null;
		_pairs[item] = (key, value);
		var body = new List<Stmt>();
		LowerStatement(loop.Statement, body);
		_pairs.Remove(item);
		SortedPairLoop(loop.Expression, feature, key is null ? null : new Parameter(key.Identifier, key.Type), value is null ? null : new Parameter(value.Identifier, value.Type), body, into);
	}

	/// <summary>
	/// <c>foreach</c> over the <c>Keys</c> or the <c>Values</c> of a sorted dictionary, as the loop over its indexes that
	/// <see cref="SortedPairLoop"/> writes, which reads the key or the value at each. Gives false for another loop.
	/// </summary>
	private bool LowerSortedPartForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into)
	{
		if (Unwrap(loop.Expression) is not MemberAccessExpressionSyntax { Name.Identifier.Text: "Keys" or "Values" } access
			|| _model.GetTypeInfo(access.Expression).Type is not INamedTypeSymbol dictionary || !IsSortedDictionary(dictionary))
			return false;
		if (FeatureClass(dictionary) is not { } feature)
		{
			MapReplaced(dictionary, false, access.Expression);
			return true;
		}

		var keys = access.Name.Identifier.Text == "Keys";
		var element = dictionary.TypeArguments[keys ? 0 : 1];
		if (!SymbolEqualityComparer.Default.Equals(item.Type, element))
			Report(loop.Type, "statement", $"foreach over the {access.Name.Identifier.Text} of a sorted dictionary declares its local with var or as {Display(element)}.");
		var type = keys ? MapKey(element, loop) : Map(element, loop);
		var body = new List<Stmt>();
		var part = new Parameter(Rename(item.Name), type);
		if (type.Kind == Kind.Tuple)
		{
			var held = new Name(Fresh("e"), type);
			part = new Parameter(held.Identifier, type);
			TupleLocalOf(item, held, body);
		}

		LowerStatement(loop.Statement, body);
		SortedPairLoop(access.Expression, feature, keys ? part : null, keys ? null : part, body, into);
		return true;
	}

	/// <summary>
	/// <c>dictionary.TryAdd(key, value)</c> of a sorted dictionary, the extension method of <c>CollectionExtensions</c>, as
	/// the feature's <c>TryAdd</c>. Null for another call.
	/// </summary>
	private Expr? LowerSortedTryAdd(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "TryAdd", ReducedFrom: not null, ContainingType.Name: "CollectionExtensions" } || !IsCollectionsGeneric(method.ContainingType)
			|| invocation.Expression is not MemberAccessExpressionSyntax { Expression: var owner } || _model.GetTypeInfo(owner).Type is not INamedTypeSymbol dictionary
			|| !IsSortedDictionary(dictionary))
			return null;
		if (FeatureClass(dictionary)?.GetMembers("TryAdd").OfType<IMethodSymbol>().FirstOrDefault() is not { } added)
		{
			MapReplaced(dictionary, false, owner);
			return Zero;
		}

		return CallOf(invocation, added, IrType.Bool);
	}

	/// <summary>
	/// The <c>for</c> over the indexes of a sorted dictionary whose body starts with its key and its value, each when it is
	/// not null.
	/// </summary>
	private void SortedPairLoop(ExpressionSyntax collection, INamedTypeSymbol feature, Parameter? key, Parameter? value, List<Stmt> body, List<Stmt> into)
	{
		var read = LowerValue(collection);
		var local = new Name(Fresh("d"), read.Type with { Nullable = false });
		into.Add(new Declare(local.Identifier, local.Type, read));
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(count.Identifier, IrType.Int, Member(local, feature.GetMembers("Count").OfType<IPropertySymbol>().First(), collection)));
		var start = new List<Stmt>();
		foreach (var (part, name) in new[] { (key, "KeyAt"), (value, "ValueAt") })
		{
			if (part is null)
				continue;
			var at = feature.GetMembers(name).OfType<IMethodSymbol>().First();
			start.Add(new Declare(part.Identifier, part.Type, new Call(local, Owner(feature, collection), at.Name, [index], false, part.Type, Signature(at))));
		}

		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block([.. start, .. body])));
	}
}
