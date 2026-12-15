using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for dictionaries and sets: <c>Dictionary&lt;TKey, TValue&gt;</c>,
/// <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c> and <c>HashSet&lt;T&gt;</c>, the types their keys and elements take, their
/// creation, the indexer, <c>Count</c>, <c>TryGetValue</c> and <c>foreach</c> over a set and over a dictionary's keys,
/// values and pairs. Their other members are bindings of the built-in binding file. docs/subset.md gives the lowering of each.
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
		type is INamedTypeSymbol { Arity: 2, Name: "Dictionary" or "IReadOnlyDictionary" or "OrderedDictionary" } named && IsCollectionsGeneric(named);

	private static bool IsDictionaryClass(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 2, Name: "Dictionary" or "OrderedDictionary" } named && IsCollectionsGeneric(named);

	/// <summary>
	/// Whether a dictionary or a set of string keys is made with <c>new(StringComparer.Ordinal)</c>, which compares as each
	/// target's map and set compare a string, by its UTF-16 units.
	/// </summary>
	private bool IsOrdinalComparer(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor) =>
		constructor.Parameters is [{ Type: INamedTypeSymbol { Name: "IEqualityComparer", TypeArguments: [{ SpecialType: SpecialType.System_String }] } }]
		&& creation.ArgumentList?.Arguments is [{ NameColon: null, Expression: var comparer }]
		&& _model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: { Name: "StringComparer", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>Whether a type is <c>HashSet&lt;T&gt;</c>.</summary>
	private static bool IsSet(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 1, Name: "HashSet" } named && IsCollectionsGeneric(named);

	private static bool IsKeyValuePair(ITypeSymbol? type) => type is INamedTypeSymbol { Arity: 2, Name: "KeyValuePair" } named && IsCollectionsGeneric(named);

	private IrType MapDictionary(INamedTypeSymbol dictionary, bool nullable, SyntaxNode at)
	{
		RefuseKey(dictionary.TypeArguments[0], "a key of a dictionary", at);
		return IrType.MapOf(Map(dictionary.TypeArguments[0], at), Map(dictionary.TypeArguments[1], at), nullable);
	}

	private IrType MapSet(INamedTypeSymbol set, bool nullable, SyntaxNode at)
	{
		RefuseKey(set.TypeArguments[0], "an element of a set", at);
		return IrType.SetOf(Map(set.TypeArguments[0], at), nullable);
	}

	/// <summary>
	/// Refuses a key of a dictionary or an element of a set that the targets do not compare as .NET's default comparer
	/// does, once for each type. A string, an int, a char and an enum are compared by their values everywhere. An object
	/// of a class of the sources is compared by its reference everywhere unless the class or a base overrides Equals or
	/// GetHashCode or implements IEquatable, which TypeScript's Map and Set do not call. A record, a struct, a tuple, a
	/// double, an interface and a type parameter are refused.
	/// </summary>
	private void RefuseKey(ITypeSymbol key, string what, SyntaxNode at)
	{
		if (IsKey(key) || !_refusedKeys.Add(key))
			return;
		Report(
			at, "key",
			$"{Display(key)}{(key.NullableAnnotation == NullableAnnotation.Annotated ? "?" : "")} is not {what}. The targets compare it otherwise than .NET does. "
			+ "A key is a string, an int, a char, an enum, or an object of a class of the sources that keeps object's Equals and GetHashCode, which every target compares by its reference.");
	}

	private static bool IsKey(ITypeSymbol key)
	{
		if (key.NullableAnnotation == NullableAnnotation.Annotated)
			return false;
		if (key.SpecialType is SpecialType.System_String or SpecialType.System_Int32 or SpecialType.System_Char || key.TypeKind == TypeKind.Enum)
			return true;
		if (key is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named || !IsSource(named))
			return false;
		for (var at = named; at is not null && IsSource(at); at = at.BaseType)
		{
			var overrides = at.GetMembers().OfType<IMethodSymbol>().Any(method => method is { IsOverride: true, Name: "Equals" or "GetHashCode" });
			var equatable = at.Interfaces.Any(implemented => implemented is { Name: "IEquatable", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } });
			if (overrides || equatable)
				return false;
		}

		return true;
	}

	/// <summary>
	/// <c>new Dictionary&lt;TKey, TValue&gt;()</c> and <c>new HashSet&lt;T&gt;()</c>, which are empty, with or without the
	/// ordinal comparer of string keys. A collection
	/// initializer is refused: a dictionary is filled with its indexer or Add, and a set with elements is a collection
	/// expression.
	/// </summary>
	private ArrayLiteral LowerNewCollection(BaseObjectCreationExpressionSyntax creation)
	{
		if (creation.Initializer is not null)
		{
			Report(
				creation.Initializer, "initializer",
				"A collection initializer has no lowering. A dictionary is made empty and filled with its indexer or Add, and a set with elements is a collection expression, as [a, b].");
		}

		return new ArrayLiteral([], TypeOf(creation) with { Nullable = false });
	}

	/// <summary>A set with its elements, or an empty dictionary, of a collection expression.</summary>
	private Expr LowerCollectionData(ExpressionSyntax syntax, IReadOnlyList<ExpressionSyntax> elements, ITypeSymbol collection)
	{
		if (IsDictionary(collection) && elements.Count > 0)
		{
			Report(syntax, "expression", "A dictionary's collection expression is empty. A dictionary is filled with its indexer or Add.");
			return Zero;
		}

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
	/// TypeScript's <c>set</c> and Java's <c>put</c> do not give the value assigned. A compound assignment reads the entry,
	/// which throws when it is missing, as in .NET.
	/// </summary>
	private Expr LowerEntryAssignment(AssignmentExpressionSyntax assignment, Intrinsic entry, Expr? made)
	{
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
	/// .NET's default of a type, which a TryGetValue or a TryDequeue that finds nothing writes to its out value: 0, false,
	/// <c>'\0'</c>, the zero of a struct, or null.
	/// </summary>
	private Expr AbsentOf(ITypeSymbol type, SyntaxNode at) => Primitive(type) switch
	{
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
		if (Unwrap(loop.Expression) is MemberAccessExpressionSyntax { Expression: var owner } access
			&& _model.GetSymbolInfo(access).Symbol is IPropertySymbol { Name: "Keys" or "Values" } part && IsDictionary(part.ContainingType))
		{
			var map = LowerValue(owner);
			var keys = part.Name == "Keys";
			var element = ((INamedTypeSymbol)part.ContainingType).TypeArguments[keys ? 0 : 1];
			LowerItemLoop(loop, item, map, keys ? Iterated.Keys : Iterated.Values, element, keys ? KeyOf(map) : ValueOf(map), into);
			return true;
		}

		var type = _model.GetTypeInfo(loop.Expression).Type;
		if (IsSet(type))
		{
			var set = LowerValue(loop.Expression);
			LowerItemLoop(loop, item, set, Iterated.Elements, ((INamedTypeSymbol)type!).TypeArguments[0], set.Type.ElementType(), into);
			return true;
		}

		if (!IsDictionary(type))
			return false;

		var dictionary = LowerValue(loop.Expression);
		var reads = loop.Statement.DescendantNodes().OfType<IdentifierNameSyntax>()
			.Where(name => SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(name).Symbol, item))
			.Select(name => name.Parent is MemberAccessExpressionSyntax read && read.Expression == name ? read.Name.Identifier.Text : null)
			.ToHashSet();
		var key = reads.Contains("Key") ? new Name(Fresh("k"), KeyOf(dictionary)) : null;
		var value = reads.Contains("Value") ? new Name(Fresh("v"), ValueOf(dictionary)) : null;
		_pairs[item] = (key, value);
		var body = new List<Stmt>();
		LowerStatement(loop.Statement, body);
		_pairs.Remove(item);
		into.Add(new ForEachLoop(
			dictionary, Iterated.Entries, key is null ? null : new Parameter(key.Identifier, key.Type), value is null ? null : new Parameter(value.Identifier, value.Type),
			Fresh("e"), new Block(body)));
		return true;
	}

	private void LowerItemLoop(ForEachStatementSyntax loop, ILocalSymbol item, Expr collection, Iterated over, ITypeSymbol element, IrType elementType, List<Stmt> into)
	{
		if (!SymbolEqualityComparer.Default.Equals(item.Type, element))
			Report(loop.Type, "statement", $"foreach over a dictionary or a set declares its local with var or as {Display(element)}, the type of what it runs over.");
		var body = new List<Stmt>();
		LowerStatement(loop.Statement, body);
		into.Add(new ForEachLoop(collection, over, new Parameter(Rename(item.Name), elementType), null, "", new Block(body)));
	}

	/// <summary>
	/// <c>foreach (var (key, value) in dictionary)</c>, which deconstructs each pair into two locals. A local the body does
	/// not read, or a discard, is not written.
	/// </summary>
	private void LowerPairForEach(ForEachVariableStatementSyntax loop, List<Stmt> into)
	{
		var type = _model.GetTypeInfo(loop.Expression).Type;
		var parts = loop.Variable switch
		{
			DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax { Variables: [var key, var value] } } => [key, value],
			TupleExpressionSyntax { Arguments: [{ Expression: DeclarationExpressionSyntax { Designation: var key } }, { Expression: DeclarationExpressionSyntax { Designation: var value } }] } =>
				new[] { key, value },
			_ => null,
		};
		if (!IsDictionary(type) || parts is null)
		{
			Report(loop, "statement", "foreach deconstructs the pairs of a dictionary, into two new locals, as var (key, value).");
			return;
		}

		var dictionary = LowerValue(loop.Expression);
		var arguments = ((INamedTypeSymbol)type!).TypeArguments;
		var declared = new List<ILocalSymbol>();

		// C# gives a local of var deconstructed a type that may be null, and each local has the type of the dictionary's keys or values here.
		Parameter? Local(VariableDesignationSyntax designation, ITypeSymbol expected, IrType irType)
		{
			if (designation is not SingleVariableDesignationSyntax single || _model.GetDeclaredSymbol(single) is not ILocalSymbol local)
				return null;
			if (!SymbolEqualityComparer.Default.Equals(local.Type, expected))
				Report(single, "statement", $"foreach over a dictionary declares its locals with var or as the types of its keys and values, here {Display(expected)}.");
			if (!IsRead(local))
				return null;
			_aliases[local] = new Name(Rename(local.Name), irType);
			declared.Add(local);
			return new Parameter(Rename(local.Name), irType);
		}

		var keyLocal = Local(parts[0], arguments[0], KeyOf(dictionary));
		var valueLocal = Local(parts[1], arguments[1], ValueOf(dictionary));
		var body = new List<Stmt>();
		LowerStatement(loop.Statement, body);
		foreach (var local in declared)
			_aliases.Remove(local);
		into.Add(new ForEachLoop(dictionary, Iterated.Entries, keyLocal, valueLocal, Fresh("e"), new Block(body)));
	}
}
