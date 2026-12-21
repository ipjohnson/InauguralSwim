using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string StringIgnoreCaseFeature = "string_ignore_case";
	private const string StringSplitFeature = "string_split";
	private const string StringJoinFeature = "string_join";
	private const string StringTrimFeature = "string_trim";
	private const string StringRepeatFeature = "string_repeat";
	private const string StringBuilderMembersFeature = "string_builder_members";

	/// <summary>The text of the rule <c>format</c>, which refuses the text of a float or a decimal in a string.</summary>
	private const string FloatText =
		"The text of a float or a decimal in a string differs between .NET and the targets, so it has no lowering. Write a float as a double, whose text the subset takes, and a decimal with ToString(CultureInfo.InvariantCulture).";

	private const string DoubleToStringFeature = "double_to_string";
	private const string DoubleFormatFeature = "double_format";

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

	/// <summary>
	/// An interpolated string, whose holes have no alignment. A hole's format is one that <see cref="FormattedPart"/> writes.
	/// </summary>
	/// <summary>
	/// An interpolated string that C# converts to a handler of the sources, a type with <c>[InterpolatedStringHandler]</c>,
	/// as C# compiles it: the handler is made into a local before the statement, each literal part is a call of its
	/// <c>AppendLiteral</c> and each hole a call of the <c>AppendFormatted</c> that C# chose, and the argument is the
	/// local. Null for any other argument.
	/// </summary>
	private Expr? HandlerArgument(ArgumentSyntax argument, BaseArgumentListSyntax list, SyntaxNode at)
	{
		if (Unwrap(argument.Expression) is not InterpolatedStringExpressionSyntax)
			return null;
		var operation = _model.GetOperation(argument.Expression);
		while (operation is not null and not IInterpolatedStringHandlerCreationOperation && operation.Parent is { } parent && parent.Syntax == operation.Syntax)
			operation = parent;
		if (operation is not IInterpolatedStringHandlerCreationOperation creation)
			return null;
		// A handler of .NET, as that of StringBuilder.Append, is its member's to lower.
		if (creation.HandlerCreation is IObjectCreationOperation { Constructor.ContainingType: var handlerType } && !IsSource(handlerType))
			return null;
		if (creation.HandlerCreation is not IObjectCreationOperation { Constructor: { } constructor } made
			|| creation.HandlerAppendCallsReturnBool || creation.Content is not IInterpolatedStringOperation content)
		{
			Report(argument, "call", "An interpolated string handler is a type of the sources whose constructor takes no out parameter and whose Append methods return nothing, and its string is one interpolated string.");
			return Zero;
		}

		var receiver = at is InvocationExpressionSyntax { Expression: var called } ? called : null;
		var others = list.Arguments.Where(other => other != argument).Select(other => other.Expression);
		if (_before is null || !Hoists(argument.Expression) || !others.All(IsPure) || (receiver is MemberAccessExpressionSyntax { Expression: var target } && !IsPure(target)))
		{
			Report(argument, "call", "An interpolated string handler is made into a local before its statement, and here that would change what runs first. The call's object and its other arguments have no side effect.");
			return Zero;
		}

		var type = Map(constructor.ContainingType, argument);
		var values = new List<Expr>();
		foreach (var given in made.Arguments)
		{
			switch (given.Value)
			{
				case ILiteralOperation { ConstantValue: { HasValue: true, Value: int count } }:
					values.Add(new Literal(count, IrType.Int));
					break;
				case IInterpolatedStringHandlerArgumentPlaceholderOperation { PlaceholderKind: InterpolatedStringArgumentPlaceholderKind.CallsiteReceiver } when receiver is not null:
					values.Add(Receiver(receiver));
					break;
				case IInterpolatedStringHandlerArgumentPlaceholderOperation { PlaceholderKind: InterpolatedStringArgumentPlaceholderKind.CallsiteArgument, ArgumentIndex: var index }
					when index >= 0 && index < list.Arguments.Count && !IsSpan(_model.GetTypeInfo(list.Arguments[index].Expression).ConvertedType):
					values.Add(LowerValue(list.Arguments[index].Expression));
					break;
				default:
					Report(argument, "call", "The constructor of an interpolated string handler takes the two counts and then the call's object or its arguments that are not spans.");
					return Zero;
			}
		}

		var handler = new Name(Fresh("h"), type);
		var owner = Owner(constructor.ContainingType, argument);
		_before.Add(new Declare(handler.Identifier, type, new New(owner, Signature(constructor), values, type)));
		foreach (var part in content.Parts)
		{
			if (part is not IInterpolatedStringAppendOperation { AppendCall: IInvocationOperation { TargetMethod: { IsGenericMethod: false, Parameters: [var parameter] } append, Arguments: [{ Value: var appended }] } }
				|| parameter.RefKind != RefKind.None)
			{
				Report(part.Syntax, "call", "A part of an interpolated string handler's string is a call of AppendLiteral or of an AppendFormatted of one parameter that is not generic, so a hole has no alignment and no format.");
				return Zero;
			}

			var arguments = new List<Expr>();
			if (appended.Syntax is ExpressionSyntax hole && IsSpan(parameter.Type))
			{
				var span = SpanOf(hole);
				arguments.AddRange([span.Array, span.Offset, span.Count]);
			}
			else if (appended.Syntax is ExpressionSyntax value)
			{
				arguments.Add(Widen(LowerCopy(value), parameter.Type, value));
			}
			else if (appended.ConstantValue is { HasValue: true, Value: string text })
			{
				arguments.Add(new Literal(text, IrType.String));
			}
			else
			{
				Report(part.Syntax, "call", "A part of an interpolated string handler's string is a literal or a hole.");
				return Zero;
			}

			_before.Add(new Evaluate(new Call(handler, owner, append.Name, arguments, false, IrType.Void, Signature(append))));
		}

		return handler;
	}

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
				case InterpolationSyntax { AlignmentClause: null, FormatClause: { } format } hole when FormattedPart(hole.Expression, format.FormatStringToken.ValueText) is { } formatted:
					parts.Add(formatted);
					break;
				default:
					Report(
						content, "format",
						"A hole of an interpolated string has no alignment, and a format of D or X of an int, a byte or a ushort, N0 of a long, or R or G of a double. Another format's text differs between .NET and the targets. Format the value in the subset.");
					break;
			}
		}

		return new Concat(parts);
	}

	/// <summary>
	/// The text of a hole with a format, as the value's <c>ToString</c> of the format writes it with the invariant culture:
	/// <c>D</c> or <c>X</c> of an int, a byte or a ushort, <c>N0</c> of a long, and <c>R</c> or <c>G</c> of a double. Null
	/// for another format or type.
	/// </summary>
	private Expr? FormattedPart(ExpressionSyntax value, string format)
	{
		var type = _model.GetTypeInfo(value).Type;
		switch (type?.SpecialType)
		{
			case SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_UInt16:
				return IntFormatText(LowerValue(value), format, value);
			case SpecialType.System_Int64 when format == "N0":
				return FeatureMethod(NumberFormatFeature, "long.ToString", "ToGrouped", Compilation.GetSpecialType(SpecialType.System_String), [type], [LowerValue(value)], value);
			case SpecialType.System_Double when format is "R" or "r" or "G" or "g":
				return DoubleText(LowerValue(value), value);
			default:
				return null;
		}
	}

	/// <summary>
	/// A part of a string: a string, a char, an int, a long, a bool or a span of chars, whose text every target writes as .NET does,
	/// or a double, whose text is the feature double_to_string's, or an enum of the sources, whose text is
	/// <see cref="EnumText"/>'s. A <c>StringBuilder</c> and an object of a class, a struct or a record of the sources that
	/// declares <c>ToString()</c> are the text their <c>ToString()</c> gives.
	/// </summary>
	private Expr Part(ExpressionSyntax value)
	{
		var type = _model.GetTypeInfo(value).Type;
		if (type is null && _model.GetConstantValue(value) is { HasValue: true, Value: null })
			return new NullLiteral(new IrType(Kind.String, Nullable: true));
		if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType && IsSource(enumType))
			return IsIntEnum(enumType, "The text", value, "expression") ? EnumText(LowerValue(value), enumType, value, "expression") : new Literal("", IrType.String);
		else if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum })
			Report(value, "expression", $"The text of {Display(type)}, an enum of .NET, has no lowering, because the output does not hold its names. Write the text with a switch.");
		else if (type?.SpecialType is SpecialType.System_Double)
			return DoubleText(LowerValue(value), value);
		else if (type?.SpecialType is SpecialType.System_Single or SpecialType.System_Decimal)
			Report(value, "format", FloatText);
		else if (type?.SpecialType is SpecialType.System_String or SpecialType.System_Char or SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int64 or SpecialType.System_Boolean)
			return LowerValue(value);
		else if (type is not null && IsCharSpan(type))
			return SpanText(value) ?? StringOfSpan(value);
		else if (TextOf(value, type) is { } text)
			return text;
		else
			Report(
				value, "expression",
				$"A part of a string is a string, a char, an int, a long, a bool, a double, a span of chars, a StringBuilder, or an object of a class, a struct or a record of the sources that declares ToString(). The text of {type?.ToDisplayString() ?? "this value"} has no lowering. Declare ToString() on the type, or write the text the part gives.");
		return new Literal("", IrType.String);
	}

	/// <summary>
	/// The text of a part that is a <c>StringBuilder</c> or an object of a type of the sources that declares or inherits a
	/// <c>ToString()</c> written in the sources, as a call of that <c>ToString()</c>. C# writes no text for null, so a part that may
	/// be null is <c>value == null ? "" : value.ToString()</c>, which reads it twice, so it has no side effect. Null for
	/// another type, which the caller refuses.
	/// </summary>
	private Expr? TextOf(ExpressionSyntax value, ITypeSymbol? type)
	{
		IMethodSymbol? toString = null;
		if (IsStringBuilder(type))
		{
			toString = type!.GetMembers("ToString").OfType<IMethodSymbol>().FirstOrDefault(method => method.Parameters.Length == 0);
			if (toString is null || bindings.Of(toString) is null)
				return null;
		}
		else
		{
			for (var at = type as INamedTypeSymbol; at is not null && IsSource(at) && toString is null; at = at.BaseType)
				toString = at.GetMembers("ToString").OfType<IMethodSymbol>().FirstOrDefault(method => method is { Parameters: [], IsStatic: false });
			// A record's own ToString(), which C# writes, prints its members, as no target does.
			if (toString is null or { IsImplicitlyDeclared: true } || type is INamedTypeSymbol { TypeKind: TypeKind.Interface })
				return null;
		}

		var mayBeNull = !type!.IsValueType && FlowState(value) == NullableFlowState.MaybeNull;
		if (mayBeNull && !IsPure(value))
		{
			Report(value, "expression", $"A part of a string that may be null is written twice in the output, as value == null ? \"\" : value.ToString(), so it has no side effect. Read {type.Name} into a local first.");
			return new Literal("", IrType.String);
		}

		var receiver = LowerValue(value);
		var target = receiver.Type.Nullable ? new NonNull(receiver, receiver.Type with { Nullable = false }) : receiver;
		Expr text = bindings.Of(toString) is { } bound
			? LowerBound(value, toString, target, [], bound, IrType.String)
			: new Call(target, Owner(toString.ContainingType, value), toString.Name, [], false, IrType.String, Signature(toString));
		return mayBeNull ? new Conditional(Equal(receiver, new NullLiteral(receiver.Type with { Nullable = true })), new Literal("", IrType.String), text, IrType.String) : text;
	}

	/// <summary>The text of a double as .NET writes it with <c>ToString()</c>, a call of the feature double_to_string.</summary>
	private Expr DoubleText(Expr value, SyntaxNode at) =>
		FeatureMethod(DoubleToStringFeature, "A double's text", "Format", Compilation.GetSpecialType(SpecialType.System_String), [Compilation.GetSpecialType(SpecialType.System_Double)], [value], at);

	/// <summary>
	/// <c>ToString</c> and <c>TryFormat</c> of a double, with no format, <c>"R"</c> or <c>"G"</c>, which give the shortest
	/// text that reads back, and with no culture or <c>CultureInfo.InvariantCulture</c>. Each calls the feature
	/// double_to_string. TryFormat passes its span of chars as the array, offset and length, and its out value as an array
	/// of one element. <c>ToString</c> with a format of <see cref="DoubleFormatOf"/> calls the feature double_format.
	/// Another format has the rule <c>format</c>, another culture the rule <c>culture</c>, and a span of UTF-8 bytes the
	/// rule <c>call</c>.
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

		var receiver = Receiver(invocation.Expression);
		(string Method, Expr Digits)? formatted = null;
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
				formatted = method.Name == "ToString" && value is not null ? DoubleFormatOf(value) : null;
				if (formatted is null)
				{
					Report(
						(SyntaxNode?)value ?? invocation, "format",
						$"{name} takes no format, \"R\" or \"G\", which write the shortest text that reads back as the double, F or G and a count of digits, as \"F2\" and \"G6\", \"F\" + an int's text, or 0 and # after the point, as \"0.##\". Another format has no lowering. Write the formatter in the subset.");
					return Zero;
				}
			}
		}

		if (formatted is { } format)
		{
			var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
			return FeatureMethod(
				DoubleFormatFeature, name, format.Method, Compilation.GetSpecialType(SpecialType.System_String), [Compilation.GetSpecialType(SpecialType.System_Double), intType],
				[receiver, format.Digits], invocation);
		}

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

	/// <summary>
	/// The method of the feature double_format of a format of a double, and its count of digits: <c>Fixed</c> of <c>F</c>
	/// and up to two digits, or of <c>"F" + n.ToString()</c> of an int, which the output does not check is from 0 to 99,
	/// <c>General</c> of <c>G</c> and one or two digits other than 0, and <c>Places</c> of <c>0</c> and of <c>0.</c> and
	/// <c>#</c>s. Null for another format.
	/// </summary>
	private (string Method, Expr Digits)? DoubleFormatOf(ExpressionSyntax format)
	{
		if (_model.GetConstantValue(format) is { HasValue: true, Value: string text })
		{
			static bool AreDigits(string digits) => digits.Length <= 2 && digits.All(char.IsAsciiDigit);
			if (text is ['F' or 'f', .. var places] && AreDigits(places))
				return ("Fixed", new Literal(places.Length == 0 ? 2 : int.Parse(places, CultureInfo.InvariantCulture), IrType.Int));
			if (text is ['G', .. var precision] && precision.Length > 0 && AreDigits(precision) && int.Parse(precision, CultureInfo.InvariantCulture) > 0)
				return ("General", new Literal(int.Parse(precision, CultureInfo.InvariantCulture), IrType.Int));
			if (text == "0" || (text.StartsWith("0.", StringComparison.Ordinal) && text.Length > 2 && text[2..].All(c => c == '#')))
				return ("Places", new Literal(Math.Max(0, text.Length - 2), IrType.Int));
			return null;
		}

		if (Unwrap(format) is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression, Left: var letter, Right: var count }
			&& _model.GetConstantValue(letter) is { HasValue: true, Value: "F" or "f" }
			&& Unwrap(count) is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: var digits } } call
			&& _model.GetSymbolInfo(call).Symbol is IMethodSymbol { Name: "ToString", ContainingType.SpecialType: SpecialType.System_Int32 } toString
			&& (toString.Parameters.Length == 0 || (toString.Parameters is [var provider] && FixedOf(provider) == Fixed.Provider && call.ArgumentList.Arguments is [{ Expression: var culture }]
				&& _model.GetSymbolInfo(culture).Symbol is IPropertySymbol { Name: "InvariantCulture" })))
			return ("Fixed", LowerValue(digits));
		return null;
	}

	/// <summary>Whether a format of a double is none, empty, <c>"R"</c> or <c>"G"</c>, in either case, which .NET writes as ToString() does.</summary>
	private bool IsShortestFormat(ExpressionSyntax? format) =>
		format is null or DefaultExpressionSyntax or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }
		|| _model.GetConstantValue(format) is { HasValue: true, Value: null or "" or "R" or "r" or "G" or "g" };

	/// <summary>
	/// <c>a?.b</c> as <c>a == null ? null : a.b</c>, which every target writes, so <c>a</c> is written twice and has no
	/// side effect. A <c>?.</c> that gives a struct, as an int, is the left of <c>??</c>, unless its member gives a
	/// nullable struct, which may stand alone. When <paramref name="otherwise"/>, the right of <c>??</c>, is given, the
	/// output gives it in the place of null.
	/// </summary>
	private Expr LowerConditionalAccess(ConditionalAccessExpressionSyntax access, ExpressionSyntax? otherwise)
	{
		var type = _model.GetTypeInfo(access).Type;
		if (type is null || type.SpecialType == SpecialType.System_Void)
		{
			Report(access, "expression", "A ?. that calls a method that returns nothing is a statement of its own.");
			return Zero;
		}

		if (type.IsValueType && otherwise is null && !IsNullable(_model.GetTypeInfo(LastOfChain(access)).Type))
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
		var receiver = HeldOnce(access.Expression, "The object of ?.");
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
		if (arguments is [{ Expression: RangeExpressionSyntax range }] && (type is IArrayTypeSymbol || type?.SpecialType == SpecialType.System_String))
		{
			if (type is IArrayTypeSymbol { ElementType: var item } && IsCopiedStruct(item))
			{
				Report(binding, "struct-copy", $"A range of an array of the struct {item.Name} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
				return Zero;
			}

			var run = Slice(new Triple(receiver, Zero, new Length(receiver)), range.LeftOperand, range.RightOperand, isEnd: true);
			var isText = type.SpecialType == SpecialType.System_String;
			return new Intrinsic(isText ? IntrinsicKind.Substring : IntrinsicKind.CopyOfRange, [run.Array, run.Offset, run.Count], isText ? IrType.String : receiver.Type with { Nullable = false });
		}

		if (arguments is not [{ Expression: { } index }])
		{
			Report(binding, "expression", "An element access of more than one index has no lowering.");
			return Zero;
		}

		if (index is RangeExpressionSyntax)
		{
			Report(binding, "expression", $"A range in ?[] of {type?.ToDisplayString() ?? "?"} has no lowering. One of an array or a string is.");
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
	/// <c>a ?? b</c>. A target without <c>??</c> writes it as <see cref="CoalesceAsConditional"/> gives it. A
	/// <c>?.</c> on its left whose member gives a struct that is not nullable or a reference C# knows is not null is one
	/// conditional, as <c>text == null ? 0 : text.length</c>, which reads the member once. One whose member may be null,
	/// as a <c>double?</c>, is the left of the <c>??</c>, so its right is taken when the member is null too.
	/// </summary>
	private Expr LowerCoalesce(BinaryExpressionSyntax binary)
	{
		if (Unwrap(binary.Left) is ConditionalAccessExpressionSyntax access
			&& _model.GetTypeInfo(LastOfChain(access)).Type is var last
			&& ((last is { IsValueType: true } && !IsNullable(last)) || (last is { IsValueType: false } && FlowState(LastOfChain(access)) == NullableFlowState.NotNull)))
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
	/// does, and <c>new string(c, count)</c>, which calls the feature string_repeat.
	/// </summary>
	private Expr LowerNewString(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		var arguments = creation.ArgumentList?.Arguments.Select(argument => argument.Expression).ToList() ?? [];
		if (constructor.Parameters is [{ Type.SpecialType: SpecialType.System_Char } c, { Type.SpecialType: SpecialType.System_Int32 } count]
			&& creation.ArgumentList?.Arguments is [{ NameColon: null }, { NameColon: null }])
			return FeatureMethod(StringRepeatFeature, "new string", "Repeat", constructor.ContainingType, [c.Type, count.Type], [LowerValue(arguments[0]), LowerValue(arguments[1])], creation);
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
			Report(creation, "call", "A new string is of a span of chars, an array of chars, a run of an array of chars, or a char and a count.");
			return new Literal("", IrType.String);
		}

		return new Intrinsic(IntrinsicKind.StringOf, [chars.Array, chars.Offset, chars.Count], IrType.String);
	}

	/// <summary>
	/// A member of <c>string</c>, <c>StringBuilder</c> or <c>StringComparer</c> that a binding cannot write: a comparison
	/// of <c>StringComparison.OrdinalIgnoreCase</c>, <c>string.Create</c>, <c>Split</c> with options, <c>Trim</c> of a
	/// span of chars, which <c>text.Trim(' ', '\t')</c> calls, <c>string.Join</c> of a list, <c>Append</c> of a span,
	/// <c>StringComparer.Ordinal.GetHashCode</c> and <c>GetHashCode</c> of a string or of a span of chars, which are the
	/// ordinal comparer's. Null for another call, which a binding writes or the caller refuses.
	/// </summary>
	private Expr? LowerStringMember(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (IsStringBuilder(method.ContainingType) && method is { Name: "Append", Parameters: [{ Type: var appended }] } && IsCharSpan(appended))
			return LowerAppendOfSpan(invocation, method);
		if (IsStringBuilder(method.ContainingType) && LowerBuilderMember(invocation, method) is { } built)
			return built;
		if (method is { Name: "Invariant", IsStatic: true } && IsSystemType(method.ContainingType, "FormattableString")
			&& invocation.ArgumentList.Arguments is [{ NameColon: null, Expression: var invariant }] && Unwrap(invariant) is InterpolatedStringExpressionSyntax invariantText)
			return LowerInterpolation(invariantText);
		if (method is { Name: "GetHashCode", Parameters: [{ Type.SpecialType: SpecialType.System_String } hashed] } && IsSystemType(method.ContainingType, "StringComparer"))
		{
			if (invocation is { Expression: MemberAccessExpressionSyntax { Expression: var comparer }, ArgumentList.Arguments: [{ NameColon: null, Expression: var text }] }
				&& _model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal" })
				return FeatureMethod(HashCodeCombineFeature, "StringComparer.Ordinal.GetHashCode", "Hash", method.ReturnType, [hashed.Type], [LowerValue(text)], invocation);
			Report(invocation, "call", "StringComparer.Ordinal.GetHashCode is the hash of a string's UTF-16 units. Another comparer's hash has no lowering.");
			return Zero;
		}

		if (method.ContainingType.SpecialType != SpecialType.System_String)
			return null;
		if (method.Name == "GetHashCode")
			return LowerStringHash(invocation, method);
		if (method.Name == "Create" && method.IsStatic)
			return LowerStringCreate(invocation, method);
		if (method is { Name: "ToCharArray", Parameters: [] })
			return new Intrinsic(IntrinsicKind.Chars, [Receiver(invocation.Expression)], IrType.ArrayOf(Kind.Char));
		if (method.Name == "Split")
			return LowerSplit(invocation, method);
		if (method is { Name: "Trim" or "TrimStart" or "TrimEnd", Parameters: [{ Type: var chars }] } && IsCharSpan(chars))
		{
			List<Expr> trimmed = [Receiver(invocation.Expression), .. Arguments(invocation.ArgumentList, method, invocation)];
			return FeatureMethod(StringTrimFeature, $"string.{method.Name}", method.Name, method.ReturnType, [method.ContainingType, chars], trimmed, invocation);
		}

		if (method is { Name: "Join", IsStatic: true, Parameters: [{ Type.SpecialType: SpecialType.System_String or SpecialType.System_Char }, { Type: INamedTypeSymbol { Name: "IEnumerable", TypeArguments: [{ SpecialType: SpecialType.System_String }] } values }] })
		{
			var separator = method.Parameters[0].Type;
			var arguments = Arguments(invocation.ArgumentList, method, invocation);
			return FeatureMethod(StringJoinFeature, "string.Join", "Join", method.ReturnType, [separator, values], arguments, invocation);
		}

		if (method is { Name: "Join", IsStatic: true, Parameters: [{ Type.SpecialType: SpecialType.System_String or SpecialType.System_Char } joiner, { IsParams: true, Type: var elements }] }
			&& IsSpan(elements) && ((INamedTypeSymbol)elements).TypeArguments[0].SpecialType == SpecialType.System_String)
			return LowerJoinOfElements(invocation, method, joiner);
		if (method is { Name: "Join", IsStatic: true, IsGenericMethod: true, TypeArguments: [var element], Parameters: [{ Type.SpecialType: SpecialType.System_Char } builderSeparator, { Type: var builders }] }
			&& IsStringBuilder(element))
			return FeatureMethod(StringJoinFeature, "string.Join", "JoinBuilders", method.ReturnType, [builderSeparator.Type, builders], Arguments(invocation.ArgumentList, method, invocation), invocation);

		return LowerIgnoreCase(invocation, method);
	}

	/// <summary>
	/// A member of <c>string</c> with <c>StringComparison.OrdinalIgnoreCase</c>, as the method of the feature
	/// string_ignore_case of its name and <c>IgnoreCase</c>, which takes the receiver of an instance member first and
	/// then the other values, without the comparison. Null when the call compares otherwise.
	/// </summary>
	private Expr? LowerIgnoreCase(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var comparison = method.Parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Comparison);
		var arguments = invocation.ArgumentList.Arguments;
		if (comparison is null || comparison.Ordinal >= arguments.Count
			|| _model.GetConstantValue(arguments[comparison.Ordinal].Expression) is not { HasValue: true, Value: (int)StringComparison.OrdinalIgnoreCase })
			return null;
		var replaced = $"string.{method.Name}";
		if (arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{replaced} takes its values in order, without names.");
			return Zero;
		}

		var parameters = new List<ITypeSymbol>();
		var values = new List<Expr>();
		if (!method.IsStatic)
		{
			parameters.Add(method.ContainingType);
			values.Add(Receiver(invocation.Expression));
		}

		foreach (var parameter in method.Parameters.Where(parameter => parameter.Ordinal != comparison.Ordinal))
		{
			parameters.Add(parameter.Type);
			values.Add(LowerValue(arguments[parameter.Ordinal].Expression));
		}

		return FeatureMethod(StringIgnoreCaseFeature, replaced, method.Name + "IgnoreCase", method.ReturnType, parameters, values, invocation);
	}

	/// <summary>
	/// <c>Split</c> of a char, of chars or of a string with <c>StringSplitOptions</c>, and of chars given one by one or as an
	/// array without options, as the method <c>Split</c> of the feature string_split, or <c>SplitOnText</c> of a string,
	/// that takes the text, the separator, and whether the options remove empty parts and trim them.
	/// Null for <c>Split(c)</c> with <c>StringSplitOptions.None</c>, which a binding writes, and for an overload without
	/// options, which the caller refuses.
	/// </summary>
	private Expr? LowerSplit(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var flag = Compilation.GetSpecialType(SpecialType.System_Boolean);
		if (method.Parameters is [{ IsParams: true, Type: var separators }] && (separators is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char } || IsCharSpan(separators)))
		{
			var chars = Compilation.CreateArrayTypeSymbol(Compilation.GetSpecialType(SpecialType.System_Char));
			var parts = invocation.ArgumentList.Arguments;
			Expr array;
			if (parts is [{ NameColon: null, Expression: var whole }] && _model.GetTypeInfo(whole).ConvertedType is IArrayTypeSymbol)
			{
				array = LowerValue(whole);
			}
			else if (parts.All(argument => argument.NameColon is null && _model.GetTypeInfo(argument.Expression).ConvertedType?.SpecialType == SpecialType.System_Char))
			{
				array = new ArrayLiteral([.. parts.Select(argument => LowerValue(argument.Expression))], Map(chars, invocation));
			}
			else
			{
				Report(invocation, "call", "string.Split takes its separator chars one by one or as an array, without names. A span of them has no lowering.");
				return Zero;
			}

			List<Expr> split = [Receiver(invocation.Expression), array, new Literal(false, IrType.Bool), new Literal(false, IrType.Bool)];
			return FeatureMethod(StringSplitFeature, "string.Split", "Split", method.ReturnType, [method.ContainingType, chars, flag, flag], split, invocation);
		}

		if (method.Parameters is not [var separator, var options] || FixedOf(options) != Fixed.SplitOptions)
			return null;
		var arguments = invocation.ArgumentList.Arguments;
		object? constant = arguments.Count > 1
			? _model.GetConstantValue(arguments[1].Expression) is { HasValue: true } given ? given.Value : null
			: options.HasExplicitDefaultValue ? options.ExplicitDefaultValue : null;
		const int Known = (int)(StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		if (constant is not int flags || (flags & ~Known) != 0 || arguments.Any(argument => argument.NameColon is not null) || arguments.Count == 0)
		{
			Report(invocation, "call", "string.Split takes its separator and a constant StringSplitOptions of None, RemoveEmptyEntries, TrimEntries or both, in order and without names.");
			return Zero;
		}

		if (flags == 0 && separator.Type.SpecialType == SpecialType.System_Char)
			return null;
		List<Expr> values =
		[
			Receiver(invocation.Expression), LowerValue(arguments[0].Expression),
			new Literal((flags & (int)StringSplitOptions.RemoveEmptyEntries) != 0, IrType.Bool), new Literal((flags & (int)StringSplitOptions.TrimEntries) != 0, IrType.Bool),
		];
		var name = separator.Type.SpecialType == SpecialType.System_String ? "SplitOnText" : "Split";
		return FeatureMethod(StringSplitFeature, "string.Split", name, method.ReturnType, [method.ContainingType, separator.Type, flag, flag], values, invocation);
	}

	/// <summary>
	/// <c>string.Join(separator, a, b, ...)</c>, whose strings C# passes as a span of params, as the method <c>Join</c> of
	/// the feature string_join of an array of them. A span given whole is refused.
	/// </summary>
	private Expr LowerJoinOfElements(InvocationExpressionSyntax invocation, IMethodSymbol method, IParameterSymbol separator)
	{
		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Count == 0 || arguments.Any(argument => argument.NameColon is not null)
			|| (arguments.Count == 2 && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(arguments[1].Expression).ConvertedType, method.Parameters[1].Type)))
		{
			Report(invocation, "call", "string.Join takes its separator and its strings one by one, in order and without names, or an array or a list of them. A span of strings has no lowering.");
			return Zero;
		}

		var array = Compilation.CreateArrayTypeSymbol(Compilation.GetSpecialType(SpecialType.System_String));
		var elements = new ArrayLiteral([.. arguments.Skip(1).Select(argument => LowerValue(argument.Expression))], Map(array, invocation));
		return FeatureMethod(StringJoinFeature, "string.Join", "Join", method.ReturnType, [separator.Type, array], [LowerValue(arguments[0].Expression), elements], invocation);
	}

	/// <summary>
	/// A member of <c>StringBuilder</c> that no binding writes: <c>Append</c> of the invariant culture and an interpolated
	/// string, which appends the string, <c>AppendJoin</c> of a list of strings and <c>ToString</c> of a run, which call the
	/// feature string_builder_members. Null for another member.
	/// </summary>
	private Expr? LowerBuilderMember(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var arguments = invocation.ArgumentList.Arguments;
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		if (method is { Name: "Append", Parameters: [var provider, { RefKind: RefKind.Ref }] } && FixedOf(provider) == Fixed.Provider)
		{
			var append = method.ContainingType.GetMembers("Append").OfType<IMethodSymbol>().FirstOrDefault(other => other.Parameters is [{ Type.SpecialType: SpecialType.System_String }]);
			if (append is null || bindings.Of(append) is not { } bound || arguments is not [{ NameColon: null, Expression: var culture }, { NameColon: null, Expression: var text }]
				|| Unwrap(text) is not InterpolatedStringExpressionSyntax interpolation)
			{
				Report(invocation, "call", "StringBuilder.Append of a culture takes CultureInfo.InvariantCulture and an interpolated string, without names.");
				return Zero;
			}

			CheckFixed(method, provider, culture, invocation);
			return LowerBound(invocation, append, Receiver(invocation.Expression), [LowerInterpolation(interpolation)], bound, Map(method.ReturnType, invocation));
		}

		if (method is { Name: "AppendJoin", Parameters: [{ Type.SpecialType: SpecialType.System_Char or SpecialType.System_String } separator, { Type: var values }] })
		{
			if (method is not { IsGenericMethod: true, TypeArguments: [{ SpecialType: SpecialType.System_String }] } || arguments.Any(argument => argument.NameColon is not null))
			{
				Report(invocation, "call", "StringBuilder.AppendJoin takes a separator and a list of strings, without names. Strings one by one, an array and a list of another type have no lowering.");
				return Zero;
			}

			return FeatureMethod(
				StringBuilderMembersFeature, "StringBuilder.AppendJoin", "AppendJoin", method.ReturnType, [method.ContainingType, separator.Type, values],
				[Receiver(invocation.Expression), .. Arguments(invocation.ArgumentList, method, invocation)], invocation);
		}

		if (method is { Name: "ToString", Parameters: [{ Type.SpecialType: SpecialType.System_Int32 }, { Type.SpecialType: SpecialType.System_Int32 }] })
		{
			if (arguments.Any(argument => argument.NameColon is not null))
			{
				Report(invocation, "call", "StringBuilder.ToString takes its start and its length in order, without names.");
				return Zero;
			}

			return FeatureMethod(
				StringBuilderMembersFeature, "StringBuilder.ToString", "Substring", method.ReturnType, [method.ContainingType, intType, intType],
				[Receiver(invocation.Expression), LowerValue(arguments[0].Expression), LowerValue(arguments[1].Expression)], invocation);
		}

		return null;
	}

	/// <summary>Whether an assignment's target is the <c>Length</c> of a <c>StringBuilder</c>.</summary>
	private bool IsBuilderLength(ExpressionSyntax target) =>
		Unwrap(target) is MemberAccessExpressionSyntax && _model.GetSymbolInfo(Unwrap(target)).Symbol is IPropertySymbol { Name: "Length", IsStatic: false } property
		&& IsStringBuilder(property.ContainingType) && bindings.Of(property) is not null;

	/// <summary>
	/// A write of the <c>Length</c> of a <c>StringBuilder</c>, <c>b.Length = n</c>, a compound assignment of it, or
	/// <c>++</c> or <c>--</c> of it: <c>SetLength</c> of the feature string_builder_members with the new length, which
	/// gives it. <paramref name="op"/> and <paramref name="value"/> are the operator and its operand of the new length, or
	/// null for a plain assignment of <paramref name="value"/>. A compound assignment reads the builder twice, so the
	/// builder has no side effect. <paramref name="givesOld"/> is a postfix step, whose value is the old length, so its
	/// value is not read.
	/// </summary>
	private Expr LowerBuilderLengthWrite(ExpressionSyntax syntax, ExpressionSyntax target, BinaryOp? op, Func<Expr> value, bool givesOld)
	{
		var access = (MemberAccessExpressionSyntax)Unwrap(target);
		var property = (IPropertySymbol)_model.GetSymbolInfo(access).Symbol!;
		if (givesOld && syntax.Parent is not ExpressionStatementSyntax && !(syntax.Parent is ForStatementSyntax loop && loop.Incrementors.Contains(syntax)))
		{
			Report(syntax, "binding", "A postfix ++ or -- of the Length of a StringBuilder is a statement of its own, because the output gives the new length.");
			return Zero;
		}

		if (op is not null && !IsPure(access.Expression))
		{
			Report(access.Expression, "binding", "The StringBuilder whose Length this assignment writes is read twice in the output, so it has no side effect.");
			return Zero;
		}

		var builder = LowerValue(access.Expression);
		var length = op is { } binary ? new Binary(binary, LowerBound(access, property, builder, [], bindings.Of(property)!, IrType.Int), value(), false, IrType.Int) : value();
		var number = Compilation.GetSpecialType(SpecialType.System_Int32);
		return FeatureMethod(StringBuilderMembersFeature, "StringBuilder.Length", "SetLength", number, [property.ContainingType, number], [builder, length], syntax);
	}

	private static bool IsStringBuilder(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "StringBuilder", ContainingNamespace: { Name: "Text", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// <c>StringBuilder.Append</c> of a span of chars, as <c>Append</c> of the span's text: a string or <c>AsSpan</c> of a
	/// string is that string or its <c>Substring</c>, and another span is <c>new string(span)</c>.
	/// </summary>
	private Expr LowerAppendOfSpan(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var append = method.ContainingType.GetMembers("Append").OfType<IMethodSymbol>().FirstOrDefault(other => other.Parameters is [{ Type.SpecialType: SpecialType.System_String }]);
		if (append is null || bindings.Of(append) is not { } bound || invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var chars }])
		{
			Report(invocation, "call", "StringBuilder.Append of a span of chars takes one span, without a name, and appends its text as Append of a string does.");
			return Zero;
		}

		var receiver = Receiver(invocation.Expression);
		var text = SpanText(chars) ?? StringOfSpan(SpanOf(chars));
		return LowerBound(invocation, append, receiver, [text], bound, Map(method.ReturnType, invocation));
	}

	/// <summary>
	/// A read of an indexer of .NET with a binding, as <c>builder[i]</c> of a <c>StringBuilder</c>. An index from the end,
	/// <c>builder[^1]</c>, reads the property <c>Length</c> of its binding, so the object is written twice and has no side
	/// effect.
	/// </summary>
	private Expr LowerBoundIndexer(ElementAccessExpressionSyntax element, IPropertySymbol indexer, ExpressionSyntax index, IReadOnlyDictionary<string, Binding> bound)
	{
		if (IsWrittenThrough(element) || (element.Parent is AssignmentExpressionSyntax { Left: var written } && written == element)
			|| element.Parent is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression }
			|| element.Parent is PostfixUnaryExpressionSyntax)
		{
			Report(element, "binding", $"The indexer of {indexer.ContainingType.Name} has a binding, which reads an element. An element of it is not written, stepped or passed by ref.");
			return Zero;
		}

		var receiver = LowerValue(element.Expression);
		Expr at;
		if (index is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd)
		{
			if (indexer.ContainingType.GetMembers("Length").OfType<IPropertySymbol>().FirstOrDefault() is not { } length || bindings.Of(length) is not { } lengthBound)
			{
				Report(element, "expression", $"An index from the end of {indexer.ContainingType.Name} reads its Length, which has no binding.");
				return Zero;
			}

			if (!IsPure(element.Expression))
				Report(element.Expression, "expression", "The collection of an index from the end is written twice in the output, so it has no side effect.");
			at = Subtract(LowerBound(element, length, receiver, [], lengthBound, IrType.Int), LowerValue(fromEnd.Operand));
		}
		else
		{
			at = LowerValue(index);
		}

		return LowerBound(element, indexer, receiver, [at], bound, Map(indexer.Type, element));
	}

	private static Intrinsic StringOfSpan(Triple span) => new(IntrinsicKind.StringOf, [span.Array, span.Offset, span.Count], IrType.String);

	/// <summary>
	/// <c>string.Create(CultureInfo.InvariantCulture, $"...")</c>, which is the interpolated string. Its holes are those of
	/// any interpolation. <c>string.Create</c> of a <c>SpanAction</c> or of a buffer is refused.
	/// </summary>
	private Expr LowerStringCreate(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Parameters is [var provider, { RefKind: RefKind.Ref }] && FixedOf(provider) == Fixed.Provider
			&& invocation.ArgumentList.Arguments is [{ NameColon: null, Expression: var culture }, { NameColon: null, Expression: var text }]
			&& Unwrap(text) is InterpolatedStringExpressionSyntax interpolation)
		{
			CheckFixed(method, provider, culture, invocation);
			return LowerInterpolation(interpolation);
		}

		Report(
			invocation, "call",
			"string.Create takes CultureInfo.InvariantCulture and an interpolated string. Its SpanAction writes the chars through a span that a lambda takes, which has no lowering, and so does a buffer of its own. Write the string with a StringBuilder, new string of an array of chars, or an interpolation.");
		return Zero;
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

	/// <summary>
	/// <c>text.GetHashCode()</c>, <c>string.GetHashCode(text)</c> and <c>string.GetHashCode(span)</c>, the hash of the
	/// UTF-16 units that <c>StringComparer.Ordinal.GetHashCode</c> is. .NET's hash differs from one process to the next, so
	/// no result depends on its value, and each target's is the feature's. A span of chars is hashed as its string, and a
	/// span of a whole string, as <c>string.GetHashCode(text)</c> binds to, as the string.
	/// </summary>
	private Expr LowerStringHash(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var stringType = Compilation.GetSpecialType(SpecialType.System_String);
		Expr text;
		if (method is { IsStatic: false, Parameters: [] })
		{
			text = Receiver(invocation.Expression);
		}
		else if (method is { IsStatic: true, Parameters: [{ Type: var hashed }] } && invocation.ArgumentList.Arguments is [{ NameColon: null, Expression: var argument }])
		{
			if (IsCharSpan(hashed) && StringOf(argument) is { } whole)
			{
				text = LowerValue(whole);
			}
			else if (IsCharSpan(hashed))
			{
				var span = SpanOf(argument);
				text = new Intrinsic(IntrinsicKind.StringOf, [span.Array, span.Offset, span.Count], IrType.String);
			}
			else
			{
				text = LowerValue(argument);
			}
		}
		else
		{
			Report(invocation, "call", "string.GetHashCode takes no comparison. Its hash is the one of the string's UTF-16 units, as StringComparer.Ordinal gives it.");
			return Zero;
		}

		return FeatureMethod(HashCodeCombineFeature, "string.GetHashCode", "Hash", method.ReturnType, [stringType], [text], invocation);
	}
}
