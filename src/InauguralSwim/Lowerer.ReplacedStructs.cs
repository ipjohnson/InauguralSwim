using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for the structs of .NET that a struct of a feature of C# of the subset replaces in every target:
/// <c>System.TimeSpan</c>, which the readonly struct of the feature <c>time_span</c> replaces, <c>decimal</c>, which the
/// readonly struct of the feature <c>decimal</c> replaces, <c>System.Text.Rune</c>,
/// which the readonly struct of the feature <c>rune</c> replaces, <c>System.HashCode</c>, which the struct of the
/// feature <c>hash_code</c> replaces, which is not readonly and is copied where C# copies it,
/// <c>System.ReadOnlyMemory&lt;char&gt;</c>, which the readonly struct of the feature <c>char_memory</c> replaces,
/// <c>System.Index</c> and <c>System.Range</c>, which those of the features <c>index</c> and <c>range</c> replace, with
/// <c>a..b</c> as a value, a string's run of a range and <c>AsMemory</c> of one, and the structs of
/// <c>System.Text.Json</c>, including <c>Utf8JsonReader</c>, reader and writer options, and a document's options,
/// elements, properties and enumerators. It gives their type, their
/// zero, <c>new T[n]</c>, their members, which are the struct's members of the same names and parameters, <c>Add</c> of a
/// HashCode, their object initializers, <c>foreach</c> over an enumerator, and their operators, which are the struct's static
/// methods named after them. <c>==</c> and <c>!=</c> compare
/// the struct's fields, as of any readonly struct. docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>The feature whose readonly struct replaces a struct of .NET, or null for another type.</summary>
	private static string? ReplacingStructFeature(ITypeSymbol? type) => type switch
	{
		INamedTypeSymbol { Name: "TimeSpan", Arity: 0, ContainingType: null, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } => "time_span",
		INamedTypeSymbol { SpecialType: SpecialType.System_Decimal } => DecimalFeature,
		INamedTypeSymbol { Name: "Rune", Arity: 0, ContainingType: null } rune when IsSystemText(rune) => "rune",
		INamedTypeSymbol { Name: "HashCode" } hashCode when IsSystemType(hashCode, "HashCode") => "hash_code",
		INamedTypeSymbol { Name: "ReadOnlyMemory", TypeArguments: [{ SpecialType: SpecialType.System_Char }] } memory when IsSystemType(memory, "ReadOnlyMemory") => "char_memory",
		INamedTypeSymbol { Name: "Index" } index when IsSystemType(index, "Index") => "index",
		INamedTypeSymbol { Name: "Range" } range when IsSystemType(range, "Range") => "range",
		INamedTypeSymbol { Name: "CancellationToken", Arity: 0, ContainingType: null } token when IsSystemThreading(token) => "cancellation_token",
		INamedTypeSymbol { Name: "DateTimeOffset" } offset when IsSystemType(offset, "DateTimeOffset") => "date_time_offset",
		INamedTypeSymbol { Arity: 0, ContainingType: null } json when IsSystemTextJson(json) => json.Name switch
		{
			"Utf8JsonReader" => "utf8_json_reader",
			"JsonReaderOptions" => "json_reader_options",
			"JsonWriterOptions" => "json_writer_options",
			"JsonDocumentOptions" => "json_document_options",
			"JsonElement" => "json_element",
			"JsonProperty" => "json_property",
			_ => null,
		},
		INamedTypeSymbol { Name: "ObjectEnumerator" or "ArrayEnumerator", Arity: 0, ContainingType: { Name: "JsonElement", ContainingType: null } element } when IsSystemTextJson(element) =>
			type.Name == "ObjectEnumerator" ? "json_object_enumerator" : "json_array_enumerator",
		_ => null,
	};

	private static bool IsSystemTextJson(INamedTypeSymbol type) =>
		type.ContainingNamespace is { Name: "Json", ContainingNamespace: { Name: "Text", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// The run of a span or an array that a <c>Range</c> value gives, as <c>text[parts[i]]</c>: its offset is the range's
	/// <c>OffsetIn</c> of the span's length, and its length is the range's <c>LengthIn</c> of it, which throw for a range
	/// outside the span, as .NET's <c>GetOffsetAndLength</c> does. A range with a side effect is read into a local before the statement,
	/// because the output writes it twice, and elsewhere it is refused with the rule <c>span</c>.
	/// </summary>
	private Triple SliceByRange(Triple span, ExpressionSyntax range)
	{
		var type = _model.GetTypeInfo(range).Type!;
		if (StructFeature(type) is not { } feature)
		{
			MapReplacedStruct(type, range);
			return span;
		}

		var value = LowerValue(range);
		if (!IsPure(range))
		{
			if (_before is null || !Hoists(range))
			{
				Report(range, "span", "A range with a side effect is read into a local before its statement, because the output writes it twice, and here that would change what runs first.");
			}
			else
			{
				var held = new Name(Fresh("r"), value.Type);
				_before.Add(new Declare(held.Identifier, held.Type, value));
				value = held;
			}
		}

		var offset = feature.GetMembers("OffsetIn").OfType<IMethodSymbol>().First();
		var count = feature.GetMembers("LengthIn").OfType<IMethodSymbol>().First();
		return new Triple(
			span.Array,
			Add(span.Offset, new Call(value, Owner(feature, range), offset.Name, [span.Count], false, IrType.Int, Signature(offset))),
			new Call(value, Owner(feature, range), count.Name, [span.Count], false, IrType.Int, Signature(count)));
	}

	/// <summary>A new array of a replaced struct of <paramref name="size"/> elements, each its zero, as the feature's <c>NewArray</c> makes them.</summary>
	private Expr? NewReplacedStructArray(ITypeSymbol element, Expr size, SyntaxNode at, IrType type)
	{
		if (StructFeature(element) is not { } feature)
			return null;
		var method = feature.GetMembers("NewArray").OfType<IMethodSymbol>().First();
		return new Call(null, Owner(feature, at), method.Name, [size], false, type, Signature(method));
	}

	private static bool IsSystemText(INamedTypeSymbol type) =>
		type.ContainingNamespace is { Name: "Text", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	/// <summary>Whether a type is a struct of .NET that a struct of a feature replaces, as <c>System.TimeSpan</c>.</summary>
	private static bool IsReplacedStruct(ITypeSymbol? type) => ReplacingStructFeature(type) is not null;

	/// <summary>The struct of the feature that replaces a struct of .NET, or null for another type or when the run has no such feature.</summary>
	private INamedTypeSymbol? StructFeature(ITypeSymbol? type) =>
		ReplacingStructFeature(type) is { } name && _featureUnits.ContainsKey(name) ? Compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(name)}") : null;

	/// <summary>The type of a replaced struct, the feature's struct, or a refusal when the run has no such feature.</summary>
	private IrType MapReplacedStruct(ITypeSymbol type, SyntaxNode at)
	{
		if (StructFeature(type) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at));
		Report(at, "type", $"The type {Display(type)} has no lowering, because the run has no feature {ReplacingStructFeature(type)}.");
		return IrType.Int;
	}

	/// <summary>
	/// The member of the feature's struct that replaces a member of a replaced struct: the one of its name, its parameters and
	/// whether it is static, a public constructor of its parameters, a property for a field such as <c>Zero</c>, the static
	/// method named after an operator, as <c>Addition</c> of <c>op_Addition</c>, a built-in one of decimal too, and <c>ToUtf16String</c> of <c>ToString</c>,
	/// which a readonly struct of the subset does not declare. Null for one the struct does not declare, which is refused as
	/// a member of .NET.
	/// </summary>
	private static ISymbol? StructMember(ISymbol member, INamedTypeSymbol feature)
	{
		var name = member switch
		{
			IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator or MethodKind.BuiltinOperator } => member.Name["op_".Length..],
			IMethodSymbol { Name: "ToString", Parameters: [] } => "ToUtf16String",
			_ => member.Name,
		};
		var candidates = feature.GetMembers(name).Where(candidate => candidate.DeclaredAccessibility != Accessibility.Private && candidate.IsStatic == member.IsStatic);
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => feature.InstanceConstructors.FirstOrDefault(candidate =>
				candidate.DeclaredAccessibility == Accessibility.Public && SameParameters(candidate, constructor, feature)),
			IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator or MethodKind.BuiltinOperator } method => candidates.OfType<IMethodSymbol>().FirstOrDefault(candidate => SameParameters(candidate, method, feature)),
			IPropertySymbol { IsIndexer: false } or IFieldSymbol { IsConst: false } => candidates.OfType<IPropertySymbol>().FirstOrDefault(),
			_ => null,
		};
	}

	/// <summary>
	/// Whether a method of a feature takes the parameters of a member of .NET it replaces: of the same types and kinds, where
	/// the replaced type itself is the feature's, another replaced struct is its feature's struct, and a
	/// <c>ReadOnlyMemory&lt;byte&gt;</c> is an array of bytes, which is what converts to it.
	/// </summary>
	private static bool SameParameters(IMethodSymbol candidate, IMethodSymbol method, INamedTypeSymbol feature) =>
		candidate.Parameters.Length == method.Parameters.Length
		&& candidate.Parameters.Zip(method.Parameters).All(pair => pair.First.RefKind == pair.Second.RefKind
			&& (SymbolEqualityComparer.Default.Equals(pair.Second.Type, method.ContainingType) || SymbolEqualityComparer.Default.Equals(pair.Second.Type, method.ContainingType.OriginalDefinition)
				? SymbolEqualityComparer.Default.Equals(pair.First.Type, feature)
				: SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type) || IsFeatureOf(pair.First.Type, pair.Second.Type) || IsByteMemory(pair.Second.Type, pair.First.Type)));

	/// <summary>
	/// Whether a type is the class or the struct of the feature that replaces a type of .NET that is not generic, by its name
	/// in the namespace of the features, as CancellationToken.
	/// </summary>
	private static bool IsFeatureOf(ITypeSymbol candidate, ITypeSymbol replaced) =>
		replaced is INamedTypeSymbol { Arity: 0 } && (ReplacingFeature(replaced) ?? ReplacingStructFeature(replaced)) is { } name
		&& candidate is INamedTypeSymbol { ContainingType: null } named && named.Name == Feature.ClassName(name)
		&& named.ContainingNamespace is { Name: "Features", ContainingNamespace: { Name: "InauguralSwim", ContainingNamespace.IsGlobalNamespace: true } };

	/// <summary>Whether a parameter of .NET is a <c>ReadOnlyMemory&lt;byte&gt;</c> that the feature takes as an array of bytes.</summary>
	private static bool IsByteMemory(ITypeSymbol replaced, ITypeSymbol candidate) =>
		replaced is INamedTypeSymbol { Name: "ReadOnlyMemory", TypeArguments: [{ SpecialType: SpecialType.System_Byte }] } memory && IsSystemType(memory, "ReadOnlyMemory")
		&& candidate is IArrayTypeSymbol { Rank: 1, ElementType.SpecialType: SpecialType.System_Byte };

	/// <summary>
	/// The zero of a replaced struct, as <c>default</c>, a field without a value and an absent out value hold it: the
	/// feature's struct made by its constructor without parameters, which is the one the output gives a struct with
	/// constructors, as TimeSpan and Rune, or the implicit one of a struct that declares none, as the feature's HashCode.
	/// Its field holds zero, which is no ticks of a TimeSpan and U+0000 of a Rune.
	/// </summary>
	private New? StructZero(ITypeSymbol type, SyntaxNode at) =>
		StructFeature(type) is { } feature ? new New(Owner(feature, at), [], [], MapReplacedStruct(type, at)) : null;

	/// <summary>
	/// A binary or a unary operator of a replaced struct other than <c>==</c> and <c>!=</c>, as a call of the feature's
	/// static method named after it, or a refusal when it has none or an operand may be null.
	/// </summary>
	private Expr LowerStructOperator(IMethodSymbol op, ExpressionSyntax at, params ExpressionSyntax[] operands)
	{
		if (StructFeature(op.ContainingType) is not { } feature)
		{
			MapReplacedStruct(op.ContainingType, at);
			return Zero;
		}

		var name = op.ContainingType.Name;
		if (StructMember(op.OriginalDefinition, feature) is not IMethodSymbol method)
		{
			Report(at, "expression", $"The operator {op.Name} of {name} has no lowering.");
			return Zero;
		}

		if (operands.Any(operand => IsNullable(_model.GetTypeInfo(operand).Type)))
			Report(at, "nullable", $"An operator of a nullable {name} has no lowering. Read its Value first, or use ?? or GetValueOrDefault.");
		var arguments = operands.Select((operand, index) => Widen(LowerValue(operand), op.Parameters[index].Type, operand));
		return new Call(null, Owner(feature, at), method.Name, [.. arguments], false, Map(method.ReturnType, at), Signature(method));
	}

	/// <summary>
	/// The user-defined operator of a replaced struct that an expression calls, or an operator of decimal, which C# calls
	/// built in, or null for any other.
	/// </summary>
	private IMethodSymbol? StructOperator(ExpressionSyntax syntax) =>
		_model.GetSymbolInfo(syntax).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator or MethodKind.BuiltinOperator } op
		&& (op.MethodKind == MethodKind.UserDefinedOperator ? IsReplacedStruct(op.ContainingType) : IsDecimal(op.ContainingType))
			? op
			: null;

	/// <summary><c>t += d</c> or <c>t -= d</c> of a replaced struct, as <c>t = Addition(t, d)</c>, whose target is written twice.</summary>
	private Expr LowerStructCompound(AssignmentExpressionSyntax assignment, IMethodSymbol op, Expr target, Place? place)
	{
		if (!IsPure(assignment.Left))
			Report(assignment.Left, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
		var call = LowerStructOperator(op, assignment, assignment.Left, assignment.Right);
		return new Assign(target, call, target.Type, place);
	}

	/// <summary><c>new T[n]</c> of a replaced struct, whose elements hold the zero, as the feature's <c>NewArray</c> makes them.</summary>
	private Expr LowerNewReplacedStructs(ArrayCreationExpressionSyntax creation, ITypeSymbol element, ExpressionSyntax size)
	{
		if (StructFeature(element) is not { } feature)
		{
			MapReplacedStruct(element, creation);
			return Zero;
		}

		var method = feature.GetMembers("NewArray").OfType<IMethodSymbol>().First();
		return new Call(null, Owner(feature, creation), method.Name, [LowerValue(size)], false, TypeOf(creation) with { Nullable = false }, Signature(method));
	}

	/// <summary>
	/// <c>h.Add(value)</c> of a HashCode, as a call of the feature's <c>Add</c> with the int that <see cref="HashOf"/> hashes
	/// the value to, as <c>HashCode.Combine</c> hashes it. <c>h.Add(text, StringComparer.Ordinal)</c> of a string hashes it
	/// as <c>h.Add(text)</c> does, because .NET's ordinal hash of a string is its default hash. Another comparer is refused.
	/// </summary>
	private Expr LowerHashAdd(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (StructFeature(method.ContainingType) is not { } feature)
		{
			MapReplacedStruct(method.ContainingType, invocation);
			return Zero;
		}

		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Any(argument => argument.NameColon is not null) || arguments.Count != method.Parameters.Length)
		{
			Report(invocation, "call", "HashCode.Add takes its value, and a comparer of a string, in order and without names.");
			return Zero;
		}

		if (arguments.Count == 2 && !(_model.GetTypeInfo(arguments[0].Expression).Type?.SpecialType == SpecialType.System_String
			&& _model.GetSymbolInfo(arguments[1].Expression).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: var comparer } && IsSystemType(comparer, "StringComparer")))
		{
			Report(arguments[1], "call", "HashCode.Add takes a comparer only of a string, and that is StringComparer.Ordinal, whose hash is a string's own.");
			return Zero;
		}

		var add = feature.GetMembers("Add").OfType<IMethodSymbol>().First();
		var receiver = Receiving(invocation.Expression, Receiver(invocation.Expression), method);
		return new Call(receiver, Owner(feature, invocation), add.Name, [HashOf(arguments[0].Expression)], false, IrType.Void, Signature(add));
	}

	/// <summary>
	/// <c>AsMemory</c> of a string, with or without a start and a length, as the constructor of the feature char_memory of
	/// the string and those arguments.
	/// </summary>
	private Expr LowerAsMemory(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (StructFeature(method.ReturnType) is not { } feature)
		{
			MapReplacedStruct(method.ReturnType, invocation);
			return Zero;
		}

		var arguments = invocation.ArgumentList.Arguments;
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax { Expression: var ranged } && arguments is [{ NameColon: null, Expression: var range }]
			&& IsSystemRange(method.Parameters[0].Type))
			return RangeOfString(ranged, range, "MemoryOf", invocation);
		if (method.ReducedFrom is null || invocation.Expression is not MemberAccessExpressionSyntax { Expression: var text } || arguments.Any(argument => argument.NameColon is not null)
			|| !method.Parameters.All(parameter => parameter.Type.SpecialType == SpecialType.System_Int32))
		{
			Report(invocation, "call", "AsMemory is called on its string, with an int start and length, or a Range, in order and without names. An Index has no lowering.");
			return Zero;
		}

		var constructor = feature.InstanceConstructors.First(made => made.Parameters.Length == arguments.Count + 1);
		return new New(Owner(feature, invocation), Signature(constructor), [LowerValue(text), .. arguments.Select(argument => LowerValue(argument.Expression))], MapReplacedStruct(method.ReturnType, invocation));
	}

	/// <summary>
	/// <c>foreach</c> over a replaced struct that is an enumerator, as <c>JsonElement.ObjectEnumerator</c>, as the loop C#
	/// compiles over the GetEnumerator, MoveNext and Current of the feature's struct. .NET's Dispose of such an enumerator
	/// changes nothing that is read after the loop, so the feature declares none and the loop calls none.
	/// </summary>
	private void LowerReplacedEnumeratorForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol type, List<Stmt> into)
	{
		if (StructFeature(type) is null)
		{
			MapReplacedStruct(type, loop.Expression);
			return;
		}

		if (_model.GetForEachStatementInfo(loop) is not { GetEnumeratorMethod: { } replacedGet, MoveNextMethod: { } replacedNext, CurrentProperty: { } replacedCurrent }
			|| FeatureMember(replacedGet) is not IMethodSymbol getEnumerator || FeatureMember(replacedNext) is not IMethodSymbol moveNext
			|| FeatureMember(replacedCurrent) is not IPropertySymbol current)
		{
			Report(loop, "statement", $"foreach over {Display(type)} has no lowering, because its feature declares no GetEnumerator, MoveNext and Current of its own.");
			return;
		}

		LowerEnumeratorLoop(loop, item, getEnumerator, moveNext, current, into);
	}

	/// <summary>The element of an array creation that makes a one-dimensional array of a replaced struct with a count and no elements, or null.</summary>
	private ITypeSymbol? NewReplacedStructs(ArrayCreationExpressionSyntax creation) =>
		creation is { Initializer: null, Type.RankSpecifiers: [{ Sizes: [not OmittedArraySizeExpressionSyntax] }] }
		&& _model.GetTypeInfo(creation).Type is IArrayTypeSymbol { ElementType: var element } && IsReplacedStruct(element)
			? element
			: null;

	// Index and Range

	private static bool IsSystemRange(ITypeSymbol? type) => type is INamedTypeSymbol named && IsSystemType(named, "Range");

	/// <summary>
	/// <c>a..b</c> as a value, which is not the index of an element access: the feature's Range of the Index of each
	/// operand. An operand left out is the start or the end, <c>^x</c> is the index <c>x</c> from the end, an int is the
	/// index from the start, and an Index is itself.
	/// </summary>
	private Expr LowerRangeValue(RangeExpressionSyntax range)
	{
		var type = _model.GetTypeInfo(range).Type;
		if (StructFeature(type) is not { } feature || StructFeature(Compilation.GetTypeByMetadataName("System.Index")) is not { } index)
		{
			MapReplacedStruct(type!, range);
			return Zero;
		}

		var constructor = feature.InstanceConstructors.First(made => made.Parameters.Length == 2);
		return new New(Owner(feature, range), Signature(constructor), [IndexValue(range.LeftOperand, false, index, range), IndexValue(range.RightOperand, true, index, range)], MapReplacedStruct(type!, range));
	}

	/// <summary><c>^x</c> as a value, which is not the index of an element access: the feature's Index of x from the end.</summary>
	private Expr LowerFromEnd(PrefixUnaryExpressionSyntax fromEnd)
	{
		var type = _model.GetTypeInfo(fromEnd).Type;
		if (StructFeature(type) is not { } index)
		{
			MapReplacedStruct(type!, fromEnd);
			return Zero;
		}

		return NewIndex(LowerValue(fromEnd.Operand), true, index, fromEnd);
	}

	/// <summary>An operand of a range as the feature's Index, as <see cref="LowerRangeValue"/> gives it.</summary>
	private Expr IndexValue(ExpressionSyntax? operand, bool isEnd, INamedTypeSymbol index, SyntaxNode at) => (operand is null ? null : Unwrap(operand)) switch
	{
		null => NewIndex(new Literal(0, IrType.Int), isEnd, index, at),
		PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd => NewIndex(LowerValue(fromEnd.Operand), true, index, at),
		var value when _model.GetTypeInfo(value).Type?.SpecialType == SpecialType.System_Int32 => NewIndex(LowerValue(value), false, index, at),
		var value => LowerValue(value),
	};

	private New NewIndex(Expr value, bool fromEnd, INamedTypeSymbol index, SyntaxNode at)
	{
		var constructor = index.InstanceConstructors.First(made => made.Parameters.Length == 2);
		return new New(Owner(index, at), Signature(constructor), [value, new Literal(fromEnd, IrType.Bool)], new IrType(Kind.Object, Reference: Owner(index, at)));
	}

	/// <summary>
	/// An int that C# converts to an Index where it is not an operand of a range or an index of an element access, as the
	/// feature's Index of it from the start, or the value as it is. An index of an element access, and a branch of a
	/// conditional that is one, is a position, as <see cref="FromStart"/> gives it.
	/// </summary>
	private Expr ConvertToIndex(Expr value, TypeInfo info, ExpressionSyntax syntax)
	{
		if (info.Type?.SpecialType != SpecialType.System_Int32 || info.ConvertedType is not INamedTypeSymbol converted || !IsSystemType(converted, "Index"))
			return value;
		SyntaxNode node = syntax;
		while (node.Parent is ParenthesizedExpressionSyntax || (node.Parent is ConditionalExpressionSyntax conditional && node != conditional.Condition))
			node = node.Parent;
		if (node.Parent is RangeExpressionSyntax or ArgumentSyntax { Parent: BracketedArgumentListSyntax } || StructFeature(converted) is not { } index)
			return value;
		return NewIndex(value, false, index, syntax);
	}

	/// <summary>The position in a collection of <paramref name="length"/> of an Index that is a value, as its <c>GetOffset</c> gives it.</summary>
	private Expr OffsetOfIndex(ExpressionSyntax index, Expr length)
	{
		var type = _model.GetTypeInfo(index).Type!;
		if (StructFeature(type) is not { } feature)
		{
			MapReplacedStruct(type, index);
			return Zero;
		}

		var offset = feature.GetMembers("GetOffset").OfType<IMethodSymbol>().First();
		return new Call(LowerValue(index), Owner(feature, index), offset.Name, [length], false, IrType.Int, Signature(offset));
	}

	/// <summary>
	/// <c>text[range]</c> or <c>text.AsMemory(range)</c> of a Range that is a value, as the feature's <c>SliceOf</c> or
	/// <c>MemoryOf</c> of the string. The output evaluates the range first, so the string and the range do not both have a
	/// side effect.
	/// </summary>
	private Expr RangeOfString(ExpressionSyntax text, ExpressionSyntax range, string member, SyntaxNode at)
	{
		var type = _model.GetTypeInfo(range).Type;
		if (StructFeature(type) is not { } feature)
		{
			MapReplacedStruct(type!, at);
			return Zero;
		}

		if (!IsPure(text) && !IsPure(range))
			Report(at, "expression", "The output reads the range before the string, so the string and the range do not both have a side effect.");
		var method = feature.GetMembers(member).OfType<IMethodSymbol>().First();
		return new Call(LowerValue(range), Owner(feature, at), method.Name, [LowerValue(text)], false, Map(method.ReturnType, at), Signature(method));
	}
}
