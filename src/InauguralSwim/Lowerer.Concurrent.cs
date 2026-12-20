using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>ConcurrentDictionary&lt;TKey, TValue&gt;</c>, <c>ConditionalWeakTable&lt;TKey, TValue&gt;</c>
/// and <c>IEqualityComparer&lt;T&gt;</c>, which the features concurrent_dictionary, conditional_weak_table and
/// key_comparer, C# of the subset, replace: their creation, the members of a dictionary and a table, <c>foreach</c>
/// over a dictionary's pairs, and <c>EqualityComparer&lt;T&gt;.Default.Equals</c>. The targets run one thread, so the
/// features keep .NET's results without its locks. docs/subset/dictionaries-and-sets.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private static bool IsKeyedReplaced(ITypeSymbol? type) => ReplacingFeature(type) is "concurrent_dictionary" or "conditional_weak_table";

	private static bool IsEqualityComparer(ITypeSymbol? type) => ReplacingFeature(type) == "key_comparer";

	/// <summary>
	/// The method of the feature key_comparer that a method of a class of the sources implements for
	/// <c>IEqualityComparer&lt;T&gt;</c>, whose signature the method takes, so each target names the two alike. Null for
	/// another method.
	/// </summary>
	private IMethodSymbol? ComparerMember(IMethodSymbol method)
	{
		if (method is not { MethodKind: MethodKind.Ordinary, Name: "Equals" or "GetHashCode", IsStatic: false, ContainingType: { } type } || !IsSource(type))
			return null;
		foreach (var comparer in type.AllInterfaces.Where(IsEqualityComparer))
		{
			foreach (var member in comparer.GetMembers(method.Name).OfType<IMethodSymbol>())
			{
				if (SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(member)?.OriginalDefinition, method.OriginalDefinition)
					&& FeatureClass(comparer)?.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault() is { } replaced)
					return replaced.OriginalDefinition;
			}
		}

		return null;
	}

	/// <summary>
	/// Whether a type is the delegate <c>CreateValueCallback</c> of a ConditionalWeakTable, which the output writes as the
	/// <c>Func</c> of the table's key and value types.
	/// </summary>
	private static bool IsCreateValueCallback(ITypeSymbol? type) =>
		type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, Name: "CreateValueCallback", ContainingType: { } table } && ReplacingFeature(table) == "conditional_weak_table";

	/// <summary>
	/// The method of the feature concurrent_dictionary or conditional_weak_table that replaces a method of the dictionary or
	/// the table: the public one of its name whose parameters are the method's types, and .NET's default of the value type
	/// after an out value. A <c>CreateValueCallback</c> is the feature's <c>Func</c>. An overload the feature does not
	/// declare, as <c>TryRemove(KeyValuePair&lt;TKey, TValue&gt;)</c> and <c>GetOrAdd</c> with a factory's argument, is
	/// refused as a member of .NET.
	/// </summary>
	private static IMethodSymbol? KeyedMember(IMethodSymbol method, INamedTypeSymbol feature)
	{
		var absent = method.Parameters is [.., { RefKind: RefKind.Out }] ? 1 : 0;
		return feature.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => candidate is { DeclaredAccessibility: Accessibility.Public, IsStatic: false }
			&& candidate.Parameters.Length == method.Parameters.Length + absent
			&& method.Parameters.Zip(candidate.Parameters).All(pair => pair.First.RefKind == pair.Second.RefKind
				&& (SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type) || (IsCreateValueCallback(pair.First.Type) && FunctionName(pair.Second.Type) == "Func"))));
	}

	/// <summary>
	/// <c>new ConcurrentDictionary&lt;TKey, TValue&gt;()</c>, the feature's class over a new map of the target, whose keys are
	/// those of a dictionary; with <c>StringComparer.Ordinal</c> of string keys or <c>ReferenceEqualityComparer.Instance</c>
	/// of keys of a class compared by reference, which compare as the target's map does, the same; and with an
	/// <c>IEqualityComparer&lt;TKey&gt;</c> of the sources, the feature's class over buckets that the comparer searches.
	/// <c>new ConditionalWeakTable&lt;TKey, TValue&gt;()</c> is the feature's class made with the reference equality and
	/// the identity hash of its key type. A capacity, a concurrency level, a collection to copy and an initializer are refused.
	/// </summary>
	private Expr LowerNewKeyed(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var collection = constructor.ContainingType;
		var type = MapReplaced(collection, false, creation);
		if (creation.Initializer is not null)
			Report(creation, "initializer", $"A {collection.Name} is made without an initializer.");
		if (FeatureClass(collection) is not { } feature)
			return Zero;
		var key = collection.TypeArguments[0];
		var arguments = creation.ArgumentList?.Arguments ?? default;
		if (ReplacingFeature(collection) == "conditional_weak_table")
		{
			if (arguments.Count == 0)
				return NewTable(creation, feature, key, type);
			Report(creation, "call", "A ConditionalWeakTable is made with new().");
			return Zero;
		}

		if (constructor.Parameters.Length == 0)
			return NewMapped(creation, collection, feature, type);
		if (constructor.Parameters is [{ Type: INamedTypeSymbol { Name: "IEqualityComparer" } }] && arguments is [{ NameColon: null, Expression: var comparer }])
		{
			if (IsOwnComparer(comparer, key))
				return NewMapped(creation, collection, feature, type);
			if (_model.GetTypeInfo(comparer).Type is INamedTypeSymbol given && IsComparerOf(given, key))
			{
				var made = feature.InstanceConstructors.First(candidate => candidate.Parameters is [{ Type.TypeKind: TypeKind.Interface }]);
				return new New(Owner(feature, creation), Signature(made), [LowerValue(comparer)], type);
			}
		}

		Report(
			creation, "call",
			"A ConcurrentDictionary is made with new(), or with new(comparer) of an IEqualityComparer<TKey> of the sources, of StringComparer.Ordinal of string keys or of ReferenceEqualityComparer.Instance of keys of a class compared by reference. "
			+ "A capacity, a concurrency level and a collection to copy have no lowering.");
		return Zero;
	}

	/// <summary>Whether a type is <c>IEqualityComparer&lt;T&gt;</c> of a key, or a class of the sources that implements it.</summary>
	private static bool IsComparerOf(INamedTypeSymbol type, ITypeSymbol key) =>
		(IsEqualityComparer(type) ? [type] : IsSource(type) ? type.AllInterfaces.Where(IsEqualityComparer) : [])
			.Any(comparer => SymbolEqualityComparer.Default.Equals(comparer.TypeArguments[0], key));

	/// <summary>The feature's dictionary over a new map of the target, whose keys a dictionary's rule takes.</summary>
	private New NewMapped(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol collection, INamedTypeSymbol feature, IrType type)
	{
		RefuseKey(collection.TypeArguments[0], "a key of a dictionary", creation);
		var map = IrType.MapOf(MapKey(collection.TypeArguments[0], creation), Map(collection.TypeArguments[1], creation));
		var made = feature.InstanceConstructors.First(candidate => candidate.Parameters is [{ Type: INamedTypeSymbol { Name: "Dictionary" } }]);
		return new New(Owner(feature, creation), Signature(made), [new ArrayLiteral([], map)], type);
	}

	/// <summary>
	/// The feature's table made with two lambdas of the key type: the reference equality, and the identity hash, as
	/// <c>RuntimeHelpers.GetHashCode</c> gives it. A key whose identity some target does not keep, as a string, is refused.
	/// </summary>
	private Expr NewTable(BaseObjectCreationExpressionSyntax creation, INamedTypeSymbol feature, ITypeSymbol key, IrType type)
	{
		if (key is not { IsReferenceType: true, SpecialType: not (SpecialType.System_String or SpecialType.System_Object) } || key.TypeKind == TypeKind.TypeParameter)
		{
			Report(creation, "key", $"{Display(key)} is not a key of a ConditionalWeakTable, which compares its keys by reference. A key is an object of a class, an interface, a delegate, an array or a list, whose identity every target keeps.");
			return Zero;
		}

		var made = feature.InstanceConstructors.First(candidate => candidate.Parameters.Length == 2);
		var keyType = Map(key, creation) with { Nullable = false };
		var left = new Name(Fresh("a"), keyType);
		var right = new Name(Fresh("b"), keyType);
		var held = new Name(Fresh("k"), keyType);
		var same = new Lambda(
			[new Parameter(left.Identifier, keyType), new Parameter(right.Identifier, keyType)], IrType.Bool,
			[new ReturnValue(new Intrinsic(IntrinsicKind.Same, [left, right], IrType.Bool))], Map(made.Parameters[0].Type, creation));
		var identity = new Lambda(
			[new Parameter(held.Identifier, keyType)], IrType.Int,
			[new ReturnValue(new Intrinsic(IntrinsicKind.IdentityHash, [held], IrType.Int))], Map(made.Parameters[1].Type, creation));
		return new New(Owner(feature, creation), Signature(made), [same, identity], type);
	}

	/// <summary>
	/// <c>foreach</c> over a ConcurrentDictionary, as a <c>for</c> over the indexes of copies of its keys and its values,
	/// which the feature's <c>KeyItems</c> and <c>ValueItems</c> make before the loop, so the body may add and remove keys, as
	/// .NET's enumerator lets it. <c>pair.Key</c> and <c>pair.Value</c> read them, and the loop copies only those the body
	/// reads. <c>foreach</c> over a ConditionalWeakTable is refused.
	/// </summary>
	private void LowerConcurrentPairForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol dictionary, INamedTypeSymbol feature, List<Stmt> into)
	{
		if (ReplacingFeature(dictionary) == "conditional_weak_table")
		{
			Report(loop.Expression, "statement", "foreach over a ConditionalWeakTable has no lowering. Keep the keys in a list of their own.");
			return;
		}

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

		var read = LowerValue(loop.Expression);
		var local = new Name(Fresh("d"), read.Type with { Nullable = false });
		into.Add(new Declare(local.Identifier, local.Type, read));
		var index = new Name(Fresh("i"), IrType.Int);
		var start = new List<Stmt>();
		foreach (var (part, name) in new[] { (key, "KeyItems"), (value, "ValueItems") })
		{
			if (part is null)
				continue;
			var items = feature.GetMembers(name).OfType<IMethodSymbol>().First();
			var copy = new Name(Fresh(part == key ? "ks" : "vs"), IrType.ListOf(part.Type));
			into.Add(new Declare(copy.Identifier, copy.Type, new Call(local, Owner(feature, loop.Expression), items.Name, [], false, copy.Type, Signature(items))));
			start.Add(new Declare(part.Identifier, part.Type, new Element(copy, index, part.Type)));
		}

		var count = new Name(Fresh("n"), IrType.Int);
		into.Add(new Declare(count.Identifier, IrType.Int, Member(local, feature.GetMembers("Count").OfType<IPropertySymbol>().First(), loop.Expression)));
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block([.. start, .. body])));
	}

	/// <summary>
	/// <c>EqualityComparer&lt;T&gt;.Default.Equals(a, b)</c>: a record's or a readonly struct's equality and that of a class
	/// of the sources that overrides Equals, as <c>object.Equals(a, b)</c> of them, and the reference equality of a class of
	/// the sources that keeps object's Equals. Null for another call. Another type, and <c>EqualityComparer&lt;T&gt;.Default</c>
	/// as a value, are refused.
	/// </summary>
	private Expr? LowerDefaultEquals(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "Equals", IsStatic: false, Parameters.Length: 2, ContainingType: { Name: "EqualityComparer", Arity: 1 } owner } || !IsCollectionsGeneric(owner)
			|| invocation.Expression is not MemberAccessExpressionSyntax { Expression: var comparer } || _model.GetSymbolInfo(comparer).Symbol is not IPropertySymbol { Name: "Default", IsStatic: true })
			return null;
		var compared = owner.TypeArguments[0];
		if (invocation.ArgumentList.Arguments is [{ NameColon: null, Expression: var first }, { NameColon: null, Expression: var second }])
		{
			if (IsValueType(compared) || OverridesEquals(compared))
				return ValueEquality(first, second, equal: true, invocation);
			if (compared is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named && IsSource(named) && Equality(named) == EqualityKind.Reference)
				return new Intrinsic(IntrinsicKind.Same, [LowerValue(first), LowerValue(second)], IrType.Bool);
		}

		Report(invocation, "call", "EqualityComparer<T>.Default.Equals(a, b) compares two values of a record, a readonly struct or a class of the sources, with their arguments in order.");
		return Zero;
	}
}
