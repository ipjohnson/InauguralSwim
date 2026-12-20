using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for dictionaries and sets: <c>Dictionary&lt;TKey, TValue&gt;</c>,
/// <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>, <c>HashSet&lt;T&gt;</c>, <c>FrozenSet&lt;T&gt;</c> and
/// <c>FrozenDictionary&lt;TKey, TValue&gt;</c>, the types their keys and elements take, a
/// tuple as a key, the overrides of <c>Equals</c> and <c>GetHashCode</c> of a class that is a key, their creation, the indexer, <c>Count</c>, <c>TryGetValue</c>, <c>GetValueOrDefault</c>, the alternate lookups by a span of chars and <c>foreach</c> over a set and over a dictionary's keys,
/// values and pairs, their keys, values and pairs read as a list, <c>CopyTo</c> of the keys or the values, and <c>SetEquals</c>. Their other members are bindings of the built-in binding file. docs/subset/dictionaries-and-sets.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// The locals of the key and the value of the pair a <c>foreach</c> over a dictionary declares, by the pair's local,
	/// which <c>pair.Key</c> and <c>pair.Value</c> read. Either is null when the body does not read it.
	/// </summary>
	private readonly Dictionary<ILocalSymbol, (Name? Key, Name? Value)> _pairs = new(SymbolEqualityComparer.Default);

	/// <summary>The key types refused once each, so a type of many uses is refused at its first.</summary>
	private readonly HashSet<ITypeSymbol> _refusedKeys = new(SymbolEqualityComparer.Default);

	/// <summary>
	/// Whether a type is <c>Dictionary&lt;TKey, TValue&gt;</c>, <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c> or
	/// <c>OrderedDictionary&lt;TKey, TValue&gt;</c>, which each target's map is: it enumerates in the order of insertion, a
	/// removal keeps the order of the other keys, and a new key goes last, as an OrderedDictionary does.
	/// </summary>
	private static bool IsDictionary(ITypeSymbol? type) =>
		(type is INamedTypeSymbol { Arity: 2, Name: "Dictionary" or "IReadOnlyDictionary" or "OrderedDictionary" } named && IsCollectionsGeneric(named))
		|| (type is INamedTypeSymbol { Arity: 2, Name: "FrozenDictionary" } frozen && IsCollectionsFrozen(frozen));

	private static bool IsDictionaryClass(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 2, Name: "Dictionary" or "OrderedDictionary" } named && IsCollectionsGeneric(named);

	/// <summary>
	/// Whether a dictionary or a set of string keys is made with <c>new(StringComparer.Ordinal)</c>, which compares as each
	/// target's map and set compare a string, by its UTF-16 units.
	/// </summary>
	private bool IsOrdinalComparer(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor) =>
		constructor.Parameters is [{ Type: INamedTypeSymbol { Name: "IEqualityComparer", TypeArguments: [{ SpecialType: SpecialType.System_String }] } }]
		&& creation.ArgumentList?.Arguments is [{ NameColon: null, Expression: var comparer }]
		&& _model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: { Name: "StringComparer", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// Whether a type is <c>HashSet&lt;T&gt;</c>, <c>FrozenSet&lt;T&gt;</c> or <c>IReadOnlySet&lt;T&gt;</c>, which a value of
	/// either of the others converts to.
	/// </summary>
	private static bool IsSet(ITypeSymbol? type) =>
		(type is INamedTypeSymbol { Arity: 1, Name: "HashSet" or "IReadOnlySet" } named && IsCollectionsGeneric(named))
		|| (type is INamedTypeSymbol { Arity: 1, Name: "FrozenSet" } frozen && IsCollectionsFrozen(frozen));

	/// <summary>
	/// Refuses a value that C# converts to <c>IReadOnlySet&lt;T&gt;</c>, which the output writes as its set, when the value
	/// is not a HashSet or a FrozenSet, as a SortedSet, whose class of a feature is not the target's set.
	/// </summary>
	private void RefuseSetConversion(TypeInfo info, ExpressionSyntax syntax)
	{
		if (info.ConvertedType is INamedTypeSymbol { Name: "IReadOnlySet" } to && IsSet(to) && info.Type is not (null or IErrorTypeSymbol) && !IsSet(info.Type))
			Report(syntax, "type", $"{Display(info.Type)} becomes {Display(to)}, which every target writes as its set, and the value is not a HashSet or a FrozenSet. Make a HashSet<T> of it.");
	}

	/// <summary>
	/// Whether a type is <c>FrozenSet&lt;T&gt;</c> or <c>FrozenDictionary&lt;TKey, TValue&gt;</c>, a set or a map that no
	/// member changes after it is made, so a static field may hold one.
	/// </summary>
	private static bool IsFrozen(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 1 or 2, Name: "FrozenSet" or "FrozenDictionary" } named && IsCollectionsFrozen(named);

	private static bool IsCollectionsFrozen(INamedTypeSymbol type) =>
		type.ContainingNamespace is { Name: "Frozen", ContainingNamespace: { Name: "Collections", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>A method of <c>CollectionExtensions</c> called on a dictionary, as <c>GetValueOrDefault</c>.</summary>
	private static bool IsDictionaryExtension(IMethodSymbol method) =>
		method is { ReducedFrom: not null, ContainingType.Name: "CollectionExtensions" } && IsCollectionsGeneric(method.ContainingType) && IsDictionary(method.ReceiverType);

	private static bool IsKeyValuePair(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 2, Name: "KeyValuePair" } named && IsCollectionsGeneric(named);

	private static bool IsOrderedDictionary(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 2, Name: "OrderedDictionary" } named && IsCollectionsGeneric(named);

	/// <summary>
	/// The tuple of two that a <c>KeyValuePair&lt;TKey, TValue&gt;</c> is in the output, of the key's type and the value's.
	/// <c>Key</c> is its first element and <c>Value</c> its second.
	/// </summary>
	private INamedTypeSymbol PairTuple(ITypeSymbol pair) => Compilation.CreateTupleTypeSymbol([.. ((INamedTypeSymbol)pair).TypeArguments]);

	/// <summary>Whether a type is the <c>AlternateLookup&lt;TAlternate&gt;</c> of a Dictionary, a HashSet, a FrozenDictionary or a FrozenSet.</summary>
	private static bool IsAlternateLookup(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "AlternateLookup", Arity: 1, ContainingType: { } owner } && HasAlternateLookup(owner);

	private static bool HasAlternateLookup(INamedTypeSymbol type) =>
		(type is { Name: "Dictionary", Arity: 2 } or { Name: "HashSet", Arity: 1 } && IsCollectionsGeneric(type))
		|| (type is { Name: "FrozenDictionary", Arity: 2 } or { Name: "FrozenSet", Arity: 1 } && IsCollectionsFrozen(type));

	/// <summary>Whether an alternate lookup finds a string key by a <c>ReadOnlySpan&lt;char&gt;</c>, the one the subset lowers.</summary>
	private static bool IsTextLookup(INamedTypeSymbol lookup) =>
		lookup.TypeArguments[0] is INamedTypeSymbol { Name: "ReadOnlySpan" } span && IsCharSpan(span) && lookup.ContainingType.TypeArguments[0].SpecialType == SpecialType.System_String;

	/// <summary>The type of an alternate lookup by a span of chars, which is its collection's.</summary>
	private IrType MapAlternateLookup(INamedTypeSymbol lookup, bool nullable, SyntaxNode at)
	{
		if (IsTextLookup(lookup))
			return Map(lookup.ContainingType, at) with { Nullable = nullable };
		Report(at, "type", $"The type {Display(lookup)} has no lowering. An alternate lookup finds a string key by a ReadOnlySpan<char>.");
		return IrType.Int;
	}

	/// <summary>
	/// <c>GetAlternateLookup&lt;ReadOnlySpan&lt;char&gt;&gt;()</c>, which is the collection itself, and a member of an alternate
	/// lookup by a span of chars, which is the collection's member of the same name with the span's text as the key. Null
	/// for another method.
	/// </summary>
	private Expr? LowerAlternateLookup(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is { Name: "GetAlternateLookup", IsStatic: false } && HasAlternateLookup(method.ContainingType))
			return Map(method.ReturnType, invocation).Kind is Kind.Map or Kind.Set ? Receiver(invocation.Expression) : Zero;
		if (!IsAlternateLookup(method.ContainingType))
			return null;
		var lookup = method.ContainingType;
		if (!IsTextLookup(lookup))
		{
			Map(lookup, invocation);
			return Zero;
		}

		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Any(argument => argument.NameColon is not null) || arguments.Count != method.Parameters.Length)
		{
			Report(invocation, "call", $"{method.Name} of an alternate lookup takes its arguments in order, without names.");
			return Zero;
		}

		var owner = lookup.ContainingType;
		var collection = Receiver(invocation.Expression);
		var isSet = IsSet(owner);
		switch (method.Name, arguments.Count)
		{
			case ("TryGetValue", 2) when !isSet:
				return new Intrinsic(
					IntrinsicKind.DictionaryTryGetValue,
					[collection, LookupKey(arguments[0].Expression), OutArgument(arguments[1].Expression, method.Parameters[1]), AbsentOf(method.Parameters[1].Type, invocation)],
					IrType.Bool);
			case ("TryGetValue", 3) when !isSet:
				return ActualKey(
					invocation, collection, arguments[0].Expression, arguments[1].Expression, method.Parameters[1],
					(map, key) => new Intrinsic(IntrinsicKind.DictionaryTryGetValue, [map, key, OutArgument(arguments[2].Expression, method.Parameters[2]), AbsentOf(method.Parameters[2].Type, invocation)], IrType.Bool));
			case ("TryGetValue", 2):
				var contains = owner.GetMembers("Contains").OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == 1);
				if (bindings.Of(contains) is not { } containsBound)
					break;
				return ActualKey(invocation, collection, arguments[0].Expression, arguments[1].Expression, method.Parameters[1], (set, key) => LowerBound(invocation, contains, set, [key], containsBound, IrType.Bool));
		}

		// Contains, ContainsKey, Add, TryAdd and Remove of a key are the collection's members of a string key.
		var same = owner.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate =>
			!candidate.IsStatic && candidate.Parameters.Length == method.Parameters.Length && candidate.Parameters.Length > 0
			&& candidate.Parameters[0].Type.SpecialType == SpecialType.System_String && IsCharSpan(method.Parameters[0].Type)
			&& candidate.Parameters.Skip(1).Zip(method.Parameters.Skip(1)).All(pair => pair.First.RefKind == RefKind.None && pair.Second.RefKind == RefKind.None && SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type)));
		if (same is null || bindings.Of(same) is not { } bound)
		{
			Report(invocation, "call", $"{method.Name} of an alternate lookup has no lowering.");
			return Zero;
		}

		List<Expr> values = [LookupKey(arguments[0].Expression), .. arguments.Skip(1).Select(argument => LowerCopy(argument.Expression))];
		return LowerBound(invocation, same, collection, values, bound, Map(same.ReturnType, invocation));
	}

	/// <summary>
	/// The key an alternate lookup finds for a span of chars: the string of a span of a string, as <see cref="SpanText"/>
	/// gives it, or a new string of the span's chars. A string that is null is an empty span, and its key is empty.
	/// </summary>
	private Expr LookupKey(ExpressionSyntax span)
	{
		if (SpanText(span) is { } text)
		{
			return IsText(span) && _model.GetTypeInfo(span).Nullability.FlowState == NullableFlowState.MaybeNull
				? new Coalesce(text, new Literal("", IrType.String), IrType.String, PlaceOf(span))
				: text;
		}

		var run = SpanOf(span);
		return new Intrinsic(IntrinsicKind.StringOf, [run.Array, run.Offset, run.Count], IrType.String);
	}

	/// <summary>
	/// <c>TryGetValue</c> of an alternate lookup that writes the key the collection holds, as <c>TryGetValue(span, out
	/// actualKey, out value)</c> of a dictionary and <c>TryGetValue(span, out actualValue)</c> of a set. The collection, the
	/// key and whether <paramref name="find"/> finds it are read into locals before the statement, and the key is written
	/// as the actual key, or null when it is missing. The key equals the one the collection holds, because every target
	/// compares a string by its UTF-16 units.
	/// </summary>
	private Expr ActualKey(InvocationExpressionSyntax invocation, Expr collection, ExpressionSyntax span, ExpressionSyntax actual, IParameterSymbol parameter, Func<Expr, Expr, Expr> find)
	{
		if (_before is null || !Hoists(invocation))
		{
			Report(invocation, "call", "TryGetValue of an alternate lookup that gives the actual key is read into locals before its statement, and here that would change what runs first.");
			return Zero;
		}

		var before = _before;
		Expr Keep(Expr value, string suffix)
		{
			if (IsName(value))
				return value;
			var held = new Name(Fresh(suffix), value.Type with { Nullable = false });
			before.Add(new Declare(held.Identifier, held.Type, value));
			return held;
		}

		var map = Keep(collection, "c");
		var key = Keep(LookupKey(span), "k");
		var box = OutArgument(actual, parameter);
		var found = new Name(Fresh("f"), IrType.Bool);
		before.Add(new Declare(found.Identifier, IrType.Bool, find(map, key)));
		if (box is not NewArray)
		{
			var text = IrType.String with { Nullable = true };
			before.Add(new Evaluate(new Assign(new Element(box, Zero, box.Type.ElementType()), new Conditional(found, key, new NullLiteral(text), text), box.Type.ElementType())));
		}

		return found;
	}

	private IrType MapDictionary(INamedTypeSymbol dictionary, bool nullable, SyntaxNode at)
	{
		RefuseKey(dictionary.TypeArguments[0], "a key of a dictionary", at);
		return IrType.MapOf(MapKey(dictionary.TypeArguments[0], at), Map(dictionary.TypeArguments[1], at), nullable);
	}

	private IrType MapSet(INamedTypeSymbol set, bool nullable, SyntaxNode at)
	{
		RefuseKey(set.TypeArguments[0], "an element of a set", at);
		return IrType.SetOf(MapKey(set.TypeArguments[0], at), nullable);
	}

	/// <summary>
	/// The type of a key or of an element of a set. A tuple is one value there, of the unit being lowered, as the tuple a
	/// method returns is of the method's unit, so Java makes it a class of that unit.
	/// </summary>
	private IrType MapKey(ITypeSymbol key, SyntaxNode at) => key is INamedTypeSymbol { IsTupleType: true } tuple ? TupleType(tuple, _unit.Name, at) : Map(key, at);

	/// <summary>
	/// Refuses a key of a dictionary or an element of a set that the targets do not compare as .NET's default comparer
	/// does, once for each type.
	/// </summary>
	private void RefuseKey(ITypeSymbol key, string what, SyntaxNode at)
	{
		if (IsKey(key) || !_refusedKeys.Add(key))
			return;
		if (key.SpecialType == SpecialType.System_Double)
		{
			Report(
				at, "key",
				$"double is not {what}. The targets compare its NaN and -0.0 otherwise than .NET does: Dart's map finds no NaN, Java's tells -0.0 from 0.0, and TypeScript's holds 0 for -0.0. "
				+ "Wrap the double in a readonly record struct of the sources, as readonly record struct Instant(double Value), which every target compares as .NET does.");
			return;
		}

		Report(
			at, "key",
			$"{Display(key)}{(key.NullableAnnotation == NullableAnnotation.Annotated ? "?" : "")} is not {what}. The targets compare it otherwise than .NET does. "
			+ "A key is a string, an int, a long, a uint, a char, a bool, an enum, a record or a readonly struct of the sources, an object of a class of the sources that keeps object's Equals and GetHashCode or overrides both, a type parameter, "
			+ "or a tuple of those, of doubles and arrays, and of values that may be null.");
	}

	/// <summary>
	/// Refuses the making of a dictionary or a set whose key is a type parameter without a base class that is a key: the
	/// type parameter may be a double or a type the targets compare otherwise, and the map or the set each target makes is
	/// chosen where it is made. A dictionary of such a key made elsewhere and passed in compares as its maker's does.
	/// </summary>
	private void RefuseMadeKey(ITypeSymbol? collection, SyntaxNode at)
	{
		if (collection is not INamedTypeSymbol { TypeArguments: [ITypeParameterSymbol parameter, ..] } || !(IsDictionary(collection) || IsSet(collection)))
			return;
		if (parameter.ConstraintTypes.Any(constraint => constraint.TypeKind == TypeKind.Class && IsKey(constraint)))
			return;
		Report(
			at, "key",
			$"A dictionary or a set of keys of the type parameter {parameter.Name} is made only where {parameter.Name} has a base class that is a key, because {parameter.Name} may be a double or a type the targets compare otherwise than .NET does. "
			+ $"Constrain {parameter.Name} to such a class, as where {parameter.Name} : Shape, or make the collection where its key type is known and pass it in.");
	}

	/// <summary>
	/// Whether every target compares and hashes a key as .NET's default comparer does. A string, an int, a long, a uint, a
	/// char, a bool and an enum are compared by their values, and an object of a class of the sources that keeps object's
	/// Equals and GetHashCode by its reference, in each target's own map and set. A record and a readonly struct are
	/// compared by their fields, a class that overrides Equals and GetHashCode by them, and a tuple by its elements, which
	/// TypeScript's own Map and Set do not do, so TypeScript writes the feature value_keys for them. A type parameter is a
	/// key where a dictionary of it is passed, because the dictionary compares as the code that made it chose, and
	/// <see cref="RefuseMadeKey"/> refuses the making of one. A struct that is not readonly, a double, an interface, a key
	/// that may be null, and a class that overrides one of Equals and GetHashCode or implements IEquatable are refused.
	/// </summary>
	private static bool IsKey(ITypeSymbol key)
	{
		if (key.NullableAnnotation == NullableAnnotation.Annotated)
			return false;
		if (key is ITypeParameterSymbol)
			return true;
		if (key.SpecialType is SpecialType.System_String or SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Char
			or SpecialType.System_Int64 or SpecialType.System_UInt32 or SpecialType.System_Boolean || key.TypeKind == TypeKind.Enum)
			return true;
		if (key is INamedTypeSymbol { IsTupleType: true } tuple)
			return tuple.TupleElements.All(element => IsTupleKeyElement(element.Type));
		if (IsValueType(key))
			return !IsCopiedStruct(key);
		return key is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named && IsSource(named) && Equality(named) is not EqualityKind.Partial;
	}

	/// <summary>
	/// Whether an element of a tuple key is compared as .NET compares it: a key, a double, or a string, a record or an
	/// object of a class of the sources that may be null, or an int, a double or a bool that may be, or an array, which
	/// .NET and every target compare by its reference.
	/// </summary>
	private static bool IsTupleKeyElement(ITypeSymbol element) =>
		element is IArrayTypeSymbol { IsSZArray: true }
		|| (element is INamedTypeSymbol { IsTupleType: false }
			&& (IsKey(element.WithNullableAnnotation(NullableAnnotation.NotAnnotated))
				|| element.SpecialType == SpecialType.System_Double
				|| NullableValue(element) is not null));

	/// <summary>How a class of the sources compares its objects.</summary>
	private enum EqualityKind
	{
		/// <summary>By reference, with object's Equals and GetHashCode.</summary>
		Reference,

		/// <summary>By the overrides of Equals(object) and GetHashCode of the class or of a base of the sources.</summary>
		Overridden,

		/// <summary>By one override and not the other, or through IEquatable, which the subset does not take as a key.</summary>
		Partial,
	}

	private static EqualityKind Equality(INamedTypeSymbol type)
	{
		var equals = false;
		var hashCode = false;
		for (var at = type; at is not null && IsSource(at); at = at.BaseType)
		{
			equals |= at.GetMembers("Equals").OfType<IMethodSymbol>().Any(IsEqualsOverride);
			hashCode |= at.GetMembers("GetHashCode").OfType<IMethodSymbol>().Any(method => method is { IsOverride: true, Parameters.Length: 0 });
			if (at.Interfaces.Any(implemented => implemented is { Name: "IEquatable", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } }))
				return EqualityKind.Partial;
		}

		return (equals, hashCode) switch
		{
			(false, false) => EqualityKind.Reference,
			(true, true) => EqualityKind.Overridden,
			_ => EqualityKind.Partial,
		};
	}

	/// <summary>
	/// The member of <c>object</c> that a method of a class of the sources overrides, which the targets' maps and sets call.
	/// A class that overrides Equals declares no other method of that name but the <c>Equals(T)</c> of its
	/// <c>IEquatable&lt;T&gt;</c> of itself, because each target names its equality <c>equals</c>, and the rule
	/// <c>member</c> refuses another. TypeScript and Dart name that one as an overload, as <c>equalsTile</c>.
	/// </summary>
	private ObjectMember ObjectOverride(IMethodSymbol method, SyntaxNode at)
	{
		if (IsOwnEquality(method))
			return method.Name == "Equals" ? ObjectMember.EqualsOfType : ObjectMember.GetHashCode;
		if (method.ContainingType is not { TypeKind: TypeKind.Class, IsRecord: false } type)
			return ObjectMember.None;
		if (IsEqualsOverride(method))
		{
			if (type.GetMembers("Equals").Count(member => !IsEquatableEquals(member)) > 1)
				Report(at, "member", "A class that overrides Equals declares no other Equals but the Equals(T) of its IEquatable<T> of itself, because each target names its equality equals.");
			return ObjectMember.Equals;
		}

		return method is { Name: "GetHashCode", IsOverride: true, Parameters.Length: 0 } ? ObjectMember.GetHashCode : ObjectMember.None;
	}

	/// <summary>Whether a class of the sources or a base of it in the sources overrides <c>Equals(object)</c>, so Dart's <c>==</c> calls it.</summary>
	private static bool OverridesEquals(ITypeSymbol? type)
	{
		for (var at = type as INamedTypeSymbol; at is { TypeKind: TypeKind.Class, IsRecord: false } && IsSource(at); at = at.BaseType)
		{
			if (at.GetMembers("Equals").OfType<IMethodSymbol>().Any(IsEqualsOverride))
				return true;
		}

		return false;
	}

	/// <summary>Whether a method is an override of object's <c>Equals(object)</c>.</summary>
	private static bool IsEqualsOverride(IMethodSymbol method) =>
		method is { Name: "Equals", IsOverride: true, Parameters: [{ Type.SpecialType: SpecialType.System_Object }] };

	/// <summary>
	/// Refuses a member of another unit whose type, parameters or return hold a tuple whose shape has no unit that both
	/// units share, as <see cref="TupleUnit"/> gives, other than a method that returns one, and such a tuple that a method
	/// of another unit returns where it is read as one value, with the rule <c>tuple</c>. Java makes the shape a class of
	/// each unit then, so the two units' types would differ.
	/// </summary>
	private void RefuseForeignTuples(SyntaxNode at)
	{
		if (at is not ExpressionSyntax expression || at.SyntaxTree != _model.SyntaxTree)
			return;
		var symbol = _model.GetSymbolInfo(expression).Symbol;
		if (symbol is IMethodSymbol method && (IsTuple(method.ReturnType) || IsKeyValuePair(method.ReturnType)) && HoldsUnsharedTuple(method.ReturnType) && IsWholeTuple(expression))
		{
			Report(at, "tuple", $"{method.Name} returns a tuple of its own unit, which Java makes a class of that unit, and here it is one value. Deconstruct it or read it into a local first.");
			return;
		}

		IEnumerable<ITypeSymbol> types = symbol switch
		{
			IFieldSymbol field => [field.Type],
			IPropertySymbol property => [property.Type],
			IMethodSymbol called => [
				.. IsTuple(called.ReturnType) || IsKeyValuePair(called.ReturnType) || NullableTuple(called.ReturnType) is not null ? [] : new[] { called.ReturnType },
				.. called.Parameters.Select(parameter => parameter.Type),
			],
			_ => [],
		};
		if (types.Any(HoldsUnsharedTuple))
			Report(at, "tuple", "A member of another unit whose type holds a tuple stays in its unit when no unit that both use holds the tuple's shape, because Java makes the shape a class of each unit then.");
	}

	/// <summary>Whether a type holds a tuple or a KeyValuePair whose shape has no unit that every unit shares, as <see cref="TupleUnit"/> gives.</summary>
	private bool HoldsUnsharedTuple(ITypeSymbol type) => type switch
	{
		INamedTypeSymbol { IsTupleType: true } tuple => TupleUnit(tuple, _unit.Name) is null || tuple.TupleElements.Any(element => HoldsUnsharedTuple(element.Type)),
		INamedTypeSymbol pair when IsKeyValuePair(pair) => HoldsUnsharedTuple(PairTuple(pair)),
		INamedTypeSymbol named => named.TypeArguments.Any(HoldsUnsharedTuple),
		IArrayTypeSymbol array => HoldsUnsharedTuple(array.ElementType),
		_ => false,
	};

	/// <summary>
	/// Whether the tuple a call gives is read as one value, and not deconstructed, read by its elements, held in a tuple
	/// local, returned by a method that returns a tuple or dropped.
	/// </summary>
	private bool IsWholeTuple(ExpressionSyntax syntax)
	{
		var at = syntax.Parent is InvocationExpressionSyntax call && call.Expression == syntax ? call : syntax;
		while (at.Parent is ParenthesizedExpressionSyntax inner)
			at = inner;
		return at.Parent switch
		{
			MemberAccessExpressionSyntax access => access.Expression != at,
			EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent.Parent: LocalDeclarationStatementSyntax } } => false,
			AssignmentExpressionSyntax assignment => assignment.Right != at || !(assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax || IsTupleLocal(assignment.Left)),
			ReturnStatementSyntax or ArrowExpressionClauseSyntax => _tupleReturn is null,
			ExpressionStatementSyntax => false,
			_ => true,
		};
	}

	/// <summary>The override of GetHashCode of a class of the sources or of its nearest base of the sources that has one, or null.</summary>
	private static IMethodSymbol? HashCodeOverride(INamedTypeSymbol type)
	{
		for (var at = type; at is not null && IsSource(at); at = at.BaseType)
		{
			if (at.GetMembers("GetHashCode").OfType<IMethodSymbol>().FirstOrDefault(method => method is { IsOverride: true, Parameters.Length: 0 }) is { } found)
				return found;
		}

		return null;
	}

	/// <summary>
	/// <c>new Dictionary&lt;TKey, TValue&gt;()</c> and <c>new HashSet&lt;T&gt;()</c>, which are empty, with or without the
	/// ordinal comparer of string keys. A set's collection initializer adds its values in order, as the collection
	/// expression <c>[a, b]</c> does. A dictionary's is <see cref="Initialized"/>'s, which sets each key after the
	/// dictionary is made.
	/// </summary>
	private ArrayLiteral LowerNewCollection(BaseObjectCreationExpressionSyntax creation)
	{
		RefuseMadeKey(_model.GetTypeInfo(creation).Type, creation);
		var type = TypeOf(creation) with { Nullable = false };
		if (creation.Initializer is not { } initializer)
			return new ArrayLiteral([], type);
		if (type.Kind == Kind.Set)
			return new ArrayLiteral([.. Added(initializer).Select(LowerCopy)], type);
		if (creation != _madeBeforeInitializer)
			Report(initializer, "initializer", "A dictionary's initializer has no lowering here.");
		return new ArrayLiteral([], type);
	}

	/// <summary>
	/// Whether this makes a dictionary with an initializer, as <c>new Dictionary&lt;K, V&gt; { [k] = v }</c>, which C#
	/// parses as an object initializer of the indexer, or <c>{ { k, v } }</c>, a collection initializer of Add.
	/// </summary>
	private bool IsDictionaryInitializer(BaseObjectCreationExpressionSyntax creation) =>
		creation.Initializer is not null && _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor && IsDictionaryClass(constructor.ContainingType);

	/// <summary>
	/// Sets each key of a dictionary's initializer, <c>[key] = value</c>, in order, as statements after the
	/// dictionary is made. Add, as <c>{ key, value }</c>, is refused.
	/// </summary>
	private void InitializeDictionary(Name holder, InitializerExpressionSyntax initializer, List<Stmt> into)
	{
		foreach (var expression in initializer.Expressions)
		{
			if (expression is not AssignmentExpressionSyntax
				{
					RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: ImplicitElementAccessSyntax { ArgumentList.Arguments: [{ Expression: var key }] },
				} assignment)
			{
				Report(expression, "initializer", "A dictionary's initializer sets each key with [key] = value. Add, as { key, value }, has no lowering.");
				continue;
			}

			into.Add(new Evaluate(new Intrinsic(IntrinsicKind.DictionarySet, [holder, LowerValue(key), LowerCopy(assignment.Right)], IrType.Void)));
		}
	}

	/// <summary>
	/// A dictionary or a set made with its capacity or with a collection it copies, with or without a comparer that
	/// compares as the target's own map and set do, or null for another constructor. The targets make it without its
	/// capacity.
	/// </summary>
	private Expr? LowerNewCollectionOf(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		if (creation.ArgumentList?.Arguments is not { } arguments || arguments.Any(argument => argument.NameColon is not null) || arguments.Count != constructor.Parameters.Length)
			return null;
		var count = arguments.Count;
		if (count > 0 && constructor.Parameters[^1].Type is INamedTypeSymbol { Name: "IEqualityComparer" })
		{
			if (!IsOwnComparer(arguments[^1].Expression, constructor.ContainingType.TypeArguments[0]))
			{
				if (!IsReferenceComparer(arguments[^1].Expression))
					return null;
				Report(
					arguments[^1], "call",
					$"ReferenceEqualityComparer.Instance of keys of {Display(constructor.ContainingType.TypeArguments[0])}, which .NET's default comparer compares by value, has no lowering, because Java's LinkedHashMap and LinkedHashSet compare a key with its equals, and Java has no map or set in the order of insertion that compares by reference. "
					+ "Key by an object of a class of the sources that keeps object's Equals and GetHashCode, or by an index or an id that the value holds.");
				return Zero;
			}

			count--;
		}

		if (count == 0)
			return LowerNewCollection(creation);
		if (count != 1)
			return null;
		var first = arguments[0].Expression;
		if (constructor.Parameters[0].Type.SpecialType == SpecialType.System_Int32)
		{
			Capacity(first, IsDictionaryClass(constructor.ContainingType) ? "dictionary" : "set");
			return LowerNewCollection(creation);
		}

		if (creation.Initializer is not null && !IsDictionaryClass(constructor.ContainingType))
			Report(creation.Initializer, "initializer", "A set that copies a collection has no initializer.");
		RefuseMadeKey(constructor.ContainingType, creation);
		var type = TypeOf(creation) with { Nullable = false };
		if (IsDictionaryClass(constructor.ContainingType))
			return IsDictionary(_model.GetTypeInfo(first).Type) ? new Intrinsic(IntrinsicKind.DictionaryCopy, [LowerValue(first)], type) : null;
		var copy = constructor.ContainingType.InstanceConstructors
			.FirstOrDefault(other => other.Parameters is [var only] && SymbolEqualityComparer.Default.Equals(only.Type, constructor.Parameters[0].Type));
		return copy is not null && bindings.Of(copy) is { } bound ? LowerBound(creation, copy, null, [LowerValue(first)], bound, type) : null;
	}

	private bool IsReferenceComparer(ExpressionSyntax comparer) =>
		_model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Instance", ContainingType: { Name: "ReferenceEqualityComparer" } owner } && IsCollectionsGeneric(owner);

	/// <summary>
	/// Whether a comparer compares keys as the target's own map and set do: <c>StringComparer.Ordinal</c> of strings, by
	/// their UTF-16 units, and <c>ReferenceEqualityComparer.Instance</c> of a class of the sources that keeps object's
	/// Equals and GetHashCode, by reference.
	/// </summary>
	private bool IsOwnComparer(ExpressionSyntax comparer, ITypeSymbol key) => _model.GetSymbolInfo(comparer).Symbol switch
	{
		IPropertySymbol { Name: "Ordinal", ContainingType: { Name: "StringComparer", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } =>
			key.SpecialType == SpecialType.System_String,
		IPropertySymbol { Name: "Instance", ContainingType: { Name: "ReferenceEqualityComparer" } owner } when IsCollectionsGeneric(owner) =>
			key is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named && IsSource(named) && Equality(named) == EqualityKind.Reference,
		_ => false,
	};

	/// <summary>
	/// <c>FrozenSet.Create</c>, a set of the elements it is given one by one or as a collection expression, and
	/// <c>dictionary.ToFrozenDictionary()</c>, a copy of a dictionary, each with or without a comparer that compares keys as
	/// the target's own map and set do. Null for another method.
	/// </summary>
	private Expr? LowerFrozen(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.ContainingType is not { Arity: 0, Name: "FrozenSet" or "FrozenDictionary" } owner || !IsCollectionsFrozen(owner))
			return null;
		var isCreate = method is { Name: "Create", ContainingType.Name: "FrozenSet" };
		if (!isCreate && !IsToFrozenDictionary(method))
			return null;
		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{method.Name} takes its arguments in order, without names.");
			return Zero;
		}

		var arrayData = _arrayData;
		_arrayData = false;
		var made = isCreate ? LowerFrozenSet(invocation, method, arguments) : LowerFrozenDictionary(invocation, method, arguments);
		_arrayData = arrayData;
		return made;
	}

	private Expr LowerFrozenSet(InvocationExpressionSyntax invocation, IMethodSymbol method, SeparatedSyntaxList<ArgumentSyntax> arguments)
	{
		var first = 0;
		if (method.Parameters[0].Type is INamedTypeSymbol { Name: "IEqualityComparer" })
		{
			if (!IsOwnComparer(arguments[0].Expression, method.TypeArguments[0]))
			{
				Report(arguments[0], "call", FrozenComparer);
				return Zero;
			}

			first = 1;
		}

		RefuseMadeKey(method.ReturnType, invocation);
		var type = Map(method.ReturnType, invocation) with { Nullable = false };
		var given = arguments.Skip(first).Select(argument => argument.Expression).ToList();
		var whole = given is [var single] && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(single).ConvertedType, method.Parameters[^1].Type);
		if (!whole)
			return new ArrayLiteral([.. given.Select(LowerCopy)], type);
		if (given[0] is not CollectionExpressionSyntax collection)
		{
			Report(given[0], "call", "FrozenSet.Create takes its elements one by one or as a collection expression. A span of them has no lowering.");
			return Zero;
		}

		return collection.Elements.All(element => element is ExpressionElementSyntax)
			? new ArrayLiteral([.. collection.Elements.Cast<ExpressionElementSyntax>().Select(element => LowerCopy(element.Expression))], type)
			: LowerSpreadData(collection, method.ReturnType);
	}

	private Expr LowerFrozenDictionary(InvocationExpressionSyntax invocation, IMethodSymbol method, SeparatedSyntaxList<ArgumentSyntax> arguments)
	{
		if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: var source } || !IsDictionary(_model.GetTypeInfo(source).Type))
		{
			Report(invocation, "call", "ToFrozenDictionary copies a dictionary, as dictionary.ToFrozenDictionary(). Another collection of pairs has no lowering.");
			return Zero;
		}

		if (arguments is [{ Expression: var comparer }] && !IsOwnComparer(comparer, method.TypeArguments[0]))
		{
			Report(comparer, "call", FrozenComparer);
			return Zero;
		}

		RefuseMadeKey(method.ReturnType, invocation);
		return new Intrinsic(IntrinsicKind.DictionaryCopy, [LowerValue(source)], Map(method.ReturnType, invocation) with { Nullable = false });
	}

	/// <summary><c>ToFrozenDictionary</c> of the pairs of a collection, with or without a comparer, called as an extension method.</summary>
	private static bool IsToFrozenDictionary(IMethodSymbol method) =>
		method is { Name: "ToFrozenDictionary", ReducedFrom: not null, Parameters: [{ Type: INamedTypeSymbol { Name: "IEqualityComparer" } }], ContainingType: { Name: "FrozenDictionary" } owner }
		&& IsCollectionsFrozen(owner);

	/// <summary>
	/// Whether an expression is the dictionary that <c>ToFrozenDictionary</c> copies, which C# converts to its pairs as an
	/// <c>IEnumerable&lt;KeyValuePair&lt;TKey, TValue&gt;&gt;</c> and the output copies as a map.
	/// </summary>
	private bool IsCopiedByToFrozenDictionary(ExpressionSyntax syntax) =>
		syntax.Parent is MemberAccessExpressionSyntax access && access.Expression == syntax && access.Parent is InvocationExpressionSyntax
		&& _model.GetSymbolInfo(access).Symbol is IMethodSymbol method && IsToFrozenDictionary(method) && IsDictionary(_model.GetTypeInfo(syntax).Type);

	/// <summary>
	/// Whether an expression is the dictionary that the constructor of a dictionary copies, which C# converts to its pairs
	/// as an <c>IEnumerable&lt;KeyValuePair&lt;TKey, TValue&gt;&gt;</c> when it is not an <c>IDictionary</c>, as an
	/// <c>IReadOnlyDictionary</c>, and the output copies as a map.
	/// </summary>
	private bool IsCopiedByDictionaryConstructor(ExpressionSyntax syntax) =>
		syntax.Parent is ArgumentSyntax { NameColon: null, Parent: ArgumentListSyntax { Parent: BaseObjectCreationExpressionSyntax creation } list } argument
		&& list.Arguments[0] == argument && _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor && IsDictionaryClass(constructor.ContainingType)
		&& IsDictionary(_model.GetTypeInfo(syntax).Type);

	private const string FrozenComparer =
		"A frozen set or dictionary is made with no comparer, with StringComparer.Ordinal of string keys or with ReferenceEqualityComparer.Instance of keys of a class compared by reference. "
		+ "Another comparer, as StringComparer.OrdinalIgnoreCase, has no lowering, because each target's set and map compare a string by its UTF-16 units. "
		+ "Keep the keys in lower case and look up the text lowered with ToLowerInvariant.";

	/// <summary>A set with its elements, or an empty dictionary, of a collection expression.</summary>
	private Expr LowerCollectionData(ExpressionSyntax syntax, IReadOnlyList<ExpressionSyntax> elements, ITypeSymbol collection)
	{
		if (IsDictionary(collection) && elements.Count > 0)
		{
			Report(syntax, "expression", "A dictionary's collection expression is empty. A dictionary is filled with its indexer or Add.");
			return Zero;
		}

		RefuseMadeKey(collection, syntax);
		return new ArrayLiteral([.. elements.Select(LowerCopy)], Map(collection, syntax) with { Nullable = false });
	}

	/// <summary>The value of a dictionary's key, which throws in every target when the dictionary has no such key, as in .NET.</summary>
	private Intrinsic LowerDictionaryGet(ExpressionSyntax dictionary, ExpressionSyntax key)
	{
		var map = LowerValue(dictionary);
		return new Intrinsic(IntrinsicKind.DictionaryGet, [map, LowerValue(key)], ValueOf(map));
	}

	/// <summary>The key type of a lowered dictionary, or an int when its lowering was refused.</summary>
	private static IrType KeyOf(Expr map) => map.Type.Kind == Kind.Map ? map.Type.KeyType() : IrType.Int;

	/// <summary>The value type of a lowered dictionary, or an int when its lowering was refused.</summary>
	private static IrType ValueOf(Expr map) => map.Type.Kind == Kind.Map ? map.Type.ValueType() : IrType.Int;

	/// <summary>Whether an expression is an entry of a dictionary as <see cref="LowerTarget"/> gives it.</summary>
	private static bool IsEntry(Expr target) => target is Intrinsic { Function: IntrinsicKind.DictionaryGet };

	/// <summary>
	/// An assignment to an entry of a dictionary, which writes it with the target's set: a statement of its own, because
	/// TypeScript's <c>set</c> and Java's <c>put</c> do not give the value assigned. A simple assignment whose value is used,
	/// as <c>return d[k] = v;</c>, writes the entry before its statement, with its value read into a local unless it is a
	/// name or a constant, and gives that value. That local is read before the dictionary and the key, so they have no side
	/// effect. A compound assignment reads the entry, which throws when it is missing, as in .NET.
	/// </summary>
	private Expr LowerEntryAssignment(AssignmentExpressionSyntax assignment, Intrinsic entry, Expr? made)
	{
		if (!IsEffect(assignment) && made is null && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && _before is not null && Hoists(assignment))
		{
			RefuseRefAssignment(assignment);
			var value = LowerCopy(assignment.Right);
			if (IsName(value) || IsPure(assignment.Left))
			{
				value = Held(value);
				_before.Add(new Evaluate(EntrySet(entry, value)));
				return value;
			}
		}

		if (!IsEffect(assignment))
		{
			Report(assignment, "dictionary", "An assignment to an entry of a dictionary is a statement of its own, because TypeScript's set and Java's put do not give the value assigned.");
			return Zero;
		}

		if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
		{
			RefuseRefAssignment(assignment);
			return EntrySet(entry, made ?? LowerCopy(assignment.Right));
		}

		if (!Rereads(assignment.Left, entry.Type, assignment, assignment.IsKind(SyntaxKind.AddAssignmentExpression)))
			return Zero;
		if (entry.Type.Kind == Kind.String)
			return EntrySet(entry, new Concat([entry, Part(assignment.Right)]));
		if (CompoundOperator(assignment.Kind()) is not { } op)
		{
			Report(assignment, "expression", $"{assignment.Kind()} has no lowering.");
			return Zero;
		}

		return EntrySet(entry, new Binary(op, entry, LowerValue(assignment.Right), Wraps(op, entry.Type), entry.Type));
	}

	/// <summary><c>++</c> and <c>--</c> of an entry of a dictionary, which read it and write it with the target's set.</summary>
	private Expr LowerEntryStep(ExpressionSyntax unary, ExpressionSyntax operand, Intrinsic entry, bool increment)
	{
		if (!IsEffect(unary))
		{
			Report(unary, "dictionary", "++ and -- of an entry of a dictionary are a statement of their own, because TypeScript's set and Java's put do not give the value assigned.");
			return Zero;
		}

		if (!Rereads(operand, entry.Type, unary, false))
			return Zero;
		Expr one = entry.Type.Kind switch
		{
			Kind.Long => new Literal(1L, IrType.Long),
			Kind.Double => new Literal(1.0, IrType.Double),
			_ => new Literal(1, IrType.Int),
		};
		return EntrySet(entry, new Binary(increment ? BinaryOp.Add : BinaryOp.Subtract, entry, one, false, entry.Type));
	}

	private static Intrinsic EntrySet(Intrinsic entry, Expr value) =>
		new(IntrinsicKind.DictionarySet, [entry.Arguments[0], entry.Arguments[1], value], IrType.Void);

	/// <summary>
	/// Whether a compound assignment or a step of an entry can read the entry and write it: the dictionary and the key
	/// have no side effect, because the output writes them twice, and the value is an int, a long or a double, or a
	/// string that <c>+=</c> appends to. Refuses it otherwise.
	/// </summary>
	private bool Rereads(ExpressionSyntax target, IrType type, SyntaxNode at, bool appends)
	{
		if (type.Nullable || !(type.Kind is Kind.Int or Kind.Long or Kind.Double || (appends && type.Kind == Kind.String)))
		{
			Report(at, "dictionary", "A compound assignment or ++ of an entry of a dictionary takes a value of int, long or double, or a string that += appends to.");
			return false;
		}

		if (Unwrap(target) is ElementAccessExpressionSyntax { Expression: var dictionary, ArgumentList.Arguments: [{ Expression: var key }] } && IsPure(dictionary) && IsPure(key))
			return true;
		Report(target, "expression", "The dictionary and the key of a compound assignment or of ++ of an entry are written twice in the output, so they have no side effect.");
		return false;
	}

	/// <summary>
	/// Whether the value of an expression is not read: it is a statement, a part of a for statement's header, or the body
	/// of a member or a local function that returns nothing.
	/// </summary>
	private bool IsEffect(ExpressionSyntax syntax) => syntax.Parent switch
	{
		ExpressionStatementSyntax => true,
		ForStatementSyntax loop => loop.Incrementors.Contains(syntax) || loop.Initializers.Contains(syntax),
		ArrowExpressionClauseSyntax { Parent: { } member } => _model.GetDeclaredSymbol(member) is IMethodSymbol { ReturnsVoid: true },
		_ => false,
	};

	private static BinaryOp? CompoundOperator(SyntaxKind kind) => kind switch
	{
		SyntaxKind.AddAssignmentExpression => BinaryOp.Add,
		SyntaxKind.SubtractAssignmentExpression => BinaryOp.Subtract,
		SyntaxKind.MultiplyAssignmentExpression => BinaryOp.Multiply,
		SyntaxKind.DivideAssignmentExpression => BinaryOp.Divide,
		SyntaxKind.ModuloAssignmentExpression => BinaryOp.Remainder,
		SyntaxKind.LeftShiftAssignmentExpression => BinaryOp.ShiftLeft,
		SyntaxKind.RightShiftAssignmentExpression => BinaryOp.ShiftRight,
		SyntaxKind.AndAssignmentExpression => BinaryOp.BitAnd,
		SyntaxKind.OrAssignmentExpression => BinaryOp.BitOr,
		SyntaxKind.ExclusiveOrAssignmentExpression => BinaryOp.BitXor,
		_ => null,
	};

	/// <summary>
	/// <c>dictionary.TryGetValue(key, out value)</c>. The out argument is an array of one element, as for a method of the
	/// sources, and a key that is not found writes .NET's default of the value's type to it.
	/// </summary>
	private Expr LowerTryGetValue(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var key }, { NameColon: null, Expression: var value }])
		{
			Report(invocation, "call", "TryGetValue takes its key and its out value in order, without names.");
			return Zero;
		}

		var map = Receiver(invocation.Expression);
		var found = LowerValue(key);
		var box = OutArgument(value, method.Parameters[1]);
		return new Intrinsic(IntrinsicKind.DictionaryTryGetValue, [map, found, box, AbsentOf(method.Parameters[1].Type, invocation)], IrType.Bool);
	}

	/// <summary>
	/// <c>dictionary.GetValueOrDefault(key)</c> and <c>dictionary.GetValueOrDefault(key, value)</c>, which give the value
	/// of the key, or the default when it is not found: the value given, or .NET's default of the value's type.
	/// </summary>
	private Expr LowerGetValueOrDefault(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", "GetValueOrDefault takes its key and its default in order, without names.");
			return Zero;
		}

		var map = Receiver(invocation.Expression);
		var key = LowerValue(invocation.ArgumentList.Arguments[0].Expression);
		var absent = invocation.ArgumentList.Arguments is [_, { Expression: var given }]
			? LowerCopy(given)
			: AbsentOf(method.TypeArguments[1], invocation);
		var type = ValueOf(map);
		return new Intrinsic(IntrinsicKind.DictionaryGetValueOrDefault, [map, key, absent], absent is NullLiteral || absent.Type.Nullable ? type with { Nullable = true } : type);
	}

	/// <summary>
	/// <c>dictionary.Remove(key, out value)</c> of a dictionary or an OrderedDictionary, which is <c>TryGetValue</c> of the
	/// key and then <c>Remove</c> of it when it was found: it writes the value, or .NET's default of the value's type, and
	/// gives whether it removed the key. The output reads the dictionary and the key twice, so they have no side effect.
	/// </summary>
	private Expr LowerRemoveValue(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var key }, { NameColon: null, Expression: var value }]
			|| invocation.Expression is not MemberAccessExpressionSyntax { Expression: var dictionary }
			|| method.ContainingType.GetMembers("Remove").OfType<IMethodSymbol>().FirstOrDefault(other => other.Parameters.Length == 1) is not { } remove
			|| bindings.Of(remove) is not { } bound)
		{
			Report(invocation, "call", "Remove with an out value is called on a dictionary with its key and its out value in order, without names.");
			return Zero;
		}

		if (!IsPure(dictionary) || !IsPure(key))
		{
			Report(invocation, "expression", "Remove with an out value reads the dictionary and the key twice in the output, so they have no side effect.");
			return Zero;
		}

		var map = LowerValue(dictionary);
		var found = new Intrinsic(IntrinsicKind.DictionaryTryGetValue, [map, LowerValue(key), OutArgument(value, method.Parameters[1]), AbsentOf(method.Parameters[1].Type, invocation)], IrType.Bool);
		return new Binary(BinaryOp.And, found, LowerBound(invocation, remove, map, [LowerValue(key)], bound, IrType.Bool), false, IrType.Bool);
	}

	/// <summary>
	/// <c>IndexOf</c> and <c>GetAt</c> of an <c>OrderedDictionary</c>, which call the feature ordered_dictionary: the index
	/// of a key in the order of insertion, and a new tuple of the key and the value at an index. Each walks the map from its
	/// first key, because no target's map has an index. IndexOf of a key that .NET compares by value is refused, because
	/// TypeScript's map holds an object that equals the key and not the key. Null for another member.
	/// </summary>
	private Expr? LowerOrderedMember(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (!IsOrderedDictionary(method.ContainingType) || method is not { Name: "IndexOf" or "GetAt", Parameters.Length: 1 })
			return null;
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var argument }])
		{
			Report(invocation, "call", $"{method.Name} of an OrderedDictionary takes its argument without a name.");
			return Zero;
		}

		var map = Receiver(invocation.Expression);
		if (method.Name == "GetAt")
			return new Intrinsic(IntrinsicKind.OrderedDictionaryGetAt, [map, LowerValue(argument)], Map(method.ReturnType, invocation) with { Nullable = false });
		if (KeyOf(map).IsComparedByValue)
		{
			Report(
				invocation, "call",
				$"IndexOf of an OrderedDictionary of {Display(method.ContainingType.TypeArguments[0])} keys has no lowering, because TypeScript's map holds an object equal to the key, which it compares by reference.");
			return Zero;
		}

		return new Intrinsic(IntrinsicKind.OrderedDictionaryIndexOf, [map, LowerValue(argument)], IrType.Int);
	}

	/// <summary>
	/// <c>set.SetEquals(other)</c> of a HashSet, as <c>SetEquals</c> of the feature set_members, which takes the other
	/// collection as a new HashSet of its elements, made as <c>new HashSet&lt;T&gt;(other)</c> is, so it compares them as the
	/// set does and counts each once. Null for another method.
	/// </summary>
	private Expr? LowerSetEquals(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "SetEquals", Parameters.Length: 1, ContainingType: { Name: "HashSet" } set } || !IsSet(set))
			return null;
		var copy = set.InstanceConstructors.FirstOrDefault(made => made.Parameters is [{ Type: INamedTypeSymbol { Name: "IEnumerable" } }]);
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var other }] || copy is null || bindings.Of(copy) is not { } bound)
		{
			Report(invocation, "call", "SetEquals of a HashSet takes its collection without a name.");
			return Zero;
		}

		var receiver = Receiver(invocation.Expression);
		var type = Map(set, invocation) with { Nullable = false };
		var made = LowerBound(invocation, copy, null, [LowerValue(other)], bound, type);
		var feature = compilations.Features.GetSymbolsWithName(Feature.ClassName("set_members"), SymbolFilter.Type).OfType<INamedTypeSymbol>().First(found => found.ContainingType is null);
		var equals = feature.GetMembers("SetEquals").OfType<IMethodSymbol>().First();
		return new Call(null, new TypeReference(Joined(feature), "set_members", false, Feature: "set_members"), equals.Name, [receiver, made], false, IrType.Bool, Signature(equals))
		{
			TypeArguments = [type.Kind == Kind.Set ? type.ElementType() : IrType.Int],
		};
	}

	/// <summary>
	/// Refuses <c>ContainsValue</c> of a dictionary of values that .NET compares with an Equals the targets do not share: a
	/// double, whose NaN and -0.0 they compare otherwise, and a tuple, a record, a struct or an object of a class that
	/// overrides Equals, which TypeScript's <c>includes</c> compares by reference.
	/// </summary>
	private bool RefuseValueSearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { Name: "ContainsValue", Parameters.Length: 1 } || !IsDictionaryClass(method.ContainingType))
			return false;
		var value = method.ContainingType.TypeArguments[1];
		if (Primitive(value) != Kind.Double && !IsValueType(value) && !OverridesEquals(value) && !IsTuple(value) && !IsKeyValuePair(value) && !IsSourceStruct(value))
			return false;
		Report(
			invocation, "call",
			$"ContainsValue of a dictionary of {Display(value)} values compares with .NET's Equals, which the targets do not share for a double's NaN and -0.0, a record, a struct or a tuple. Search the values with == in a loop.");
		return true;
	}

	/// <summary>
	/// A new <c>KeyValuePair</c>, of <c>new KeyValuePair&lt;TKey, TValue&gt;(key, value)</c>, <c>new(key, value)</c> or
	/// <c>KeyValuePair.Create(key, value)</c>: a new tuple of the key and the value, which are read in order.
	/// </summary>
	private Expr LowerNewPair(BaseArgumentListSyntax? arguments, ITypeSymbol pair, SyntaxNode at)
	{
		if (arguments?.Arguments is not [{ NameColon: null, Expression: var key }, { NameColon: null, Expression: var value }])
		{
			Report(at, "call", "A KeyValuePair is made of its key and its value in order, without names.");
			return Zero;
		}

		return new TupleNew([LowerCopy(key), LowerCopy(value)], Map(pair, at) with { Nullable = false });
	}

	/// <summary>A value that C# has found not null, which a spread reads, asserted so where its type may be null.</summary>
	private static Expr Present(Expr value) => value.Type.Nullable ? new NonNull(value, value.Type with { Nullable = false }) : value;

	/// <summary>Whether a method is <c>KeyValuePair.Create</c>.</summary>
	private static bool IsPairCreate(IMethodSymbol method) =>
		method is { Name: "Create", ContainingType: { Name: "KeyValuePair", Arity: 0 } owner } && IsCollectionsGeneric(owner);

	/// <summary>
	/// What a spread of a dictionary adds to a collection of <paramref name="element"/>: its keys of <c>.. d.Keys</c>, its
	/// values of <c>.. d.Values</c>, or its pairs of <c>.. d</c>, each in the dictionary's order, or null for a spread of
	/// another collection or of another element type.
	/// </summary>
	private Intrinsic? DictionarySpread(ExpressionSyntax spread, ITypeSymbol element)
	{
		if (Unwrap(spread) is MemberAccessExpressionSyntax { Expression: var owner } access
			&& _model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Keys" or "Values" } part && IsDictionary(part.ContainingType))
		{
			var keys = part.Name == "Keys";
			if (!KeepsElements(((INamedTypeSymbol)part.ContainingType).TypeArguments[keys ? 0 : 1], element))
				return null;
			var map = Present(LowerValue(owner));
			return new Intrinsic(keys ? IntrinsicKind.DictionaryKeys : IntrinsicKind.DictionaryValues, [map], IrType.ListOf(keys ? KeyOf(map) : ValueOf(map)));
		}

		if (_model.GetTypeInfo(spread).Type is not INamedTypeSymbol dictionary || !IsDictionary(dictionary) || !IsKeyValuePair(element)
			|| !dictionary.TypeArguments.Zip(((INamedTypeSymbol)element).TypeArguments).All(pair => SymbolEqualityComparer.Default.Equals(pair.First, pair.Second)))
			return null;
		var pairs = Present(LowerValue(spread));
		return new Intrinsic(IntrinsicKind.DictionaryPairs, [pairs], IrType.ListOf(Map(element, spread) with { Nullable = false }));
	}

	/// <summary>Whether a type is the <c>KeyCollection</c> or the <c>ValueCollection</c> of a Dictionary or an OrderedDictionary.</summary>
	private static bool IsDictionaryView(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "KeyCollection" or "ValueCollection", ContainingType: { } owner } && IsDictionaryClass(owner);

	/// <summary>
	/// <c>d.Keys</c> or <c>d.Values</c> read as a value: of a frozen dictionary, a copy of its keys or values in its order, as
	/// the <c>ImmutableArray&lt;T&gt;</c> .NET gives; of another dictionary, where C# converts it to a list type, a copy
	/// of them, as <c>[.. d.Keys]</c> makes. The argument of <c>new List&lt;T&gt;(d.Keys)</c> or <c>new
	/// HashSet&lt;T&gt;(d.Values)</c>, which copy it at once, is the target's own view, which the constructor copies. Null
	/// for another member, or for a view that is not converted to a list type.
	/// </summary>
	private Expr? LowerDictionaryView(MemberAccessExpressionSyntax access)
	{
		if (_model.GetSymbolInfo(access).Symbol is not IPropertySymbol { Name: "Keys" or "Values" } part || part.ContainingType is not INamedTypeSymbol dictionary || !IsDictionary(dictionary))
			return null;
		var frozen = IsFrozen(dictionary);
		var converted = _model.GetTypeInfo(access).ConvertedType;
		if (!frozen && !IsReadOnlyListType(converted))
			return null;
		var keys = part.Name == "Keys";
		var list = frozen ? part.Type : converted!;
		if (ElementOf(list) is not { } element || !KeepsElements(dictionary.TypeArguments[keys ? 0 : 1], element))
		{
			Report(access, "type", $"{Display(dictionary)}.{part.Name} becomes {Display(converted ?? list)}, whose elements are not the dictionary's. Make a List<T> of it.");
			return Zero;
		}

		var map = Present(LowerValue(access.Expression));
		var view = new Intrinsic(keys ? IntrinsicKind.DictionaryKeys : IntrinsicKind.DictionaryValues, [map], IrType.ListOf(keys ? KeyOf(map) : ValueOf(map)));
		return IsCopiedByConstructor(access) ? view : ListCopy(view, Map(list, access) with { Nullable = false });
	}

	/// <summary>
	/// A set, or a dictionary as its pairs, that C# converts to a list type, as an <c>IEnumerable&lt;T&gt;</c>: a copy of its
	/// elements or pairs in its order, or the set or the pairs themselves as the argument of a constructor that copies them
	/// at once. Null for another value.
	/// </summary>
	private Expr? CollectionAsList(Expr value, TypeInfo info, ExpressionSyntax syntax)
	{
		if (!IsReadOnlyListType(info.ConvertedType))
			return null;
		var to = (INamedTypeSymbol)info.ConvertedType!;
		var element = to.TypeArguments[0];
		Expr part;
		if (info.Type is INamedTypeSymbol set && IsSet(set) && KeepsElements(set.TypeArguments[0], element))
			part = Present(value);
		else if (info.Type is INamedTypeSymbol dictionary && IsDictionary(dictionary) && IsKeyValuePair(element)
			&& dictionary.TypeArguments.Zip(((INamedTypeSymbol)element).TypeArguments).All(pair => SymbolEqualityComparer.Default.Equals(pair.First, pair.Second)))
			part = new Intrinsic(IntrinsicKind.DictionaryPairs, [Present(value)], IrType.ListOf(Map(element, syntax) with { Nullable = false }));
		else
			return null;

		if (info.Nullability.FlowState == NullableFlowState.MaybeNull)
		{
			Report(syntax, "type", $"{Display(info.Type)} becomes {Display(to)}, which the output copies, so it is not null here.");
			return value;
		}

		return IsCopiedByConstructor(syntax) ? part : ListCopy(part, Map(to, syntax) with { Nullable = false });
	}

	/// <summary>
	/// Whether a type is <c>IEnumerable&lt;T&gt;</c>, <c>IReadOnlyCollection&lt;T&gt;</c> or <c>IReadOnlyList&lt;T&gt;</c>,
	/// through which no member writes, so a copy of a view or of a set is read as the value itself would be. A copy as an
	/// <c>ICollection&lt;T&gt;</c> or an <c>IList&lt;T&gt;</c> would take writes that .NET makes to the collection.
	/// </summary>
	private static bool IsReadOnlyListType(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 1, Name: "IEnumerable" or "IReadOnlyCollection" or "IReadOnlyList" } named && IsCollectionsGeneric(named);

	/// <summary>A new list of the elements of a collection, as <c>[.. items]</c> makes.</summary>
	private static ArrayLiteral ListCopy(Expr items, IrType list) => new([new Intrinsic(IntrinsicKind.Spread, [items], items.Type)], list);

	/// <summary>
	/// Whether an expression is the collection that <c>new List&lt;T&gt;(items)</c> or <c>new HashSet&lt;T&gt;(items)</c>
	/// copies, with or without a comparer, which each target's constructor of the binding copies from any collection.
	/// </summary>
	private bool IsCopiedByConstructor(ExpressionSyntax syntax)
	{
		while (syntax.Parent is ParenthesizedExpressionSyntax inner)
			syntax = inner;
		return syntax.Parent is ArgumentSyntax { NameColon: null, Parent: ArgumentListSyntax { Parent: BaseObjectCreationExpressionSyntax creation } list } argument
			&& list.Arguments[0] == argument
			&& _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters: [{ Type: INamedTypeSymbol { Name: "IEnumerable" } }, ..] } constructor
			&& (IsListClass(constructor.ContainingType) || constructor.ContainingType is { Name: "HashSet" } && IsSet(constructor.ContainingType));
	}

	/// <summary>
	/// Whether an effect is <c>d.Keys.CopyTo(array, index)</c> or <c>d.Values.CopyTo(array, index)</c> of a Dictionary
	/// or an OrderedDictionary, which <see cref="LowerViewCopyTo"/> writes.
	/// </summary>
	private bool IsViewCopyTo(InvocationExpressionSyntax invocation) =>
		invocation.Expression is MemberAccessExpressionSyntax { Expression: var view } && Unwrap(view) is MemberAccessExpressionSyntax { Name.Identifier.Text: "Keys" or "Values" }
		&& _model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "CopyTo", Parameters: [{ Type: IArrayTypeSymbol }, { Type.SpecialType: SpecialType.System_Int32 }] } method
		&& IsDictionaryView(method.ContainingType);

	/// <summary>
	/// <c>d.Keys.CopyTo(array, index)</c>: the dictionary, the array and the index are read in that order into locals, the
	/// feature dictionary_copy_to throws as .NET does for an index outside the array or an array without room for every key,
	/// and a loop over the keys or the values writes each to the array from the index on.
	/// </summary>
	private void LowerViewCopyTo(InvocationExpressionSyntax invocation, List<Stmt> into)
	{
		var view = (MemberAccessExpressionSyntax)Unwrap(((MemberAccessExpressionSyntax)invocation.Expression).Expression);
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var array }, { NameColon: null, Expression: var index }])
		{
			Report(invocation, "call", "CopyTo of a dictionary's Keys or Values takes its array and its index in order, without names.");
			return;
		}

		Expr Keep(Expr value, string suffix)
		{
			if (IsName(value))
				return value;
			var held = new Name(Fresh(suffix), value.Type with { Nullable = false });
			into.Add(new Declare(held.Identifier, held.Type, value));
			return held;
		}

		var map = Keep(Present(LowerValue(view.Expression)), "c");
		var target = Keep(Present(LowerValue(array)), "a");
		var at = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(at.Identifier, IrType.Int, LowerValue(index)));
		var number = Compilation.GetSpecialType(SpecialType.System_Int32);
		into.Add(new Evaluate(FeatureMethod(
			"dictionary_copy_to", "CopyTo", "Check", Compilation.GetSpecialType(SpecialType.System_Void), [number, number, number], [new Length(target), at, new Length(map)], invocation)));
		var keys = view.Name.Identifier.Text == "Keys";
		var item = new Name(Fresh("k"), keys ? KeyOf(map) : ValueOf(map));
		var element = target.Type.Kind == Kind.Array ? target.Type.ElementType() : item.Type;
		Stmt[] body = [new Evaluate(new Assign(new Element(target, at, element), item, element)), new Evaluate(new Step(at, true, false, IrType.Int))];
		into.Add(new ForEachLoop(map, keys ? Iterated.Keys : Iterated.Values, new Parameter(item.Identifier, item.Type), null, "", new Block([.. body])));
	}

	/// <summary>
	/// .NET's default of a type, which a TryGetValue or a TryDequeue that finds nothing writes to its out value: 0, false,
	/// <c>'\0'</c>, the zero of a struct, a tuple of its elements' defaults, or null.
	/// </summary>
	private Expr AbsentOf(ITypeSymbol type, SyntaxNode at) => Primitive(type) switch
	{
		_ when type is INamedTypeSymbol { IsTupleType: true } tuple => (Expr?)TupleZero(tuple, at) ?? new NullLiteral(Map(type, at) with { Nullable = true }),
		Kind.Int => Zero,
		Kind.Long => new Literal(0L, IrType.Long),
		Kind.Double => new Literal(0.0, IrType.Double),
		Kind.Char => new Literal('\0', IrType.Char),
		Kind.Bool => new Literal(false, IrType.Bool),
		_ when IsSourceStruct(type) => ZeroOrRefuse(type, at),
		_ => new NullLiteral(Map(type, at) with { Nullable = true }),
	};

	/// <summary><c>pair.Key</c> or <c>pair.Value</c> of the pair a <c>foreach</c> over a dictionary declares, or null for another pair.</summary>
	private Name? PairPart(MemberAccessExpressionSyntax access, string member)
	{
		if (_model.GetSymbolInfo(access.Expression).Symbol is not ILocalSymbol local || !_pairs.TryGetValue(local, out var pair))
			return null;
		return member == "Key" ? pair.Key : pair.Value;
	}

	/// <summary>
	/// <c>foreach</c> over a set, over a dictionary's <c>Keys</c> or <c>Values</c>, or over a dictionary's pairs, as each
	/// target's own loop over its set or map. Gives false for a loop over anything else.
	/// </summary>
	private bool LowerCollectionForEach(ForEachStatementSyntax loop, List<Stmt> into)
	{
		var item = _model.GetDeclaredSymbol(loop)!;
		if (ItemsOf(loop.Expression) is { } items)
		{
			if (!SymbolEqualityComparer.Default.Equals(item.Type, items.Element))
				Report(loop.Type, "statement", $"foreach over a dictionary or a set declares its local with var or as {Display(items.Element)}, the type of what it runs over.");
			var body = new List<Stmt>();
			var name = Rename(item.Name);
			if (items.Type.Kind == Kind.Tuple)
			{
				var held = new Name(Fresh("e"), items.Type);
				name = held.Identifier;
				TupleLocalOf(item, held, body);
			}

			LowerStatement(loop.Statement, body);
			into.Add(new ForEachLoop(items.Collection, items.Over, new Parameter(name, items.Type), null, "", new Block(body)));
			return true;
		}

		var type = _model.GetTypeInfo(loop.Expression).Type;
		if (!IsDictionary(type))
			return false;

		var dictionary = LowerValue(loop.Expression);
		var reads = loop.Statement.DescendantNodes().OfType<IdentifierNameSyntax>()
			.Where(name => SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(name).Symbol, item))
			.Select(name => name.Parent is MemberAccessExpressionSyntax read && read.Expression == name ? read.Name.Identifier.Text : null)
			.ToHashSet();
		// A pair the body reads whole, as list.Add(pair), is a new tuple of the entry's key and value.
		var whole = reads.Contains(null);
		var key = whole || reads.Contains("Key") ? new Name(Fresh("k"), KeyOf(dictionary)) : null;
		var value = whole || reads.Contains("Value") ? new Name(Fresh("v"), ValueOf(dictionary)) : null;
		_pairs[item] = (key, value);
		var pairBody = new List<Stmt>();
		if (whole)
		{
			var pairType = Map(item.Type, loop) with { Nullable = false };
			pairBody.Add(new Declare(Rename(item.Name), pairType, new TupleNew([key!, value!], pairType)));
		}

		LowerStatement(loop.Statement, pairBody);
		_pairs.Remove(item);
		into.Add(new ForEachLoop(
			dictionary, Iterated.Entries, key is null ? null : new Parameter(key.Identifier, key.Type), value is null ? null : new Parameter(value.Identifier, value.Type),
			Fresh("e"), new Block(pairBody)));
		return true;
	}

	/// <summary>
	/// What a <c>foreach</c> over a set or over a dictionary's <c>Keys</c> or <c>Values</c> runs over: the collection, its
	/// part, the type C# gives each item and the item's type in the output. Null for a loop over anything else.
	/// </summary>
	private (Expr Collection, Iterated Over, ITypeSymbol Element, IrType Type)? ItemsOf(ExpressionSyntax expression)
	{
		if (Unwrap(expression) is MemberAccessExpressionSyntax { Expression: var owner } access
			&& _model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Keys" or "Values" } part && IsDictionary(part.ContainingType))
		{
			var map = LowerValue(owner);
			var keys = part.Name == "Keys";
			return (map, keys ? Iterated.Keys : Iterated.Values, ((INamedTypeSymbol)part.ContainingType).TypeArguments[keys ? 0 : 1], keys ? KeyOf(map) : ValueOf(map));
		}

		var type = _model.GetTypeInfo(expression).Type;
		if (!IsSet(type))
			return null;
		var set = LowerValue(expression);
		return (set, Iterated.Elements, ((INamedTypeSymbol)type!).TypeArguments[0], set.Type.Kind == Kind.Set ? set.Type.ElementType() : IrType.Int);
	}

	/// <summary>The local of each element of a tuple local that a loop declares, read from the tuple the loop gives, at the start of its body.</summary>
	private void TupleLocalOf(ILocalSymbol local, Expr tuple, List<Stmt> body)
	{
		var elements = tuple.Type.Elements!;
		for (var i = 0; i < elements.Count; i++)
			body.Add(new Declare(ElementName(local, i), elements[i], new TupleItem(tuple, i, elements[i])));
	}

	/// <summary>
	/// The locals a deconstruction of a tuple that a loop gives declares, as <c>var (a, b)</c> or <c>(var a, var b)</c>,
	/// read from the tuple at the start of its body. A local the body does not read, or a discard, is not written.
	/// </summary>
	private void DeconstructItem(SyntaxNode variables, Expr tuple, List<Stmt> body)
	{
		var parts = DeconstructedParts(variables);
		var elements = tuple.Type.Elements!;
		if (parts is null || parts.Count != elements.Count)
		{
			Report(variables, "tuple", "A deconstruction of a tuple that a foreach gives declares a local or a discard for each element.");
			return;
		}

		for (var i = 0; i < parts.Count; i++)
		{
			var part = parts[i] is DeclarationExpressionSyntax declaration ? declaration.Designation : parts[i];
			if (part is DiscardDesignationSyntax || (part is ExpressionSyntax discard && _model.GetSymbolInfo(discard).Symbol is IDiscardSymbol))
				continue;
			if (part is not SingleVariableDesignationSyntax single || _model.GetDeclaredSymbol(single) is not ILocalSymbol local)
			{
				Report(part, "tuple", "A deconstruction is not nested.");
				continue;
			}

			if (IsRead(local))
				body.Add(new Declare(Rename(local.Name), elements[i], new TupleItem(tuple, i, elements[i])));
		}
	}

	/// <summary>The parts of a deconstruction, <c>var (a, b)</c>, <c>(a, b)</c> of a nested one, or <c>(var a, var b)</c>, or null for another node.</summary>
	private static List<SyntaxNode>? DeconstructedParts(SyntaxNode variables) => variables switch
	{
		DeclarationExpressionSyntax declaration => DeconstructedParts(declaration.Designation),
		ParenthesizedVariableDesignationSyntax designation => [.. designation.Variables],
		TupleExpressionSyntax tuple => [.. tuple.Arguments.Select(argument => (SyntaxNode)argument.Expression)],
		_ => null,
	};

	/// <summary>
	/// <c>foreach (var (key, value) in dictionary)</c>, which deconstructs each pair into two locals, a key that is a tuple
	/// into the locals of its elements too, <c>foreach (var (a, b) in set)</c> of a set of tuples or of a dictionary's
	/// keys or values that are, and the deconstruction of each element of a list or an array. A local the body does not
	/// read, or a discard, is not written.
	/// </summary>
	private void LowerPairForEach(ForEachVariableStatementSyntax loop, List<Stmt> into)
	{
		if (ItemsOf(loop.Expression) is { Type.Kind: Kind.Tuple } items)
		{
			var held = new Name(Fresh("e"), items.Type);
			var itemBody = new List<Stmt>();
			DeconstructItem(loop.Variable, held, itemBody);
			LowerStatement(loop.Statement, itemBody);
			into.Add(new ForEachLoop(items.Collection, items.Over, new Parameter(held.Identifier, held.Type), null, "", new Block(itemBody)));
			return;
		}

		var type = _model.GetTypeInfo(loop.Expression).Type;
		if (IsList(type) || type is IArrayTypeSymbol)
		{
			LowerDeconstructedForEach(loop, type is IArrayTypeSymbol array ? array.ElementType : ((INamedTypeSymbol)type!).TypeArguments[0], into);
			return;
		}

		var parts = DeconstructedParts(loop.Variable);
		var sorted = IsSortedDictionary(type);
		if (!(IsDictionary(type) || sorted) || parts is not { Count: 2 })
		{
			Report(loop, "statement", Deconstructs);
			return;
		}

		var arguments = ((INamedTypeSymbol)type!).TypeArguments;
		var feature = sorted ? FeatureClass((INamedTypeSymbol)type!) : null;
		if (sorted && feature is null)
		{
			Map(type, loop.Expression);
			return;
		}

		// A sorted dictionary is read once by the loop that SortedPairLoop writes, after its body is lowered.
		var dictionary = sorted ? null : LowerValue(loop.Expression);
		var keyType = dictionary is null ? MapKey(arguments[0], loop.Expression) : KeyOf(dictionary);
		var valueType = dictionary is null ? Map(arguments[1], loop.Expression) : ValueOf(dictionary);
		var declared = new List<ILocalSymbol>();
		var body = new List<Stmt>();

		// C# gives a local of var deconstructed a type that may be null, and each local has the type of the dictionary's keys or values here.
		Parameter? Local(SyntaxNode part, ITypeSymbol expected, IrType irType)
		{
			var designation = part is DeclarationExpressionSyntax declaration ? declaration.Designation : part;
			if (irType.Kind == Kind.Tuple && designation is ParenthesizedVariableDesignationSyntax or TupleExpressionSyntax)
			{
				var tuple = new Name(Fresh("k"), irType);
				DeconstructItem(designation, tuple, body);
				return new Parameter(tuple.Identifier, irType);
			}

			if (designation is not SingleVariableDesignationSyntax single || _model.GetDeclaredSymbol(single) is not ILocalSymbol local)
			{
				if (designation is not DiscardDesignationSyntax && !(designation is ExpressionSyntax discard && _model.GetSymbolInfo(discard).Symbol is IDiscardSymbol))
					Report(designation, "statement", "foreach over a dictionary declares a local or a discard for its key and for its value.");
				return null;
			}

			if (!SymbolEqualityComparer.Default.Equals(local.Type, expected))
				Report(single, "statement", $"foreach over a dictionary declares its locals with var or as the types of its keys and values, here {Display(expected)}.");
			if (irType.Kind == Kind.Tuple)
			{
				var tuple = new Name(Fresh("k"), irType);
				TupleLocalOf(local, tuple, body);
				return new Parameter(tuple.Identifier, irType);
			}

			if (!IsRead(local))
				return null;
			_aliases[local] = new Name(Rename(local.Name), irType);
			declared.Add(local);
			return new Parameter(Rename(local.Name), irType);
		}

		var keyLocal = Local(parts[0], arguments[0], keyType);
		var valueLocal = Local(parts[1], arguments[1], valueType);
		LowerStatement(loop.Statement, body);
		foreach (var local in declared)
			_aliases.Remove(local);
		if (dictionary is null)
			SortedPairLoop(loop.Expression, feature!, keyLocal, valueLocal, body, into);
		else
			into.Add(new ForEachLoop(dictionary, Iterated.Entries, keyLocal, valueLocal, Fresh("e"), new Block(body)));
	}
}
