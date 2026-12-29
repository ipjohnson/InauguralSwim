using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end: reads C# with Roslyn's semantic model and lowers it to the tree of Ir.cs. A construct it has no
/// lowering for becomes a <see cref="Problem"/>, so what it accepts is the subset of docs/subset.md. The sources of each
/// feature of C# of <paramref name="features"/> are a unit of their own, named after the feature, that uses no unit, and
/// <see cref="LowerFeature"/> lowers one with the same refusals.
/// </summary>
internal sealed partial class Lowerer(
	Compilations compilations,
	IReadOnlyList<Unit> units,
	IReadOnlyDictionary<string, Feature> features,
	IReadOnlyList<BindingEntry> entries,
	Bindings bindings,
	List<Problem> problems)
{
	private static readonly Literal Zero = new(0, IrType.Int);

	// Words one of the targets reserves and C# does not.
	private static readonly HashSet<string> Reserved =
	[
		"function", "var", "let", "final", "late", "dynamic", "extends", "implements", "import", "export", "package", "native", "super", "with",
		"arguments", "eval", "delete", "typeof", "instanceof", "boolean", "byte", "short", "transient", "synchronized", "strictfp", "covariant",
		"factory", "library", "mixin", "part", "show", "hide", "rethrow", "assert", "num", "required", "await", "yield", "async", "constructor",
		.. Emitter.RuntimeFunctions,
	];

	private readonly Dictionary<ISymbol, Root> _roots = new(SymbolEqualityComparer.Default);
	private readonly Dictionary<ILocalSymbol, bool> _nullableLocals = new(SymbolEqualityComparer.Default);
	private readonly List<OutputName> _names = [];

	private readonly Dictionary<ILocalSymbol, bool> _boxedLocals = new(SymbolEqualityComparer.Default);
	private readonly Dictionary<IParameterSymbol, bool> _boxedValueSpans = new(SymbolEqualityComparer.Default);

	// The span parameters passed by value that the method's body copies into their boxes before its first statement.
	private readonly List<(string Name, ITypeSymbol Type, SyntaxNode At)> _spanParameterBoxes = [];
	private readonly Dictionary<ILocalSymbol, bool> _genericOutLocals = new(SymbolEqualityComparer.Default);

	// The names of the locals that the output names apart from another local of their name.
	private readonly Dictionary<ILocalSymbol, string> _localNames = new(SymbolEqualityComparer.Default);

	// The element that each ref local of an element of an array or a list names, at the locals that hold the collection and
	// the index.
	private readonly Dictionary<ILocalSymbol, Expr> _refLocals = new(SymbolEqualityComparer.Default);

	// The locals that out var declares in the member being lowered, which a statement declares before it runs.
	private readonly HashSet<ILocalSymbol> _hoisted = new(SymbolEqualityComparer.Default);
	private readonly Dictionary<string, Unit> _featureUnits = features.Values.Where(feature => feature.IsCSharp)
		.ToDictionary(feature => feature.Name, feature => new Unit(feature.Name, [], feature.Sources), StringComparer.Ordinal);
	private readonly Dictionary<string, string> _unitOfPath = units.Concat(features.Values.Where(feature => feature.IsCSharp).Select(feature => new Unit(feature.Name, [], feature.Sources)))
		.SelectMany(unit => unit.Sources.Select(source => (source.Path, unit.Name)))
		.ToDictionary(pair => pair.Path, pair => pair.Name, StringComparer.Ordinal);
	private Unit _unit = null!;
	private readonly Dictionary<string, HashSet<string>> _typeNames = new(StringComparer.Ordinal);

	/// <summary>The compilation of the unit being lowered, which references those it uses, or the top one before a unit.</summary>
	private CSharpCompilation Compilation => _unit is null ? compilations.Top : compilations.Of(_unit.Name);

	private SemanticModel Model(SyntaxTree tree) => compilations.Model(tree);

	private string _declaring = null!;

	// The dictionary whose collection initializer runs after it is made, while it is made.
	private BaseObjectCreationExpressionSyntax? _madeBeforeInitializer;
	private SemanticModel _model = null!;
	private INamedTypeSymbol _type = null!;
	private bool _returnsSpan;

	/// <summary>The tuple that the member being lowered returns its span as, when it carries its array, as <see cref="Carries"/> gives.</summary>
	private IrType? _carried;

	// The value of the method SetItem of an indexer that gives a ref, which each return ref of its getter's body assigns,
	// or null outside it.
	private Name? _refSetter;

	// The tuple the method being lowered returns, in C# and in the output, or null when it returns no tuple.
	private (INamedTypeSymbol Symbol, IrType Type)? _tupleReturn;
	private int _unchecked;

	// Whether the expression being lowered is inside checked(...) and not inside an unchecked(...) in it.
	private bool _checked;
	private int _temporaries;
	private bool _arrayData;

	// The primary constructor of the type being lowered and its body, to which each initializer that reads its parameters
	// moves, or null when the type has none.
	private IMethodSymbol? _primary;
	private List<Stmt>? _primaryBody;

	// The instance field initializers of a struct with constructors, in their order, which each of its constructors that
	// calls no other runs, or null for another type.
	private List<Stmt>? _structInitializers;

	// The statements of the statement being lowered, before which a call of a member with a binding declares its locals.
	private List<Stmt>? _before;

	// The statements before the statement being lowered while a branch of it lowers into statements of its own, or null
	// outside such a branch.
	private List<Stmt>? _outer;

	// The places that the call being lowered takes by ref through an array of one element of their own, each with its
	// array, which the call writes back after it returns, or null outside a call.
	private List<(Expr Place, Name Box)>? _writeBacks;

	// The branches of conditionals and the right operands of && and || that are being lowered into statements of their own,
	// before the statement and inside an if statement, where a call in them reads its values into locals.
	private readonly HashSet<ExpressionSyntax> _branches = [];

	// The objects with an initializer and the with expressions that are being made into a local before the statement, whose
	// initializer's values are lowered after the object, so a value in it reads its own locals after the object's.
	private readonly HashSet<ExpressionSyntax> _made = [];

	// The methods that give the values of the static fields of the type being lowered whose values read values into locals.
	private readonly List<MethodDecl> _fieldMethods = [];

	// The fields of the UTF-8 string literals of the type being lowered, each with its text, or null outside a type.
	private List<(string Text, FieldDecl Field)>? _utf8Fields;

	// The full names of the records that a record of any unit extends, read once.
	private HashSet<string>? _extendedRecords;

	// The span of an array or of a call that a statement reads into locals, by its expression, with the statements they are
	// declared in, so a span that is lowered twice is read once.
	private readonly Dictionary<ExpressionSyntax, (List<Stmt> Before, Triple Span)> _heldSpans = [];

	/// <summary>The arguments that <see cref="CallArguments"/> read into locals before their statement, so a later argument may read its own there.</summary>
	private readonly HashSet<ExpressionSyntax> _heldArguments = [];

	private enum RootKind
	{
		Any,
		Parameter,
		Field,
		ArrayField,
		Unknown,
	}

	/// <summary>Whose array a returned span views: one span parameter's, one span field's of <c>this</c>, or one array field of <c>this</c>.</summary>
	private readonly record struct Root(RootKind Kind, int Index = -1, string? Field = null)
	{
		/// <summary>An array field of a nullable type, which is null where the member returns the empty span.</summary>
		public bool IsNullable { get; init; }
	}

	private readonly record struct Triple(Expr Array, Expr Offset, Expr Count);

	public List<LoweredUnit> Lower()
	{
		ReadBindings();
		return [.. units.Select(LowerUnit)];
	}

	/// <summary>
	/// The unit of a feature of C#, after <see cref="Lower"/>. Its sources declare one class, named after the feature in
	/// Pascal case and with no TargetName, which each target writes as the feature's file and imports by that name. Anything
	/// else is refused with the rule <c>feature</c>.
	/// </summary>
	public LoweredUnit LowerFeature(string feature)
	{
		var unit = _featureUnits[feature];
		var lowered = LowerUnit(unit) with { IsFeature = true };
		var name = Feature.ClassName(feature);
		if (lowered is not { Classes: [{ } declaration], Delegates: [], Natives: [] } || declaration.Identifier != name || lowered.Names.Any(given => given.Member is null))
			problems.Add(new Problem(unit.Sources[0].Path, 1, "feature", $"The feature {feature} is C#, so its sources declare one class, {name}, with no TargetName, and no other type."));
		return lowered;
	}

	private LoweredUnit LowerUnit(Unit unit)
	{
		_unit = unit;
		_names.Clear();
		var classes = new List<ClassDecl>();
		var delegates = new List<DelegateDecl>();
		var natives = new List<NativeType>();
		var merged = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
		foreach (var tree in Compilation.SyntaxTrees.Where(tree => _unitOfPath.GetValueOrDefault(tree.FilePath) == unit.Name))
		{
			_model = Model(tree);

			// The front end does not read inside a native type or a type for .NET only, which may use anything.
			foreach (var node in tree.GetRoot().DescendantNodes(node => !IsEscaped(node)))
			{
				switch (node)
				{
					case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax when _model.GetDeclaredSymbol(node) is { } escaped && Has(escaped, DotNetOnlyAttribute):
						break;
					case BaseTypeDeclarationSyntax or DelegateDeclarationSyntax when _model.GetDeclaredSymbol(node) is { ContainingType.IsGenericType: true } nested:
						if (merged.Add((INamedTypeSymbol)nested))
							Report(node, "type", $"{nested.Name} is nested in a generic type. The output writes a nested type as a type of its own, outside the type parameters it reads.");
						break;
					case BaseTypeDeclarationSyntax type when _model.GetDeclaredSymbol(type) is { } native && IsNative(native):
						if (merged.Add(native))
						{
							natives.Add(LowerNative(native));
							NamesOf(native);
						}

						break;
					case TypeDeclarationSyntax type when InlineArrayElement(_model.GetDeclaredSymbol(type)) is not null:
						break;
					case TypeDeclarationSyntax type:
						// A partial type is lowered once, from all its parts, where its first part is.
						var symbol = _model.GetDeclaredSymbol(type)!;
						_declaring = Joined(symbol);
						if (merged.Add(symbol) && LowerType(symbol) is { } lowered)
						{
							classes.Add(lowered);
							NamesOf(symbol);
						}

						break;
					case DelegateDeclarationSyntax declaration:
						var function = _model.GetDeclaredSymbol(declaration)!;
						_declaring = Joined(function);
						RefuseDotNetOnly(declaration);
						var invoke = function.DelegateInvokeMethod!;
						delegates.Add(new DelegateDecl(_declaring, Parameters(invoke, declaration), Map(invoke.ReturnType, declaration), PlaceOf(declaration))
						{
							TypeParameters = TypeParametersOf(function.TypeParameters, declaration),
						});
						Names(function, _declaring, null);
						break;
					case EnumDeclarationSyntax declaration:
						_declaring = Joined(_model.GetDeclaredSymbol(declaration)!);
						if (LowerEnum(declaration) is { } constants)
						{
							classes.Add(constants);
							NamesOf(_model.GetDeclaredSymbol(declaration)!);
						}

						break;
				}
			}
		}

		return new LoweredUnit(unit.Name, classes, delegates) { Natives = natives, Names = [.. _names], Uses = unit.Uses };
	}

	/// <summary>
	/// A type of the sources that the type being lowered names. The rule <c>unit</c> refuses a type of a unit that the
	/// unit being lowered does not use.
	/// The class of a feature of C# that replaces a type of .NET, as <c>Queue&lt;T&gt;</c>, has its feature, and any unit
	/// may name it.
	/// </summary>
	private TypeReference Owner(INamedTypeSymbol type, SyntaxNode at)
	{
		if (StructFeature(type) is { } replaced)
			type = replaced;
		var unit = UnitOf(type);
		var feature = unit != _unit.Name && _featureUnits.ContainsKey(unit) ? unit : null;
		var reference = new TypeReference(
			Joined(type), unit, type.TypeKind == TypeKind.Delegate, IsNative(type), Feature: feature, IsInterface: type.TypeKind == TypeKind.Interface, IsValue: IsValueType(type),
			IsStruct: IsCopiedStruct(type), IsEquatable: OverridesEquals(type))
		{
			Arguments = TypeArgumentsOf(type, at),
		};
		if ((reference.Name == _declaring && reference.Unit == _unit.Name) || feature is not null)
			return reference;
		RefuseUnit(type, at);
		if (reference.Unit != _unit.Name)
			RefuseForeignTuples(at);
		return reference;
	}

	/// <summary>The unit of a type of the sources, or the unit being lowered for a type of .NET.</summary>
	private string UnitOf(INamedTypeSymbol type) =>
		_unitOfPath.TryGetValue(type.DeclaringSyntaxReferences.FirstOrDefault()?.SyntaxTree.FilePath ?? "", out var unit) ? unit : _unit.Name;

	/// <summary>Refuses a type of a unit that the unit being lowered does not use, with the rule <c>unit</c>.</summary>
	private void RefuseUnit(INamedTypeSymbol type, SyntaxNode at)
	{
		var owner = UnitOf(type);
		if (owner != _unit.Name && !_unit.Uses.Contains(owner))
			Report(at, "unit", $"{Joined(type)} is in the unit {owner}, which the unit {_unit.Name} does not use.");
	}

	/// <summary>
	/// A type's name in the output: a nested type's is joined to the names of the types around it, as <c>OuterInner</c>,
	/// or <c>Outer_Inner</c> when a type that is not nested in its unit has the name <c>OuterInner</c>.
	/// </summary>
	private static string Joined(INamedTypeSymbol type)
	{
		if (type.ContainingType is not { } outer)
			return type.Name;
		var around = Joined(outer);
		return TopLevelNames.GetValue(type.ContainingAssembly, NamesOfTypes).Contains(around + type.Name) ? around + "_" + type.Name : around + type.Name;
	}

	private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IAssemblySymbol, HashSet<string>> TopLevelNames = [];

	/// <summary>The names of the types of an assembly that are not nested.</summary>
	private static HashSet<string> NamesOfTypes(IAssemblySymbol assembly)
	{
		var names = new HashSet<string>(StringComparer.Ordinal);
		var namespaces = new Stack<INamespaceSymbol>([assembly.GlobalNamespace]);
		while (namespaces.TryPop(out var at))
		{
			names.UnionWith(at.GetTypeMembers().Select(type => type.Name));
			foreach (var inner in at.GetNamespaceMembers())
				namespaces.Push(inner);
		}

		return names;
	}

	/// <summary>
	/// Whether a member is private in the output. A type's nested types are types of their own there, and they read its
	/// private members, so a type with nested types has none.
	/// </summary>
	private static bool IsPrivate(ISymbol member) => member.DeclaredAccessibility == Accessibility.Private && member.ContainingType.GetTypeMembers().Length == 0;

	private static Place PlaceOf(SyntaxNode node)
	{
		var span = node.GetLocation().GetLineSpan();
		return new Place(span.Path, span.StartLinePosition.Line + 1);
	}

	private void Report(SyntaxNode node, string rule, string text) => Report(node.GetLocation(), rule, text);

	private void Report(Location location, string rule, string text)
	{
		var span = location.GetLineSpan();
		var problem = new Problem(span.Path, span.StartLinePosition.Line + 1, rule, text);
		if (!problems.Contains(problem))
			problems.Add(problem);
	}

	/// <summary>
	/// A local's or a parameter's name in the output, with a <c>_</c> after a word a target reserves. A keyword of C#, which
	/// C# names only as <c>@class</c>, is one, because each target reserves most of them.
	/// </summary>
	private static string Rename(string name) => Reserved.Contains(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? name + "_" : name;

	/// <summary>A local's name in the output, which is its own name unless another local of the statement has it.</summary>
	private string LocalName(ILocalSymbol local) => _localNames.GetValueOrDefault(local) ?? Rename(local.Name);

	/// <summary>
	/// The array of a span field. Another type reads it to rebuild a span this type returns, so it has no leading
	/// underscore, which makes a name private to its library in Dart.
	/// </summary>
	private static string ArrayField(string field) => field.TrimStart('_') + "_a";

	private string Fresh(string suffix) => $"t{++_temporaries}_{suffix}";

	private static bool IsSource(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Length > 0;

	private static bool IsSpan(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "Span" or "ReadOnlySpan", IsGenericType: true, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	/// <summary>Whether a type is a struct of the sources that declares a constructor, a primary one included.</summary>
	private static bool HasConstructors(INamedTypeSymbol type) =>
		type.TypeKind == TypeKind.Struct && IsSource(type) && type.InstanceConstructors.Any(constructor => !constructor.IsImplicitlyDeclared);

	/// <summary>
	/// Whether a struct of the sources has a zero, which the output makes with a constructor without parameters whose
	/// fields hold their zeros. A struct that declares a constructor without parameters has none, because <c>new S()</c>
	/// runs that constructor.
	/// </summary>
	private static bool HasZero(INamedTypeSymbol type) =>
		!type.InstanceConstructors.Any(constructor => !constructor.IsImplicitlyDeclared && constructor.Parameters.Length == 0);

	private static bool IsSourceStruct(ITypeSymbol? type) => (type is INamedTypeSymbol { TypeKind: TypeKind.Struct, IsTupleType: false } named && IsSource(named)) || IsReplacedStruct(type);

	/// <summary>
	/// A struct of the sources that is not readonly, whose copy C# makes on assignment. The output holds it as one object,
	/// so it writes a copy where C# copies it.
	/// </summary>
	private static bool IsCopiedStruct(ITypeSymbol? type) => IsSourceStruct(type) && !type!.IsReadOnly;

	/// <summary>A record, a record struct or a readonly struct of the sources, which is compared by its fields and copied by <c>with</c>.</summary>
	private static bool IsValueType(ITypeSymbol? type) =>
		(type is INamedTypeSymbol named && IsSource(named) && (named.IsRecord || (named.TypeKind == TypeKind.Struct && named.IsReadOnly && !named.IsRefLikeType))) || IsReplacedStruct(type);

	private static ExpressionSyntax Unwrap(ExpressionSyntax syntax)
	{
		while (syntax is ParenthesizedExpressionSyntax parenthesized)
			syntax = parenthesized.Expression;
		return syntax;
	}

	/// <summary>
	/// The kind of a type's values. An <c>sbyte</c>, a <c>byte</c>, a <c>short</c> and a <c>ushort</c> are ints, which
	/// every conversion to them wraps to 8 or 16 bits.
	/// </summary>
	private static Kind Primitive(ITypeSymbol? type) => type is INamedTypeSymbol { TypeKind: TypeKind.Enum } ? Kind.Int : IsBigInteger(type) ? Kind.BigInteger : type?.SpecialType switch
	{
		SpecialType.System_Int32 or SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 => Kind.Int,
		SpecialType.System_Int64 => Kind.Long,
		SpecialType.System_UInt32 => Kind.UInt,
		SpecialType.System_UInt64 => Kind.ULong,
		SpecialType.System_Double => Kind.Double,
		SpecialType.System_Boolean => Kind.Bool,
		SpecialType.System_Char => Kind.Char,
		SpecialType.System_String => Kind.String,
		SpecialType.System_Void => Kind.Void,
		_ => Kind.Object,
	};

	/// <summary>Whether a type is <c>System.Numerics.BigInteger</c>.</summary>
	private static bool IsBigInteger(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "BigInteger", ContainingNamespace: { Name: "Numerics", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>The type of an <c>int?</c>, a <c>uint?</c>, a <c>char?</c>, a <c>double?</c> or a <c>bool?</c>, or null for any other type.</summary>
	private static Kind? NullableValue(ITypeSymbol? type) =>
		type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] }
		&& Primitive(value) is var kind && kind is Kind.Int or Kind.UInt or Kind.Char or Kind.Double or Kind.Bool
			? kind
			: null;

	private static bool IsNullable(ITypeSymbol? type) => type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T };

	/// <summary>The struct of a nullable struct of the sources, as <c>Rect?</c>, which the output holds as a reference that may be null.</summary>
	private static INamedTypeSymbol? NullableStruct(ITypeSymbol? type) =>
		type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [INamedTypeSymbol inner] } && IsSourceStruct(inner) && !inner.IsRefLikeType
			? inner
			: null;

	/// <summary>The tuple of a nullable tuple, as <c>(int, int)?</c>, which the output holds as the tuple's one object or null.</summary>
	private static INamedTypeSymbol? NullableTuple(ITypeSymbol? type) =>
		type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [INamedTypeSymbol { IsTupleType: true } inner] } ? inner : null;

	private static bool IsTuple(ITypeSymbol? type) => type is INamedTypeSymbol { IsTupleType: true };

	/// <summary>The pair of a nullable <c>KeyValuePair</c>, which the output holds as the tuple of its key and value or null.</summary>
	private static INamedTypeSymbol? NullablePair(ITypeSymbol? type) =>
		type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [INamedTypeSymbol inner] } && IsKeyValuePair(inner) ? inner : null;

	/// <summary>The type of a tuple held outside a local, which the output holds as one object.</summary>
	private IrType TupleObjectType(INamedTypeSymbol tuple, SyntaxNode at)
	{
		// The output shares a tuple object where C# copies the tuple, which keeps C#'s copy only while no element is written.
		if (tuple.TupleElements.Any(element => IsCopiedStruct(element.Type) || IsCopiedStruct(NullableStruct(element.Type))))
			Report(at, "tuple", "A tuple held outside a local has no element of a struct that is not readonly, or of a nullable one, because the output shares the tuple where C# copies it.");
		return TupleType(tuple, _unit.Name, at);
	}

	private IrType Map(ITypeSymbol? type, SyntaxNode at)
	{
		if (type is { SpecialType: SpecialType.System_Object })
			return new IrType(Kind.Any, Nullable: type.NullableAnnotation == NullableAnnotation.Annotated);
		if (NullableValue(type) is { } value)
			return new IrType(value, Nullable: true);
		if (NullableStruct(type) is { } structType)
			return Map(structType, at) with { Nullable = true };
		if (NullableTuple(type) is { } tuple)
			return TupleObjectType(tuple, at) with { Nullable = true };
		if (IsTuple(type))
			return TupleObjectType((INamedTypeSymbol)type!, at);
		if (IsKeyValuePair(type))
			return TupleObjectType(PairTuple(type!), at);
		if (NullablePair(type) is { } pair)
			return TupleObjectType(PairTuple(pair), at) with { Nullable = true };

		var primitive = Primitive(type);
		var nullable = type is { IsReferenceType: true, NullableAnnotation: NullableAnnotation.Annotated };
		if (primitive == Kind.String)
			return new IrType(Kind.String, Nullable: nullable);
		if (primitive != Kind.Object)
			return new IrType(primitive);
		if (type is ITypeParameterSymbol parameter)
			return MapParameter(parameter, nullable);
		if (type is IArrayTypeSymbol { Rank: > 1 } matrix)
			return MapMatrix(matrix, nullable, at);
		if (type is IArrayTypeSymbol { Rank: 1 } array && HasArray(array.ElementType))
			return ArrayType(array.ElementType, at) with { Nullable = nullable };
		if (InlineArrayElement(type) is { } inline)
			return ArrayType(inline.Element, at);
		if (type is IArrayTypeSymbol { Rank: 1 } held && (held.ElementType is IArrayTypeSymbol { Rank: 1 } || IsHeldInArray(held.ElementType)))
		{
			if (held.ElementType is ITypeParameterSymbol { ConstraintTypes.Length: > 0 } constrained)
				Report(at, "type", $"An array of {constrained.Name}, which is constrained to an interface, has no lowering, because Java erases it to an array of the interface and makes it as an array of Object.");
			return IrType.ArrayOfType(Map(held.ElementType, at) with { Nullable = false }, nullable);
		}
		if (IsList(type))
			return MapList((INamedTypeSymbol)type!, nullable, at);
		if (IsImmutableBuilder(type))
			return IrType.ListOf(Map(type!.ContainingType!.TypeArguments[0], at), nullable);
		if (IsDictionary(type))
			return MapDictionary((INamedTypeSymbol)type!, nullable, at);
		if (IsSet(type))
			return MapSet((INamedTypeSymbol)type!, nullable, at);
		if (IsAlternateLookup(type))
			return MapAlternateLookup((INamedTypeSymbol)type!, nullable, at);
		if (IsReplaced(type))
			return MapReplaced((INamedTypeSymbol)type!, nullable, at);
		if (IsReplacedStruct(type))
			return MapReplacedStruct(type!, at);
		if (IsSearchValues(type))
			return MapSearchValues((INamedTypeSymbol)type!, nullable, at);
		if (FunctionName(type) is not null)
			return MapFunction((INamedTypeSymbol)type!, nullable, at);
		if (type is INamedTypeSymbol { TypeKind: TypeKind.Delegate } function && IsSource(function))
			return new IrType(Kind.Delegate, Reference: Owner(function, at), Nullable: nullable);
		if (type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct or TypeKind.Interface } named && IsSource(named))
			return new IrType(Kind.Object, Reference: Owner(named, at), Nullable: nullable);
		if (bindings.TypeOf(type) is { } bound)
			return new IrType(Kind.Object, Reference: bound, Nullable: nullable);
		if (IsSpan(type))
			Report(at, "span", "A span is a local, a parameter, a field of a ref struct or a return value. Hold it in a span local, or copy it with ToArray where an object holds it.");
		else if (type is INamedTypeSymbol { Name: "Type", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } })
			Report(
				at, "type",
				"System.Type, as GetType() gives it, has no lowering, because the targets keep neither .NET's types nor their names: TypeScript and Java erase a type argument, and an output name may differ from the C# one. Test the type with a pattern, or write the name as a string or with nameof.");
		else
			Report(at, "type", $"The type {type?.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString() ?? "?"} has no lowering.");
		return IrType.Int;
	}

	/// <summary>Whether <see cref="Map"/> lowers the type without a problem.</summary>
	private bool Lowers(ITypeSymbol? type) =>
		Primitive(type) != Kind.Object
		|| IsObject(type)
		|| type is ITypeParameterSymbol
		|| NullableValue(type) is not null
		|| NullableStruct(type) is not null
		|| (NullableTuple(type) is { } nullableTuple && Lowers(nullableTuple))
		|| (IsTuple(type) && ((INamedTypeSymbol)type!).TupleElements is { Length: <= 7 } elements
			&& elements.All(element => !IsTuple(element.Type) && !IsSpan(element.Type) && element.Type is not ITypeParameterSymbol && Lowers(element.Type)))
		|| (IsKeyValuePair(type) && Lowers(PairTuple(type!)))
		|| (NullablePair(type) is { } nullablePair && Lowers(PairTuple(nullablePair)))
		|| (type is IArrayTypeSymbol { Rank: 1 } array
			&& (HasArray(array.ElementType) || ((array.ElementType is IArrayTypeSymbol { Rank: 1 } || IsHeldInArray(array.ElementType)) && Lowers(array.ElementType))))
		|| InlineArrayElement(type) is not null
		|| ((IsList(type) || IsDictionary(type) || IsSet(type)) && ((INamedTypeSymbol)type!).TypeArguments.All(Lowers))
		|| (IsImmutableBuilder(type) && Lowers(type!.ContainingType!.TypeArguments[0]))
		|| (IsAlternateLookup(type) && IsTextLookup((INamedTypeSymbol)type!) && Lowers(type!.ContainingType))
		|| (IsReplaced(type) && FeatureClass((INamedTypeSymbol)type!) is not null && ((INamedTypeSymbol)type!).TypeArguments.All(Lowers))
		|| StructFeature(type) is not null
		|| MatrixFeature(type) is not null
		|| (IsSearchValues(type) && ((INamedTypeSymbol)type!).TypeArguments[0].SpecialType == SpecialType.System_Char && SearchValuesFeature() is not null)
		|| (type is INamedTypeSymbol { TypeKind: TypeKind.Delegate or TypeKind.Class or TypeKind.Struct or TypeKind.Interface } named && IsSource(named))
		|| FunctionName(type) is not null
		|| bindings.TypeOf(type) is not null;

	/// <summary>
	/// Refuses the type of a value that a member, an index or a creation is used on, when the value is not a span and
	/// its type has no lowering, and gives whether it did. What is done with such a value follows from its type, so it
	/// has no problem of its own, and the refusal is the type's, once on a line.
	/// </summary>
	private bool RefuseTypeOf(ExpressionSyntax value, SyntaxNode at)
	{
		if (_model.GetSymbolInfo(value).Symbol is ITypeSymbol or INamespaceSymbol)
			return false;
		var type = _model.GetTypeInfo(value).Type;
		if (type is null or IErrorTypeSymbol || IsSpan(type) || Lowers(type))
			return false;
		Map(type, at);
		return true;
	}

	/// <summary>
	/// The element and the length of a struct of the sources with <c>[InlineArray(n)]</c> of one field of a number, a bool
	/// or a char, which the output writes as an array of that length, or null.
	/// </summary>
	private static (ITypeSymbol Element, int Length)? InlineArrayElement(ITypeSymbol? type) =>
		type is INamedTypeSymbol { TypeKind: TypeKind.Struct } named && IsSource(named)
		&& named.GetAttributes().FirstOrDefault(attribute => attribute.AttributeClass is { Name: "InlineArrayAttribute", ContainingNamespace: { Name: "CompilerServices", ContainingNamespace: { Name: "Runtime", ContainingNamespace.Name: "System" } } })
			is { ConstructorArguments: [{ Value: int length }] }
		&& named.GetMembers().OfType<IFieldSymbol>().Where(field => !field.IsStatic).ToList() is [{ Type: var element }]
		&& Primitive(element) is Kind.Int or Kind.Long or Kind.Double or Kind.Char or Kind.Bool
			? (element, length)
			: null;

	/// <summary>
	/// Whether a struct of the sources holds an inline array, in a field of its own or of a struct it holds. The output
	/// holds the inline array as an array, which a copy of the struct would share, where C# copies its elements.
	/// </summary>
	private static bool HoldsInlineArray(ITypeSymbol? type, int depth = 0) =>
		depth < 8 && type is INamedTypeSymbol named && IsSourceStruct(named) && InlineArrayElement(named) is null
		&& named.GetMembers().OfType<IFieldSymbol>().Any(field => !field.IsStatic && (InlineArrayElement(field.Type) is not null || HoldsInlineArray(field.Type, depth + 1)));

	/// <summary>
	/// Whether an array or a span of the element has a lowering: an element of a number, a char, a bool or a string, or
	/// of a class, an interface or a struct of the sources that is not generic.
	/// </summary>
	private static bool HasArray(ITypeSymbol element) =>
		Primitive(element) is Kind.Int or Kind.Long or Kind.UInt or Kind.Double or Kind.Char or Kind.Bool or Kind.String
		|| (element is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface or TypeKind.Struct, IsGenericType: false } named && IsSource(named))
		|| IsReplacedStruct(element);

	/// <summary>
	/// Whether an array of the element is an <see cref="IrType.ArrayOfType"/>: a list, a dictionary, a set, a type parameter,
	/// a generic class or interface of the sources, a tuple or a <c>KeyValuePair</c>, which may be nullable, or a nullable
	/// struct of the sources, whose elements are null until they are written.
	/// </summary>
	private static bool IsHeldInArray(ITypeSymbol element) =>
		IsList(element) || IsDictionary(element) || IsSet(element) || element is ITypeParameterSymbol || IsTuple(element) || NullableTuple(element) is not null
		|| IsKeyValuePair(element) || NullablePair(element) is not null || NullableStruct(element) is not null
		|| (element is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface, IsGenericType: true } named && IsSource(named));

	/// <summary>The array of an element that <see cref="HasArray"/> gives. An array of bytes is of <see cref="Kind.Byte"/>.</summary>
	private IrType ArrayType(ITypeSymbol element, SyntaxNode at) => element.SpecialType == SpecialType.System_Byte
		? IrType.ArrayOf(Kind.Byte)
		: Primitive(element) is var kind && kind != Kind.Object
			? IrType.ArrayOf(kind)
			: new IrType(Kind.Array, Kind.Object, Owner((INamedTypeSymbol)element, at));

	/// <summary>The array that holds the elements of a span.</summary>
	private IrType SpanArray(ITypeSymbol type, SyntaxNode at)
	{
		var element = ((INamedTypeSymbol)type).TypeArguments[0];
		if (HasArray(element))
			return ArrayType(element, at);

		// An element of a span of objects may be null already, so a nullable struct of the sources shares its array.
		if (NullableStruct(element) is { } inner && HasArray(inner))
			return ArrayType(inner, at);
		if (IsHeldInArray(element) || (Primitive(element) == Kind.Object && NullableValue(element) is null && !IsSpan(element) && Lowers(element)))
			return IrType.ArrayOfType(Map(element, at) with { Nullable = false });
		Report(at, "span", $"A span of {Display(element)} has no lowering. A span holds an int, a long, a double, a char, a bool, a string, a tuple, a type parameter, or another type that the subset lowers and that is not a number or a nullable one.");
		return IrType.ArrayOf(Kind.Int);
	}

	// Types and members

	private ClassDecl? LowerType(INamedTypeSymbol symbol)
	{
		var outer = _model;
		var outerUtf8Fields = _utf8Fields;
		_type = symbol;
		_utf8Fields = [];
		var fields = new List<FieldDecl>();
		var methods = new List<MethodDecl>();
		var constructors = new List<ConstructorDecl>();
		var parts = symbol.DeclaringSyntaxReferences.Select(reference => (TypeDeclarationSyntax)reference.GetSyntax()).ToList();
		var isInterface = symbol.TypeKind == TypeKind.Interface;
		var cloned = IsCloned(symbol);
		_primary = PrimaryConstructor(symbol);
		_primaryBody = _primary is null ? null : [];
		_structInitializers = HasConstructors(symbol) ? [] : null;
		foreach (var type in parts)
		{
			if (type is not (ClassDeclarationSyntax or InterfaceDeclarationSyntax or StructDeclarationSyntax or RecordDeclarationSyntax))
			{
				Report(type, "type", $"An {type.Keyword.Text} is allowed by the subset and not emitted yet.");
				_utf8Fields = outerUtf8Fields;
				return null;
			}

			if ((type is RecordDeclarationSyntax || symbol.IsRefLikeType) && type.TypeParameterList is { } generic)
				Report(generic, "type", "A generic record or ref struct has no lowering. A generic type is a class, an interface or a struct.");
			_model = Model(type.SyntaxTree);
			if (type.ParameterList is { } positional)
			{
				if (type is RecordDeclarationSyntax)
					LowerPositional(symbol, type, positional, fields, constructors);
				else
					LowerPrimary(symbol, type, positional, fields, constructors);
			}

			foreach (var member in type.Members)
			{
				// A member for .NET only and a bound member are not lowered, and so may use anything. A nested type or delegate is
				// lowered as a type of its own. One for .NET only that a call through another type of its hierarchy reaches is
				// refused.
				if (member is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
					continue;
				var isBound = member is MethodDeclarationSyntax or PropertyDeclarationSyntax && bindings.Of(_model.GetDeclaredSymbol(member)!) is not null;
				if (IsDotNetOnly(member) || isBound)
				{
					if (!isBound && member is MethodDeclarationSyntax or PropertyDeclarationSyntax && _model.GetDeclaredSymbol(member) is { } skipped
						&& (skipped.IsVirtual || skipped.IsAbstract || OverridesSource(skipped) || isInterface))
						Report(member, "dotnet-only", $"{skipped.Name} is virtual, abstract, an override or an interface's, so every type of its hierarchy has it in the targets.");
					continue;
				}

				RefuseDotNetOnly(member);
				if (symbol.IsGenericType && IsStaticOfGeneric(member))
				{
					Report(member, "member", $"A static member of the generic type {symbol.Name} has no lowering. C# has one for each type argument, and the targets one.");
					continue;
				}

				if (IsValueType(symbol) || IsCopiedStruct(symbol))
					RefuseValueMember(member);
				else if (cloned)
					RefuseClonedMember(member);
				if (IsValueType(symbol) && member is MethodDeclarationSyntax && _model.GetDeclaredSymbol(member) is IMethodSymbol objectEquals && IsForwardingObjectEquals(objectEquals))
					continue;
				if (isInterface && IsDefaultMember(member))
				{
					// A default body is copied into each class that takes it, and the interface declares the member.
					if (member is MethodDeclarationSyntax method)
						methods.Add(LowerMethod(method, isAbstract: true));
					else
						LowerAbstractProperty(_model.GetDeclaredSymbol((PropertyDeclarationSyntax)member)!, (PropertyDeclarationSyntax)member, methods);
					continue;
				}

				if (isInterface && !IsAbstractMember(member))
				{
					Report(member, "member", "An interface's member is a method or a property, without a body or with a default body. A static member and any other member have no lowering.");
					continue;
				}

				if (member is MethodDeclarationSyntax { ExplicitInterfaceSpecifier: not null } or PropertyDeclarationSyntax { ExplicitInterfaceSpecifier: not null })
				{
					if (Forwarded(_model.GetDeclaredSymbol(member)!) is null)
						Report(member, "member", "An explicit interface implementation has no lowering, because a type has one member of a name in the targets. Implement the member as a public one, or forward it to a member of its name, parameters and type.");
					continue;
				}

				if (member is BaseFieldDeclarationSyntax fieldDeclaration)
				{
					foreach (var variable in fieldDeclaration.Declaration.Variables)
						RefuseHiding(_model.GetDeclaredSymbol(variable)!, variable);
				}
				else if (_model.GetDeclaredSymbol(member) is { } declared)
				{
					RefuseHiding(declared, member);
				}

				switch (member)
				{
					case FieldDeclarationSyntax field:
						LowerFields(field, fields);
						break;
					case ConstructorDeclarationSyntax declaration:
						if (LowerConstructor(declaration) is { } constructor)
							constructors.Add(constructor);
						break;
					case MethodDeclarationSyntax declaration:
						methods.AddRange(LowerMethods(declaration));
						methods.AddRange(TextBodies(declaration));
						break;
					case PropertyDeclarationSyntax declaration:
						LowerProperty(declaration, fields, methods);
						break;
					case IndexerDeclarationSyntax declaration:
						LowerIndexer(declaration, methods);
						break;
					default:
						Report(member, "member", $"{member.Kind()} has no lowering.");
						break;
				}
			}
		}

		_model = Model(parts[0].SyntaxTree);
		if (DefaultConstructor(symbol, parts[0]) is { } implicitConstructor)
			constructors.Add(implicitConstructor);
		methods.AddRange(_fieldMethods);
		_fieldMethods.Clear();
		if (!isInterface)
			LowerDefaultMembers(symbol, fields, methods);

		// A static field's value may read a literal's field, which TypeScript and Java make in the order of the fields.
		fields.InsertRange(0, _utf8Fields.Select(held => held.Field));
		_utf8Fields = outerUtf8Fields;
		_model = outer;
		_primary = null;
		_primaryBody = null;
		if (_structInitializers is { } initializers)
		{
			constructors = [.. constructors.Select(constructor => constructor.Body is [ThisCall, ..] ? constructor : constructor with { Body = [.. initializers, .. constructor.Body] })];
			if (HasZero(symbol))
			{
				constructors.Add(new ConstructorDecl([], [], [], PlaceOf(parts[0])) { IsZero = true });
				fields = [.. fields.Select(field => field.IsStatic ? field : field with { IsReadOnly = false })];
			}
		}

		_structInitializers = null;
		var (extended, interfaces) = Hierarchy(symbol, parts);
		var comparesClass = symbol is { IsRecord: true, TypeKind: TypeKind.Class } && (extended is not null || IsExtendedRecord(symbol));
		if (comparesClass && OwnEquals(symbol) is { } own && BaseRecords(symbol).Any(record => OwnEquals(record) is not null))
			Report(own.DeclaringSyntaxReferences[0].GetSyntax(), "record", $"A record that extends a record with an Equals of its own declares no Equals({symbol.Name}), because Dart's override of a method takes the base's parameter. Compare the fields in the base's Equals.");
		var isException = IsSourceException(symbol);
		if (isException)
		{
			RefuseExceptionMembers(symbol);
			if (IsBaseException(symbol.BaseType) && symbol.InstanceConstructors.All(constructor => constructor.IsImplicitlyDeclared)
				&& ExceptionCallOf(symbol, null, null, null, parts[0]) is { } call)
				constructors.Add(new ConstructorDecl([], [], [call], PlaceOf(parts[0])));
		}

		return new ClassDecl(Joined(symbol), symbol.IsStatic, fields, constructors, methods)
		{
			IsException = isException,
			Kind = KindOf(symbol),
			Base = extended,
			Interfaces = IsStructArgument(symbol) ? [.. interfaces, StructValueMark] : interfaces,
			Place = PlaceOf(parts[0]),
			TypeParameters = TypeParametersOf(symbol.TypeParameters, parts[0]),
			IsValue = IsValueType(symbol),
			ComparesClass = comparesClass,
			IsStruct = IsCopiedStruct(symbol),
			IsCloned = cloned,
		};
	}

	/// <summary>
	/// The parameters of a positional record, each a property that the output writes as a field, and its primary
	/// constructor, which assigns them.
	/// </summary>
	private void LowerPositional(INamedTypeSymbol symbol, TypeDeclarationSyntax type, ParameterListSyntax list, List<FieldDecl> fields, List<ConstructorDecl> constructors)
	{
		var primary = _primary!;
		var owner = Owner(symbol, type);
		var body = _primaryBody!;
		if (symbol.BaseType is { IsRecord: true } extended && IsSource(extended))
		{
			var baseType = type.BaseList?.Types.FirstOrDefault() as PrimaryConstructorBaseTypeSyntax;
			var called = baseType is null
				? DefaultBaseConstructor(symbol, extended)
				: _model.GetSymbolInfo(baseType).Symbol as IMethodSymbol;
			if (called is not null)
				body.Add(new BaseCall(Owner(extended, type), Signature(called), Arguments(baseType?.ArgumentList, called, (SyntaxNode?)baseType ?? type)));
		}

		foreach (var parameter in primary.Parameters)
		{
			var at = parameter.DeclaringSyntaxReferences[0].GetSyntax();
			// C# declares no property of a parameter whose name is a property of a base record, and passes it to the base.
			if (!symbol.GetMembers(parameter.Name).Any() && BaseRecords(symbol).Any(record => record.GetMembers(parameter.Name).OfType<IPropertySymbol>().Any()))
				continue;
			if (symbol.GetMembers(parameter.Name).OfType<IPropertySymbol>().FirstOrDefault() is not { } property || !IsPositional(property))
			{
				Report(at, "record", $"The parameter {parameter.Name} of a positional record is its property, which the record does not declare again.");
				continue;
			}

			var name = AutoName(property);
			if (symbol.GetMembers().Any(member => !SymbolEqualityComparer.Default.Equals(member, property) && OutputName(member) == name))
				Report(at, "member", $"The property {property.Name} is the field {name}, which is the name of another member of {symbol.Name}.");
			var fieldType = Map(parameter.Type, at);
			fields.Add(new FieldDecl(name, fieldType, false, false, false, null, PlaceOf(at)));
			body.Add(new Evaluate(new Assign(new FieldRef(This(), owner, name, fieldType), new Name(Rename(parameter.Name), fieldType), fieldType)));
		}

		_returnsSpan = false;
		_tupleReturn = null;
		constructors.Add(new ConstructorDecl(Parameters(primary, list), Signature(primary), body, PlaceOf(type)));
	}

	/// <summary>Whether a property is one that a positional record's parameter declares.</summary>
	private static bool IsPositional(IPropertySymbol property) => property.DeclaringSyntaxReferences is [var reference] && reference.GetSyntax() is ParameterSyntax;

	/// <summary>The records of the sources that a record extends, from its base on.</summary>
	private static IEnumerable<INamedTypeSymbol> BaseRecords(INamedTypeSymbol record)
	{
		for (var at = record.BaseType; at is { IsRecord: true } && IsSource(at); at = at.BaseType)
			yield return at;
	}

	/// <summary>The <c>Equals(T)</c> that a record or a readonly struct <c>T</c> declares, or null.</summary>
	private static IMethodSymbol? OwnEquals(INamedTypeSymbol type) =>
		type.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault(method => method.Name == "Equals" && IsOwnEquality(method));

	/// <summary>Whether a record of any unit extends a record, by its full name, because each unit has symbols of its own.</summary>
	private bool IsExtendedRecord(INamedTypeSymbol record)
	{
		if (_extendedRecords is null)
		{
			_extendedRecords = [];
			foreach (var tree in compilations.Trees)
			{
				var model = compilations.Model(tree);
				foreach (var declaration in tree.GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>())
				{
					if (model.GetDeclaredSymbol(declaration)?.BaseType is { IsRecord: true } extended)
						_extendedRecords.Add(extended.OriginalDefinition.ToDisplayString());
				}
			}
		}

		return _extendedRecords.Contains(record.OriginalDefinition.ToDisplayString());
	}

	/// <summary>The primary constructor of a class, a struct or a record, or null when it has none.</summary>
	private static IMethodSymbol? PrimaryConstructor(INamedTypeSymbol type) =>
		type.InstanceConstructors.FirstOrDefault(constructor => constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is TypeDeclarationSyntax));

	/// <summary>Whether a parameter is one of the primary constructor of a class, a struct or a record.</summary>
	private static bool IsPrimaryParameter(ISymbol? symbol) =>
		symbol is IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.Constructor } constructor }
		&& constructor.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax() is TypeDeclarationSyntax);

	/// <summary>
	/// The primary constructor of a class or a struct, which calls the base's constructor with its arguments, keeps each
	/// parameter that a member reads in a private field of its name, as C# does, and then runs the initializers that read a
	/// parameter, which <see cref="LowerField"/> moves to its body.
	/// </summary>
	private void LowerPrimary(INamedTypeSymbol symbol, TypeDeclarationSyntax type, ParameterListSyntax list, List<FieldDecl> fields, List<ConstructorDecl> constructors)
	{
		var primary = _primary!;
		var body = _primaryBody!;
		var baseType = type.BaseList?.Types.FirstOrDefault() as PrimaryConstructorBaseTypeSyntax;
		var called = baseType is null ? null : _model.GetSymbolInfo(baseType).Symbol as IMethodSymbol;
		if (IsBaseException(symbol.BaseType))
		{
			if (ExceptionCallOf(symbol, called, baseType?.ArgumentList, baseType, type) is { } call)
				body.Add(call);
		}
		else if (called is not null && IsSource(called.ContainingType))
		{
			body.Add(new BaseCall(Owner(called.ContainingType, baseType!), Signature(called), Arguments(baseType!.ArgumentList, called, baseType)));
		}
		else if (called is not null && IsReadOnlyBase(called.ContainingType))
		{
			body.Add(ReadOnlyBaseCall(called, baseType!.ArgumentList, baseType));
		}
		else if (baseType is null && symbol.BaseType is { } extended && IsSource(extended)
			&& DefaultBaseConstructor(symbol, extended) is { } implicitBase)
		{
			body.Add(new BaseCall(Owner(extended, type), Signature(implicitBase), Arguments(null, implicitBase, type)));
		}

		var owner = Owner(symbol, type);
		foreach (var parameter in primary.Parameters.Where(IsCaptured))
		{
			var at = parameter.DeclaringSyntaxReferences[0].GetSyntax();
			var name = CaptureName(parameter);
			if (symbol.GetMembers().Any(member => OutputName(member) == name))
				Report(at, "member", $"The parameter {parameter.Name} of the primary constructor is the field {name}, which is the name of another member of {symbol.Name}.");
			var fieldType = Map(parameter.Type, at);
			fields.Add(new FieldDecl(name, fieldType, false, false, symbol.GetTypeMembers().Length == 0, null, PlaceOf(at)));
			body.Add(new Evaluate(new Assign(new FieldRef(This(), owner, name, fieldType), new Name(Rename(parameter.Name), fieldType), fieldType)));
		}

		_returnsSpan = false;
		_tupleReturn = null;
		constructors.Add(new ConstructorDecl(Parameters(primary, list), Signature(primary), body, PlaceOf(type)));
	}

	/// <summary>
	/// The field of a parameter of the primary constructor that a member reads: the parameter's name, or the name with a
	/// leading underscore when a member of the type has the name in the output.
	/// </summary>
	private string CaptureName(IParameterSymbol parameter)
	{
		var name = Rename(parameter.Name);
		return parameter.ContainingType.GetMembers().Any(member => OutputName(member) == name) ? "_" + name : name;
	}

	/// <summary>
	/// Whether a member reads or writes a parameter of the primary constructor outside an initializer and the base's
	/// arguments, so C# keeps it in a field.
	/// </summary>
	private bool IsCaptured(IParameterSymbol parameter) => parameter.ContainingType.DeclaringSyntaxReferences
		.Select(reference => reference.GetSyntax())
		.Any(part => part.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => name.Identifier.Text == parameter.Name && !InInitializer(name)
			&& SymbolEqualityComparer.Default.Equals(Model(part.SyntaxTree).GetSymbolInfo(name).Symbol, parameter)));

	/// <summary>
	/// Whether a node is in the initializer of an instance field or property or in the base's arguments of a primary
	/// constructor, which run in the primary constructor.
	/// </summary>
	private static bool InInitializer(SyntaxNode node) => node.Ancestors().Any(ancestor => ancestor switch
	{
		EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } } => true,
		EqualsValueClauseSyntax { Parent: PropertyDeclarationSyntax } => true,
		ArgumentListSyntax { Parent: PrimaryConstructorBaseTypeSyntax } => true,
		_ => false,
	});

	/// <summary>Whether an initializer reads a parameter of the primary constructor, so it runs in the constructor.</summary>
	private bool ReadsPrimary(ExpressionSyntax initializer) =>
		initializer.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name => IsPrimaryParameter(_model.GetSymbolInfo(name).Symbol));

	/// <summary>
	/// Refuses a member of a value type that has a name the output gives the members it writes for the type, or that
	/// changes how C# compares it, with the rule <c>record</c>.
	/// </summary>
	private void RefuseValueMember(MemberDeclarationSyntax member)
	{
		var symbol = member switch
		{
			FieldDeclarationSyntax field => field.Declaration.Variables.Select(variable => _model.GetDeclaredSymbol(variable)).FirstOrDefault(),
			_ => _model.GetDeclaredSymbol(member),
		};
		if (symbol is null)
			return;
		if (!IsValueType(_type))
		{
			if (OutputName(symbol) == "copy")
				Report(member, "member", $"The output gives a struct that is not readonly the member copy, which it calls where C# copies the struct, so the struct declares no {symbol.Name}.");
			return;
		}

		if (symbol is IMethodSymbol { Name: "ToString", IsOverride: true, Parameters.Length: 0 } || IsOwnEquality(symbol))
		{
			if (symbol is IMethodSymbol { Name: "ToString", IsSealed: false } && _type.IsRecord && IsExtendedRecord(_type))
				Report(member, "record", $"A record that a record extends declares its ToString sealed, because C# writes a ToString of its own for each record that extends {_type.Name}, which the output does not.");
			if (symbol.Name is "Equals" or "GetHashCode" && !(_type.GetMembers("Equals").Any(IsOwnEquality) && _type.GetMembers("GetHashCode").Any(IsOwnEquality)))
				Report(member, "record", $"A record or a readonly struct that declares Equals({_type.Name}) declares GetHashCode too, and one that declares GetHashCode declares Equals({_type.Name}), because the targets' maps and sets call both.");
			return;
		}

		if (symbol is IMethodSymbol method && IsForwardingObjectEquals(method))
			return;
		if (symbol.Name is "Equals" or "GetHashCode" or "ToString" or "PrintMembers" || OutputName(symbol) is "copy" or "equals" or "hashCode")
			Report(member, "record", $"A record or a readonly struct is compared by its fields, or by an Equals({_type.Name}) and a GetHashCode of its own, and the output gives it the members equals, hashCode and copy, so it declares no other {symbol.Name}.");
	}

	/// <summary>
	/// Whether a method is the <c>Equals(T)</c> of its record or readonly struct <c>T</c>, or the override of its
	/// <c>GetHashCode()</c>, which the output's equality calls in place of the comparison and the hash of its fields.
	/// </summary>
	private static bool IsOwnEquality(ISymbol member) =>
		member is IMethodSymbol { IsStatic: false, IsImplicitlyDeclared: false, ContainingType: { } type } method && IsValueType(type)
		&& (method is { Name: "GetHashCode", IsOverride: true, Parameters.Length: 0 }
			|| (method is { Name: "Equals", ReturnType.SpecialType: SpecialType.System_Boolean, Parameters: [{ RefKind: RefKind.None } other] } && SymbolEqualityComparer.Default.Equals(other.Type.OriginalDefinition, type)));

	/// <summary>
	/// Whether a method is a readonly struct's override of <c>Equals(object)</c> that is <c>obj is T other &amp;&amp;
	/// Equals(other)</c>, which the output's equality is, so it writes no member of its own.
	/// </summary>
	private bool IsForwardingObjectEquals(IMethodSymbol method)
	{
		if (method is not { Name: "Equals", IsOverride: true, Parameters: [{ Type.SpecialType: SpecialType.System_Object } parameter] }
			|| method.DeclaringSyntaxReferences is not [var reference] || reference.GetSyntax() is not MethodDeclarationSyntax declaration
			|| (declaration.ExpressionBody?.Expression ?? (declaration.Body?.Statements is [ReturnStatementSyntax { Expression: { } returned }] ? returned : null))
				is not BinaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalAndExpression, Left: IsPatternExpressionSyntax { Expression: IdentifierNameSyntax tested, Pattern: DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax local } pattern }, Right: InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: IdentifierNameSyntax passed }] } call })
			return false;
		var model = Model(declaration.SyntaxTree);
		return tested.Identifier.Text == parameter.Name && passed.Identifier.Text == local.Identifier.Text
			&& SymbolEqualityComparer.Default.Equals(model.GetTypeInfo(pattern.Type).Type, method.ContainingType)
			&& model.GetSymbolInfo(call).Symbol is IMethodSymbol called && IsOwnEquality(called) && called.Name == "Equals";
	}

	/// <summary>
	/// The C# type of each parameter by name, as <see cref="ConstructorDecl.Signature"/> gives it, of the method that
	/// declares the parameters, so a call of a generic method and an override of a generic base's have the declaration's.
	/// The words are those of the method's unit, so every unit that calls it gives the same.
	/// </summary>
	private List<string> Signature(IMethodSymbol method)
	{
		var declared = ComparerMember(method) ?? Declared(method);
		var unit = IsSource(declared.ContainingType) ? UnitOf(declared.ContainingType) : _unit?.Name ?? "";
		return [.. declared.Parameters.Select(parameter => (parameter.RefKind == RefKind.Out ? "Out" : IsBoxedParameter(parameter) ? "Ref" : "") + TypeWord(parameter.Type, unit))];
	}

	/// <summary>A constructor, whose body starts with a <see cref="ThisCall"/> when it calls another with <c>: this(...)</c>.</summary>
	private ConstructorDecl? LowerConstructor(ConstructorDeclarationSyntax declaration)
	{
		if (declaration.Modifiers.Any(SyntaxKind.StaticKeyword))
		{
			Report(declaration, "member", "A type has no static constructor.");
			return null;
		}

		var constructor = _model.GetDeclaredSymbol(declaration)!;
		_returnsSpan = false;
		_tupleReturn = null;
		var parameters = Parameters(constructor, declaration);
		var body = new List<Stmt>();
		RefuseVirtualCalls(declaration);
		if (IsBaseException(_type.BaseType) && declaration.Initializer is not { RawKind: (int)SyntaxKind.ThisConstructorInitializer })
		{
			var called = declaration.Initializer is null ? null : _model.GetSymbolInfo(declaration.Initializer).Symbol as IMethodSymbol;
			if (ExceptionCallOf(_type, called, declaration.Initializer?.ArgumentList, declaration.Initializer, declaration) is { } call)
				body.Add(call);
		}
		else if (declaration.Initializer is { } initializer)
		{
			// this() of a struct's implicit constructor makes its zero, which the object of the output already is, and C#
			// runs the struct's initializers after it, as a constructor that calls no other does.
			if (_model.GetSymbolInfo(initializer).Symbol is not IMethodSymbol called)
				Report(initializer, "call", "This constructor call does not bind to a constructor.");
			else if (initializer.IsKind(SyntaxKind.ThisConstructorInitializer))
			{
				if (called is not { IsImplicitlyDeclared: true, ContainingType.TypeKind: TypeKind.Struct })
					body.Add(new ThisCall(Owner(called.ContainingType, initializer), Signature(called), Arguments(initializer.ArgumentList, called, initializer)));
			}
			else if (IsSource(called.ContainingType))
				body.Add(new BaseCall(Owner(called.ContainingType, initializer), Signature(called), Arguments(initializer.ArgumentList, called, initializer)));
			else if (IsReadOnlyBase(called.ContainingType))
				body.Add(ReadOnlyBaseCall(called, initializer.ArgumentList, initializer));
		}
		else if (ImplicitBaseCall(declaration) is { } implicitCall)
		{
			body.Add(implicitCall);
		}

		body.AddRange(Body(declaration.Body, declaration.ExpressionBody, isVoid: true));
		return new ConstructorDecl(parameters, Signature(constructor), body, PlaceOf(declaration));
	}

	private string TypeWord(ITypeSymbol type, string unit) => type switch
	{
		IArrayTypeSymbol array => TypeWord(array.ElementType, unit) + "Array",
		INamedTypeSymbol { IsGenericType: true } span when IsSpan(span) => TypeWord(span.TypeArguments[0], unit) + "Span",
		INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] } => "Nullable" + TypeWord(value, unit),
		INamedTypeSymbol { IsTupleType: true } tuple => "Tuple" + string.Concat(tuple.TupleElements.Select(element => ElementWord(element.Type, unit))),
		_ => type.SpecialType switch
		{
			SpecialType.System_Int32 => "Int",
			SpecialType.System_Int64 => "Long",
			SpecialType.System_UInt32 => "UInt",
			SpecialType.System_UInt64 => "ULong",
			SpecialType.System_Double => "Double",
			SpecialType.System_Char => "Char",
			SpecialType.System_Boolean => "Bool",
			SpecialType.System_String => "String",
			_ => type is INamedTypeSymbol named ? SourceWord(named, unit) : type.Name,
		},
	};

	/// <summary>
	/// The word of an element of a tuple in <paramref name="unit"/>: its <see cref="TypeWord"/>, then the words of its type
	/// arguments, as <c>DictionaryStringDouble</c>, so two shapes whose elements differ only in their type arguments are
	/// classes of their own in a target without tuples.
	/// </summary>
	private string ElementWord(ITypeSymbol type, string unit) => type switch
	{
		IArrayTypeSymbol array => ElementWord(array.ElementType, unit) + "Array",
		INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var value] } => "Nullable" + ElementWord(value, unit),
		INamedTypeSymbol { IsGenericType: true, IsTupleType: false } named when !IsSpan(named) =>
			TypeWord(named, unit) + string.Concat(named.TypeArguments.Select(argument => ElementWord(argument, unit))),
		_ => TypeWord(type, unit),
	};

	/// <summary>
	/// The word of a named type in <paramref name="unit"/>: its name, after the name of its unit when it is a type of
	/// another unit whose name <paramref name="unit"/> sees twice, as <c>LayoutPathData</c>.
	/// </summary>
	private string SourceWord(INamedTypeSymbol type, string unit)
	{
		var name = Joined(type);
		var owner = IsSource(type) ? UnitOf(type) : unit;
		var uses = units.FirstOrDefault(other => other.Name == unit)?.Uses ?? [];
		return owner != unit && (TypeNamesOf(unit).Contains(name) || uses.Any(other => other != owner && TypeNamesOf(other).Contains(name)))
			? Feature.ClassName(owner) + name
			: name;
	}

	/// <summary>The name of each type a unit declares, a nested type's joined.</summary>
	private HashSet<string> TypeNamesOf(string unit)
	{
		if (_typeNames.TryGetValue(unit, out var names))
			return names;
		names = new HashSet<string>(StringComparer.Ordinal);
		foreach (var tree in compilations.Of(unit).SyntaxTrees.Where(tree => _unitOfPath.GetValueOrDefault(tree.FilePath) == unit))
		{
			var model = Model(tree);
			foreach (var node in tree.GetRoot().DescendantNodes().Where(node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax))
			{
				if (model.GetDeclaredSymbol(node) is INamedTypeSymbol declared)
					names.Add(Joined(declared));
			}
		}

		_typeNames[unit] = names;
		return names;
	}

	/// <summary>An enum is a class of int constants. The values it names are folded where they are used.</summary>
	private ClassDecl? LowerEnum(EnumDeclarationSyntax declaration)
	{
		var symbol = _model.GetDeclaredSymbol(declaration)!;
		if (symbol.EnumUnderlyingType?.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Byte))
		{
			Report(declaration, "type", "An enum is of int or byte, which every target holds as an int.");
			return null;
		}

		var constants = symbol.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue && !Has(field, DotNetOnlyAttribute))
			.Select(field => new FieldDecl(field.Name, IrType.Int, true, true, false, new Literal(System.Convert.ToInt32(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture), IrType.Int)));
		return new ClassDecl(Joined(symbol), true, [.. constants], [], []);
	}

	private void LowerFields(FieldDeclarationSyntax declaration, List<FieldDecl> fields)
	{
		foreach (var variable in declaration.Declaration.Variables)
		{
			var field = (IFieldSymbol)_model.GetDeclaredSymbol(variable)!;
			if (field.IsStatic && !field.IsConst && !field.IsReadOnly)
			{
				Report(variable, "static-state", "A static field that changes is global mutable state.");
				continue;
			}

			LowerField(
				field.Name, field.Type, field.IsStatic, field.IsReadOnly && !IsWrittenByInit(field), field.IsConst, IsPrivate(field) && !IsSpanRoot(field), variable.Initializer?.Value, variable, fields,
				field);
		}
	}

	/// <summary>Whether an init accessor of the field's type assigns a readonly field, which the output writes in a setter.</summary>
	private static bool IsWrittenByInit(IFieldSymbol field) =>
		field.IsReadOnly && field.ContainingType.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax().DescendantNodes()
			.OfType<AccessorDeclarationSyntax>().Where(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration))
			.Any(accessor => accessor.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(assignment => assignment.Left switch
			{
				IdentifierNameSyntax name => name.Identifier.Text == field.Name,
				MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax, Name.Identifier.Text: var name } => name == field.Name,
				_ => false,
			})));

	private void LowerField(
		string name, ITypeSymbol fieldType, bool isStatic, bool isReadOnly, bool isConst, bool isPrivate, ExpressionSyntax? initializer, SyntaxNode at, List<FieldDecl> fields,
		ISymbol? member = null)
	{
		// An instance field initialized with null! is set before it is read, as C# has checked, so it has no initializer.
		if (!isStatic && IsForgivenNull(initializer))
			initializer = null;
		if (IsSpan(fieldType))
		{
			var arrayType = member is null ? SpanArray(fieldType, at) : HeldArrayType(member, fieldType, at);

			// An initializer is three assignments in each constructor that calls no other, where a struct's initializers run. C#
			// gives a struct with an initializer a constructor, so the field's ref struct has one.
			if (initializer is not null)
			{
				var owner = Owner(_type, at);
				var before = _before;
				_before = _structInitializers;
				var target = new Triple(
					new FieldRef(This(), owner, ArrayField(name), arrayType), new FieldRef(This(), owner, name + "_o", IrType.Int), new FieldRef(This(), owner, name + "_n", IrType.Int));
				if (arrayType.Kind != Kind.Array)
					AssignText(target, initializer, _structInitializers!);
				else
					AssignSpan(target, initializer, _structInitializers!);
				_before = before;
			}

			// The array is not private, because a caller reads it to rebuild a span this type returns. The offset and the length
			// are not either, because a type that only indexes its span reads no length, and TypeScript refuses a private
			// field that nothing reads.
			// A span of chars holds the empty span until it is assigned, as a struct's field holds its zero below, because the
			// members of a default ref struct read its array, one that tests its kind on each call.
			Expr? empty = arrayType.Kind is Kind.String or Kind.TextOrChars ? new Literal("", IrType.String)
				: arrayType.Element == Kind.Char ? Empty(arrayType).Array
				: null;
			fields.Add(new FieldDecl(ArrayField(name), arrayType, false, isReadOnly && empty is null, false, empty));
			fields.Add(new FieldDecl(name + "_o", IrType.Int, false, isReadOnly, false, null));
			fields.Add(new FieldDecl(name + "_n", IrType.Int, false, isReadOnly, false, null));
			return;
		}

		if (!isStatic && (InlineArrayElement(fieldType) is not null || HoldsInlineArray(fieldType)) && IsValueType(_type))
			Report(at, "struct-copy", $"{_type.Name} is compared and copied by its fields, and a field of an inline array has no lowering there, because the output would share the array where C# copies its elements.");
		_arrayData = isStatic && isReadOnly;
		var type = Map(fieldType, at);
		if (isStatic && ReplacingFeature(fieldType) == "utf8_encoding")
			Report(at, "static-state", "A static field's encoding is an object the output makes at load. Use Encoding.UTF8 or new UTF8Encoding(...) where the encoding is used.");
		else if (isStatic && ((IsList(fieldType) && !IsImmutableArray(fieldType) && !IsReadOnlyCollection(fieldType)) || ((IsDictionary(fieldType) || IsSet(fieldType)) && !IsFrozen(fieldType))
			|| (IsReplaced(fieldType) && ReplacingFeature(fieldType) is not ("lock" or "time_provider"))))
			Report(at, "static-state", $"A static field's {(IsList(fieldType) ? "list" : IsSet(fieldType) ? "set" : ReplacingFeature(fieldType) ?? "dictionary")} is global mutable state. A table of constants is an array.");
		var initializers = isStatic || initializer is null
			? null
			: _structInitializers ?? (_primaryBody is not null && ReadsPrimary(initializer) ? _primaryBody : null);
		// A static field's value that reads values into locals, as an object with an initializer that a call reads, is what
		// a private static method of the type returns after those statements.
		var hoisted = isStatic && !isConst && initializer is not null ? new List<Stmt>() : null;
		var previousBefore = _before;
		_before = initializers ?? hoisted;
		var value = initializer is null ? null : LowerCopy(initializer);
		_before = previousBefore;
		if (hoisted is { Count: > 0 } && value is not null)
		{
			var method = "Make" + name;
			for (var i = 2; _type.GetMembers(method).Any() || _fieldMethods.Any(made => made.Identifier == method); i++)
				method = $"Make{name}{i}";
			_fieldMethods.Add(new MethodDecl(method, [], type, true, true, false, [.. hoisted, new ReturnValue(value)], Place: PlaceOf(at)));
			value = new Call(null, Owner(_type, at), method, [], false, type);
		}

		// An initializer of a struct with constructors is an assignment in each constructor that calls no other, because
		// its zero, which the output makes by a constructor of its own, does not run it. One of another type that reads a
		// parameter of the primary constructor is an assignment in that constructor.
		if (value is not null && initializers is not null)
		{
			initializers.Add(new Evaluate(new Assign(new FieldRef(This(), Owner(_type, at), name, type), value, type)));
			value = null;
		}

		// An instance field of a struct, a replaced struct of .NET or a tuple holds its zero until it is assigned, as in .NET. A constructor may assign a
		// readonly one, which Dart does not let a final field with a value take, so the output does not make it readonly.
		Expr? zero = value is not null || isStatic ? null
			: IsSourceStruct(fieldType) ? ZeroOf(fieldType, at)
			: IsTuple(fieldType) ? TupleZero((INamedTypeSymbol)fieldType, at)
			: null;
		if (zero is not null)
		{
			value = zero;
			isReadOnly = false;
		}

		// A constant is folded where it is read, so no target reads a private one.
		if (!(isConst && isPrivate))
			fields.Add(new FieldDecl(name, type, isStatic || isConst, isReadOnly || isConst, isPrivate, value, PlaceOf(at)));
		_arrayData = false;
	}

	/// <summary>
	/// Whether a span that a method or a getter of the field's type returns is a slice of the array field, whose array a
	/// caller reads to rebuild the span, so the field is not private.
	/// </summary>
	private bool IsSpanRoot(IFieldSymbol field) =>
		field is { IsStatic: false, Type: IArrayTypeSymbol }
		&& field.ContainingType.GetMembers().Any(member =>
			((member is IMethodSymbol { MethodKind: MethodKind.Ordinary, ReturnType: var returned } && IsSpan(returned)) || (member is IPropertySymbol { Type: var type } && IsSpan(type)))
			&& RootOf(member) is { Kind: RootKind.ArrayField, Field: var name } && name == field.Name);

	/// <summary>
	/// The members of the interfaces of the sources whose default bodies a class or a struct takes, because neither it nor
	/// a base of the sources that implements the interface declares them. Each is lowered as the class's own member.
	/// </summary>
	private void LowerDefaultMembers(INamedTypeSymbol symbol, List<FieldDecl> fields, List<MethodDecl> methods)
	{
		foreach (var implemented in symbol.AllInterfaces.Where(IsSource))
		{
			if (symbol.BaseType is { } extended && IsSource(extended) && extended.AllInterfaces.Contains(implemented, SymbolEqualityComparer.Default))
				continue;
			foreach (var member in implemented.GetMembers().Where(member => !member.IsStatic && SymbolEqualityComparer.Default.Equals(symbol.FindImplementationForInterfaceMember(member), member)))
			{
				if (member.DeclaringSyntaxReferences is not [var reference] || reference.GetSyntax() is not MemberDeclarationSyntax declaration || !IsDefaultMember(declaration))
					continue;
				_model = Model(declaration.SyntaxTree);
				if (declaration is MethodDeclarationSyntax method)
					methods.Add(LowerMethod(method));
				else
					LowerProperty((PropertyDeclarationSyntax)declaration, fields, methods);
			}
		}
	}

	/// <summary>Whether a member of an interface is a method or a property with a default body, which is not static.</summary>
	private static bool IsDefaultMember(MemberDeclarationSyntax member) => member switch
	{
		MethodDeclarationSyntax method => (method.Body is not null || method.ExpressionBody is not null) && !method.Modifiers.Any(SyntaxKind.StaticKeyword),
		PropertyDeclarationSyntax property => !property.Modifiers.Any(SyntaxKind.StaticKeyword)
			&& (property.ExpressionBody is not null || property.AccessorList?.Accessors.All(accessor => accessor.Body is not null || accessor.ExpressionBody is not null) == true),
		_ => false,
	};

	private MethodDecl LowerMethod(MethodDeclarationSyntax declaration, bool isAbstract = false)
	{
		var method = _model.GetDeclaredSymbol(declaration)!;
		if (declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
			Report(declaration, "member", "A partial method has no lowering.");
		if (method.IsExtensionMethod || method.IsAsync)
			Report(declaration, "member", "Extension and async methods have no lowering.");
		if (method.IsAbstract && method.IsOverride)
			Report(declaration, "member", "An abstract override has no lowering. Leave the member to the base, or override it with a body.");
		_returnsSpan = IsSpan(method.ReturnType);
		_tupleReturn = IsTuple(method.ReturnType) ? ((INamedTypeSymbol)method.ReturnType, TupleType((INamedTypeSymbol)method.ReturnType, _unit.Name, declaration.ReturnType)) : null;
		var returnType = _returnsSpan ? SpanReturnType(method.ReturnType, method, declaration.ReturnType) : _tupleReturn?.Type ?? Map(method.ReturnType, declaration.ReturnType);
		var overrides = ObjectOverride(method, declaration);
		var parameters = Parameters(method, declaration);
		var body = isAbstract ? [] : Body(declaration.Body, declaration.ExpressionBody, method.ReturnsVoid);
		return new MethodDecl(method.Name, parameters, returnType, method.IsStatic, IsPrivate(method), false, body, Signature: Signature(method), Place: PlaceOf(declaration))
		{
			IsAbstract = method.IsAbstract || isAbstract,
			IsOverride = OverridesSource(method),
			Overrides = overrides,
			TypeParameters = TypeParametersOf(method.TypeParameters, declaration),
			IsDirect = IsDirect(method),
		};
	}

	/// <summary>Whether only direct calls of the run's sources reach a method, as <see cref="MethodDecl.IsDirect"/> gives.</summary>
	private bool IsDirect(IMethodSymbol method)
	{
		if (method.IsVirtual || method.IsAbstract || method.IsOverride || method.ContainingType.TypeKind == TypeKind.Interface || method.ExplicitInterfaceImplementations.Length > 0)
			return false;
		if (method.ContainingType.AllInterfaces.SelectMany(face => face.GetMembers()).Any(member => SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(member), method)))
			return false;
		if (_featureUnits.ContainsKey(_unit.Name))
			return method.DeclaredAccessibility == Accessibility.Private;
		for (ISymbol? symbol = method; symbol is not null and not INamespaceSymbol; symbol = symbol.ContainingSymbol)
		{
			if (symbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Internal or Accessibility.ProtectedAndInternal)
				return true;
		}

		return false;
	}

	/// <summary>
	/// An auto-property is a field, which every target writes in camel case, as a getter's name is. A property with
	/// bodies is a getter and, when it has a <c>set</c> or <c>init</c> accessor, a setter.
	/// </summary>
	private void LowerProperty(PropertyDeclarationSyntax declaration, List<FieldDecl> fields, List<MethodDecl> methods)
	{
		var property = _model.GetDeclaredSymbol(declaration)!;
		if (declaration.Modifiers.Any(SyntaxKind.PartialKeyword))
		{
			Report(declaration, "member", "A partial property has no lowering.");
			return;
		}

		if (property.OverriddenProperty is { } overridden && ((overridden.GetMethod is null) != (property.GetMethod is null) || (overridden.SetMethod is null) != (property.SetMethod is null)))
			Report(declaration, "member", "An override of a property has the accessors of the property it overrides, because a TypeScript class that declares one accessor of a pair has no other.");
		if (property.IsAbstract)
		{
			LowerAbstractProperty(property, declaration, methods);
			return;
		}

		if (IsBacked(property))
		{
			LowerBacked(property, declaration, fields, methods);
			return;
		}

		if (IsAuto(property))
		{
			var name = AutoName(property);
			if (property.ContainingType.GetMembers().Any(member => !SymbolEqualityComparer.Default.Equals(member, property) && OutputName(member) == name))
				Report(declaration, "member", $"The auto-property {property.Name} is the field {name}, which is the name of another member of {property.ContainingType.Name}.");
			if (property.IsStatic && property.SetMethod is not null)
				Report(declaration, "static-state", "A static property that changes is global mutable state.");
			else
				LowerField(name, property.Type, property.IsStatic, property.SetMethod is null, false, IsPrivate(property), declaration.Initializer?.Value, declaration, fields, property);
			return;
		}

		if (StaticData(property) is { } data)
		{
			var arrayType = ArrayType(((INamedTypeSymbol)property.Type).TypeArguments[0], declaration);
			Expr array = data is CollectionExpressionSyntax collection
				? new ArrayLiteral([.. collection.Elements.Cast<ExpressionElementSyntax>().Select(item => LowerCopy(item.Expression))], arrayType)
				: new Intrinsic(IntrinsicKind.Chars, [LowerValue(data)], arrayType);
			fields.Add(new FieldDecl(property.Name, arrayType, true, true, IsPrivate(property), array, PlaceOf(declaration)));
			return;
		}

		var getter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
		var setter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration);
		var arrow = declaration.ExpressionBody ?? getter?.ExpressionBody;
		if (arrow is null && getter?.Body is null)
		{
			Report(declaration, "member", "A property has a getter.");
			return;
		}

		_returnsSpan = IsSpan(property.Type);
		_tupleReturn = null;
		if (_returnsSpan && setter is not null)
			Report(setter, "span", "A property of a span has no setter.");
		var type = _returnsSpan ? SpanReturnType(property.Type, property, declaration.Type) : Map(property.Type, declaration.Type);
		methods.Add(new MethodDecl(property.Name, [], type, property.IsStatic, IsPrivate(property), true, Body(getter?.Body, arrow, isVoid: false), Place: PlaceOf(declaration))
		{
			IsOverride = OverridesSource(property),
		});
		if (setter is null || _returnsSpan)
			return;
		_returnsSpan = false;
		methods.Add(new MethodDecl(
			property.Name, [new Parameter("value", type)], IrType.Void, property.IsStatic, IsPrivate(property), false, Body(setter.Body, setter.ExpressionBody, isVoid: true),
			IsSetter: true, Place: PlaceOf(setter))
		{
			IsOverride = OverridesSource(property),
		});
	}

	/// <summary>
	/// A property that <see cref="IsBacked"/> holds in a private field: the field, which the initializer assigns, a getter
	/// and a setter when it has <c>set</c> or <c>init</c>. An accessor without a body reads or writes the field, and
	/// <c>field</c> in an accessor's body is the field.
	/// </summary>
	private void LowerBacked(IPropertySymbol property, PropertyDeclarationSyntax declaration, List<FieldDecl> fields, List<MethodDecl> methods)
	{
		if (IsSpan(property.Type))
		{
			Report(declaration, "span", "A property of a span has a getter with a body and no setter.");
			return;
		}

		var backing = BackingName(property);
		if (BackingTaken(property) is { } taken)
			Report(declaration, "member", $"The property {property.Name} is held in the field {backing}, which is the name of {taken}.");
		if (property.IsStatic && property.SetMethod is not null)
		{
			Report(declaration, "static-state", "A static property that changes is global mutable state.");
			return;
		}

		LowerField(backing, BackingType(property), property.IsStatic, false, false, true, declaration.Initializer?.Value, declaration, fields);
		var type = Map(property.Type, declaration.Type);
		var field = new FieldRef(property.IsStatic ? null : This(), Owner(property.ContainingType, declaration), backing, Map(BackingType(property), declaration.Type));
		var getter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
		var setter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration);
		var arrow = declaration.ExpressionBody ?? getter?.ExpressionBody;
		_returnsSpan = false;
		_tupleReturn = null;
		var read = arrow is null && getter?.Body is null
			? [new ReturnValue(IsCopiedStruct(property.Type) ? CopyCall(field) : field)]
			: Body(getter?.Body, arrow, isVoid: false);
		methods.Add(new MethodDecl(property.Name, [], type, property.IsStatic, IsPrivate(property), true, read, Place: PlaceOf(declaration))
		{
			IsOverride = OverridesSource(property),
		});
		if (setter is null)
			return;
		var write = setter.Body is null && setter.ExpressionBody is null
			? [new Evaluate(new Assign(field, new Name("value", type), type))]
			: Body(setter.Body, setter.ExpressionBody, isVoid: true);
		methods.Add(new MethodDecl(property.Name, [new Parameter("value", type)], IrType.Void, property.IsStatic, IsPrivate(property), false, write, IsSetter: true, Place: PlaceOf(setter))
		{
			IsOverride = OverridesSource(property),
		});
	}

	/// <summary>An abstract property or an interface's: a getter without a body, and a setter when it has <c>set</c> or <c>init</c>.</summary>
	private void LowerAbstractProperty(IPropertySymbol property, PropertyDeclarationSyntax declaration, List<MethodDecl> methods)
	{
		if (property.IsOverride)
			Report(declaration, "member", "An abstract override has no lowering. Leave the member to the base, or override it with a body.");
		if (property.GetMethod is null)
		{
			Report(declaration, "member", "An abstract property has a getter.");
			return;
		}

		if (IsSpan(property.Type))
		{
			Report(declaration, "span", "An abstract property gives no span, because the caller of a span takes its array from the member that returns it.");
			return;
		}

		var type = Map(property.Type, declaration.Type);
		methods.Add(new MethodDecl(property.Name, [], type, false, false, true, [], Place: PlaceOf(declaration)) { IsAbstract = true });
		if (property.SetMethod is not null)
			methods.Add(new MethodDecl(property.Name, [new Parameter("value", type)], IrType.Void, false, false, false, [], IsSetter: true, Place: PlaceOf(declaration)) { IsAbstract = true });
	}

	/// <summary>The method of an indexer's getter, and of its setter, which the output writes in camel case.</summary>
	private const string GetItem = "GetItem";

	private const string SetItem = "SetItem";

	/// <summary>
	/// An indexer, which is the method <c>GetItem</c> of its parameters, and the method <c>SetItem</c> of its parameters
	/// and the value when it has a <c>set</c> accessor. Each accessor has a body.
	/// </summary>
	private void LowerIndexer(IndexerDeclarationSyntax declaration, List<MethodDecl> methods)
	{
		var indexer = _model.GetDeclaredSymbol(declaration)!;
		var getter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration));
		var setter = declaration.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.Kind() is SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration);
		var arrow = declaration.ExpressionBody ?? getter?.ExpressionBody;
		if (!IsLoweredIndexer(indexer) || (arrow is null && getter?.Body is null) || (setter is not null && setter.Body is null && setter.ExpressionBody is null))
		{
			Report(declaration, "member", "An indexer has a getter with a body, and a setter with a body or none. It is not abstract, virtual or an override, takes no span and takes no ref. One that gives a ref or a span has no setter, and the element of one that gives a ref is not a struct that is not readonly.");
			return;
		}

		if (indexer.ContainingType.GetMembers().Any(member => OutputName(member) is "getItem" or "setItem"))
			Report(declaration, "member", $"The indexer of {indexer.ContainingType.Name} is the methods getItem and setItem in the output, which another member of it names.");
		_returnsSpan = IsSpan(indexer.Type);
		_tupleReturn = null;
		var type = _returnsSpan ? SpanReturnType(indexer.Type, indexer, declaration.Type) : Map(indexer.Type, declaration.Type);
		var get = indexer.GetMethod!;
		methods.Add(new MethodDecl(GetItem, Parameters(get, declaration), type, false, IsPrivate(indexer), false, Body(getter?.Body, arrow, isVoid: false), Signature: Signature(get), Place: PlaceOf(declaration)));
		if (setter is null && indexer.ReturnsByRef)
		{
			var parameters = Parameters(get, declaration);
			if (parameters.Any(parameter => parameter.Identifier == "value"))
				Report(declaration, "member", $"The indexer of {indexer.ContainingType.Name} gives a ref, so its method setItem takes the value assigned as value, which is the name of one of its parameters.");
			_refSetter = new Name("value", type);
			var body = Body(getter?.Body, arrow, isVoid: false);
			_refSetter = null;
			methods.Add(new MethodDecl(SetItem, [.. parameters, new Parameter("value", type)], IrType.Void, false, IsPrivate(indexer), false, body, Signature: SetterSignature(indexer), Place: PlaceOf(declaration)));
		}

		if (setter is null)
			return;
		var set = indexer.SetMethod!;
		methods.Add(new MethodDecl(SetItem, Parameters(set, declaration), IrType.Void, false, IsPrivate(indexer), false, Body(setter.Body, setter.ExpressionBody, isVoid: true), Signature: Signature(set), Place: PlaceOf(setter)));
	}

	/// <summary>The signature of an indexer's method SetItem: its setter's, or for one that gives a ref, its getter's and the element's type.</summary>
	private List<string> SetterSignature(IPropertySymbol indexer)
	{
		if (indexer.SetMethod is { } set)
			return Signature(set);
		var get = Declared(indexer.GetMethod!);
		return [.. Signature(get), TypeWord(get.ReturnType, IsSource(get.ContainingType) ? UnitOf(get.ContainingType) : _unit?.Name ?? "")];
	}

	/// <summary>
	/// Whether an indexer of the sources is one that <see cref="LowerIndexer"/> writes as methods. One that returns a ref
	/// has no setter. Its getter returns the element as it is, which is the object itself of a struct that is not
	/// readonly, so a change of a member through it changes the element, as C#'s ref does, and a copy of the value copies
	/// it. Such a struct is not returned as a ref readonly, whose struct C# copies before it calls a member. One that
	/// returns a ref that is not readonly has the method SetItem too, which assigns the element. One that returns a span
	/// is read only, and returns it as a method does.
	/// </summary>
	private static bool IsLoweredIndexer(IPropertySymbol indexer) =>
		indexer is { IsAbstract: false, IsVirtual: false, IsOverride: false, GetMethod: not null }
		&& (indexer is { ReturnsByRef: false, ReturnsByRefReadonly: false } || (indexer.SetMethod is null && (indexer.ReturnsByRef || !IsCopiedStruct(indexer.Type))))
		&& !IsNative(indexer.ContainingType) && (!IsSpan(indexer.Type) || indexer is { SetMethod: null, ReturnsByRef: false, ReturnsByRefReadonly: false })
		&& indexer.Parameters.All(parameter => parameter.RefKind == RefKind.None && !IsSpan(parameter.Type));

	/// <summary>
	/// Whether a property of the sources is an auto-property, whose accessors have no bodies, which the output writes as a
	/// field. A native type's property is a getter in the files written by hand, whatever its accessors are in C#.
	/// </summary>
	private static bool IsAuto(IPropertySymbol property) =>
		!IsNative(property.ContainingType)
		&& !property.IsAbstract
		&& (IsPositional(property)
			|| (property.DeclaringSyntaxReferences is [var reference, ..]
				&& reference.GetSyntax() is PropertyDeclarationSyntax { ExpressionBody: null, AccessorList.Accessors: var accessors }
				&& accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null)
				&& !IsBacked(property)));

	/// <summary>
	/// Whether a property of the sources is held in a private field of its own, which its getter and setter read and
	/// write: an auto-property that a call through its base or its interface reaches, which Java calls as a getter, and a
	/// property whose accessors read <c>field</c> or of which one has a body and another has none.
	/// </summary>
	private static bool IsBacked(IPropertySymbol property)
	{
		if (IsNative(property.ContainingType) || property.IsAbstract || property.IsIndexer || IsPositional(property)
			|| property.DeclaringSyntaxReferences is not [var reference, ..] || reference.GetSyntax() is not PropertyDeclarationSyntax declaration)
			return false;
		if (declaration.ExpressionBody is { } arrow)
			return ReadsField(arrow);
		if (declaration.AccessorList is not { Accessors: var accessors })
			return false;
		var bare = accessors.Count(accessor => accessor.Body is null && accessor.ExpressionBody is null);
		if (bare == accessors.Count)
			return property.IsVirtual || property.IsOverride || Implements(property);
		return bare > 0 || accessors.Any(ReadsField);
	}

	/// <summary>Whether an initializer is <c>null!</c>.</summary>
	private static bool IsForgivenNull(ExpressionSyntax? initializer)
	{
		while (initializer is ParenthesizedExpressionSyntax parenthesized)
			initializer = parenthesized.Expression;
		if (initializer is not PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed)
			return false;
		var operand = suppressed.Operand;
		while (operand is ParenthesizedExpressionSyntax parenthesized)
			operand = parenthesized.Expression;
		return operand.IsKind(SyntaxKind.NullLiteralExpression);
	}

	/// <summary>
	/// The type of the field of a property <see cref="IsBacked"/> gives: the property's, or the property's that may be
	/// null when it is of a reference type without an initializer whose accessor tests its field with <c>??</c> or
	/// <c>??=</c>, which C# then holds as null until it is assigned. An instance property initialized with <c>null!</c>
	/// is one without an initializer.
	/// </summary>
	private static ITypeSymbol BackingType(IPropertySymbol property)
	{
		if (property.Type.IsValueType || property.Type.NullableAnnotation == NullableAnnotation.Annotated
			|| property.DeclaringSyntaxReferences is not [var reference, ..] || reference.GetSyntax() is not PropertyDeclarationSyntax declaration
			|| (declaration.Initializer is not null && (property.IsStatic || !IsForgivenNull(declaration.Initializer.Value))))
			return property.Type;
		var isTested = declaration.DescendantNodes().Any(node => node.IsKind(SyntaxKind.FieldExpression)
			&& node.Parent is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceAssignmentExpression } or BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression }
			&& node.Parent switch
			{
				AssignmentExpressionSyntax assignment => assignment.Left == node,
				BinaryExpressionSyntax binary => binary.Left == node,
				_ => false,
			});
		return isTested ? property.Type.WithNullableAnnotation(NullableAnnotation.Annotated) : property.Type;
	}

	private static bool ReadsField(SyntaxNode node) => node.DescendantNodesAndSelf().Any(child => child.IsKind(SyntaxKind.FieldExpression));

	/// <summary>
	/// The private field that holds a property <see cref="IsBacked"/> gives: its name in camel case after an underscore,
	/// and the number of the properties it overrides that have fields of their own, so an override's is not its base's.
	/// </summary>
	private static string BackingName(IPropertySymbol property)
	{
		var overridden = 0;
		for (var at = property.OverriddenProperty; at is not null && IsSource(at); at = at.OverriddenProperty)
			overridden += IsBacked(at) ? 1 : 0;
		return "_" + Emitter.Camel(property.Name) + (overridden == 0 ? "" : overridden.ToString(System.Globalization.CultureInfo.InvariantCulture));
	}

	/// <summary>
	/// The member of the property's type or of a base of the sources whose name in the output is the property's field, or
	/// null when none has it. A field of a base would be the derived type's own in TypeScript and Dart.
	/// </summary>
	private static string? BackingTaken(IPropertySymbol property)
	{
		var backing = BackingName(property);
		for (var type = property.ContainingType; type is not null && IsSource(type); type = type.BaseType)
		{
			foreach (var member in type.GetMembers().Where(member => !SymbolEqualityComparer.Default.Equals(member, property)))
			{
				if (OutputName(member) == backing || (member is IPropertySymbol other && IsBacked(other) && BackingName(other) == backing))
					return $"{type.Name}.{member.Name}";
			}
		}

		return null;
	}

	private static string AutoName(IPropertySymbol property) => Rename(Emitter.Camel(property.Name));

	/// <summary>The name a member of the sources has in the output, or null when it has none of its own.</summary>
	private static string? OutputName(ISymbol member) => member switch
	{
		IFieldSymbol { IsImplicitlyDeclared: false } field => field.Name,
		IPropertySymbol property => IsAuto(property) ? AutoName(property) : Emitter.Camel(property.Name),
		IMethodSymbol { MethodKind: MethodKind.Ordinary } method => Emitter.Camel(method.Name),
		_ => null,
	};

	private List<Parameter> Parameters(IMethodSymbol method, SyntaxNode at)
	{
		var parameters = new List<Parameter>();
		foreach (var parameter in method.Parameters)
		{
			var name = Rename(parameter.Name);
			if (parameter.IsParams && !IsParamsCollection(parameter.Type))
				Report(at, "member", $"The params parameter {parameter.Name} is of {Display(parameter.Type)}. A params parameter is an array, a span or a list.");
			if (IsBoxedSpan(parameter))
			{
				var boxes = SpanBoxes(name, parameter.Type, at);
				parameters.AddRange(new[] { boxes.Array, boxes.Offset, boxes.Count }.Cast<Name>().Select(box => new Parameter(box.Identifier, box.Type)));
				continue;
			}

			if (IsBoxedValueSpan(parameter))
			{
				var array = SpanArray(parameter.Type, at);
				parameters.Add(new Parameter(name + "_v_a", array));
				parameters.Add(new Parameter(name + "_v_o", IrType.Int));
				parameters.Add(new Parameter(name + "_v_n", IrType.Int));
				_spanParameterBoxes.Add((name, parameter.Type, at));
				continue;
			}

			if (IsSpan(parameter.Type))
			{
				parameters.Add(new Parameter(name + "_a", HoldsText(parameter) ? IrType.String : HoldsEither(parameter) ? IrType.TextOrChars : SpanArray(parameter.Type, at)));
				parameters.Add(new Parameter(name + "_o", IrType.Int));
				parameters.Add(new Parameter(name + "_n", IrType.Int));
				continue;
			}

			if (IsBoxedParameter(parameter))
			{
				if (parameter.RefKind == RefKind.Ref && (NullableValue(parameter.Type) is not null || NullableStruct(parameter.Type) is not null || NullableTuple(parameter.Type) is not null))
					Report(at, "out", $"The ref parameter {parameter.Name} of {Display(parameter.Type)} has no lowering. A ref value is of a type the subset lowers other than a nullable value, a nullable struct, a nullable tuple and a span.");
				parameters.Add(new Parameter(name, BoxOf(parameter.Type, at)) { Passed = parameter.RefKind == RefKind.Out ? Passing.Out : Passing.Ref });
				continue;
			}

			// A parameter of T? without class takes .NET's default of T, which is null for a type argument of a reference type.
			var type = Map(parameter.Type, at);
			parameters.Add(new Parameter(name, parameter.Type is ITypeParameterSymbol { NullableAnnotation: NullableAnnotation.Annotated } ? type with { Nullable = true } : type)
			{
				Held = IsHeld(parameter) ? new HeldParameter(Fresh("p"), PlaceOf(parameter.DeclaringSyntaxReferences[0].GetSyntax())) : null,
			});
		}

		return parameters;
	}

	/// <summary>
	/// Whether a parameter is an array of one element, which the callee writes and the caller reads: an <c>out</c>
	/// parameter, and a <c>ref</c> parameter of a type other than a struct of the sources that is not readonly and a span.
	/// Such a struct is one object in the output, which a ref parameter of it holds, and a ref span is refused where it is
	/// declared. An <c>in</c> and a <c>ref readonly</c> parameter, which the callee does not write, are values.
	/// </summary>
	private static bool IsBoxedParameter(IParameterSymbol parameter) =>
		parameter.RefKind == RefKind.Out || (parameter.RefKind == RefKind.Ref && !IsCopiedStruct(parameter.Type));

	/// <summary>Whether a parameter is an <c>out</c> or <c>ref</c> span, which is the three arrays of <see cref="SpanBoxes"/>.</summary>
	private static bool IsBoxedSpan(IParameterSymbol parameter) => IsSpan(parameter.Type) && parameter.RefKind is RefKind.Out or RefKind.Ref;

	/// <summary>
	/// Whether a span parameter of a method, passed by value, is one the method passes on by <c>ref</c> or as <c>out</c>.
	/// Its three parts come in under the names of <c>_v</c>, and the body copies them into the three arrays of
	/// <see cref="SpanBoxes"/> before its first statement, which the parameter is for the rest of the method.
	/// </summary>
	private bool IsBoxedValueSpan(IParameterSymbol parameter)
	{
		if (!IsSpan(parameter.Type) || parameter.RefKind != RefKind.None || parameter.ContainingSymbol is not IMethodSymbol { MethodKind: MethodKind.Ordinary } method)
			return false;
		if (_boxedValueSpans.TryGetValue(parameter, out var boxed))
			return boxed;
		boxed = method.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).Any(declaration =>
		{
			var model = Model(declaration.SyntaxTree);
			return declaration.DescendantNodes().OfType<ArgumentSyntax>().Any(argument => argument.RefKindKeyword.RawKind is (int)SyntaxKind.RefKeyword or (int)SyntaxKind.OutKeyword
				&& SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(argument.Expression).Symbol, parameter));
		});
		_boxedValueSpans[parameter] = boxed;
		return boxed;
	}

	/// <summary>The statements that copy each span parameter passed by value that <see cref="IsBoxedValueSpan"/> into its boxes.</summary>
	private List<Stmt> SpanParameterBoxes()
	{
		var into = new List<Stmt>();
		foreach (var (name, type, at) in _spanParameterBoxes)
		{
			DeclareSpanBoxes(name, type, at, into);
			var boxes = SpanBoxes(name, type, at);
			var array = SpanArray(type, at);
			into.Add(new Evaluate(new Assign(Unboxed((Name)boxes.Array), new Name(name + "_v_a", array), array)));
			into.Add(new Evaluate(new Assign(Unboxed((Name)boxes.Offset), new Name(name + "_v_o", IrType.Int), IrType.Int)));
			into.Add(new Evaluate(new Assign(Unboxed((Name)boxes.Count), new Name(name + "_v_n", IrType.Int), IrType.Int)));
		}

		_spanParameterBoxes.Clear();
		return into;
	}

	/// <summary>
	/// The array of one element that holds the value of an <c>out</c> parameter or of a local passed as one, and of a
	/// <c>ref</c> parameter that <see cref="IsBoxedParameter"/>. An int, a
	/// long, a double, a char, a bool, a string, and an object of a class, an interface or a struct of the sources that is
	/// not generic each have an array of their own. Any other type the subset lowers is in a <see cref="IrType.BoxOf"/>, as a
	/// uint and a tuple object are, and an out nullable value, nullable struct and nullable tuple, whose box holds null until
	/// it is written. With
	/// <paramref name="generic"/>, as for a local passed to an out parameter of a type parameter, an int, a long, a double, a
	/// char and a bool are in a <see cref="IrType.BoxOf"/> too, because the callee's array is of its type parameter. A span
	/// is in the three arrays of <see cref="SpanBoxes"/>.
	/// </summary>
	private IrType BoxOf(ITypeSymbol type, SyntaxNode at, bool generic = false) => BoxType(type, at, generic) with { IsBox = true };

	private IrType BoxType(ITypeSymbol type, SyntaxNode at, bool generic)
	{
		var kind = Primitive(type);
		if (NullableValue(type) is not null || NullableStruct(type) is not null || NullableTuple(type) is not null)
			return IrType.BoxOf(Map(type, at));
		if (IsNullable(type) || IsSpan(type))
		{
			Report(at, "out", $"An out or ref value of {Display(type)} has no lowering here. An out or ref value is of a type the subset lowers, and an out span is a parameter, a local or an argument.");
			return IrType.ArrayOf(Kind.Int);
		}

		// A uint, a ulong and a BigInteger are each held in an array of their type, as Java's Integer[].
		if (kind is Kind.UInt or Kind.ULong or Kind.BigInteger)
			return IrType.BoxOf(new IrType(kind));

		if (kind is Kind.Int or Kind.Long or Kind.Double or Kind.Char or Kind.Bool)
			return generic ? IrType.BoxOf(new IrType(kind)) : IrType.ArrayOf(kind);
		if (kind == Kind.String)
			return IrType.ArrayOf(Kind.String);
		if (type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface or TypeKind.Struct, IsGenericType: false } named && (IsSource(named) || IsReplacedStruct(named)))
		{
			if (IsCopiedStruct(named))
				ZeroOrRefuse(named, at);
			return new IrType(Kind.Array, Kind.Object, Owner(named, at));
		}

		return IrType.BoxOf(Map(type, at) with { Nullable = false });
	}

	/// <summary>
	/// A new array of one element of an out value. Java makes the array of a type parameter as an array of Object, which a
	/// type parameter with a constraint is not, so such an array is refused with the rule <c>out</c>.
	/// </summary>
	private NewArray NewBox(IrType box, ITypeSymbol type, SyntaxNode at)
	{
		if (type is ITypeParameterSymbol { ConstraintTypes.Length: > 0 } parameter)
			Report(at, "out", $"The array of an out value of {parameter.Name}, which has a constraint, has no lowering, because Java makes it as an array of Object. Pass a value of {parameter.Name} from the caller.");
		return new NewArray(new Literal(1, IrType.Int), box);
	}

	/// <summary>
	/// The arrays of one element that hold the array, the offset and the length of an out or ref span parameter or of a span
	/// local passed as one, named as the three parts of a span are. A ref span's caller writes them before the call.
	/// </summary>
	private Triple SpanBoxes(string name, ITypeSymbol type, SyntaxNode at) =>
		new(new Name(name + "_a", IrType.BoxOf(SpanArray(type, at)) with { IsBox = true }), new Name(name + "_o", IrType.ArrayOf(Kind.Int) with { IsBox = true }),
			new Name(name + "_n", IrType.ArrayOf(Kind.Int) with { IsBox = true }));

	/// <summary>The span that <see cref="SpanBoxes"/> hold, whose array C# has assigned before it is read.</summary>
	private static Triple Unboxed(Triple boxes)
	{
		var array = Unboxed((Name)boxes.Array);
		return new Triple(new NonNull(array, array.Type with { Nullable = false }), Unboxed((Name)boxes.Offset), Unboxed((Name)boxes.Count));
	}

	/// <summary>Declares the three arrays of a span local passed as <c>out</c>.</summary>
	private void DeclareSpanBoxes(string name, ITypeSymbol type, SyntaxNode at, List<Stmt> into)
	{
		var boxes = SpanBoxes(name, type, at);
		foreach (var box in new[] { boxes.Array, boxes.Offset, boxes.Count }.Cast<Name>())
			into.Add(new Declare(box.Identifier, box.Type, new NewArray(new Literal(1, IrType.Int), box.Type)));
	}

	/// <summary>The array of a local that a method passes as <c>out</c>, which holds it for its whole life.</summary>
	private IrType LocalBox(ILocalSymbol local, SyntaxNode at) => BoxOf(local.Type, at, PassesToTypeParameter(local));

	/// <summary>
	/// Whether the out or ref parameter of a call is a type parameter where its method is declared, as <c>out T</c> of a
	/// method of the sources or of a feature of C#. Such a parameter's array is a <see cref="IrType.BoxOf"/> of the type
	/// parameter.
	/// </summary>
	private static bool TakesGenericBox(IParameterSymbol parameter) =>
		parameter.ContainingSymbol is IMethodSymbol method && IsSource(method) && Declared(method).Parameters[parameter.Ordinal].Type is ITypeParameterSymbol;

	/// <summary>
	/// Whether an argument passes the array of a local: <c>out</c>, or <c>ref</c> to a parameter of the sources that
	/// <see cref="IsBoxedParameter"/>. A ref argument of a method of .NET, as of <c>Array.Resize</c>, is lowered by the call.
	/// </summary>
	private bool PassesBox(ArgumentSyntax argument, SemanticModel model) =>
		argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword)
		|| (argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) && OutParameterOf(argument, model) is { } parameter && IsSource(parameter.ContainingSymbol) && IsBoxedParameter(parameter));

	/// <summary>Whether a local is passed as <c>out</c> or <c>ref</c> to a parameter that <see cref="TakesGenericBox"/>.</summary>
	private bool PassesToTypeParameter(ILocalSymbol local)
	{
		if (_genericOutLocals.TryGetValue(local, out var passes))
			return passes;
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		var model = Model(declaration.SyntaxTree);
		passes = member.DescendantNodes().OfType<ArgumentSyntax>()
			.Where(argument => PassesBox(argument, model))
			.Where(argument => argument.Expression is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single }
				? SymbolEqualityComparer.Default.Equals(model.GetDeclaredSymbol(single), local)
				: SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(argument.Expression).Symbol, local))
			.Any(argument => OutParameterOf(argument, model) is { } parameter && TakesGenericBox(parameter));
		_genericOutLocals[local] = passes;
		return passes;
	}

	/// <summary>The parameter an out or ref argument is passed to, of the feature's member where a feature of C# replaces the call's.</summary>
	private IParameterSymbol? OutParameterOf(ArgumentSyntax argument, SemanticModel model)
	{
		if (model.GetOperation(argument) is not IArgumentOperation { Parameter: { } parameter })
			return null;
		return parameter.ContainingSymbol is IMethodSymbol method && FeatureMember(method) is IMethodSymbol replaced ? replaced.Parameters[parameter.Ordinal] : parameter;
	}

	private List<Stmt> Body(BlockSyntax? block, ArrowExpressionClauseSyntax? arrow, bool isVoid)
	{
		_hoisted.Clear();
		_before = null;
		_catches.Clear();
		var statements = SpanParameterBoxes();
		if (block is not null)
		{
			statements.AddRange(LowerBlock(block.Statements, 0));
			return statements;
		}

		if (arrow is null)
			return statements;
		Hoist(arrow, statements);
		_before = statements;
		if (arrow.Expression is ThrowExpressionSyntax thrown)
			LowerThrow(thrown.Expression, thrown, statements);
		else if (_returnsSpan)
			statements.Add(SpanReturn(arrow.Expression));
		else if (isVoid && arrow.Expression is ConditionalAccessExpressionSyntax access)
			statements.Add(LowerConditionalEffect(access));
		else if (isVoid && arrow.Expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment
			&& !IsDiscard(assignment.Left) && (assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax || IsTupleLocal(assignment.Left)))
			Deconstruct(assignment, statements);
		else if (isVoid)
			LowerEffect(arrow.Expression, statements);
		else
			LowerReturn(arrow.Expression, statements);
		_before = null;
		return statements;
	}

	// Statements

	private List<Stmt> LowerBlock(IReadOnlyList<StatementSyntax> statements, int start)
	{
		var into = new List<Stmt>();
		for (var i = start; i < statements.Count; i++)
		{
			WriteLocalFunctions(statements, i, into);
			if (statements[i] is LocalFunctionStatementSyntax)
				continue;
			if (statements[i] is LocalDeclarationStatementSyntax { UsingKeyword.RawKind: (int)SyntaxKind.UsingKeyword } resources)
			{
				var before = _before;
				_before = into;
				LowerUsingDeclaration(resources, statements, i, into);
				_before = before;
				return into;
			}

			if (StackAllocation(statements[i]) is { } allocation && SpanArray(allocation.Local.Type, allocation.Creation).Element is Kind.Char or Kind.Int or Kind.Byte or Kind.Double)
			{
				var (local, creation) = allocation;
				var element = SpanArray(local.Type, creation).Element;
				var count = creation.Type is ArrayTypeSyntax { RankSpecifiers: [{ Sizes: [{ } size] }] } && creation.Initializer is null ? LowerValue(size) : Zero;
				if (ReferenceEquals(count, Zero))
					Report(creation, "span", "stackalloc gives one length and no initializer.");
				into.Add(new StackAllocate(Rename(local.Name), element, count, LowerBlock(statements, i + 1)));
				return into;
			}

			LowerStatement(statements[i], into);
		}

		WriteLocalFunctions(statements, statements.Count, into);
		return into;
	}

	private (ILocalSymbol Local, StackAllocArrayCreationExpressionSyntax Creation)? StackAllocation(StatementSyntax statement)
	{
		if (statement is not LocalDeclarationStatementSyntax { Declaration.Variables: [{ Initializer.Value: { } value } variable] }
			|| Unwrap(value) is not StackAllocArrayCreationExpressionSyntax creation)
			return null;
		var local = (ILocalSymbol)_model.GetDeclaredSymbol(variable)!;
		if (IsSpan(local.Type))
			return (local, creation);
		Report(creation, "span", "stackalloc is the initializer of a span local.");
		return null;
	}

	private Stmt Single(StatementSyntax statement)
	{
		var into = new List<Stmt>();
		LowerStatement(statement, into);
		return into is [var only] ? only : new Block(into);
	}

	private void LowerStatement(StatementSyntax statement, List<Stmt> into)
	{
		var before = _before;
		_before = into;
		LowerStatementIn(statement, into);
		_before = before;
	}

	private void LowerStatementIn(StatementSyntax statement, List<Stmt> into)
	{
		Hoist(statement, into);
		switch (statement)
		{
			case LocalDeclarationStatementSyntax local:
				foreach (var variable in local.Declaration.Variables)
					LowerLocal(variable, into);
				break;
			case ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment }
				when IsDiscard(assignment.Left):
				LowerEffect(assignment, into);
				break;
			case ExpressionStatementSyntax { Expression: ConditionalAccessExpressionSyntax access }:
				if (!LowerConditionalSpanListCall(access, into))
					into.Add(LowerConditionalEffect(access));
				break;
			case ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment }
				when assignment.Left is TupleExpressionSyntax or DeclarationExpressionSyntax || IsTupleLocal(assignment.Left):
				Deconstruct(assignment, into);
				break;
			case ExpressionStatementSyntax expression:
				LowerEffect(expression.Expression, into);
				break;
			case IfStatementSyntax branch:
				into.Add(new IfElse(LowerValue(branch.Condition), Single(branch.Statement), branch.Else is null ? null : Single(branch.Else.Statement)));
				break;
			case WhileStatementSyntax loop:
				into.Add(new WhileLoop(LowerValue(loop.Condition), Single(loop.Statement)));
				break;
			case DoStatementSyntax loop:
				into.Add(new DoLoop(Single(loop.Statement), LowerValue(loop.Condition)));
				break;
			case ForStatementSyntax loop:
				LowerFor(loop, into);
				break;
			case ForEachStatementSyntax loop:
				LowerForEach(loop, into);
				break;
			case ForEachVariableStatementSyntax loop:
				LowerPairForEach(loop, into);
				break;
			case SwitchStatementSyntax switching:
				LowerSwitch(switching, into);
				break;
			case ReturnStatementSyntax { Expression: null }:
				into.Add(new ReturnValue(null));
				break;
			case ReturnStatementSyntax { Expression: { } value }:
				if (_returnsSpan)
					into.Add(SpanReturn(value));
				else
					LowerReturn(value, into);
				break;
			case BreakStatementSyntax:
				into.Add(new BreakLoop());
				break;
			case ContinueStatementSyntax:
				into.Add(new ContinueLoop());
				break;
			case BlockSyntax block:
				into.Add(new Block(LowerBlock(block.Statements, 0)));
				break;
			case CheckedStatementSyntax { RawKind: (int)SyntaxKind.UncheckedStatement } block:
				_unchecked++;
				into.Add(new Block(LowerBlock(block.Block.Statements, 0)));
				_unchecked--;
				break;
			case ThrowStatementSyntax thrown:
				LowerThrow(thrown.Expression, thrown, into);
				break;
			case TryStatementSyntax attempt:
				LowerTry(attempt, into);
				break;
			case UsingStatementSyntax resources:
				LowerUsing(resources, into);
				break;
			case LockStatementSyntax locked:
				LowerLock(locked, into);
				break;
			case LocalFunctionStatementSyntax function:
				into.AddRange(LowerLocalFunctions(function));
				break;
			case EmptyStatementSyntax:
				break;
			default:
				Report(statement, "statement", $"{statement.Kind()} has no lowering.");
				break;
		}
	}

	private void LowerLocal(VariableDeclaratorSyntax variable, List<Stmt> into)
	{
		var local = (ILocalSymbol)_model.GetDeclaredSymbol(variable)!;
		var name = Rename(local.Name);
		var value = variable.Initializer?.Value;
		if (local.IsRef)
		{
			LowerRefLocal(local, name, variable, into);
			return;
		}
		if (IsBoxed(local) && IsSpan(local.Type))
		{
			DeclareSpanBoxes(name, local.Type, variable, into);
			if (value is not null)
				AssignSpan(Unboxed(SpanBoxes(name, local.Type, variable)), value, into);
			return;
		}

		if (IsBoxed(local))
		{
			var box = LocalBox(local, variable);
			into.Add(new Declare(name, box, NewBox(box, local.Type, variable)) { IsBox = true });
			if (value is not null)
				into.Add(new Evaluate(new Assign(new Element(new Name(name, box), Zero, box.ElementType()), LowerValue(value), box.ElementType())));
			return;
		}

		if (IsTuple(local.Type))
		{
			TupleLocal(local, variable, into);
			return;
		}

		if (!IsSpan(local.Type))
		{
			Expr? zero = null;
			if (value is null && IsSourceStruct(local.Type) && (zero = ZeroOf(local.Type, variable)) is null)
				Report(variable, "struct", $"A local of {local.Type.Name} is made where it is declared, because {local.Type.Name} declares a constructor without parameters, which new {local.Type.Name}() runs, so the output has no form of its zero.");
			if (value is not null && Initialized(value) is { } creation)
			{
				var type = LocalType(local, variable);
				var held = IsHeld(local);
				into.Add(new Declare(name, type, MadeValue(creation)) { Held = held ? PlaceOf(variable) : null });
				Initialize(new Name(name, type with { Nullable = false }) { Held = held }, creation, into);
				return;
			}

			// The type of a var local follows from its value, so a value that is refused stands for both.
			var reported = problems.Count;
			var lowered = value is null ? zero : LowerCopy(value);
			if (variable.Parent is VariableDeclarationSyntax { Type.IsVar: true } && !Lowers(local.Type) && problems.Count > reported)
				return;
			var localType = LocalType(local, variable);
			if (localType.Nullable && lowered is NonNull { Operand: Element element } && ReadsArrayElement(value!))
				lowered = element;
			into.Add(new Declare(name, localType, lowered) { Held = IsHeld(local) ? PlaceOf(variable) : null });
			return;
		}

		if (HoldsText(local) || HoldsEither(local))
		{
			var arrayKind = HoldsText(local) ? IrType.String : IrType.TextOrChars;
			var over = value is null ? new Triple(new Literal("", IrType.String), Zero, Zero) : arrayKind.Kind == Kind.String ? AsText(value) : KindedSpanOf(value);
			into.Add(new Declare(name + "_a", arrayKind, over.Array));
			into.Add(new Declare(name + "_o", IrType.Int, over.Offset));
			into.Add(new Declare(name + "_n", IrType.Int, over.Count));
			return;
		}

		var arrayType = SpanArray(local.Type, variable);
		if (value is null)
		{
			into.Add(new Declare(name + "_a", arrayType, Empty(arrayType).Array));
			into.Add(new Declare(name + "_o", IrType.Int, Zero));
			into.Add(new Declare(name + "_n", IrType.Int, Zero));
			return;
		}

		if (SpanCall(value) is { } call)
		{
			HoldSpanCall(call, arrayType, into, name);
			return;
		}

		if (StringOf(value) is { } text)
		{
			into.Add(new Declare(name + "_a", arrayType, new Intrinsic(IntrinsicKind.Chars, [LowerValue(text)], arrayType)));
			into.Add(new Declare(name + "_o", IrType.Int, Zero));
			into.Add(new Declare(name + "_n", IrType.Int, new Length(new Name(name + "_a", arrayType))));
			return;
		}

		if (ListOfSpan(value) is { } list)
		{
			DeclareListSpan(local, variable, name, list, into);
			return;
		}

		var span = SpanOf(value);
		into.Add(new Declare(name + "_a", arrayType, span.Array));
		into.Add(new Declare(name + "_o", IrType.Int, span.Offset));
		into.Add(new Declare(name + "_n", IrType.Int, span.Count));
	}

	/// <summary>
	/// <c>ref var x = ref e;</c>. A local of a struct that is not readonly holds the object of <c>e</c> itself, which the
	/// output does not copy, so a change of a member of it changes <c>e</c>, as through C#'s ref. A local of another type
	/// that is an element of an array or a list is that element: the collection and the index are read into locals where C#
	/// takes the ref, and each read or assignment of the local reads or writes the element at them. Any other ref local is
	/// refused with the rule <c>expression</c>.
	/// </summary>
	private void LowerRefLocal(ILocalSymbol local, string name, VariableDeclaratorSyntax variable, List<Stmt> into)
	{
		if (variable.Initializer?.Value is not RefExpressionSyntax { Expression: var referenced })
		{
			Report(variable, "expression", "A ref local is initialized with ref of an element or a variable.");
			return;
		}

		if (IsCopiedStruct(local.Type))
		{
			RefuseReplacedReferent(local, variable, referenced);
			into.Add(new Declare(name, LocalType(local, variable), LowerValue(referenced)));
			return;
		}

		if (Unwrap(referenced) is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: var index }] } element
			&& !IsFromEnd(index) && index is not RangeExpressionSyntax && _model.GetTypeInfo(element.Expression).Type is var collection
			&& (collection is IArrayTypeSymbol { Rank: 1 } || IsListClass(collection))
			&& LowerTarget(element) is Element { Array: var array, Index: var at } target)
		{
			var held = new Name(name + "_a", array.Type with { Nullable = false });
			var position = new Name(name + "_i", IrType.Int);
			into.Add(new Declare(held.Identifier, held.Type, array));
			into.Add(new Declare(position.Identifier, IrType.Int, at));
			_refLocals[local] = target with { Array = held, Index = position };
			return;
		}

		Report(variable, "expression", "A ref local is of a struct that is not readonly, or of an element of an array or a list by an index from the start.");
	}

	/// <summary>
	/// Refuses a whole assignment, in the scope of a ref local of a struct, of what the local refers to: of an element of
	/// the same collection, or of the same variable. The local holds the object, so it would keep the old one, where C#'s
	/// ref sees the new value. An element of the collection at another index is refused too, because the output cannot
	/// tell the indexes apart.
	/// </summary>
	private void RefuseReplacedReferent(ILocalSymbol local, VariableDeclaratorSyntax variable, ExpressionSyntax referenced)
	{
		var target = Unwrap(referenced);
		var collection = target is ElementAccessExpressionSyntax element ? _model.GetSymbolInfo(element.Expression).Symbol : null;
		var held = collection is null ? _model.GetSymbolInfo(target).Symbol : null;
		if ((collection ?? held) is not { } root || variable.Ancestors().OfType<BlockSyntax>().FirstOrDefault() is not { } scope)
			return;
		foreach (var assignment in scope.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(assignment => assignment.SpanStart > variable.Span.End))
		{
			var left = Unwrap(assignment.Left);
			var replaced = collection is not null
				? left is ElementAccessExpressionSyntax written && SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(written.Expression).Symbol, root)
				: SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(left).Symbol, root);
			if (replaced)
				Report(assignment, "struct-copy", $"This assigns what the ref local {local.Name} refers to, whole. The local holds the struct's object in the output, which would keep the old one, where C#'s ref sees the new value. Assign the fields through {local.Name}.");
		}
	}

	/// <summary>The list of <c>CollectionsMarshal.AsSpan(list)</c>, or null for another expression.</summary>
	private ExpressionSyntax? ListOfSpan(ExpressionSyntax value) =>
		Unwrap(value) is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: var list }] } invocation
		&& _model.GetSymbolInfo(invocation).Symbol is IMethodSymbol { Name: "AsSpan", ContainingType: { Name: "CollectionsMarshal", ContainingNamespace: { Name: "InteropServices", ContainingNamespace: { Name: "Runtime", ContainingNamespace.Name: "System" } } } }
		&& IsListClass(_model.GetTypeInfo(list).Type)
			? list
			: null;

	/// <summary>
	/// A span local of <c>CollectionsMarshal.AsSpan(list)</c>, whose array is the list itself: <c>name_a</c> holds the list,
	/// so the span reads and writes its elements from 0, and <c>name_n</c> its count. Every target's list has no array of its own
	/// that a span can hold, so the local is read and written by index, its Length is read, and a foreach reads it, and it
	/// is not assigned, passed or sliced, which <see cref="RefuseListSpanUses"/> checks.
	/// </summary>
	private void DeclareListSpan(ILocalSymbol local, VariableDeclaratorSyntax variable, string name, ExpressionSyntax list, List<Stmt> into)
	{
		RefuseListSpanUses(local, variable);
		var lowered = LowerValue(list);
		var type = lowered.Type with { Nullable = false };
		var held = new Name(name + "_a", type);
		into.Add(new Declare(held.Identifier, type, lowered.Type.Nullable ? new NonNull(lowered, type) : lowered));
		into.Add(new Declare(name + "_n", IrType.Int, new Length(held)));
		_listSpans[local] = type;
	}

	/// <summary>Refuses each use of a span local of a list other than an element, its Length and the collection of a foreach.</summary>
	private void RefuseListSpanUses(ILocalSymbol local, VariableDeclaratorSyntax variable)
	{
		var member = variable.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? variable;
		foreach (var use in member.DescendantNodes().OfType<IdentifierNameSyntax>().Where(name => SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(name).Symbol, local)))
		{
			var allowed = use.Parent switch
			{
				ElementAccessExpressionSyntax element when element.Expression == use =>
					element.ArgumentList.Arguments is [{ Expression: not RangeExpressionSyntax }]
					&& element.Parent is not RefExpressionSyntax && element.Parent is not ArgumentSyntax { RefKindKeyword.RawKind: not (int)SyntaxKind.None },
				MemberAccessExpressionSyntax { Name.Identifier.Text: "Length" } access => access.Expression == use,
				ForEachStatementSyntax loop => loop.Expression == use,
				_ => false,
			};
			if (!allowed)
				Report(use, "span", $"{local.Name} is a span of a list, whose array in the output is the list, so it is read and written by index, its Length is read, and a foreach reads it.");
		}
	}

	/// <summary>An expression whose value is not read: an assignment of an object with an initializer, or any value.</summary>
	private void LowerEffect(ExpressionSyntax expression, List<Stmt> into)
	{
		if (expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } discard && IsDiscard(discard.Left))
		{
			Discard(Effect(LowerValue(discard.Right)), into);
			return;
		}

		if (expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } spanAssignment && IsSpan(_model.GetTypeInfo(spanAssignment.Left).Type))
		{
			var assigned = _model.GetSymbolInfo(spanAssignment.Left).Symbol;
			if (HoldsText(assigned))
				AssignText(TextNames(Rename(assigned!.Name)), spanAssignment.Right, into);
			else if (HoldsEither(assigned))
				AssignText(new Triple(new Name(Rename(assigned!.Name) + "_a", IrType.TextOrChars), new Name(Rename(assigned.Name) + "_o", IrType.Int), new Name(Rename(assigned.Name) + "_n", IrType.Int)), spanAssignment.Right, into);
			else if (IsHeldMember(assigned) && FieldSpan(spanAssignment.Left, assigned!, held: true) is { } fieldTarget)
				AssignText(fieldTarget, spanAssignment.Right, into);
			else
				AssignSpan(SpanOf(spanAssignment.Left), spanAssignment.Right, into);
			return;
		}

		if (expression is InvocationExpressionSyntax invocation && LowerFrameworkStatement(invocation, into))
			return;
		if (expression is InvocationExpressionSyntax copy && IsViewCopyTo(copy))
		{
			LowerViewCopyTo(copy, into);
			return;
		}
		if (expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment && Initialized(assignment.Right) is { } creation)
		{
			if (!IsFixed(assignment.Left) && !IsFixedElement(assignment.Left, creation) && !(IsEndElement(assignment.Left) && CallsNothing(creation)))
				Report(assignment.Left, "initializer", "C# evaluates this target before the object and its initializer, and the output makes the object first. The target is a local, a parameter, a field or a property of this or of a type, an element of a local or a parameter at a local, a parameter or a constant that the object's creation does not assign, or an element of one from its end, as items[^1], where the creation calls nothing.");
			into.Add(new Evaluate(LowerAssignment(assignment, Made(creation, into))));
		}
		else if (expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceAssignmentExpression } indexed
			&& Unwrap(indexed.Left) is ElementAccessExpressionSyntax element && SourceIndexer(element) is { GetMethod: not null, SetMethod: not null } indexer && IsPure(element))
		{
			LowerIndexerCoalesce(indexed, element, indexer, into);
		}
		else if (expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceAssignmentExpression } coalesced)
		{
			LowerCoalesceStatement(coalesced, into);
		}
		else
		{
			var value = Effect(LowerValue(expression));
			if (!ReferenceEquals(value, WrittenBackVoid))
				into.Add(new Evaluate(value));
		}
	}

	/// <summary>
	/// <c>x ??= y;</c> as a statement. When <c>y</c> reads values into locals, as <c>x ??= Plain(Rest(text))</c>, it is
	/// <c>if (x == null)</c> around those locals and the assignment, so they are read only when C# evaluates <c>y</c>.
	/// </summary>
	private void LowerCoalesceStatement(AssignmentExpressionSyntax coalesced, List<Stmt> into)
	{
		var then = new List<Stmt>();
		var value = Effect(Branch(coalesced.Right, then, _ => LowerValue(coalesced)));
		if (then.Count == 0 || value is not Assign { Target: var target })
		{
			into.AddRange(then);
			into.Add(new Evaluate(value));
			return;
		}

		then.Add(new Evaluate(value));
		into.Add(new IfElse(new Binary(BinaryOp.Equal, target, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool), new Block(then), null));
	}

	/// <summary>
	/// <c>x[i] ??= y;</c> of an indexer of the sources as a statement: <c>if (x[i] == null)</c> around the call of the
	/// setter's method. The object and the indexes are written twice and have no side effect, and <c>y</c> is evaluated
	/// only when the element is null, as in C#.
	/// </summary>
	private void LowerIndexerCoalesce(AssignmentExpressionSyntax coalesced, ElementAccessExpressionSyntax element, IPropertySymbol indexer, List<Stmt> into)
	{
		var receiver = LowerValue(element.Expression);
		var owner = Owner(indexer.ContainingType, element);
		var type = Map(indexer.Type, element);
		var read = new Call(receiver, owner, GetItem, IndexerArguments(element, indexer, receiver), false, type, Signature(indexer.GetMethod!));
		var then = new List<Stmt>();
		var value = Branch(coalesced.Right, then, LowerCopy);
		then.Add(new Evaluate(new Call(receiver, owner, SetItem, [.. IndexerArguments(element, indexer, receiver), value], false, IrType.Void, SetterSignature(indexer))));
		into.Add(new IfElse(new Binary(BinaryOp.Equal, read, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool), new Block(then), null));
	}

	private bool IsDiscard(ExpressionSyntax target) => _model.GetSymbolInfo(target).Symbol is IDiscardSymbol;

	/// <summary>
	/// The statements of <c>_ = value</c>, which evaluate the value for its effects in C#'s order. A conditional is an
	/// <c>if</c> whose branches discard its values, and a value that reads nothing, as a local, a constant or a lambda, is
	/// not written.
	/// </summary>
	private static void Discard(Expr value, List<Stmt> into)
	{
		switch (value)
		{
			case NonNull nonNull:
				Discard(nonNull.Operand, into);
				break;
			case Unbox unbox:
				Discard(unbox.Operand, into);
				break;
			case Literal or NullLiteral or Name or ThisRef or Lambda or MethodReference { Target: null or Name or ThisRef }:
				break;
			case Conditional conditional:
				var whenTrue = new List<Stmt>();
				var whenFalse = new List<Stmt>();
				Discard(conditional.WhenTrue, whenTrue);
				Discard(conditional.WhenFalse, whenFalse);
				if (whenTrue.Count == 0 && whenFalse.Count == 0)
					Discard(conditional.Test, into);
				else if (whenTrue.Count == 0)
					into.Add(new IfElse(new Unary(UnaryOp.Not, conditional.Test, false, IrType.Bool), Statement(whenFalse), null));
				else
					into.Add(new IfElse(conditional.Test, Statement(whenTrue), whenFalse.Count == 0 ? null : Statement(whenFalse)));
				break;
			default:
				into.Add(new Evaluate(value));
				break;
		}

		static Stmt Statement(List<Stmt> statements) => statements is [var single] ? single : new Block(statements);
	}

	/// <summary>
	/// Whether an assignment's target names a place that no code run before the assignment can move: a local, a
	/// parameter, or a field or a property of <c>this</c> or of a type.
	/// </summary>
	private bool IsFixed(ExpressionSyntax target) => Unwrap(target) switch
	{
		IdentifierNameSyntax => true,
		MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } => true,
		MemberAccessExpressionSyntax access => _model.GetSymbolInfo(access.Expression).Symbol is ITypeSymbol or ILocalSymbol { Type.IsTupleType: true },
		_ => false,
	};

	/// <summary>
	/// Whether an assignment's target is an element of a local or a parameter at a local, a parameter or a constant, as
	/// <c>items[i]</c>, that the creation of the object assigned to it does not assign, so the creation does not move it.
	/// </summary>
	private bool IsFixedElement(ExpressionSyntax target, ExpressionSyntax creation)
	{
		if (Unwrap(target) is not ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: var index }] } element)
			return false;
		var read = new List<ISymbol>();
		foreach (var part in new[] { Unwrap(element.Expression), Unwrap(index) })
		{
			if (part is LiteralExpressionSyntax && part != element.Expression)
				continue;
			var symbol = part is IdentifierNameSyntax ? _model.GetSymbolInfo(part).Symbol : null;
			if (symbol is not (ILocalSymbol or IParameterSymbol))
				return false;
			read.Add(symbol);
		}

		return !creation.DescendantNodes().Any(node => node switch
		{
			AssignmentExpressionSyntax assignment => Names(assignment.Left, read),
			PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax when node.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression
				or SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression => Names(node.ChildNodes().OfType<ExpressionSyntax>().First(), read),
			ArgumentSyntax argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) && Names(argument.Expression, read),
			_ => false,
		});
	}

	/// <summary>
	/// Whether an assignment's target is an element of a local or a parameter at a constant from its end, as
	/// <c>items[^1]</c>, whose place the count of the collection gives.
	/// </summary>
	private bool IsEndElement(ExpressionSyntax target) =>
		Unwrap(target) is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression, Operand: LiteralExpressionSyntax } }] } element
		&& Unwrap(element.Expression) is IdentifierNameSyntax name
		&& _model.GetSymbolInfo(name).Symbol is ILocalSymbol or IParameterSymbol { RefKind: RefKind.None };

	/// <summary>
	/// Whether the creation of an object and its initializer call nothing and assign nothing, so they change no count that
	/// a target reads: the object is a copy that a with expression makes, and each value reads names, members and elements.
	/// </summary>
	private static bool CallsNothing(ExpressionSyntax creation) =>
		creation is WithExpressionSyntax with && IsPure(with.Expression)
		&& with.Initializer.Expressions.All(expression => expression is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment && IsPure(assignment.Right));

	private bool Names(ExpressionSyntax syntax, List<ISymbol> symbols) =>
		_model.GetSymbolInfo(Unwrap(syntax)).Symbol is { } symbol && symbols.Contains(symbol, SymbolEqualityComparer.Default);

	private void LowerReturn(ExpressionSyntax value, List<Stmt> into)
	{
		// return ref e gives e itself, which SetItem of an indexer that gives a ref assigns.
		if (value is RefExpressionSyntax { Expression: var referenced })
		{
			if (_refSetter is not { } assigned)
			{
				into.Add(new ReturnValue(LowerValue(value)));
				return;
			}

			var target = LowerTarget(referenced);
			into.Add(new Evaluate(new Assign(target, assigned, target.Type, HasPlace(target) ? PlaceOf(value) : null)));
			into.Add(new ReturnValue(null));
			return;
		}

		if (_tupleReturn is { } tuple)
		{
			into.Add(new ReturnValue(TupleReturn(value, tuple.Symbol, tuple.Type, into)));
			return;
		}

		into.Add(new ReturnValue(Initialized(value) is { } creation ? Made(creation, into) : IsOwned(value) ? LowerValue(value) : LowerCopy(value)));
	}

	/// <summary>An object with an initializer or a with expression, made into a local of its own before the statement that uses it.</summary>
	private Name Made(ExpressionSyntax creation, List<Stmt> into)
	{
		if (creation is WithExpressionSyntax with && IsTuple(_model.GetTypeInfo(with).Type))
			return MadeTuple(with, into);
		var made = MadeValue(creation);
		var holder = new Name(Fresh("new"), made.Type with { Nullable = false });
		into.Add(new Declare(holder.Identifier, holder.Type, made));
		Initialize(holder, creation, into);
		return holder;
	}

	/// <summary>
	/// The tuple that a with expression makes of a tuple: the tuple is read into a local, then each value of the
	/// initializer into a local in its order, as C# evaluates them, and the new tuple holds those values and the other
	/// elements of the tuple read.
	/// </summary>
	private Name MadeTuple(WithExpressionSyntax with, List<Stmt> into)
	{
		var type = Map(_model.GetTypeInfo(with).Type, with) with { Nullable = false };
		var source = new Name(Fresh("new"), type);
		into.Add(new Declare(source.Identifier, type, LowerValue(with.Expression)));
		var elements = type.Elements!.Select((element, index) => (Expr)new TupleItem(source, index, element)).ToList();
		foreach (var expression in with.Initializer.Expressions)
		{
			if (expression is not AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax member } assignment
				|| _model.GetSymbolInfo(member).Symbol is not IFieldSymbol element)
			{
				Report(expression, "initializer", "A with expression of a tuple assigns each element one value with =.");
				continue;
			}

			var index = TupleIndex(element);
			var value = new Name(Fresh("new"), type.Elements![index]);
			into.Add(new Declare(value.Identifier, value.Type, LowerCopy(assignment.Right)));
			elements[index] = value;
		}

		var holder = new Name(Fresh("new"), type);
		into.Add(new Declare(holder.Identifier, type, new TupleNew(elements, type)));
		return holder;
	}

	/// <summary>The object before its initializer: a new object or dictionary, or the copy of a value that a with expression makes.</summary>
	private Expr MadeValue(ExpressionSyntax creation)
	{
		if (creation is WithExpressionSyntax with)
			return CopyOf(with);
		var made = (BaseObjectCreationExpressionSyntax)creation;
		if (IsSourceCreation(made))
			return LowerNew(made);
		if (ReplacedStructConstructor(made) is { } replaced)
			return LowerNew(made, replaced);
		_madeBeforeInitializer = made;
		var dictionary = LowerValue(made);
		_madeBeforeInitializer = null;
		return dictionary;
	}

	/// <summary>
	/// The creation of an object of the sources with an object initializer, or a with expression, which the output writes
	/// as statements: the object into a local, then each member assigned in order. It is the value of a local's
	/// declaration, of an assignment statement or of a return.
	/// </summary>
	private ExpressionSyntax? Initialized(ExpressionSyntax value) => Unwrap(value) switch
	{
		BaseObjectCreationExpressionSyntax { Initializer: not null } creation when IsSourceCreation(creation) || IsDictionaryInitializer(creation) || ReplacedStructConstructor(creation) is not null => creation,
		WithExpressionSyntax with => with,
		_ => null,
	};

	private void Initialize(Name holder, ExpressionSyntax creation, List<Stmt> into)
	{
		var registered = ReferenceEquals(into, _before) && _made.Add(creation);
		InitializeMembers(holder, creation, into);
		if (registered)
			_made.Remove(creation);
	}

	private void InitializeMembers(Name holder, ExpressionSyntax creation, List<Stmt> into)
	{
		var initializer = creation is WithExpressionSyntax with ? with.Initializer : ((BaseObjectCreationExpressionSyntax)creation).Initializer!;
		if (creation is BaseObjectCreationExpressionSyntax made && IsDictionaryInitializer(made))
		{
			InitializeDictionary(holder, initializer, into);
			return;
		}

		if (!initializer.IsKind(SyntaxKind.ObjectInitializerExpression) && !initializer.IsKind(SyntaxKind.WithInitializerExpression))
		{
			Report(initializer, "initializer", "A collection initializer has no lowering.");
			return;
		}

		foreach (var expression in initializer.Expressions)
		{
			if (expression is not AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax member } assignment
				|| assignment.Right is InitializerExpressionSyntax
				|| _model.GetSymbolInfo(member).Symbol is not { } symbol)
			{
				Report(expression, "initializer", "An object initializer assigns each member one value with =.");
				continue;
			}

			var target = Member(holder, FeatureSymbol(symbol)!, member);
			into.Add(new Evaluate(new Assign(target, LowerCopy(assignment.Right), target.Type, target is Call ? PlaceOf(assignment) : null)));
		}
	}

	/// <summary>
	/// Whether a local is passed as an <c>out</c> argument in its member, or as a <c>ref</c> one that
	/// <see cref="PassesBox"/>, which makes it an array of one element for its whole life, as such a parameter is.
	/// </summary>
	private bool IsBoxed(ILocalSymbol local)
	{
		if (_boxedLocals.TryGetValue(local, out var boxed))
			return boxed;
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		var model = Model(declaration.SyntaxTree);
		boxed = declaration is SingleVariableDesignationSyntax { Parent: DeclarationExpressionSyntax { Parent: ArgumentSyntax { RefKindKeyword.RawKind: (int)SyntaxKind.OutKeyword } } }
			|| member.DescendantNodes().OfType<ArgumentSyntax>().Any(argument => PassesBox(argument, model)
				&& SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(argument.Expression).Symbol, local));
		_boxedLocals[local] = boxed;
		return boxed;
	}

	/// <summary>
	/// Declares the locals that <c>out var</c> declares in a statement, outside the statements and lambdas inside it,
	/// before the statement runs, and with <paramref name="patterns"/> the locals of its patterns of objects. A loop's
	/// condition declares its local once, before the loop.
	/// </summary>
	private void Hoist(SyntaxNode scope, List<Stmt> into, bool patterns = true)
	{
		var declared = scope.DescendantNodesAndSelf(node => node == scope || node is not (StatementSyntax or AnonymousFunctionExpressionSyntax))
			.OfType<DeclarationExpressionSyntax>()
			.Where(declaration => declaration.Parent is ArgumentSyntax argument && argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword));
		foreach (var declaration in declared)
		{
			if (declaration.Designation is not SingleVariableDesignationSyntax single)
				continue;
			var local = (ILocalSymbol)_model.GetDeclaredSymbol(single)!;
			_hoisted.Add(local);
			if (IsSpan(local.Type))
			{
				DeclareSpanBoxes(Rename(local.Name), local.Type, declaration, into);
				continue;
			}

			var box = LocalBox(local, declaration);
			into.Add(new Declare(Rename(local.Name), box, NewBox(box, local.Type, declaration)) { IsBox = true });
		}

		if (patterns)
			HoistPatterns(scope, into);
	}

	private void HoistPatterns(SyntaxNode scope, List<Stmt> into)
	{
		// A pattern's local of an object, as of x is T t, which is null until the test assigns it. A local of a value is the value.
		var designations = scope.DescendantNodesAndSelf(node => node == scope || node is not (StatementSyntax or AnonymousFunctionExpressionSyntax))
			.OfType<SingleVariableDesignationSyntax>()
			.Where(single => single.Parent is DeclarationPatternSyntax or RecursivePatternSyntax or ListPatternSyntax);
		// Two arms or sections may each declare a local of one name, which the output declares before the statement once each.
		var names = new HashSet<string>(StringComparer.Ordinal);
		foreach (var single in designations)
		{
			if (_model.GetDeclaredSymbol(single) is not ILocalSymbol { Type.IsReferenceType: true } local || !IsRead(local) || IsObjectPatternLocal(single))
				continue;
			var name = Rename(local.Name);
			for (var i = 2; !names.Add(name); i++)
				name = $"{Rename(local.Name)}_{i}";
			_localNames[local] = name;
			var type = LocalType(local, single);
			into.Add(new Declare(name, type, new NullLiteral(type)) { Held = IsHeld(local) ? PlaceOf(single) : null });
			_hoisted.Add(local);
		}
	}

	/// <summary>The string a span is made from, as <c>text</c> or <c>text.AsSpan()</c>.</summary>
	private ExpressionSyntax? StringOf(ExpressionSyntax syntax)
	{
		syntax = Unwrap(syntax);
		if (_model.GetTypeInfo(syntax).Type?.SpecialType == SpecialType.System_String)
			return syntax;
		return syntax is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0, Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "AsSpan" } access }
			&& _model.GetTypeInfo(access.Expression).Type?.SpecialType == SpecialType.System_String
			? access.Expression
			: null;
	}

	private void AssignSpan(Triple target, ExpressionSyntax value, List<Stmt> into)
	{
		// The array of an out span is read through NonNull and written as the element itself.
		if (target.Array is NonNull { Operand: Element box })
			target = target with { Array = box };
		if (SpanCall(value) is { } call)
		{
			var held = HoldSpanCall(call, target.Array.Type, into);
			into.Add(new Evaluate(new Assign(target.Array, held.Array, target.Array.Type)));
			into.Add(new Evaluate(new Assign(target.Offset, held.Offset, IrType.Int)));
			into.Add(new Evaluate(new Assign(target.Count, held.Count, IrType.Int)));
			return;
		}

		// The new offset and length are read before any part is written, because the value may be a slice of the target.
		var span = SpanOf(value);
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		into.Add(new Declare(offset.Identifier, IrType.Int, span.Offset));
		into.Add(new Declare(count.Identifier, IrType.Int, span.Count));
		into.Add(new Evaluate(new Assign(target.Array, span.Array, target.Array.Type)));
		into.Add(new Evaluate(new Assign(target.Offset, offset, IrType.Int)));
		into.Add(new Evaluate(new Assign(target.Count, count, IrType.Int)));
	}

	/// <summary>
	/// An assignment of a span parameter, a span local or a span field that holds a string, whose value is over a string
	/// too, or that holds either kind, whose value is of any kind.
	/// </summary>
	private void AssignText(Triple target, ExpressionSyntax value, List<Stmt> into)
	{
		// The new offset and length are read before any part is written, because the value may be a slice of the target.
		var span = target.Array.Type.Kind == Kind.String ? AsText(value) : KindedSpanOf(value);
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		into.Add(new Declare(offset.Identifier, IrType.Int, span.Offset));
		into.Add(new Declare(count.Identifier, IrType.Int, span.Count));
		if ((span.Array is Cast { Operand: var uncast } ? uncast : span.Array) != target.Array)
			into.Add(new Evaluate(new Assign(target.Array, span.Array, target.Array.Type)));
		into.Add(new Evaluate(new Assign(target.Offset, offset, IrType.Int)));
		into.Add(new Evaluate(new Assign(target.Count, count, IrType.Int)));
	}

	private Stmt SpanReturn(ExpressionSyntax value)
	{
		if (_carried is { } carried)
		{
			var whole = carried.Elements![0].Kind == Kind.TextOrChars ? KindedSpanOf(value) : SpanOf(value);
			return new ReturnValue(new TupleNew([whole.Array, whole.Offset, whole.Count], carried));
		}

		if (SpanCall(value, text: true) is { Array: not null } call)
			return new ReturnValue(call.Value);

		// The caller takes the array of a slice of a parameter from what it passed, so the span over a string gives its offset and length alone,
		// and a copy of a span over a string is of the whole string, whose offsets are the string's.
		var keeps = _keepsOffsets;
		_keepsOffsets = true;
		var span = IsCharSpan(_model.GetTypeInfo(value).Type) ? KindedSpanOf(value) : SpanOf(value);
		_keepsOffsets = keeps;
		if (span is { Offset: Literal { Value: 0 }, Count: Literal { Value: 0 } })
			return new ReturnValue(new Literal(0, IrType.Packed));
		return new ReturnValue(new Intrinsic(IntrinsicKind.Pack, [span.Offset, span.Count], IrType.Packed));
	}

	/// <summary>
	/// A for statement. When a local it declares is passed as out or ref, which makes it an array of one element, its locals
	/// are declared before the loop, in a block of their own that ends with the loop.
	/// </summary>
	private void LowerFor(ForStatementSyntax loop, List<Stmt> into)
	{
		var variables = loop.Declaration?.Variables ?? [];
		var boxed = variables.Any(variable => IsBoxed((ILocalSymbol)_model.GetDeclaredSymbol(variable)!));
		var declarations = new List<Declare>();
		var before = new List<Stmt>();
		foreach (var variable in variables)
		{
			var local = (ILocalSymbol)_model.GetDeclaredSymbol(variable)!;
			if (IsSpan(local.Type) || variable.Initializer is null)
				Report(variable, "statement", "A for statement declares locals that are not spans and have initializers.");
			else if (boxed)
				LowerLocal(variable, before);
			else
				declarations.Add(new Declare(Rename(local.Name), LocalType(local, variable), LowerValue(variable.Initializer.Value)) { Held = IsHeld(local) ? PlaceOf(variable) : null });
		}

		var lowered = new ForLoop(
			declarations, [.. loop.Initializers.Select(initializer => Effect(LowerValue(initializer)))], loop.Condition is null ? null : LowerValue(loop.Condition),
			[.. loop.Incrementors.Select(incrementor => Effect(LowerValue(incrementor)))], Single(loop.Statement));
		if (boxed)
			into.Add(new Block([.. before, lowered]));
		else
			into.Add(lowered);
	}

	private void LowerForEach(ForEachStatementSyntax loop, List<Stmt> into)
	{
		var type = _model.GetTypeInfo(loop.Expression).Type;
		var item = _model.GetDeclaredSymbol(loop)!;
		if (LowerCollectionForEach(loop, into) || LowerSortedPartForEach(loop, item, into))
			return;
		if (IsList(type))
		{
			LowerListForEach(loop, item, into);
			return;
		}

		if (IsReplaced(type))
		{
			LowerReplacedForEach(loop, item, (INamedTypeSymbol)type!, into);
			return;
		}

		if (type?.SpecialType == SpecialType.System_String)
		{
			LowerStringForEach(loop, item, into);
			return;
		}

		if (type is IArrayTypeSymbol { Rank: > 1 })
		{
			Report(loop, "statement", "foreach over an array of two dimensions has no lowering. Write a loop of each index.");
			return;
		}

		if (LowerSplitForEach(loop, item, into) || LowerRuneForEach(loop, item, into))
			return;
		if (!IsSpan(type) && type is not IArrayTypeSymbol)
		{
			if (_model.GetForEachStatementInfo(loop) is { GetEnumeratorMethod: { } getEnumerator } info && IsSource(getEnumerator))
				LowerEnumeratorForEach(loop, item, info, into);
			else if (IsReplacedStruct(type))
				LowerReplacedEnumeratorForEach(loop, item, (INamedTypeSymbol)type!, into);
			else
				Report(loop, "statement", "foreach runs over a span, an array, a string, a list, a set, a queue, a stack, a dictionary, its Keys or its Values, or a value whose GetEnumerator is a method of the sources.");
			return;
		}

		// The collection is read once, as C# reads it, so a body that assigns the span does not move the loop. An array that
		// is not a name, as a call's, is read into the loop's local first, so its length reads the local.
		Name array;
		Triple span;
		if (type is IArrayTypeSymbol && !IsPure(loop.Expression))
		{
			var made = LowerValue(loop.Expression);
			array = new Name(Fresh("a"), made.Type with { Nullable = false });
			into.Add(new Declare(array.Identifier, array.Type, made));
			span = new Triple(array, Zero, new Length(array));
		}
		else
		{
			span = IsCharSpan(type) ? KindedSpanOf(loop.Expression) : SpanOf(loop.Expression);
			array = new Name(Fresh("a"), span.Array.Type);
			into.Add(new Declare(array.Identifier, array.Type, span.Array));
		}

		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(offset.Identifier, IrType.Int, span.Offset));
		into.Add(new Declare(count.Identifier, IrType.Int, span.Count));
		var elementType = IsOverText(span) || IsEither(span) ? IrType.Char : span.Array.Type.ElementType();
		if (IsTuple(item.Type) && elementType.Kind == Kind.Tuple)
		{
			var held = new Name(Fresh("e"), elementType with { Nullable = false });
			Expr read = new Element(array, Add(offset, index), elementType);
			if (elementType.Nullable)
				read = new NonNull(read, held.Type);
			var tupleBody = new List<Stmt> { new Declare(held.Identifier, held.Type, read) };
			TupleLocalOf(item, held, tupleBody);
			LowerStatement(loop.Statement, tupleBody);
			into.Add(new ForLoop(
				[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
				[new Step(index, true, false, IrType.Int)], new Block(tupleBody)));
			return;
		}

		var itemType = LocalType(item, loop);
		Expr element = CharOfSpan(span with { Array = array, Offset = offset }, index) ?? new Element(array, Add(offset, index), elementType);
		if (elementType.Nullable && !itemType.Nullable)
			element = new NonNull(element, itemType);
		if (IsCopiedStruct(item.Type))
			element = StructCopy(item.Type, element, loop);
		var body = new List<Stmt> { new Declare(Rename(item.Name), itemType, element) };
		LowerStatement(loop.Statement, body);
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block(body)));
	}

	/// <summary>
	/// <c>foreach</c> over a value whose GetEnumerator is a method of the sources, as C# compiles it: a local of what
	/// GetEnumerator gives, and a <c>while</c> over its MoveNext whose body starts with the local of its Current. The
	/// enumerator's MoveNext and Current are members of the sources, and it has no Dispose, which C# would call.
	/// </summary>
	private void LowerEnumeratorForEach(ForEachStatementSyntax loop, ILocalSymbol item, ForEachStatementInfo info, List<Stmt> into)
	{
		var getEnumerator = info.GetEnumeratorMethod!;
		if (info is not { MoveNextMethod: { } moveNext, CurrentProperty: { } current, DisposeMethod: null }
			|| getEnumerator.IsExtensionMethod || getEnumerator.Parameters.Length > 0 || !IsSource(moveNext) || !IsSource(current))
		{
			Report(loop, "statement", "foreach over a value of the sources calls its GetEnumerator without arguments, whose MoveNext and Current are members of the sources, and which has no Dispose.");
			return;
		}

		LowerEnumeratorLoop(loop, item, getEnumerator, moveNext, current, into);
	}

	/// <summary>
	/// The loop of <c>foreach</c> over an enumerator: a local of what <paramref name="getEnumerator"/> gives, and a <c>while</c>
	/// over its <paramref name="moveNext"/> whose body starts with the local of its <paramref name="current"/>.
	/// </summary>
	private void LowerEnumeratorLoop(ForEachStatementSyntax loop, ILocalSymbol item, IMethodSymbol getEnumerator, IMethodSymbol moveNext, IPropertySymbol current, List<Stmt> into)
	{
		var enumeratorType = Map(getEnumerator.ReturnType, loop) with { Nullable = false };
		var enumerator = new Name(Fresh("e"), enumeratorType);
		var made = new Call(LowerValue(loop.Expression), Owner(getEnumerator.ContainingType, loop), getEnumerator.Name, [], false, enumeratorType, Signature(getEnumerator));
		into.Add(new Declare(enumerator.Identifier, enumeratorType, made));
		var body = new List<Stmt>();
		if (IsSpan(current.Type))
		{
			EnumeratorSpan(enumerator, current, loop, item, body);
		}
		else if (IsTuple(item.Type) && !_aliases.ContainsKey(item) && !IsBoxed(item))
		{
			var held = new Name(Fresh("t"), Map(current.Type, loop));
			body.Add(new Declare(held.Identifier, held.Type, Member(enumerator, current, loop)));
			TupleLocalOf(item, held, body);
		}
		else
		{
			body.Add(new Declare(Rename(item.Name), LocalType(item, loop), Copied(current.Type, Member(enumerator, current, loop), loop)));
		}

		LowerStatement(loop.Statement, body);
		var next = new Call(enumerator, Owner(moveNext.ContainingType, loop), moveNext.Name, [], false, IrType.Bool, Signature(moveNext));
		into.Add(new WhileLoop(next, new Block(body)));
	}

	/// <summary>
	/// The span local of a <c>foreach</c> over an enumerator whose <c>Current</c> is a span: its three locals, of the
	/// fields of an auto-property, or of what the getter returns, of the kind that <c>Current</c> gives.
	/// </summary>
	private void EnumeratorSpan(Name enumerator, IPropertySymbol current, SyntaxNode at, ILocalSymbol item, List<Stmt> into)
	{
		var name = Rename(item.Name);
		var arrayType = HeldArrayType(item, current.Type, at);
		if (IsAuto(current))
		{
			var fields = HeldSpan(FieldTarget(enumerator), current, at);
			into.Add(new Declare(name + "_a", arrayType, fields.Array));
			into.Add(new Declare(name + "_o", IrType.Int, fields.Offset));
			into.Add(new Declare(name + "_n", IrType.Int, fields.Count));
			return;
		}

		var owner = Owner(current.ContainingType, at);
		var root = RootOf(current);
		(Expr, Expr?) call = Carries(current)
			? (new Call(enumerator, owner, current.Name, [], true, CarriedType(current.Type, current, at)), null)
			: (new Call(enumerator, owner, current.Name, [], true, IrType.Packed),
				root.Kind is RootKind.Field or RootKind.ArrayField ? FieldRootArray(enumerator, owner, root, arrayType, current.ContainingType, text: arrayType.Kind != Kind.Array) : Empty(arrayType).Array);
		HoldSpanCall(call, arrayType, into, name);
	}

	/// <summary>
	/// The type of a local. C# gives a reference local declared with <c>var</c> a type that may be null, so it may be
	/// null in the output only when a value that may be null is assigned to it, or it runs over such an array.
	/// </summary>
	private IrType LocalType(ILocalSymbol local, SyntaxNode at)
	{
		var type = Map(local.Type, at);
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		if (declaration is SingleVariableDesignationSyntax { Parent: DeclarationPatternSyntax or RecursivePatternSyntax } && local.Type.IsReferenceType)
			return type with { Nullable = true };
		if (!type.Nullable)
			return type;
		var isVar = declaration switch
		{
			VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type.IsVar: true } } => true,
			ForEachStatementSyntax { Type.IsVar: true } => true,
			_ => false,
		};
		if (!isVar)
			return type;
		if (!_nullableLocals.TryGetValue(local, out var nullable))
		{
			nullable = declaration switch
			{
				ForEachStatementSyntax loop => _model.GetTypeInfo(loop.Expression).Type switch
				{
					IArrayTypeSymbol array => array.ElementNullableAnnotation == NullableAnnotation.Annotated,
					INamedTypeSymbol list when IsList(list) => list.TypeArgumentNullableAnnotations[0] == NullableAnnotation.Annotated,
					INamedTypeSymbol span when IsSpan(span) => span.TypeArgumentNullableAnnotations[0] == NullableAnnotation.Annotated,
					_ => false,
				},
				VariableDeclaratorSyntax { Initializer.Value: { } value } => MaybeNull(value) || ReadsArrayElement(value),
				_ => true,
			};
			var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AnonymousFunctionExpressionSyntax) ?? declaration;
			nullable = nullable || member.DescendantNodes().OfType<AssignmentExpressionSyntax>()
				.Any(assignment => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(assignment.Left).Symbol, local) && MaybeNull(assignment.Right));
			_nullableLocals[local] = nullable;
		}

		return type with { Nullable = nullable };
	}

	private bool MaybeNull(ExpressionSyntax value) => FlowState(value) != NullableFlowState.NotNull;

	/// <summary>
	/// Whether a value reads an element of an array of a reference type, which holds null until it is written though C#
	/// annotates it not null, as an element of <c>new int[n][]</c>.
	/// </summary>
	private bool ReadsArrayElement(ExpressionSyntax value) =>
		Unwrap(value) is ElementAccessExpressionSyntax access
		&& _model.GetTypeInfo(access.Expression).Type is IArrayTypeSymbol { ElementType.IsReferenceType: true };

	// The speculative model of the right side of each deconstruction, and that right side in it.
	private readonly Dictionary<AssignmentExpressionSyntax, (SemanticModel Model, ExpressionSyntax Right)?> _deconstructed = [];

	// The when clause of each case label, in a switch expression that a speculative model binds.
	private readonly Dictionary<CasePatternSwitchLabelSyntax, (SemanticModel Model, ExpressionSyntax Condition)?> _whens = [];

	/// <summary>
	/// The nullable flow state C# gives an expression. Roslyn's semantic model gives no state to an expression in the right
	/// side of a deconstruction, so that one is the state of the same expression in the right side as the value of a local,
	/// <c>var t = right;</c>, where the deconstruction starts.
	/// </summary>
	private NullableFlowState FlowState(ExpressionSyntax syntax)
	{
		var state = _model.GetTypeInfo(syntax).Nullability.FlowState;

		// Roslyn's semantic model gives every expression in the when clause of a case label of a switch statement the state
		// NotNull. The state is that of the same expression in the when clause of an arm of a switch expression of the
		// statement's value and the label's pattern, where the switch statement starts.
		var label = syntax.FirstAncestorOrSelf<CasePatternSwitchLabelSyntax>(label => label.WhenClause is { } when && when.Condition.Span.Contains(syntax.Span));
		if (label is { WhenClause.Condition: var condition, Parent.Parent: SwitchStatementSyntax switching })
		{
			if (!_whens.TryGetValue(label, out var arm))
			{
				var arms = SyntaxFactory.SeparatedList(
				[
					SyntaxFactory.SwitchExpressionArm(label.Pattern, label.WhenClause, SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))),
					SyntaxFactory.SwitchExpressionArm(SyntaxFactory.DiscardPattern(), SyntaxFactory.LiteralExpression(SyntaxKind.NumericLiteralExpression, SyntaxFactory.Literal(0))),
				]);
				var local = SyntaxFactory.LocalDeclarationStatement(SyntaxFactory.VariableDeclaration(
					SyntaxFactory.IdentifierName("var"),
					[SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier("swim_w"), null, SyntaxFactory.EqualsValueClause(
						SyntaxFactory.SwitchExpression(SyntaxFactory.ParenthesizedExpression(switching.Expression), arms)))])).NormalizeWhitespace();
				arm = Model(switching.SyntaxTree).TryGetSpeculativeSemanticModel(switching.SpanStart, local, out var model)
					&& local.Declaration.Variables[0].Initializer!.Value is SwitchExpressionSyntax { Arms: [{ WhenClause.Condition: var speculatedCondition }, ..] }
						? (model, speculatedCondition)
						: null;
				_whens[label] = arm;
			}

			return arm is var (speculativeWhen, same) && SameIn(syntax, condition, same) is ExpressionSyntax inWhen
				? speculativeWhen.GetTypeInfo(inWhen).Nullability.FlowState
				: NullableFlowState.None;
		}

		if (state != NullableFlowState.None)
			return state;
		var deconstruction = syntax.FirstAncestorOrSelf<AssignmentExpressionSyntax>(assignment =>
			assignment is { Left: TupleExpressionSyntax or DeclarationExpressionSyntax, Parent: ExpressionStatementSyntax or ArrowExpressionClauseSyntax }
			&& assignment.Right.Span.Contains(syntax.Span));
		if (deconstruction is null)
			return state;
		if (!_deconstructed.TryGetValue(deconstruction, out var speculated))
		{
			var local = SyntaxFactory.LocalDeclarationStatement(SyntaxFactory.VariableDeclaration(
				SyntaxFactory.IdentifierName("var"),
				[SyntaxFactory.VariableDeclarator(SyntaxFactory.Identifier("swim_t"), null, SyntaxFactory.EqualsValueClause(deconstruction.Right))]));
			speculated = Model(deconstruction.SyntaxTree).TryGetSpeculativeSemanticModel(deconstruction.SpanStart, local, out var model)
				? (model, local.Declaration.Variables[0].Initializer!.Value)
				: null;
			_deconstructed[deconstruction] = speculated;
		}

		if (speculated is not var (speculative, right))
			return state;
		return SameIn(syntax, deconstruction.Right, right) is ExpressionSyntax expression ? speculative.GetTypeInfo(expression).Nullability.FlowState : state;
	}

	/// <summary>The node of a copy of a tree that is where <paramref name="node"/> is under <paramref name="root"/>.</summary>
	private static SyntaxNode SameIn(SyntaxNode node, SyntaxNode root, SyntaxNode copy)
	{
		var path = new Stack<int>();
		for (var at = node; at != root; at = at.Parent!)
			path.Push(at.Parent!.ChildNodes().TakeWhile(child => child != at).Count());
		var same = copy;
		while (path.Count > 0)
			same = same.ChildNodes().ElementAt(path.Pop());
		return same;
	}

	// Switch

	/// <summary>
	/// A switch statement as an if chain. The value is read once, and each section's test runs before any body, so a
	/// section that changes the value does not change which section runs.
	/// </summary>
	private void LowerSwitch(SwitchStatementSyntax statement, List<Stmt> into)
	{
		var input = _model.GetTypeInfo(statement.Expression).Type;
		var span = SpanInput(statement.Expression, input);
		var value = span is null ? LowerValue(statement.Expression) : Zero;

		// A pattern's local of a value reads the value, so the value is held where no statement changes it.
		var declares = statement.Sections.SelectMany(section => section.Labels).Any(label => label.DescendantNodes().OfType<SingleVariableDesignationSyntax>().Any());
		if (span is null && (value is not (Name or Literal) || (declares && value is not Literal)))
		{
			var held = new Name(Fresh("s"), value.Type);
			into.Add(new Declare(held.Identifier, value.Type, value));
			value = held;
		}

		CheckSectionLocals(statement);
		Stmt? otherwise = null;
		var branches = new List<(Expr Test, Stmt Body)>();
		foreach (var section in statement.Sections)
		{
			Expr? test = null;
			var isDefault = false;
			foreach (var label in section.Labels)
			{
				switch (label)
				{
					case DefaultSwitchLabelSyntax:
						isDefault = true;
						break;
					case CaseSwitchLabelSyntax { Value: TypeSyntax type } when _model.GetSymbolInfo(type).Symbol is ITypeSymbol:
						test = Or(test, TypeOnly(value, input, type, label));
						break;
					case CaseSwitchLabelSyntax { Value: var constant } when span is { } chars:
						test = Or(test, SpanConstantTest(chars, constant));
						break;
					case CaseSwitchLabelSyntax { Value: var constant } when constant.IsKind(SyntaxKind.NullLiteralExpression):
						test = Or(test, new Binary(BinaryOp.Equal, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool));
						break;
					case CaseSwitchLabelSyntax { Value: var constant }:
						test = Or(test, ConstantTest(value, input, constant));
						break;
					case CasePatternSwitchLabelSyntax { Pattern: var pattern, WhenClause: var when }:
						var matched = ArmTest(value, span, input, pattern, null);
						test = Or(test, when is null ? matched : And(matched, LowerValue(when.Condition)));
						break;
				}
			}

			var body = SectionBody(section, statement);
			if (isDefault)
				otherwise = body;
			else if (test is not null)
				branches.Add((test, body));
		}

		var chain = otherwise;
		for (var i = branches.Count - 1; i >= 0; i--)
			chain = new IfElse(branches[i].Test, branches[i].Body, chain);
		if (chain is not null)
			into.Add(chain);
	}

	/// <summary>A section's statements without the break that ends it, which leaves the switch as the end of an if's branch does.</summary>
	private Block SectionBody(SwitchSectionSyntax section, SwitchStatementSyntax statement)
	{
		var statements = section.Statements.ToList();
		if (statements is [.., BreakStatementSyntax])
			statements.RemoveAt(statements.Count - 1);
		else if (statements is [.., BlockSyntax { Statements: [.., BreakStatementSyntax] } last])
			statements = [.. statements.Take(statements.Count - 1), .. last.Statements.Take(last.Statements.Count - 1)];
		foreach (var exit in statements.SelectMany(kept => kept.DescendantNodesAndSelf().OfType<BreakStatementSyntax>()))
		{
			var target = exit.Ancestors().First(node => node is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or ForEachStatementSyntax or SwitchStatementSyntax);
			if (target == statement)
				Report(exit, "switch", "A break leaves a switch only as the last statement of its section.");
		}

		return new Block(LowerBlock(statements, 0));
	}

	/// <summary>C# scopes a local of a section to the whole switch, and the output scopes it to its section.</summary>
	private void CheckSectionLocals(SwitchStatementSyntax statement)
	{
		foreach (var section in statement.Sections)
		{
			var locals = section.Statements.OfType<LocalDeclarationStatementSyntax>().SelectMany(local => local.Declaration.Variables)
				.Select(variable => _model.GetDeclaredSymbol(variable)).ToHashSet(SymbolEqualityComparer.Default);
			foreach (var other in statement.Sections.Where(other => other != section))
			{
				foreach (var use in other.DescendantNodes().OfType<IdentifierNameSyntax>().Where(use => locals.Contains(_model.GetSymbolInfo(use).Symbol)))
					Report(use, "switch", $"{use.Identifier.Text} is declared in another section of the switch.");
			}
		}
	}

	/// <summary>
	/// A switch expression as conditionals. Its last arm is <c>_</c>, which the output takes when no other arm matches. When
	/// its statement can read it into a local before it and an arm reads values into locals, as
	/// <c>k switch { 1 =&gt; Trim(text).Length, _ =&gt; 0 }</c>, a local is declared before the statement, which an if
	/// statement of each arm's test assigns from the arm C# takes after that arm's locals, and the statement reads the local.
	/// </summary>
	private Expr LowerSwitchExpression(SwitchExpressionSyntax switching)
	{
		var type = TypeOf(switching);
		var input = _model.GetTypeInfo(switching.GoverningExpression).Type;
		var isSpan = input is not null && IsCharSpan(input);
		if (switching.Arms is not [.., { Pattern: DiscardPatternSyntax, WhenClause: null } last])
		{
			Report(switching, "switch", "A switch expression ends with the arm _, which the output takes when no other arm matches.");
			return Zero;
		}

		// Each arm's test and when are lowered before its value, which may read the locals they declare.
		var branching = _before is not null && Hoists(switching);
		var span = isSpan ? SpanOf(switching.GoverningExpression) : (Triple?)null;
		ExpressionSyntax? source = null;
		Assign? first = null;
		var value = span is null ? SwitchValue(switching, out source, out first) : Zero;
		var arms = new List<(Expr Test, List<Stmt> Before, Expr Value)>();
		foreach (var arm in switching.Arms)
		{
			Expr test = True;
			if (arm != last)
			{
				test = ArmTest(value, span, input, arm.Pattern, source);
			}

			if (arms.Count == 0)
				test = FirstArm(switching, test, first);
			if (arm.WhenClause is { } when)
				test = And(test, LowerValue(when.Condition));

			var before = new List<Stmt>();
			arms.Add((test, before, branching ? Branch(arm.Expression, before, LowerValue) : LowerValue(arm.Expression)));
		}

		if (arms.All(arm => arm.Before.Count == 0))
		{
			var result = arms[^1].Value;
			for (var i = arms.Count - 2; i >= 0; i--)
				result = new Conditional(arms[i].Test, arms[i].Value, result, type);
			return result;
		}

		var holder = new Name(Fresh("c"), type);
		_before!.Add(new Declare(holder.Identifier, type, null));
		Stmt? chain = null;
		for (var i = arms.Count - 1; i >= 0; i--)
		{
			var (test, before, armValue) = arms[i];
			before.Add(new Evaluate(new Assign(holder, armValue, type)));
			chain = chain is null ? new Block(before) : new IfElse(test, new Block(before), chain);
		}

		_before.Add(chain!);
		return holder;
	}

	private static Binary Equal(Expr left, Expr right) => new(BinaryOp.Equal, left, right, false, IrType.Bool);

	private static Expr Or(Expr? left, Expr right) => left is null ? right : new Binary(BinaryOp.Or, left, right, false, IrType.Bool);
}
