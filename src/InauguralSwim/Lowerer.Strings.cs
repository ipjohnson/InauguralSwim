using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	/// <summary>The text of the rule <c>format</c>, which refuses the text of a float or a decimal.</summary>
	private const string FloatText =
		"The text of a float or a decimal differs between .NET and the targets, so it has no lowering. Write the value as a double, whose text the subset takes.";

	private const string DoubleToStringFeature = "double_to_string";

	// The object of the ?. being lowered, which a member binding such as .Length reads, and its type in C#.
	private Expr? _conditional;
	private ITypeSymbol? _conditionalType;

	private bool IsText(ExpressionSyntax syntax) => _model.GetTypeInfo(syntax).Type?.SpecialType == SpecialType.System_String;

	/// <summary>A <c>+</c> of strings: its parts, with the parts of each <c>+</c> of strings on either side, in C#'s order.</summary>
	private Concat LowerConcat(BinaryExpressionSyntax binary)
	{
		var parts = new List<Expr>();
		void Add(ExpressionSyntax side)
		{
			if (Unwrap(side) is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } inner && IsText(inner) && !_model.GetConstantValue(inner).HasValue)
			{
				Add(inner.Left);
				Add(inner.Right);
			}
			else
			{
				parts.Add(Part(side));
			}
		}

		Add(binary.Left);
		Add(binary.Right);
		return new Concat(parts);
	}

	/// <summary>An interpolated string, whose holes have no alignment and no format.</summary>
	private Concat LowerInterpolation(InterpolatedStringExpressionSyntax interpolation)
	{
		var parts = new List<Expr>();
		foreach (var content in interpolation.Contents)
		{
			switch (content)
			{
				case InterpolatedStringTextSyntax text:
					// The token keeps a brace doubled, which a raw string does not double.
					var value = text.TextToken.ValueText;
					if (!interpolation.StringStartToken.IsKind(SyntaxKind.InterpolatedSingleLineRawStringStartToken)
						&& !interpolation.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken))
						value = value.Replace("{{", "{", StringComparison.Ordinal).Replace("}}", "}", StringComparison.Ordinal);
					parts.Add(new Literal(value, IrType.String));
					break;
				case InterpolationSyntax { AlignmentClause: null, FormatClause: null } hole:
					parts.Add(Part(hole.Expression));
					break;
				default:
					Report(content, "format", "A hole of an interpolated string has no alignment and no format, whose text differs between .NET and the targets. Format the value in the subset.");
					break;
			}
		}

		return new Concat(parts);
	}

	/// <summary>
	/// A part of a string: a string, a char, an int, a bool or a span of chars, whose text every target writes as .NET does,
	/// or a double, whose text is the feature double_to_string's. An enum's text is the name of its value, which the targets
	/// do not keep.
	/// </summary>
	private Expr Part(ExpressionSyntax value)
	{
		var type = _model.GetTypeInfo(value).Type;
		if (type is null && _model.GetConstantValue(value) is { HasValue: true, Value: null })
			return new NullLiteral(new IrType(Kind.String, Nullable: true));
		if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum })
			Report(value, "expression", "An enum's text is the name of its value, which the targets do not keep. Write the text with a switch.");
		else if (type?.SpecialType is SpecialType.System_Double)
			return DoubleText(LowerValue(value), value);
		else if (type?.SpecialType is SpecialType.System_Single or SpecialType.System_Decimal)
			Report(value, "format", FloatText);
		else if (type?.SpecialType is SpecialType.System_String or SpecialType.System_Char or SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Boolean)
			return LowerValue(value);
		else if (type is not null && IsCharSpan(type))
			return SpanText(value) ?? StringOfSpan(value);
		else
			Report(value, "expression", $"A part of a string is a string, a char, an int, a bool, a double or a span of chars. The text of {type?.ToDisplayString() ?? "this value"} has no lowering.");
		return new Literal("", IrType.String);
	}

	/// <summary>The text of a double as .NET writes it with <c>ToString()</c>, a call of the feature double_to_string.</summary>
	private Expr DoubleText(Expr value, SyntaxNode at) =>
		FeatureMethod(DoubleToStringFeature, "A double's text", "Format", Compilation.GetSpecialType(SpecialType.System_String), [Compilation.GetSpecialType(SpecialType.System_Double)], [value], at);

	/// <summary>
	/// <c>ToString</c> and <c>TryFormat</c> of a double, with no format, <c>"R"</c> or <c>"G"</c>, which give the shortest
	/// text that reads back, and with no culture or <c>CultureInfo.InvariantCulture</c>. Each calls the feature
	/// double_to_string. TryFormat passes its span of chars as the array, offset and length, and its out value as an array
	/// of one element. Another format has the rule <c>format</c>, another culture the rule <c>culture</c>, and a span of
	/// UTF-8 bytes the rule <c>call</c>.
	/// </summary>
	private Expr FormatDouble(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var name = $"double.{method.Name}";
		var given = new ExpressionSyntax?[method.Parameters.Length];
		var last = -1;
		foreach (var (argument, index) in invocation.ArgumentList.Arguments.Select((argument, index) => (argument, index)))
		{
			var ordinal = argument.NameColon is { } named ? method.Parameters.First(parameter => parameter.Name == named.Name.Identifier.Text).Ordinal : index;
			if (ordinal <= last)
			{
				Report(argument, "call", "Named arguments are written in the order of the parameters, so the output evaluates them in C#'s order.");
				return Zero;
			}

			given[ordinal] = argument.Expression;
			last = ordinal;
		}

		foreach (var parameter in method.Parameters)
		{
			var value = given[parameter.Ordinal];
			if (FixedOf(parameter) == Fixed.Provider)
			{
				if (value is not null && _model.GetConstantValue(value) is not { HasValue: true, Value: null })
					CheckFixed(method, parameter, value, invocation);
			}
			else if (parameter.Name == "format" && !IsShortestFormat(value))
			{
				Report(
					(SyntaxNode?)value ?? invocation, "format",
					$"{name} takes no format, \"R\" or \"G\", which write the shortest text that reads back as the double. Another format has no lowering. Write the formatter in the subset.");
				return Zero;
			}
		}

		var receiver = Receiver(invocation.Expression);
		if (method.Name == "ToString")
			return DoubleText(receiver, invocation);
		if (method.Parameters[0].Type is not INamedTypeSymbol { TypeArguments: [{ SpecialType: SpecialType.System_Char }] } || given[0] is not { } written || given[1] is not { } count)
		{
			Report(invocation, "call", $"{name} writes into a span of chars. A span of UTF-8 bytes has no lowering.");
			return Zero;
		}

		var destination = SpanOf(written);
		var charsWritten = OutArgument(count, method.Parameters[1]);
		return FeatureMethod(
			DoubleToStringFeature, method, [Compilation.GetSpecialType(SpecialType.System_Double), method.Parameters[0].Type, method.Parameters[1].Type],
			[receiver, destination.Array, destination.Offset, destination.Count, charsWritten], invocation);
	}

	/// <summary>Whether a format of a double is none, empty, <c>"R"</c> or <c>"G"</c>, in either case, which .NET writes as ToString() does.</summary>
	private bool IsShortestFormat(ExpressionSyntax? format) =>
		format is null or DefaultExpressionSyntax or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }
		|| _model.GetConstantValue(format) is { HasValue: true, Value: null or "" or "R" or "r" or "G" or "g" };

	/// <summary>
	/// <c>a?.b</c> as <c>a == null ? null : a.b</c>, which every target writes, so <c>a</c> is written twice and has no
	/// side effect. A <c>?.</c> that gives a struct, as an int, is the left of <c>??</c>. When <paramref name="otherwise"/>,
	/// the right of <c>??</c>, is given, the output gives it in the place of null.
	/// </summary>
	private Expr LowerConditionalAccess(ConditionalAccessExpressionSyntax access, ExpressionSyntax? otherwise)
	{
		var type = _model.GetTypeInfo(access).Type;
		if (type is null || type.SpecialType == SpecialType.System_Void)
		{
			Report(access, "expression", "A ?. that calls a method that returns nothing is a statement of its own.");
			return Zero;
		}

		if (type.IsValueType && otherwise is null)
		{
			Report(access, "expression", "A ?. that gives a struct, as an int, is the left of ??, as text?.Length ?? 0.");
			return Zero;
		}

		var (receiver, value) = ConditionalParts(access, otherwise);
		if (otherwise is not null)
		{
			var given = LowerValue(otherwise);
			return new Conditional(Equal(receiver, new NullLiteral(receiver.Type with { Nullable = true })), given, value, value.Type with { Nullable = value.Type.Nullable || given.Type.Nullable });
		}

		var result = type.IsValueType ? value.Type : value.Type with { Nullable = true };
		var whenNull = new NullLiteral(result);
		return new Conditional(Equal(receiver, new NullLiteral(receiver.Type with { Nullable = true })), whenNull, value, result);
	}

	/// <summary>
	/// The object of a <c>?.</c>, and what follows it, which reads the object as one that is not null. A <c>?.</c> that
	/// follows it takes <paramref name="otherwise"/>, the right of <c>??</c>, as its own, so
	/// <c>a?[i]?.Length ?? 0</c> is <c>a == null ? 0 : a[i] == null ? 0 : a[i].length</c>, which writes the right twice, so
	/// it has no side effect.
	/// </summary>
	private (Expr Receiver, Expr Value) ConditionalParts(ConditionalAccessExpressionSyntax access, ExpressionSyntax? otherwise = null)
	{
		if (!IsPure(access.Expression))
			Report(access.Expression, "expression", "The object of ?. is written twice in the output, so it has no side effect.");
		var receiver = LowerValue(access.Expression);
		var (outer, outerType) = (_conditional, _conditionalType);
		_conditional = receiver.Type.Nullable ? new NonNull(receiver, receiver.Type with { Nullable = false }) : receiver;
		_conditionalType = _model.GetTypeInfo(access.Expression).Type;
		Expr value;
		if (otherwise is not null && access.WhenNotNull is ConditionalAccessExpressionSyntax inner)
		{
			if (!IsPure(otherwise))
				Report(otherwise, "expression", "The right of ?? after a chain of ?. is written once for each ?. in the output, so it has no side effect.");
			value = LowerConditionalAccess(inner, otherwise);
		}
		else
		{
			value = LowerValue(access.WhenNotNull);
		}

		(_conditional, _conditionalType) = (outer, outerType);
		return (receiver, value);
	}

	/// <summary>
	/// The element that <c>a?[i]</c> reads of the object of its <c>?.</c>, which is not null there: an element of an array,
	/// a list or a string, the value of a dictionary's key, or a call of the getter of an indexer of the sources. The object
	/// has no side effect, so an index from the end reads its length.
	/// </summary>
	private Expr LowerElementBinding(ElementBindingExpressionSyntax binding)
	{
		var receiver = _conditional!;
		var type = _conditionalType;
		var symbol = _model.GetSymbolInfo(binding).Symbol;
		var arguments = binding.ArgumentList.Arguments;
		if (symbol is IPropertySymbol { IsIndexer: true, GetMethod: { } get } indexer && IsSource(indexer) && IsLoweredIndexer(indexer)
			&& arguments.All(argument => argument.Expression is not (RangeExpressionSyntax or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression })))
			return new Call(receiver, Owner(indexer.ContainingType, binding), GetItem, Arguments(binding.ArgumentList, get, binding), false, Map(indexer.Type, binding), Signature(get));
		if (arguments is not [{ Expression: { } index }] || index is RangeExpressionSyntax)
		{
			Report(binding, "expression", "An element access has one index, and a range gives a span.");
			return Zero;
		}

		Expr At(Expr length) => index is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd
			? Subtract(length, LowerValue(fromEnd.Operand))
			: LowerValue(index);

		if (type is IArrayTypeSymbol || (IsList(type) && symbol is IPropertySymbol { IsIndexer: true }))
			return new Element(receiver, At(new Length(receiver)), receiver.Type.ElementType());
		if (type?.SpecialType == SpecialType.System_String)
			return new CharAt(receiver, At(new Length(receiver)));
		if (IsDictionary(type) && symbol is IPropertySymbol { IsIndexer: true })
			return new Intrinsic(IntrinsicKind.DictionaryGet, [receiver, LowerValue(index)], ValueOf(receiver));

		Report(binding, "expression", $"An index into {type?.ToDisplayString() ?? "?"} has no lowering.");
		return Zero;
	}

	/// <summary>A <c>?.</c> whose value is not read: <c>if (a != null) a.b();</c>.</summary>
	private IfElse LowerConditionalEffect(ConditionalAccessExpressionSyntax access)
	{
		var (receiver, value) = ConditionalParts(access);
		return new IfElse(new Binary(BinaryOp.NotEqual, receiver, new NullLiteral(receiver.Type with { Nullable = true }), false, IrType.Bool), new Evaluate(value), null);
	}

	/// <summary>
	/// <c>a ?? b</c>. A target without <c>??</c> writes <c>a</c> twice, as <see cref="CoalesceAsConditional"/> gives it. A
	/// <c>?.</c> on its left whose member gives a struct or a reference C# knows is not null is one conditional, as
	/// <c>text == null ? 0 : text.length</c>, which reads the member once.
	/// </summary>
	private Expr LowerCoalesce(BinaryExpressionSyntax binary)
	{
		if (Unwrap(binary.Left) is ConditionalAccessExpressionSyntax access
			&& (_model.GetTypeInfo(access).Type is { IsValueType: true } || _model.GetTypeInfo(LastOfChain(access)).Nullability.FlowState == NullableFlowState.NotNull))
			return LowerConditionalAccess(access, binary.Right);
		var left = LowerValue(binary.Left);
		var right = LowerValue(binary.Right);
		return new Coalesce(left, right, TypeOf(binary), PlaceOf(binary));
	}

	/// <summary>The member that the last <c>?.</c> of a chain reads, as <c>c</c> of <c>a?.b?.c</c>.</summary>
	private static ExpressionSyntax LastOfChain(ConditionalAccessExpressionSyntax access)
	{
		while (access.WhenNotNull is ConditionalAccessExpressionSyntax inner)
			access = inner;
		return access.WhenNotNull;
	}

	/// <summary>The text of a span of chars, a new string of its units, as its <c>ToString</c> gives.</summary>
	private Intrinsic StringOfSpan(ExpressionSyntax span)
	{
		var chars = SpanOf(span);
		return new Intrinsic(IntrinsicKind.StringOf, [chars.Array, chars.Offset, chars.Count], IrType.String);
	}

	/// <summary>
	/// <c>new string(...)</c> of a span or an array of chars, and the run of an array, which copies the units once, as .NET
	/// does.
	/// </summary>
	private Expr LowerNewString(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var arguments = creation.ArgumentList?.Arguments.Select(argument => argument.Expression).ToList() ?? [];
		var isChars = constructor.Parameters.Length > 0 && (IsSpan(constructor.Parameters[0].Type) || constructor.Parameters[0].Type is IArrayTypeSymbol)
			&& constructor.Parameters.Skip(1).All(parameter => parameter.Type.SpecialType == SpecialType.System_Int32);
		Triple? run = (isChars, arguments.Count) switch
		{
			(true, 1) => SpanOf(arguments[0]),
			(true, 3) => Slice(SpanOf(arguments[0]), arguments[1], arguments[2], isEnd: false),
			_ => null,
		};
		if (run is not { } chars)
		{
			Report(creation, "call", "A new string is of a span of chars, an array of chars, or a run of an array of chars.");
			return new Literal("", IrType.String);
		}

		return new Intrinsic(IntrinsicKind.StringOf, [chars.Array, chars.Offset, chars.Count], IrType.String);
	}

	/// <summary>
	/// The overload with a string in the place of an interpolated string handler, as <c>StringBuilder.Append(string)</c> of
	/// <c>Append($"...")</c>, when it has a binding and this one has none.
	/// </summary>
	private IMethodSymbol? HandlerOverload(IMethodSymbol method)
	{
		static bool IsHandler(ITypeSymbol type) =>
			type.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == "System.Runtime.CompilerServices.InterpolatedStringHandlerAttribute");

		if (IsSource(method) || !method.Parameters.Any(parameter => IsHandler(parameter.Type)))
			return null;
		return method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(other => bindings.Of(other) is not null
			&& other.IsStatic == method.IsStatic
			&& other.Parameters.Length == method.Parameters.Length
			&& other.Parameters.Zip(method.Parameters).All(pair => IsHandler(pair.Second.Type)
				? pair.First.Type.SpecialType == SpecialType.System_String && pair.First.RefKind == RefKind.None
				: SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type) && pair.First.RefKind == pair.Second.RefKind));
	}
}
