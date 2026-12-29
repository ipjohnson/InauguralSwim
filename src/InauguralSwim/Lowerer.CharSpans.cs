using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string CharSpanFeature = "char_span";
	private const string SearchValuesFeatureName = "search_values";

	private static bool IsCharSpan(ITypeSymbol? type) =>
		IsSpan(type) && ((INamedTypeSymbol)type!).TypeArguments[0].SpecialType == SpecialType.System_Char;

	// The members of char_span that write their span, whose method takes a Span<char> where the others take a ReadOnlySpan<char>.
	private static readonly HashSet<string> CharSpanWrites = ["Reverse", "TryWrite"];

	private static bool IsRangeSpan(ITypeSymbol type) => IsSpan(type) && IsSystemRange(((INamedTypeSymbol)type).TypeArguments[0]);

	// The features whose methods have a body per kind of each of their spans of chars, an array or a string.
	private static readonly HashSet<string> TextBodiedFeatures =
	[
		CharSpanFeature, SearchValuesFeatureName, SpanIndexOfFeature, IntParseFeature, DecimalFeature, SpanTryCopyToFeature, ArrayBinarySearchFeature, StringTrimFeature,
		"ascii", "invariant_case", "utf8_encoding",
	];

	// The list that the next call of Arguments adds the span of each ReadOnlySpan<char> parameter to, of the kind it is, for
	// a call of a method that has text bodies, or null.
	private List<Triple>? _spanArguments;

	private static bool IsTextParameter(IParameterSymbol parameter) =>
		parameter is { RefKind: RefKind.None, IsParams: false, Type: INamedTypeSymbol { Name: "ReadOnlySpan" } } && IsCharSpan(parameter.Type);

	/// <summary>
	/// Whether a method has a body per kind of each of its <c>ReadOnlySpan&lt;char&gt;</c> parameters: a method of
	/// a feature of <see cref="TextBodiedFeatures"/> that returns no span, or a slice of one of its span parameters, as
	/// <c>Trim</c> does.
	/// </summary>
	private bool HasTextBodies(IMethodSymbol method) =>
		method is { MethodKind: MethodKind.Ordinary, IsGenericMethod: false, IsVirtual: false, IsOverride: false, IsAbstract: false } && IsSource(method.ContainingType)
		&& (!IsSpan(method.ReturnType) || (!Carries(method) && RootOf(method).Kind == RootKind.Parameter))
		&& UnitOf(method.ContainingType) is var unit && TextBodiedFeatures.Contains(unit) && _featureUnits.ContainsKey(unit) && method.Parameters.Any(IsTextParameter);

	/// <summary>
	/// The name of the body of a method that takes each of its spans of chars as a string or an array, in the order of the
	/// parameters: the method's own for arrays only, and else the name with <c>On</c> and <c>Text</c> or <c>Chars</c> for
	/// each span, as <c>StartsWithOnCharsText</c>.
	/// </summary>
	private static string TextBodyName(string name, IReadOnlyList<bool> texts) =>
		texts.Contains(true) ? name + "On" + string.Concat(texts.Select(text => text ? "Text" : "Chars")) : name;

	private static bool IsOverText(Triple span) => span.Array.Type.Kind == Kind.String;

	private static bool IsEither(Triple span) => span.Array.Type.Kind == Kind.TextOrChars;

	/// <summary>The char at an index from the start of a span over a string or of either kind. Null for a span over an array.</summary>
	private static Expr? CharOfSpan(Triple span, Expr index) => span.Array.Type.Kind switch
	{
		Kind.String => new CharAt(span.Array, Add(span.Offset, index)),
		Kind.TextOrChars => new Intrinsic(IntrinsicKind.CharOf, [span.Array, Add(span.Offset, index)], IrType.Char),
		_ => null,
	};

	/// <summary>
	/// A span of chars as an array of chars, for a place that holds one: the span itself over an array, and else a copy of
	/// the run that the span views, so only its own chars are copied.
	/// </summary>
	private static Triple CharsOf(Triple span)
	{
		var arrayType = IrType.ArrayOf(Kind.Char);
		return span.Array.Type.Kind switch
		{
			Kind.String => new(new Intrinsic(IntrinsicKind.Chars, [TextOf(span)], arrayType), Zero, span.Count),
			Kind.TextOrChars => span with { Array = new Intrinsic(IntrinsicKind.CharsOf, [span.Array], arrayType) },
			_ => span,
		};
	}

	/// <summary>
	/// The span field or span auto-property of a ref struct that a name reads, as the body being lowered holds it: over a string when the field
	/// holds only strings, or when the field holds either kind and the body is the one over a string of the field of this,
	/// which casts it; over an array when the field holds arrays, or either kind in the body over arrays; and of either kind
	/// otherwise. With <paramref name="held"/>, the field itself, which an assignment writes.
	/// </summary>
	private Triple FieldSpan(ExpressionSyntax syntax, ISymbol field, bool held = false)
	{
		syntax = Unwrap(syntax);
		var span = HeldSpan(FieldTarget(Receiver(syntax)), field, syntax);
		if (!held && IsEither(span) && IsOnThis(syntax) && _boundKinds.TryGetValue(field, out var bound) && bound != SpanKind.Either)
			return span with { Array = new Cast(span.Array, bound == SpanKind.Text ? IrType.String : IrType.ArrayOf(Kind.Char)) };
		return span;
	}

	/// <summary>The span field or span auto-property of its type whose slice a member of the sources returns, when it carries no array of its own. Null for another member.</summary>
	private ISymbol? FieldRoot(ISymbol? member) =>
		member is IMethodSymbol { MethodKind: MethodKind.Ordinary } or IPropertySymbol && IsSource(member) && IsSpan(member is IMethodSymbol method ? method.ReturnType : ((IPropertySymbol)member).Type)
		&& !Carries(member) && RootOf(member) is { Kind: RootKind.Field, Field: { } name }
			? HeldMember(member.ContainingType, name)
			: null;

	/// <summary>
	/// The field or the auto-property that the output writes by a name on an object of a type: the type's own, or the one it
	/// inherits. At most one has the name, because a member that hides another is refused.
	/// </summary>
	private static ISymbol? HeldMember(INamedTypeSymbol type, string name)
	{
		for (var holder = type; holder is not null; holder = holder.BaseType)
		{
			var held = holder.GetMembers(name).OfType<IFieldSymbol>().FirstOrDefault()
				?? (ISymbol?)holder.GetMembers().OfType<IPropertySymbol>().FirstOrDefault(auto => IsHeldMember(auto) && AutoName(auto) == name);
			if (held is not null)
				return held;
		}

		return null;
	}

	/// <summary>
	/// Spans that one place holds, as the branches of a conditional give them, with the type of its array: a string or an
	/// array where they agree, and else either kind. An empty span is of the kind of the others.
	/// </summary>
	private static (IrType Array, List<Triple> Spans) Joined(List<Triple> spans, IrType arrayType)
	{
		static bool IsNothing(Triple span) => span is { Count: Literal { Value: 0 }, Array: Intrinsic { Function: IntrinsicKind.EmptyArray } or ArrayLiteral { Elements.Count: 0 } };
		var kinds = spans.Where(span => !IsNothing(span)).Select(span => span.Array.Type.Kind).Distinct().ToList();
		if (kinds is [Kind.String])
			return (IrType.String, [.. spans.Select(span => IsNothing(span) ? EmptyText : span)]);
		return kinds.Any(kind => kind is Kind.String or Kind.TextOrChars) ? (IrType.TextOrChars, spans) : (arrayType, spans);
	}

	private static Triple EmptyText => new(new Literal("", IrType.String), Zero, Zero);

	/// <summary>A span for a place whose array is of a type: a string as <see cref="AsText"/> gives it, either kind, or an array.</summary>
	private Triple SpanFor(IrType arrayType, ExpressionSyntax syntax) => arrayType.Kind switch
	{
		Kind.String => AsText(syntax),
		Kind.TextOrChars => KindedSpanOf(syntax),
		_ => SpanOf(syntax),
	};

	/// <summary>A call of a method of <see cref="HasTextBodies"/>, made the call of the body of the kinds of its spans.</summary>
	private static Expr WithTextBody(Expr call, IEnumerable<Triple> spans) =>
		call is Call made ? made with { Method = TextBodyName(made.Method, [.. spans.Select(IsOverText)]) } : call;

	/// <summary>
	/// The bodies of a method of <see cref="HasTextBodies"/> that take one or more of its spans as a string: one for each
	/// set of them. A body that no call reaches is pruned by <see cref="PruneTextBodies"/>.
	/// </summary>
	private List<MethodDecl> TextBodies(MethodDeclarationSyntax declaration)
	{
		var bodies = new List<MethodDecl>();
		var method = (IMethodSymbol)_model.GetDeclaredSymbol(declaration)!;
		if (!HasTextBodies(method))
			return bodies;
		var spans = method.Parameters.Where(IsTextParameter).ToList();
		for (var kinds = 1; kinds < 1 << spans.Count; kinds++)
		{
			var texts = spans.Select((_, i) => (kinds & (1 << i)) != 0).ToList();
			bodies.Add(LowerBound(declaration, [.. spans], texts, () => LowerMethod(declaration)) with { Identifier = TextBodyName(method.Name, texts), IsTextBody = true });
		}

		return bodies;
	}

	/// <summary>
	/// The units with only the bodies of <see cref="MethodDecl.IsTextBody"/> that a call reaches, from a method that is not
	/// such a body or from a body that one reaches. With <paramref name="keepPublic"/>, as for a published runtime, which
	/// another run calls, a body that is not private is kept too.
	/// </summary>
	internal static List<LoweredUnit> PruneTextBodies(IReadOnlyList<LoweredUnit> units, bool keepPublic = false)
	{
		var reached = new Reached();
		var bodies = units.SelectMany(unit => unit.Classes.SelectMany(declaration => declaration.Methods.Where(method => method.IsTextBody)
			.Select(method => (Key: (unit.Unit, declaration.Identifier, method.Identifier), Method: method)))).ToList();
		foreach (var unit in units)
		{
			reached.Rewrite(unit with
			{
				Classes = [.. unit.Classes.Select(declaration => declaration with { Methods = [.. declaration.Methods.Where(method => !method.IsTextBody || (keepPublic && !method.IsPrivate))] })],
			});
		}

		if (keepPublic)
			reached.Calls.UnionWith(bodies.Where(body => !body.Method.IsPrivate).Select(body => body.Key));
		// Overloads share a name, so each body is read by its place in the list, and the calls of every overload are reached.
		var kept = new HashSet<(string, string, string)>();
		var read = new HashSet<int>();
		for (var grew = true; grew;)
		{
			grew = false;
			for (var i = 0; i < bodies.Count; i++)
			{
				if (!reached.Calls.Contains(bodies[i].Key) || !read.Add(i))
					continue;
				kept.Add(bodies[i].Key);
				reached.Rewrite(bodies[i].Method);
				grew = true;
			}
		}

		return [.. units.Select(unit => unit with
		{
			Classes = [.. unit.Classes.Select(declaration => declaration with
			{
				Methods = [.. declaration.Methods.Where(method => !method.IsTextBody || kept.Contains((unit.Unit, declaration.Identifier, method.Identifier)))],
			})],
		})];
	}

	/// <summary>The methods that the trees it rewrites call or name, by unit, type and name.</summary>
	private sealed class Reached : Rewriter
	{
		public HashSet<(string Unit, string Type, string Method)> Calls { get; } = [];

		public override Expr Rewrite(Call node)
		{
			Calls.Add((node.Owner.Unit, node.Owner.Name, node.Method));
			return base.Rewrite(node);
		}

		public override Expr Rewrite(MethodReference node)
		{
			Calls.Add((node.Owner.Unit, node.Owner.Name, node.Method));
			return base.Rewrite(node);
		}
	}

	/// <summary>
	/// A string as a span: the string, 0 and its length, and the empty string of a string that may be null, as in .NET. A
	/// string with a side effect is read into a local before the statement.
	/// </summary>
	private Triple TextOfString(ExpressionSyntax syntax)
	{
		if (_model.GetConstantValue(syntax) is { HasValue: true, Value: string constant })
			return new Triple(LowerValue(syntax), Zero, new Literal(constant.Length, IrType.Int));
		var pure = IsPure(syntax);
		if (!pure && (_before is null || !Hoists(syntax)))
		{
			Report(syntax, "span", "This string has a side effect, so it is read into a local before the statement, and here that would change what runs first. A string that is a name, a field or a constant becomes a span anywhere.");
			return EmptyText;
		}

		var text = LowerValue(syntax);
		if (FlowState(syntax) == NullableFlowState.MaybeNull)
			text = new Coalesce(text, new Literal("", IrType.String), IrType.String, PlaceOf(syntax));
		if (pure)
			return new Triple(text, Zero, new Length(text));
		var held = new Name(Fresh("t"), IrType.String);
		_before!.Add(new Declare(held.Identifier, IrType.String, text));
		return new Triple(held, Zero, new Length(held));
	}

	/// <summary>
	/// A span of chars for a parameter or a local that holds a string: the span over a string, the empty string for an
	/// empty span, and else the text of the span, for a value that <see cref="FindSpanKinds"/> takes for a string.
	/// </summary>
	private Triple AsText(ExpressionSyntax syntax)
	{
		var span = KindedSpanOf(syntax);
		return IsOverText(span) ? span : span.Count is Literal { Value: 0 } ? EmptyText : new Triple(TextOf(span), Zero, span.Count);
	}

	/// <summary>
	/// The string of a span's chars: a substring of a span over a string, the string itself where the span is all of it,
	/// and a new string of another's.
	/// </summary>
	private static Expr TextOf(Triple span)
	{
		if (IsOverText(span) && span.Offset is Literal { Value: 0 } && (span.Count is Length { Operand: var whole } && whole == span.Array
			|| (span is { Array: Literal { Value: string constant }, Count: Literal { Value: int length } } && length == constant.Length)))
			return span.Array;
		var made = span.Array.Type.Kind switch
		{
			Kind.String => IntrinsicKind.Substring,
			Kind.TextOrChars => IntrinsicKind.TextOfEither,
			_ => IntrinsicKind.StringOf,
		};
		return new Intrinsic(made, [span.Array, span.Offset, span.Count], IrType.String);
	}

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
			return SearchValuesCall(invocation, plain, first ?? KindedSpanOf(given[0]), given[1]);
		if (plain.Name == "Overlaps")
			return CharSpanOverlaps(invocation, plain, given);
		var charSpan = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char));
		var name = member;
		var parameters = new List<ITypeSymbol>();
		var arguments = new List<Expr>();
		var spans = new List<Triple>();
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
				var writes = CharSpanWrites.Contains(plain.Name);
				var span = parameter.Ordinal == 0 && first is { } lowered ? lowered : KindedSpanOf(value);
				arguments.AddRange([span.Array, span.Offset, span.Count]);
				parameters.Add(writes ? parameter.Type : charSpan);
				spans.Add(span);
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
		return Dispatched(spans, arguments, (given, kinded) => WithTextBody(FeatureMethod(CharSpanFeature, replaced, name, returned, parameters, given, invocation, irType), kinded));
	}

	/// <summary>
	/// A call of the bodies of a feature for the kinds of its spans, made by <paramref name="make"/> from its arguments and
	/// its spans. A span of either kind is tested once, <c>typeof</c>, <c>is</c> or <c>instanceof</c>, and each branch calls
	/// the body of its kind with the array cast to it. An array that is a field or the box of an out or ref span is read in
	/// place, because a call before it in the statement may assign it. Another that is not a name is read into a local before
	/// the statement, and in place where it cannot be, because an array of a span has no side effect.
	/// </summary>
	private Expr Dispatched(List<Triple> spans, List<Expr> arguments, Func<List<Expr>, List<Triple>, Expr> make)
	{
		var at = spans.FindIndex(IsEither);
		if (at < 0)
			return make(arguments, spans);
		var array = spans[at].Array;
		List<Expr> Arguments(Expr with) => [.. arguments.Select(argument => argument == array ? with : argument)];
		List<Triple> Spans(Expr with) => [.. spans.Select(span => span.Array == array ? span with { Array = with } : span)];
		if (!IsPlace(array) && _before is not null)
		{
			var name = new Name(Fresh("s"), IrType.TextOrChars);
			_before.Add(new Declare(name.Identifier, IrType.TextOrChars, array));
			spans = Spans(name);
			arguments = Arguments(name);
			array = name;
		}

		var text = new Cast(array, IrType.String) { Narrowed = array is Name };
		var chars = new Cast(array, IrType.ArrayOf(Kind.Char));
		var whenText = Dispatched(Spans(text), Arguments(text), make);
		var whenChars = Dispatched(Spans(chars), Arguments(chars), make);
		return new Conditional(new Intrinsic(IntrinsicKind.IsString, [array], IrType.Bool), whenText, whenChars, whenText.Type);

		static bool IsPlace(Expr expression) => expression switch
		{
			Name or ThisRef => true,
			FieldRef { Target: { } target } => IsPlace(target),
			NonNull { Operand: Element { Array: Name, Index: Literal } } => true,
			_ => false,
		};
	}

	/// <summary>
	/// <c>Overlaps</c> of two spans of chars, which calls the method of char_span of their arrays, offsets and lengths, and
	/// its out value. A span over a string overlaps no span over an array, so of those the call gives false, and of a span
	/// of either kind and an array it calls the method where the first is an array. Two spans that may both be over strings
	/// are refused, because a string has no identity in the output that tells two equal strings apart.
	/// </summary>
	private Expr CharSpanOverlaps(InvocationExpressionSyntax invocation, IMethodSymbol plain, List<ExpressionSyntax> given)
	{
		if (given.Count != plain.Parameters.Length)
		{
			Report(invocation, "call", "MemoryExtensions.Overlaps takes its two spans, and its out value when it has one.");
			return Zero;
		}

		var spans = new List<Triple> { KindedSpanOf(given[0]), KindedSpanOf(given[1]) };
		if (spans.All(span => span.Array.Type.Kind is Kind.String or Kind.TextOrChars))
		{
			Report(given[0], "span", "Overlaps of two spans that may both be over strings has no lowering. .NET compares where the two strings are in memory, and a string in the output has no identity: TypeScript compares two strings by their chars.");
			return Zero;
		}

		var arrayType = Compilation.CreateArrayTypeSymbol(Compilation.GetSpecialType(SpecialType.System_Char));
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		List<Expr> arguments = [.. spans.SelectMany(span => new[] { span.Array, span.Offset, span.Count })];
		List<ITypeSymbol> parameters = [arrayType, intType, intType, arrayType, intType, intType];
		if (plain.Parameters is [_, _, var offset])
		{
			arguments.Add(OutArgument(given[2], offset));
			parameters.Add(intType);
		}

		// The empty span of an array overlaps none and writes the offset 0, as a span over a string does.
		var none = Empty(IrType.ArrayOf(Kind.Char)).Array;
		return Dispatched(spans, arguments, (given, kinded) =>
		{
			List<Expr> passed = [.. given];
			for (var i = 0; i < kinded.Count; i++)
			{
				if (IsOverText(kinded[i]))
					(passed[3 * i], passed[3 * i + 1], passed[3 * i + 2]) = (none, Zero, Zero);
			}

			return FeatureMethod(CharSpanFeature, "MemoryExtensions.Overlaps", "Overlaps", plain.ReturnType, parameters, passed, invocation);
		});
	}

	/// <summary>
	/// <c>Trim</c>, <c>TrimStart</c> or <c>TrimEnd</c> of a span of chars, which returns a slice of it: the method of
	/// char_span returns the packed slice, which is read into locals before the statement, and the slice is of the kind of
	/// the trimmed span, over its array or its string. An array that is not a name is read into a local first.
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
		var first = KindedSpanOf(receiver);
		if (first.Array is not (Name or FieldRef or Literal or Cast { Operand: FieldRef } or NonNull { Operand: Element { Array: Name } }))
		{
			var array = new Name(Fresh(first.Array.Type.Kind == Kind.Array ? "a" : "t"), first.Array.Type);
			_before.Add(new Declare(array.Identifier, array.Type, first.Array));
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
		var source = Held(KindedSpanOf(given[0]), into);
		List<Expr> separators;
		Triple? separatorSpan = null;
		if (plain.Name == "Split")
		{
			var held = new Name(Fresh("c"), IrType.Char);
			into.Add(new Declare(held.Identifier, IrType.Char, LowerValue(given[1])));
			separators = [held];
		}
		else
		{
			var chars = given.Count == 2 && _model.GetTypeInfo(given[1]).Type?.SpecialType != SpecialType.System_Char
				? KindedSpanOf(given[1])
				: new Triple(new ArrayLiteral([.. given.Skip(1).Select(LowerValue)], IrType.ArrayOf(Kind.Char)), Zero, new Literal(given.Count - 1, IrType.Int));
			var spanOfSeparators = Held(chars, into);
			separators = [spanOfSeparators.Array, spanOfSeparators.Offset, spanOfSeparators.Count];
			separatorSpan = spanOfSeparators;
		}

		var start = new Name(Fresh("s"), IrType.Int);
		var end = new Name(Fresh("e"), IrType.Int);
		var name = plain.Name + "End";
		Expr End() => Dispatched(
			separatorSpan is { } held ? [source, held] : [source], [source.Array, source.Offset, source.Count, start, .. separators],
			(given, kinded) => WithTextBody(
				FeatureMethod(CharSpanFeature, $"MemoryExtensions.{plain.Name}", name, intType, [charSpan, intType, plain.Name == "Split" ? separator : charSpan], given, invocation), kinded));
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
	/// <c>SearchValues.Create</c> of a span of chars, as a call of the feature's <c>Of</c>, which makes the set of the chars. A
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
		var made = type with { Nullable = false };
		if (IsText(argument) && !IsPure(argument))
		{
			var ofText = feature.GetMembers("OfText").OfType<IMethodSymbol>().First();
			return new Call(null, Owner(feature, invocation), ofText.Name, [LowerValue(argument)], false, made, Signature(ofText));
		}

		var of = feature.GetMembers("Of").OfType<IMethodSymbol>().First();
		var span = KindedSpanOf(argument);
		return Dispatched(
			[span], [span.Array, span.Offset, span.Count],
			(given, kinded) => WithTextBody(new Call(null, Owner(feature, invocation), of.Name, given, false, made, Signature(of)), kinded));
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

		var owner = Owner(feature, invocation);
		var returned = Map(method.ReturnType, invocation);
		return Dispatched(
			[span], [span.Array, span.Offset, span.Count, LowerValue(values)],
			(given, kinded) => WithTextBody(new Call(null, owner, method.Name, given, false, returned, Signature(method)), kinded));
	}
}
