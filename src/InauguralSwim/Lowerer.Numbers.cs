using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string IntParseFeature = "int_parse";
	private const string NumberFormatFeature = "number_format";
	private const string MathRoundFeature = "math_round";
	private const string BigIntegerDivRemFeature = "big_integer_div_rem";
	private const string EnumTextFeature = "enum_text";
	private const string CheckedMathFeature = "checked_math";

	/// <summary>
	/// A call of a member of a number or an enum that no binding writes, because it takes a style, a span, a format or a
	/// mode, or is of a uint: <c>Parse</c> and <c>TryParse</c> of an int or a uint, <c>TryFormat</c> of an int, a uint or a
	/// long, <c>ToString</c> of an int with a format, <c>Math.Round</c> with a <c>MidpointRounding</c>, and
	/// <c>ToString</c> and <c>GetHashCode</c> of an enum, and <c>BigInteger.DivRem</c> with an out remainder. Null for any
	/// other member.
	/// </summary>
	private Expr? LowerNumber(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var owner = method.ContainingType;
		return method.Name switch
		{
			"Parse" or "TryParse" when owner.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_UInt16 => ParseInteger(invocation, method),
			"TryFormat" when owner.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 => FormatInteger(invocation, method),
			"ToString" when owner.SpecialType == SpecialType.System_Int32 && method.Parameters is [{ Type.SpecialType: SpecialType.System_String }, ..] => IntegerText(invocation, method),
			"Round" when IsSystemType(owner, "Math") && method.Parameters.Any(parameter => IsMidpointRounding(parameter.Type)) => RoundInMode(invocation, method),
			"ToString" or "GetHashCode" when owner.SpecialType == SpecialType.System_Enum => EnumMember(invocation, method),
			"DivRem" when IsBigInteger(owner) => BigIntegerDivRem(invocation, method),
			_ => null,
		};
	}

	private static bool IsMidpointRounding(ITypeSymbol type) => type is INamedTypeSymbol named && IsSystemType(named, "MidpointRounding");

	private static bool IsNumberStyles(ITypeSymbol type) =>
		type is { Name: "NumberStyles", ContainingNamespace: { Name: "Globalization", ContainingNamespace.Name: "System" } };

	/// <summary>
	/// The argument of each parameter of a call, by the parameter's ordinal, or null where the call leaves it out. Null, and
	/// refused with the rule <c>call</c>, when a named argument is out of the parameters' order, because the output
	/// evaluates the arguments in that order.
	/// </summary>
	private ExpressionSyntax?[]? GivenArguments(InvocationExpressionSyntax invocation, IMethodSymbol method, string name)
	{
		var given = new ExpressionSyntax?[method.Parameters.Length];
		var last = -1;
		foreach (var (argument, index) in invocation.ArgumentList.Arguments.Select((argument, index) => (argument, index)))
		{
			var ordinal = argument.NameColon is { } named ? method.Parameters.FirstOrDefault(parameter => parameter.Name == named.Name.Identifier.Text)?.Ordinal ?? -1 : index;
			if (ordinal <= last || ordinal >= given.Length)
			{
				Report(invocation, "call", $"{name} takes its values in the order of its parameters.");
				return null;
			}

			given[ordinal] = argument.Expression;
			last = ordinal;
		}

		return given;
	}

	/// <summary>
	/// <c>Parse</c> and <c>TryParse</c> of an int, a uint or a ushort of a string or a span of chars,
	/// with a constant style of the white space and the sign, or of the white space and the hexadecimal digits, or a
	/// conditional of two such styles, and the invariant culture. They call the feature int_parse with the bits of the
	/// style, and TryParse's out value is an array of one element. An int of a string with <c>NumberStyles.Integer</c>
	/// calls the methods without a style, as the bindings of the overloads without one do.
	/// </summary>
	private Expr ParseInteger(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var (isUInt, suffix) = method.ContainingType.SpecialType switch
		{
			SpecialType.System_UInt32 => (true, "UInt"),
			SpecialType.System_UInt16 => (true, "UShort"),
			_ => (false, ""),
		};
		var name = $"{Display(method.ContainingType)}.{method.Name}";
		if (GivenArguments(invocation, method, name) is not { } given)
			return Zero;
		var parameters = method.Parameters;
		var text = parameters[0].Type;
		var isSpan = IsCharSpan(text);
		if (text.SpecialType != SpecialType.System_String && !isSpan)
		{
			Report(invocation, "call", $"{name} parses a string or a span of chars. A span of UTF-8 bytes has no lowering.");
			return Zero;
		}

		if (parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Provider) is { } provider)
			CheckFixed(method, provider, given[provider.Ordinal], invocation);
		Expr styles = new Literal((int)NumberStyles.Integer, IrType.Int);
		if (parameters.FirstOrDefault(parameter => IsNumberStyles(parameter.Type)) is { } style)
		{
			const int signed = (int)(NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign);
			const int hex = (int)NumberStyles.HexNumber;
			Literal? Taken(object? constant) =>
				constant is int bits && ((bits & ~signed) == 0 || ((bits & ~hex) == 0 && (bits & (int)NumberStyles.AllowHexSpecifier) != 0)) ? new Literal(bits, IrType.Int) : null;
			Literal? Constant(ExpressionSyntax syntax) => _model.GetConstantValue(syntax) is { HasValue: true } known ? Taken(known.Value) : null;
			var value = given[style.Ordinal];
			Expr? taken = value is null ? Taken(style.ExplicitDefaultValue) : Constant(value);
			if (taken is null && value is not null && Unwrap(value) is ConditionalExpressionSyntax choice && Constant(choice.WhenTrue) is { } whenTrue && Constant(choice.WhenFalse) is { } whenFalse)
				taken = new Conditional(LowerValue(choice.Condition), whenTrue, whenFalse, IrType.Int);
			if (taken is null)
			{
				Report(
					(SyntaxNode?)value ?? invocation, "call",
					$"{name} parses with a constant NumberStyles of AllowLeadingWhite, AllowTrailingWhite and AllowLeadingSign, as None and Integer are, or of the white space and AllowHexSpecifier, as HexNumber is, or a conditional of two of them. Another style has no lowering.");
				return Zero;
			}

			styles = taken;
		}

		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		List<ITypeSymbol> types = [];
		List<Expr> arguments = [];
		List<Triple> spans = [];
		if (isSpan)
		{
			var span = KindedSpanOf(given[0]!);
			spans.Add(span);
			arguments.AddRange([span.Array, span.Offset, span.Count]);
			types.Add(Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char)));
		}
		else
		{
			arguments.Add(LowerValue(given[0]!));
			types.Add(text);
		}

		if (isUInt || isSpan || styles is not Literal { Value: (int)NumberStyles.Integer })
		{
			arguments.Add(styles);
			types.Add(intType);
		}

		if (method.Name == "TryParse")
		{
			arguments.Add(OutArgument(given[^1]!, parameters[^1]));
			types.Add(parameters[^1].Type);
		}

		return Dispatched(spans, arguments, (given, kinded) => WithTextBody(FeatureMethod(IntParseFeature, name, method.Name + suffix, method.ReturnType, types, given, invocation), kinded));
	}

	/// <summary>
	/// <c>TryFormat</c> of an int, a uint or a long into a span of chars, without a format and with the invariant culture or
	/// none, which calls the feature number_format with the span. Its out value is an array of one element.
	/// </summary>
	private Expr FormatInteger(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var name = $"{Display(method.ContainingType)}.TryFormat";
		if (GivenArguments(invocation, method, name) is not { } given)
			return Zero;
		var parameters = method.Parameters;
		if (parameters is not [{ Type: var destination }, { RefKind: RefKind.Out }, ..] || !IsSpan(destination) || ((INamedTypeSymbol)destination).TypeArguments[0].SpecialType != SpecialType.System_Char)
		{
			Report(invocation, "call", $"{name} writes into a span of chars. A span of UTF-8 bytes has no lowering.");
			return Zero;
		}

		foreach (var parameter in parameters.Skip(2))
		{
			var value = given[parameter.Ordinal];
			if (value is null || value.IsKind(SyntaxKind.DefaultLiteralExpression) || value is DefaultExpressionSyntax)
				continue;
			if (FixedOf(parameter) == Fixed.Provider)
			{
				CheckFixed(method, parameter, value, invocation);
			}
			else if (_model.GetConstantValue(value) is not { HasValue: true, Value: "" })
			{
				Report(value, "format", $"{name} writes the digits without a format, as the subset does. A format has no lowering.");
				return Zero;
			}
		}

		var receiver = Receiver(invocation.Expression);
		var span = SpanOf(given[0]!);
		var chars = Compilation.GetTypeByMetadataName("System.Span`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char));
		return FeatureMethod(
			NumberFormatFeature, name, method.ContainingType.SpecialType == SpecialType.System_UInt32 ? "TryFormatUInt" : "TryFormat", method.ReturnType, [method.ContainingType, chars, parameters[1].Type],
			[receiver, span.Array, span.Offset, span.Count, OutArgument(given[1]!, parameters[1])], invocation);
	}

	/// <summary>
	/// <c>ToString</c> of an int with a constant format of <c>D</c> or <c>X</c>, either case, and a count of digits up to 99,
	/// or null or empty, as <c>ToString()</c> is, which call the feature number_format.
	/// </summary>
	private Expr IntegerText(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (GivenArguments(invocation, method, "int.ToString") is not { } given)
			return Zero;
		if (method.Parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Provider) is { } provider)
			CheckFixed(method, provider, given[provider.Ordinal], invocation);
		var format = given[0];
		var text = format is null ? "" : _model.GetConstantValue(format) is { HasValue: true, Value: var known } ? known as string ?? "" : null;
		if (text is not null && IntFormatText(Receiver(invocation.Expression), text, invocation) is { } formatted)
			return formatted;
		Report(
			(SyntaxNode?)format ?? invocation, "format",
			"int.ToString takes a constant format of D or X, in either case, with a count of digits up to 99. Another format has no lowering.");
		return Zero;
	}

	/// <summary>
	/// The text of an int with a format of <c>D</c> or <c>X</c>, either case, and a count of digits up to 99, or an empty
	/// one, which calls the feature number_format. Null for another format.
	/// </summary>
	private Expr? IntFormatText(Expr value, string text, SyntaxNode at)
	{
		var digits = 0;
		if (text.Length > 0 && ("DdXx".IndexOf(text[0], StringComparison.Ordinal) < 0 || text.Length > 3
			|| (text.Length > 1 && !int.TryParse(text.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out digits))))
			return null;
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var stringType = Compilation.GetSpecialType(SpecialType.System_String);
		var count = new Literal(digits, IrType.Int);
		return text is ['X' or 'x', ..]
			? FeatureMethod(NumberFormatFeature, "int.ToString", "ToHex", stringType, [intType, intType, Compilation.GetSpecialType(SpecialType.System_Boolean)], [value, count, new Literal(text[0] == 'X', IrType.Bool)], at)
			: FeatureMethod(NumberFormatFeature, "int.ToString", "ToDecimal", stringType, [intType, intType], [value, count], at);
	}

	/// <summary>
	/// <c>Math.Round(d, mode)</c> and <c>Math.Round(d, digits, mode)</c> of a double and a constant
	/// <c>MidpointRounding</c>, which call <c>RoundIn</c> of the feature math_round with the mode's value.
	/// </summary>
	private Expr RoundInMode(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (GivenArguments(invocation, method, "Math.Round") is not { } given)
			return Zero;
		if (method.Parameters[0].Type.SpecialType != SpecialType.System_Double)
		{
			Report(invocation, "call", $"Math.Round of a {Display(method.Parameters[0].Type)} has no lowering. It rounds a double.");
			return Zero;
		}

		var mode = method.Parameters.First(parameter => IsMidpointRounding(parameter.Type));
		if (_model.GetConstantValue(given[mode.Ordinal]!) is not { HasValue: true, Value: int rounding })
		{
			Report(given[mode.Ordinal]!, "call", "Math.Round takes a constant MidpointRounding.");
			return Zero;
		}

		var value = LowerValue(given[0]!);
		var digits = method.Parameters.Length == 3 ? LowerValue(given[1]!) : Zero;
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		return FeatureMethod(
			MathRoundFeature, "Math.Round", "RoundIn", method.ReturnType, [method.ReturnType, intType, intType], [value, digits, new Literal(rounding, IrType.Int)], invocation);
	}

	/// <summary>
	/// <c>ToString()</c> and <c>GetHashCode()</c> of an enum of the sources whose values are ints, as an enum of int, byte or
	/// ushort is. Its hash is its value, as .NET's is. Its text is <see cref="EnumText"/>'s. In <c>e?.ToString()</c> of a
	/// nullable enum, the value is the one that <c>?.</c> read.
	/// </summary>
	private Expr EnumMember(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var (target, enumType) = invocation.Expression switch
		{
			MemberAccessExpressionSyntax { Expression: var operand } => (operand, _model.GetTypeInfo(operand).Type),
			MemberBindingExpressionSyntax when _conditional is not null =>
				(null, _conditionalType is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } ? inner : _conditionalType),
			_ => (null, null),
		};
		if (enumType is null || method.Parameters.Length != 0
			|| enumType is not INamedTypeSymbol { TypeKind: TypeKind.Enum } type || !IsSource(type))
		{
			Report(invocation, "call", $"Enum.{method.Name} of these parameters has no lowering. ToString() and GetHashCode() of an enum of the sources are.");
			return Zero;
		}

		if (!IsIntEnum(type, method.Name, invocation, "call"))
			return Zero;
		var value = target is null ? _conditional! : LowerValue(target);
		return method.Name == "GetHashCode" ? value : EnumText(value, type, invocation, "call");
	}

	/// <summary>Whether an enum's values are ints, as those of an enum of int, byte or ushort are, or refused with <paramref name="rule"/>.</summary>
	private bool IsIntEnum(INamedTypeSymbol type, string what, SyntaxNode at, string rule)
	{
		if (type.EnumUnderlyingType?.SpecialType is SpecialType.System_Int32 or SpecialType.System_Byte or SpecialType.System_UInt16)
			return true;
		Report(at, rule, $"{what} of an enum of {Display(type.EnumUnderlyingType!)} has no lowering. It is of an enum of int, byte or ushort, whose values are ints.");
		return false;
	}

	/// <summary>
	/// The text of a value of an enum of the sources whose values are ints, as <c>ToString()</c> writes it: the name of its
	/// value, as a conditional of each name in the order the enum declares them, and the digits of a value without one. A
	/// constant is its name or its digits.
	/// A value that is not a name or a constant, which the conditional would read again for each name, and a value of an
	/// enum with <c>[Flags]</c>, whose text joins the names of its set flags, call the feature enum_text with the values and
	/// the names of the enum. An enum of two names of one value, which .NET may give either of, is refused with
	/// <paramref name="rule"/>.
	/// </summary>
	private Expr EnumText(Expr value, INamedTypeSymbol type, SyntaxNode at, string rule)
	{
		var names = type.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue)
			.Select(field => (field.Name, Value: System.Convert.ToInt32(field.ConstantValue, CultureInfo.InvariantCulture))).ToList();
		if (names.GroupBy(name => name.Value).FirstOrDefault(group => group.Count() > 1) is { } shared)
		{
			Report(at, rule, $"The text of the enum {type.Name} has no lowering, because {string.Join(" and ", shared.Select(name => name.Name))} are names of one value, which .NET may give either of. Give each value one name.");
			return new Literal("", IrType.String);
		}

		var flags = type.GetAttributes().Any(attribute => attribute.AttributeClass is { Name: "FlagsAttribute" } flagsAttribute && IsSystemType(flagsAttribute, "FlagsAttribute"));
		if (!flags && value is Literal { Value: int constant })
			return new Literal(names.FindIndex(name => name.Value == constant) is var named and >= 0 ? names[named].Name : constant.ToString(CultureInfo.InvariantCulture), IrType.String);
		var stringType = Compilation.GetSpecialType(SpecialType.System_String);
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		if (flags || !IsName(value))
		{
			var sorted = names.OrderBy(name => unchecked((uint)name.Value)).ToList();
			var intArray = Compilation.CreateArrayTypeSymbol(intType);
			var stringArray = Compilation.CreateArrayTypeSymbol(stringType);
			return FeatureMethod(
				EnumTextFeature, "Enum.ToString", flags ? "Flags" : "Name", stringType, [intType, intArray, stringArray],
				[value, new ArrayLiteral([.. sorted.Select(name => (Expr)new Literal(name.Value, IrType.Int))], Map(intArray, at)),
				new ArrayLiteral([.. sorted.Select(name => (Expr)new Literal(name.Name, IrType.String))], Map(stringArray, at))], at);
		}

		var text = FeatureMethod(NumberFormatFeature, "Enum.ToString", "ToDecimal", stringType, [intType, intType], [value, Zero], at);
		for (var i = names.Count - 1; i >= 0; i--)
			text = new Conditional(new Binary(BinaryOp.Equal, value, new Literal(names[i].Value, IrType.Int), false, IrType.Bool), new Literal(names[i].Name, IrType.String), text, IrType.String);
		return text;
	}

	/// <summary>
	/// <c>checked(e)</c>: <c>e</c>, whose <c>+</c>, <c>-</c> and <c>*</c> of ints and <c>+</c> and <c>-</c> of longs call
	/// the feature checked_math, which throws <c>OverflowException</c> where the result is past the type, as .NET does.
	/// Another operation that checked makes throw, as <c>*</c> of longs, arithmetic of another integer type, <c>-</c> of an int, <c>++</c>, <c>--</c>, a compound assignment
	/// and a cast to an integer type, is refused with the rule <c>expression</c>, and so is a lambda in it.
	/// </summary>
	private Expr LowerChecked(CheckedExpressionSyntax syntax)
	{
		foreach (var node in syntax.Expression.DescendantNodesAndSelf(node => node is not CheckedExpressionSyntax))
		{
			if (CheckedRefusal(node) is { } reason)
			{
				Report(node, "expression", $"{reason} Write the test of the bounds in the subset, or leave the arithmetic outside checked.");
				return Zero;
			}
		}

		var (wasChecked, wasUnchecked) = (_checked, _unchecked);
		(_checked, _unchecked) = (true, 0);
		var value = LowerValue(syntax.Expression);
		(_checked, _unchecked) = (wasChecked, wasUnchecked);
		return value;
	}

	/// <summary>Why checked has no lowering of a node in it, or null when it lowers it.</summary>
	private string? CheckedRefusal(SyntaxNode node)
	{
		bool IsInteger(ITypeSymbol? type) =>
			Underlying(type)?.SpecialType is SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
				or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Char;
		switch (node)
		{
			case AnonymousFunctionExpressionSyntax:
				return "A lambda in checked has no lowering.";
			case BinaryExpressionSyntax binary when binary.Kind() is SyntaxKind.AddExpression or SyntaxKind.SubtractExpression or SyntaxKind.MultiplyExpression
				&& _model.GetTypeInfo(binary).Type is var type && IsInteger(type) && type!.SpecialType != SpecialType.System_Int32
				&& !(type.SpecialType == SpecialType.System_Int64 && !binary.IsKind(SyntaxKind.MultiplyExpression)):
				return $"Checked {binary.OperatorToken.Text} of a {Display(type)} has no lowering. checked takes +, - and * of ints, and + and - of longs.";
			case PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax when node.Kind() is not (SyntaxKind.LogicalNotExpression or SyntaxKind.SuppressNullableWarningExpression or SyntaxKind.BitwiseNotExpression or SyntaxKind.UnaryPlusExpression)
				&& IsInteger(_model.GetTypeInfo(node).Type):
				return "-, ++ and -- in checked have no lowering. checked takes +, - and * of ints, and + and - of longs.";
			case AssignmentExpressionSyntax assignment when !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) && IsInteger(_model.GetTypeInfo(assignment).Type):
				return "A compound assignment in checked has no lowering. checked takes +, - and * of ints, and + and - of longs.";
			case CastExpressionSyntax cast when IsInteger(_model.GetTypeInfo(cast).Type) && _model.GetTypeInfo(cast.Expression).Type is { } from
				&& (IsInteger(from) || from.SpecialType is SpecialType.System_Double or SpecialType.System_Single or SpecialType.System_Decimal)
				&& !SymbolEqualityComparer.Default.Equals(Underlying(from), Underlying(_model.GetTypeInfo(cast).Type)):
				return "A cast to an integer type in checked has no lowering. checked takes +, - and * of ints, and + and - of longs.";
			default:
				return null;
		}
	}

	/// <summary><c>a + b</c>, <c>a - b</c> or <c>a * b</c> of ints, or <c>a + b</c> or <c>a - b</c> of longs, in checked, a call of the feature checked_math.</summary>
	private Expr CheckedArithmetic(BinaryOp op, Expr left, Expr right, SyntaxNode at)
	{
		var numberType = Compilation.GetSpecialType(left.Type.Kind == Kind.Long ? SpecialType.System_Int64 : SpecialType.System_Int32);
		var name = op switch
		{
			BinaryOp.Add => "Add",
			BinaryOp.Subtract => "Subtract",
			_ => "Multiply",
		};
		return FeatureMethod(CheckedMathFeature, "checked arithmetic", name, numberType, [numberType, numberType], [left, right], at);
	}

	/// <summary>
	/// <c>BigInteger.DivRem(dividend, divisor, out remainder)</c>, which calls the feature big_integer_div_rem. Its out
	/// value is an array of one element. The overload that returns a tuple has no lowering.
	/// </summary>
	private Expr BigIntegerDivRem(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Parameters is not [_, _, { RefKind: RefKind.Out }] || GivenArguments(invocation, method, "BigInteger.DivRem") is not { } given)
		{
			if (method.Parameters.Length != 3)
				Report(invocation, "call", "BigInteger.DivRem gives its remainder in an out parameter. The overload that returns a tuple has no lowering.");
			return Zero;
		}

		var parameters = method.Parameters;
		return FeatureMethod(
			BigIntegerDivRemFeature, "BigInteger.DivRem", "DivRem", method.ReturnType, [.. parameters.Select(parameter => parameter.Type)],
			[LowerValue(given[0]!), LowerValue(given[1]!), OutArgument(given[2]!, parameters[2])], invocation);
	}
}
