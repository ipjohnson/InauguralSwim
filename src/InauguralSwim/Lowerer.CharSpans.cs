using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string CharSpanFeature = "char_span";
	private const string SearchValuesFeatureName = "search_values";

	private static bool IsCharSpan(ITypeSymbol type) =>
		IsSpan(type) && ((INamedTypeSymbol)type).TypeArguments[0].SpecialType == SpecialType.System_Char;

	// The members of char_span that write their span, whose method takes a Span<char> where the others take a ReadOnlySpan<char>.
	private static readonly HashSet<string> CharSpanWrites = ["Reverse", "TryWrite"];

	private static bool IsRangeSpan(ITypeSymbol type) => IsSpan(type) && IsSystemRange(((INamedTypeSymbol)type).TypeArguments[0]);

	/// <summary>
	/// The name of the method of the feature char_span that replaces a member of <c>MemoryExtensions</c> of a span of chars
	/// that gives a bool or an int, or that reverses or writes the span, before a comparison that ignores case adds
	/// <c>IgnoreCase</c>. <c>Equals</c> is <c>SequenceEqual</c>. Null for another member, and for <c>IndexOf</c> of one
	/// char, which the feature span_index_of replaces.
	/// </summary>
	private static string? CharSpanMember(IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		if (plain.Parameters is not [var first, ..] || !IsCharSpan(first.Type))
			return null;
		return plain.Name switch
		{
			"IndexOf" when plain.Parameters is [_, { Type.SpecialType: SpecialType.System_Char }] => null,
			"LastIndexOfAnyExcept" when plain.Parameters is [_, { Type: var values }] && IsSearchValues(values) => plain.Name,
			"Equals" => "SequenceEqual",
			"Split" or "SplitAny" when plain.Parameters is [_, { Type: var destination }, ..] && IsRangeSpan(destination) => plain.Name,
			"StartsWith" or "EndsWith" or "SequenceEqual" or "IndexOf" or "LastIndexOf" or "IndexOfAny" or "IndexOfAnyExcept" or "LastIndexOfAny" or "Contains"
				or "ContainsAny" or "ContainsAnyExcept" or "Count" or "IndexOfAnyInRange" or "IndexOfAnyExceptInRange" or "LastIndexOfAnyInRange"
				or "LastIndexOfAnyExceptInRange" or "ContainsAnyInRange" or "ContainsAnyExceptInRange" or "IsWhiteSpace" or "Reverse" or "TryWrite" or "Overlaps" => plain.Name,
			_ => null,
		};
	}

	/// <summary>
	/// A call of the method <paramref name="member"/> of the feature char_span for a member of <c>MemoryExtensions</c> of a
	/// span of chars. Each span is its array, offset and length, and a char is itself. A <c>StringComparison</c> is
	/// <c>Ordinal</c>, or <c>OrdinalIgnoreCase</c>, which calls the method whose name ends with <c>IgnoreCase</c>. The
	/// interpolated string of <c>TryWrite</c> is its text, its <c>IFormatProvider</c> is
	/// <c>CultureInfo.InvariantCulture</c>, and an out value is passed as a method of the sources takes it.
	/// <paramref name="first"/> is the span of the first parameter when the caller lowered it, and
	/// <paramref name="irType"/> the packed value of a method that returns a span.
	/// </summary>
	private Expr CharSpanCall(InvocationExpressionSyntax invocation, IMethodSymbol method, string member, Triple? first, IrType? irType)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var replaced = $"MemoryExtensions.{method.Name}";
		if (invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{replaced} takes its values in order, without names.");
			return Zero;
		}

		var given = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			given.Insert(0, access.Expression);
		if (plain.Parameters is [{ Type: var spanned }, { Type: var values }] && IsCharSpan(spanned) && IsSearchValues(values) && given.Count == 2)
			return SearchValuesCall(invocation, plain, first ?? SpanOf(given[0]), given[1]);
		if (plain.Name == "Overlaps")
			return CharSpanOverlaps(invocation, plain, given);
		var charSpan = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char));
		var name = member;
		var parameters = new List<ITypeSymbol>();
		var arguments = new List<Expr>();
		foreach (var parameter in plain.Parameters)
		{
			var value = parameter.Ordinal < given.Count ? given[parameter.Ordinal] : null;
			if (parameter.Type is { Name: "StringComparison", ContainingNamespace.Name: "System" })
			{
				var constant = value is not null && _model.GetConstantValue(value) is { HasValue: true } known ? known.Value : null;
				if (constant is (int)StringComparison.OrdinalIgnoreCase)
				{
					name += "IgnoreCase";
				}
				else if (constant is not (int)StringComparison.Ordinal)
				{
					Report((SyntaxNode?)value ?? invocation, "culture", $"{replaced} compares with StringComparison.Ordinal or OrdinalIgnoreCase. Another comparison has no lowering.");
					return Zero;
				}
			}
			else if (FixedOf(parameter) == Fixed.Provider)
			{
				CheckFixed(plain, parameter, value, invocation);
			}
			else if (parameter.Type is { Name: "StringSplitOptions", ContainingNamespace.Name: "System" })
			{
				const int Known = (int)(StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
				var constant = value is null ? 0 : _model.GetConstantValue(value) is { HasValue: true, Value: int known } ? known : -1;
				if (constant < 0 || (constant & ~Known) != 0)
				{
					Report((SyntaxNode?)value ?? invocation, "call", $"{replaced} takes a constant StringSplitOptions of None, RemoveEmptyEntries, TrimEntries or both.");
					return Zero;
				}

				var flag = Compilation.GetSpecialType(SpecialType.System_Boolean);
				arguments.AddRange([new Literal((constant & (int)StringSplitOptions.RemoveEmptyEntries) != 0, IrType.Bool), new Literal((constant & (int)StringSplitOptions.TrimEntries) != 0, IrType.Bool)]);
				parameters.AddRange([flag, flag]);
			}
			else if (value is not null && IsRangeSpan(parameter.Type))
			{
				var ranges = SpanOf(value);
				arguments.AddRange([ranges.Array, ranges.Offset, ranges.Count]);
				parameters.Add(parameter.Type);
			}
			else if (value is null)
			{
				Report(invocation, "call", $"The call gives no argument for {parameter.Name}, which has no default.");
				return Zero;
			}
			else if (IsCharSpan(parameter.Type))
			{
				var span = parameter.Ordinal == 0 && first is { } lowered ? lowered : SpanOf(value);
				arguments.AddRange([span.Array, span.Offset, span.Count]);
				parameters.Add(CharSpanWrites.Contains(plain.Name) ? parameter.Type : charSpan);
			}
			else if (parameter.RefKind == RefKind.Ref && Unwrap(value) is InterpolatedStringExpressionSyntax interpolation)
			{
				arguments.Add(LowerInterpolation(interpolation));
				parameters.Add(Compilation.GetSpecialType(SpecialType.System_String));
			}
			else if (parameter is { RefKind: RefKind.Out, Type.SpecialType: SpecialType.System_Int32 })
			{
				arguments.Add(OutArgument(value, parameter));
				parameters.Add(parameter.Type);
			}
			else if (parameter.Type.SpecialType == SpecialType.System_Char)
			{
				arguments.Add(LowerValue(value));
				parameters.Add(parameter.Type);
			}
			else
			{
				Report(value, "call", $"{replaced} of a {Display(parameter.Type)} has no lowering. It takes spans of chars, chars, a StringComparison, and the interpolated string of TryWrite.");
				return Zero;
			}
		}

		var returned = IsSpan(plain.ReturnType) ? charSpan : plain.ReturnType;
		return FeatureMethod(CharSpanFeature, replaced, name, returned, parameters, arguments, invocation, irType);
	}

	/// <summary>
	/// <c>Overlaps</c> of two spans of chars, which calls the method of char_span of their arrays, offsets and lengths, and
	/// its out value. A string as a span is a copy that the output makes where the span is, which overlaps no other span,
	/// so a span that is a string, or <c>AsSpan</c> or a slice of one, is refused.
	/// </summary>
	private Expr CharSpanOverlaps(InvocationExpressionSyntax invocation, IMethodSymbol plain, List<ExpressionSyntax> given)
	{
		if (given.Count != plain.Parameters.Length)
		{
			Report(invocation, "call", "MemoryExtensions.Overlaps takes its two spans, and its out value when it has one.");
			return Zero;
		}

		if (given.Take(2).FirstOrDefault(IsStringCopy) is { } copied)
		{
			Report(copied, "span", "Overlaps of a string has no lowering. A string as a span is a copy in the output, which overlaps no other span, where .NET's spans of one string overlap.");
			return Zero;
		}

		var arrayType = Compilation.CreateArrayTypeSymbol(Compilation.GetSpecialType(SpecialType.System_Char));
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var span = SpanOf(given[0]);
		var other = SpanOf(given[1]);
		List<Expr> arguments = [span.Array, span.Offset, span.Count, other.Array, other.Offset, other.Count];
		List<ITypeSymbol> parameters = [arrayType, intType, intType, arrayType, intType, intType];
		if (plain.Parameters is [_, _, var offset])
		{
			arguments.Add(OutArgument(given[2], offset));
			parameters.Add(intType);
		}

		return FeatureMethod(CharSpanFeature, "MemoryExtensions.Overlaps", "Overlaps", plain.ReturnType, parameters, arguments, invocation);
	}

	/// <summary>Whether a span is a string, <c>AsSpan</c> of one, or a slice of one, which the output copies.</summary>
	private bool IsStringCopy(ExpressionSyntax syntax)
	{
		syntax = Unwrap(syntax);
		if (_model.GetTypeInfo(syntax).Type?.SpecialType == SpecialType.System_String)
			return true;
		return syntax switch
		{
			ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: RangeExpressionSyntax }] } slice => IsStringCopy(slice.Expression),
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "AsSpan" or "Slice" } access } => IsStringCopy(access.Expression),
			_ => false,
		};
	}

	/// <summary>
	/// A string as a span: a copy of its UTF-16 units, and the empty span of a string that may be null, as in .NET. The
	/// copy is read into a local before the statement, unless the string is a name or a field, whose copy is made where
	/// the span is.
	/// </summary>
	private Triple StringSpan(ExpressionSyntax syntax)
	{
		var arrayType = IrType.ArrayOf(Kind.Char);
		var text = LowerValue(syntax);
		if (_model.GetTypeInfo(syntax).Nullability.FlowState == NullableFlowState.MaybeNull)
			text = new Coalesce(text, new Literal("", IrType.String), IrType.String, PlaceOf(syntax));
		if (IsPure(syntax))
			return new Triple(new Intrinsic(IntrinsicKind.Chars, [text], arrayType), Zero, new Length(text));
		if (_before is null || !Hoists(syntax))
		{
			Report(syntax, "span", "This string has a side effect, so its copy is read into a local before the statement, and here that would change what runs first. A string that is a name, a field or a constant becomes a span anywhere.");
			return Empty(arrayType);
		}

		var array = new Name(Fresh("a"), arrayType);
		_before.Add(new Declare(array.Identifier, arrayType, new Intrinsic(IntrinsicKind.Chars, [text], arrayType)));
		return Hold(syntax, new Triple(array, Zero, new Length(array)));
	}

	/// <summary>
	/// <c>Trim</c>, <c>TrimStart</c> or <c>TrimEnd</c> of a span of chars, which returns a slice of it: the method of
	/// char_span returns the packed slice, which is read into locals before the statement, and the slice views the
	/// trimmed span's array. An array that the span copies is read into a local first, so it is made once.
	/// </summary>
	private Triple TrimmedSpan(InvocationExpressionSyntax invocation, IMethodSymbol method, IrType arrayType)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		if (plain.Parameters is not [var trimmed, ..] || !IsCharSpan(trimmed.Type))
		{
			Report(invocation, "span", $"{method.Name} of a span trims a span of chars.");
			return Empty(arrayType);
		}

		if (_before is null || !Hoists(invocation))
		{
			Report(invocation, "span-return", "A call that returns a span is read into locals before its statement, and here that would change what runs first.");
			return Empty(arrayType);
		}

		var receiver = method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access
			? access.Expression
			: invocation.ArgumentList.Arguments[0].Expression;
		var first = SpanOf(receiver);
		if (first.Array is not (Name or FieldRef))
		{
			var array = new Name(Fresh("a"), arrayType);
			_before.Add(new Declare(array.Identifier, arrayType, first.Array));
			first = first with { Array = array };
		}

		var call = CharSpanCall(invocation, method, method.Name, first, IrType.Packed);
		var packed = new Name(Fresh("p"), IrType.Packed);
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		_before.Add(new Declare(packed.Identifier, IrType.Packed, call));
		_before.Add(new Declare(offset.Identifier, IrType.Int, new Intrinsic(IntrinsicKind.PackedOffset, [packed], IrType.Int)));
		_before.Add(new Declare(count.Identifier, IrType.Int, new Intrinsic(IntrinsicKind.PackedLength, [packed], IrType.Int)));
		return Hold(invocation, new Triple(first.Array, offset, count));
	}

	/// <summary>
	/// The start and the end of the part that each loop over <c>Split</c> or <c>SplitAny</c> of a span of chars gives as its
	/// <c>Range</c>, by the loop's local.
	/// </summary>
	private readonly Dictionary<ILocalSymbol, (Name Start, Name End)> _splitRanges = new(SymbolEqualityComparer.Default);

	private static bool IsSplitEnumerator(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "SpanSplitEnumerator", ContainingType: var owner } && IsSystemType(owner, "MemoryExtensions");

	/// <summary>
	/// <c>foreach</c> over <c>Split</c> of a span of chars by a char, or <c>SplitAny</c> by a span of chars, as a <c>for</c>
	/// over the parts. The span and the separators are read into locals before the loop, as C# reads them once. The start
	/// and the end of each part are ints, the end found by <c>SplitEnd</c> or <c>SplitAnyEnd</c> of the feature char_span,
	/// and the next part starts after the separator. The loop's <c>Range</c> is those two ints, so it is read only where
	/// <see cref="SplitRangePart"/> and <see cref="SpanOf"/> take it. False for a loop over another value.
	/// </summary>
	private bool LowerSplitForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into)
	{
		if (Unwrap(loop.Expression) is not InvocationExpressionSyntax invocation || _model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method || !IsSplitEnumerator(method.ReturnType))
			return false;
		var plain = method.GetConstructedReducedFrom() ?? method;
		var given = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			given.Insert(0, access.Expression);
		if (plain.Parameters is not [{ Type: var spanned }, { Type: var separator }] || !IsCharSpan(spanned) || given.Count < 2
			|| !((plain.Name == "Split" && separator.SpecialType == SpecialType.System_Char) || (plain.Name == "SplitAny" && IsCharSpan(separator))))
		{
			Report(invocation, "statement", "foreach runs over Split of a span of chars by a char, or SplitAny of it by chars. Split by a span of chars and SplitAny by a SearchValues have no lowering.");
			return true;
		}

		var charSpan = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char));
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var source = Held(SpanOf(given[0]), into);
		List<Expr> separators;
		if (plain.Name == "Split")
		{
			var held = new Name(Fresh("c"), IrType.Char);
			into.Add(new Declare(held.Identifier, IrType.Char, LowerValue(given[1])));
			separators = [held];
		}
		else
		{
			var chars = given.Count == 2 && _model.GetTypeInfo(given[1]).Type?.SpecialType != SpecialType.System_Char
				? SpanOf(given[1])
				: new Triple(new ArrayLiteral([.. given.Skip(1).Select(LowerValue)], IrType.ArrayOf(Kind.Char)), Zero, new Literal(given.Count - 1, IrType.Int));
			var spanOfSeparators = Held(chars, into);
			separators = [spanOfSeparators.Array, spanOfSeparators.Offset, spanOfSeparators.Count];
		}

		var start = new Name(Fresh("s"), IrType.Int);
		var end = new Name(Fresh("e"), IrType.Int);
		var name = plain.Name + "End";
		Expr End() => FeatureMethod(
			CharSpanFeature, $"MemoryExtensions.{plain.Name}", name, intType, [charSpan, intType, plain.Name == "Split" ? separator : charSpan],
			[source.Array, source.Offset, source.Count, start, .. separators], invocation);
		into.Add(new Declare(start.Identifier, IrType.Int, Zero));
		into.Add(new Declare(end.Identifier, IrType.Int, End()));
		_splitRanges[item] = (start, end);
		var body = new List<Stmt>();
		LowerStatement(loop.Statement, body);
		into.Add(new ForLoop(
			[], [], new Binary(BinaryOp.LessOrEqual, start, source.Count, false, IrType.Bool),
			[new Assign(start, Add(end, new Literal(1, IrType.Int)), IrType.Int), new Assign(end, End(), IrType.Int)], new Block(body)));
		return true;
	}

	/// <summary>A span whose array, offset and length are read into locals.</summary>
	private Triple Held(Triple span, List<Stmt> into)
	{
		var array = new Name(Fresh("a"), span.Array.Type with { Nullable = false });
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		into.Add(new Declare(array.Identifier, array.Type, span.Array));
		into.Add(new Declare(offset.Identifier, IrType.Int, span.Offset));
		into.Add(new Declare(count.Identifier, IrType.Int, span.Count));
		return new Triple(array, offset, count);
	}

	/// <summary>The start and the end of the part of a loop over Split that a name reads, or null for another expression.</summary>
	private (Name Start, Name End)? SplitRange(ExpressionSyntax syntax) =>
		Unwrap(syntax) is IdentifierNameSyntax name && _model.GetSymbolInfo(name).Symbol is ILocalSymbol local && _splitRanges.TryGetValue(local, out var part) ? part : null;

	/// <summary>
	/// <c>range.Start.GetOffset(n)</c>, <c>range.End.GetOffset(n)</c>, <c>range.Start.Value</c> or <c>range.End.Value</c>
	/// of the Range of a loop over Split, which are the start and the end of its part, counted from the span's start. Null
	/// for another expression.
	/// </summary>
	private Expr? SplitRangePart(ExpressionSyntax syntax)
	{
		var (index, offset) = syntax switch
		{
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "GetOffset", Expression: MemberAccessExpressionSyntax inner }, ArgumentList.Arguments: [{ Expression: var length }] }
				=> (inner, length),
			MemberAccessExpressionSyntax { Name.Identifier.Text: "Value", Expression: MemberAccessExpressionSyntax inner } => (inner, null),
			_ => ((MemberAccessExpressionSyntax?)null, (ExpressionSyntax?)null),
		};
		if (index is not { Name.Identifier.Text: "Start" or "End" } || SplitRange(index.Expression) is not { } part)
			return null;
		if (offset is not null && !IsPure(offset))
			Report(offset, "expression", "The length that GetOffset of a part of Split takes has no side effect, because the part's index counts from the start and the output does not read it.");
		return index.Name.Identifier.Text == "Start" ? part.Start : part.End;
	}

	/// <summary>
	/// <c>foreach</c> over <c>EnumerateRunes</c> of a string, as a <c>while</c> over its indexes. <c>EnumeratedAt</c> of the
	/// feature rune gives each rune, a surrogate that is not in a pair as <c>Rune.ReplacementChar</c>, and the index moves
	/// past the rune's UTF-16 length before the body, so a <c>continue</c> moves on. False for a loop over another value.
	/// </summary>
	private bool LowerRuneForEach(ForEachStatementSyntax loop, ILocalSymbol item, List<Stmt> into)
	{
		if (Unwrap(loop.Expression) is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access, ArgumentList.Arguments.Count: 0 } invocation
			|| _model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol { Name: "EnumerateRunes", ContainingType.SpecialType: SpecialType.System_String })
			return false;
		var runeType = Map(item.Type, loop);
		if (StructFeature(item.Type) is not { } feature)
			return true;
		var text = new Name(Fresh("t"), IrType.String);
		var index = new Name(Fresh("i"), IrType.Int);
		into.Add(new Declare(text.Identifier, IrType.String, LowerValue(access.Expression)));
		into.Add(new Declare(index.Identifier, IrType.Int, Zero));
		var at = feature.GetMembers("EnumeratedAt").OfType<IMethodSymbol>().First();
		var length = feature.GetMembers("Utf16SequenceLength").OfType<IPropertySymbol>().First();
		var rune = new Name(Rename(item.Name), runeType);
		var body = new List<Stmt>
		{
			new Declare(rune.Identifier, runeType, new Call(null, Owner(feature, loop), at.Name, [text, index], false, runeType, Signature(at))),
			new Evaluate(new Assign(index, Add(index, Member(rune, length, loop)), IrType.Int)),
		};
		LowerStatement(loop.Statement, body);
		into.Add(new WhileLoop(new Binary(BinaryOp.Less, index, new Length(text), false, IrType.Bool), new Block(body)));
		return true;
	}

	/// <summary>Whether a type is <c>System.Buffers.SearchValues&lt;T&gt;</c>.</summary>
	private static bool IsSearchValues(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "SearchValues", Arity: 1, ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>The class of the feature <c>search_values</c>, or null when the run has no such feature.</summary>
	private INamedTypeSymbol? SearchValuesFeature() =>
		_featureUnits.ContainsKey(SearchValuesFeatureName) ? Compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(SearchValuesFeatureName)}") : null;

	/// <summary>The type of a <c>SearchValues&lt;char&gt;</c>, the feature's class, or a refusal for another element or a run without the feature.</summary>
	private IrType MapSearchValues(INamedTypeSymbol type, bool nullable, SyntaxNode at)
	{
		if (type.TypeArguments[0].SpecialType != SpecialType.System_Char)
		{
			Report(at, "type", $"The type {Display(type)} has no lowering. The subset's SearchValues holds chars.");
			return IrType.Int;
		}

		if (SearchValuesFeature() is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", $"The type {Display(type)} has no lowering, because the run has no feature {SearchValuesFeatureName}.");
		return IrType.Int;
	}

	/// <summary>
	/// <c>SearchValues.Create</c> of a span of chars, as a new object of the feature's class, which copies the chars. A
	/// string with a side effect, as a call's, is passed whole to the feature's <c>OfText</c>, so it is evaluated once
	/// where C# evaluates it.
	/// </summary>
	private Expr LowerSearchValuesCreate(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Parameters is not [{ Type: var values }] || !IsCharSpan(values) || invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var argument }])
		{
			Report(invocation, "call", "SearchValues.Create takes one span of chars, which may be a string.");
			return Zero;
		}

		var type = Map(method.ReturnType, invocation);
		if (SearchValuesFeature() is not { } feature)
			return Zero;
		if (IsText(argument) && !IsPure(argument))
		{
			var ofText = feature.GetMembers("OfText").OfType<IMethodSymbol>().First();
			return new Call(null, Owner(feature, invocation), ofText.Name, [LowerValue(argument)], false, type with { Nullable = false }, Signature(ofText));
		}

		var constructor = feature.InstanceConstructors.First(made => made.Parameters.Length == 1);
		var span = SpanOf(argument);
		return new New(Owner(feature, invocation), Signature(constructor), [span.Array, span.Offset, span.Count], type with { Nullable = false });
	}

	/// <summary>
	/// A member of <c>MemoryExtensions</c> of a span of chars and a <c>SearchValues&lt;char&gt;</c>, as the static method of
	/// the feature <c>search_values</c> of its name, which takes the span and the feature's object.
	/// </summary>
	private Expr SearchValuesCall(InvocationExpressionSyntax invocation, IMethodSymbol plain, Triple span, ExpressionSyntax values)
	{
		_ = Map(plain.Parameters[1].Type, values);
		if (SearchValuesFeature() is not { } feature)
			return Zero;
		var method = feature.GetMembers(plain.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => candidate.IsStatic && candidate.Parameters.Length == 2);
		if (method is null)
		{
			Report(invocation, "call", $"MemoryExtensions.{plain.Name} of a SearchValues has no method in the feature {SearchValuesFeatureName}.");
			return Zero;
		}

		return new Call(null, Owner(feature, invocation), method.Name, [span.Array, span.Offset, span.Count, LowerValue(values)], false, Map(method.ReturnType, invocation), Signature(method));
	}
}
