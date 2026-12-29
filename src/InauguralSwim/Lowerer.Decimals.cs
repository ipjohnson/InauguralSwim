using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>decimal</c>, which the readonly struct of the feature <c>decimal</c> replaces in every
/// target: its constants, its widening from an integer, its casts to an int and a long, its operators, which C# calls
/// built in, its patterns of a constant, and the members of it that take a style, a culture, a format or a
/// <c>MidpointRounding</c>. Its other members are the struct's of the same names, as of any replaced struct.
/// docs/subset/numbers.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private const string DecimalFeature = "decimal";

	/// <summary>The bits of <c>NumberStyles</c> that the feature reads: the white space at either end, a leading sign and a point.</summary>
	private const int DecimalStyles = (int)(NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint);

	private static bool IsDecimal(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Decimal;

	private INamedTypeSymbol DecimalType => Compilation.GetSpecialType(SpecialType.System_Decimal);

	/// <summary>
	/// A constant decimal, as the struct made by its internal constructor of the coefficient's parts of nine digits, the
	/// scale and the sign, so the output computes nothing to make it.
	/// </summary>
	private Expr DecimalConstant(decimal value, SyntaxNode at)
	{
		if (StructFeature(DecimalType) is not { } feature)
		{
			MapReplacedStruct(DecimalType, at);
			return Zero;
		}

		var bits = decimal.GetBits(value);
		var coefficient = new decimal(bits[0], bits[1], bits[2], false, 0);
		var parts = new List<Expr>();
		for (var i = 0; i < 4; i++)
		{
			parts.Add(new Literal((int)(coefficient % 1_000_000_000m), IrType.Int));
			coefficient = decimal.Truncate(coefficient / 1_000_000_000m);
		}

		var constructor = feature.InstanceConstructors.First(made => made.DeclaredAccessibility == Accessibility.Internal && made.Parameters.Length == 6);
		return new New(Owner(feature, at), Signature(constructor), [.. parts, new Literal((bits[3] >> 16) & 0xFF, IrType.Int), new Literal(bits[3] < 0, IrType.Bool)], MapReplacedStruct(DecimalType, at));
	}

	/// <summary>
	/// An int, a char, a uint or a long widened to a decimal, as C# widens it implicitly or by a cast: a constant is the
	/// decimal of its value, and another value the struct's constructor of an int or of a long.
	/// </summary>
	private Expr WidenToDecimal(Expr value, SyntaxNode at)
	{
		switch (value)
		{
			case Literal { Value: int number }:
				return DecimalConstant(number, at);
			case Literal { Value: char unit }:
				return DecimalConstant(unit, at);
			case Literal { Value: long number }:
				return DecimalConstant(number, at);
			case Literal { Value: uint number }:
				return DecimalConstant(number, at);
		}

		if (value.Type.IsNullableValue)
		{
			Report(at, "nullable", "A nullable value converts to another type only once it is read with Value, GetValueOrDefault or ??.");
			return value;
		}

		if (StructFeature(DecimalType) is not { } feature)
		{
			MapReplacedStruct(DecimalType, at);
			return Zero;
		}

		var argument = value.Type.Kind == Kind.UInt ? new Convert(Conversion.UIntToLong, value, IrType.Long) : value;
		var parameter = argument.Type.Kind == Kind.Long ? SpecialType.System_Int64 : SpecialType.System_Int32;
		var constructor = feature.InstanceConstructors.First(made => made.DeclaredAccessibility == Accessibility.Public && made.Parameters is [{ Type.SpecialType: var type }] && type == parameter);
		return new New(Owner(feature, at), Signature(constructor), [argument], MapReplacedStruct(DecimalType, at));
	}

	/// <summary>
	/// A cast to or from a decimal: of an int, a char, a uint or a long to a decimal, which widens it, and of a decimal to
	/// an int or a long, which truncates it and throws OverflowException out of range, as the struct's <c>ToInt32</c> and
	/// <c>ToInt64</c> do. Null for a cast of other types. A cast between a decimal and a double or another integer is
	/// refused with the rule <c>expression</c>.
	/// </summary>
	private Expr? LowerDecimalCast(CastExpressionSyntax cast, Expr operand)
	{
		var castType = _model.GetTypeInfo(cast).Type;
		var operandType = _model.GetTypeInfo(cast.Expression).Type;
		if (IsDecimal(castType))
		{
			if (IsDecimal(operandType))
				return operand;
			if (operand.Type.Kind is Kind.Int or Kind.Char or Kind.UInt or Kind.Long && Narrowing(Underlying(operandType)) is null)
				return WidenToDecimal(operand, cast);
			Report(cast, "expression", $"A cast of a {(operandType is null ? "?" : Display(operandType))} to decimal has no lowering. A decimal is made from an int or a long, a constant, or decimal.Parse.");
			return Zero;
		}

		if (!IsDecimal(operandType))
			return null;
		var method = castType?.SpecialType switch
		{
			SpecialType.System_Int32 => "ToInt32",
			SpecialType.System_Int64 => "ToInt64",
			_ => null,
		};
		if (method is null)
		{
			Report(cast, "expression", $"A cast of a decimal to {cast.Type} has no lowering. A decimal is cast to an int or a long.");
			return Zero;
		}

		return DecimalCall(method, [operand], cast);
	}

	/// <summary>A call of a static method of the feature's struct, of its name and count of parameters.</summary>
	private Expr DecimalCall(string name, IReadOnlyList<Expr> arguments, SyntaxNode at)
	{
		if (StructFeature(DecimalType) is not { } feature)
		{
			MapReplacedStruct(DecimalType, at);
			return Zero;
		}

		var method = feature.GetMembers(name).OfType<IMethodSymbol>().First(found => found.IsStatic && found.Parameters.Length == arguments.Count);
		return new Call(null, Owner(feature, at), method.Name, arguments, false, Map(method.ReturnType, at), Signature(method));
	}

	/// <summary>
	/// A comparison of a value with a constant of a pattern of a decimal, as <c>d is 1.5m</c> or <c>d is &gt; 0m</c>, as a
	/// call of the struct's static method named after the operator, or null when the constant is not a decimal.
	/// </summary>
	private Expr? DecimalPatternTest(BinaryOp op, Expr value, ExpressionSyntax constant)
	{
		if (!IsDecimal(_model.GetTypeInfo(constant).ConvertedType))
			return null;
		var name = op switch
		{
			BinaryOp.Less => "LessThan",
			BinaryOp.LessOrEqual => "LessThanOrEqual",
			BinaryOp.Greater => "GreaterThan",
			BinaryOp.GreaterOrEqual => "GreaterThanOrEqual",
			_ => "Equality",
		};
		return DecimalCall(name, [value, LowerValue(constant)], constant);
	}

	/// <summary>
	/// A call of a member of <c>decimal</c> that the struct does not declare as it is: <c>Parse</c> and <c>TryParse</c>,
	/// <c>Round</c> with a <c>MidpointRounding</c>, <c>ToString</c> with a culture or a format, and <c>Equals</c> of a
	/// decimal. <c>GetHashCode</c> is refused, because .NET's hash is not the struct's. Null for another member, which is
	/// the struct's member of the same name and parameters, or is refused with the rule <c>call</c> when the struct has none.
	/// </summary>
	private Expr? LowerDecimalCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (!IsDecimal(method.ContainingType))
			return null;
		switch (method.Name)
		{
			case "Parse" or "TryParse":
				return ParseDecimal(invocation, method);
			case "Round" when method.Parameters.Any(parameter => IsMidpointRounding(parameter.Type)):
				return RoundDecimal(invocation, method);
			case "ToString" when method.Parameters.Length > 0:
				return DecimalText(invocation, method);
			case "Equals" when method is { IsStatic: false, Parameters: [{ Type: var other }] } && IsDecimal(other) && invocation.Expression is MemberAccessExpressionSyntax { Expression: var target }:
				return DecimalCall("Equality", [LowerValue(target), LowerValue(invocation.ArgumentList.Arguments[0].Expression)], invocation);
			case "GetHashCode":
				Report(invocation, "call", "decimal.GetHashCode has no lowering, because .NET's hash of a decimal is not the feature's. A decimal is a key of a dictionary or a set as it is.");
				return Zero;
		}

		if (FeatureMember(method) is not null)
			return null;
		Report(
			invocation, "call",
			$"decimal.{method.Name} of these parameters has no lowering. The feature decimal takes Parse and TryParse with the invariant culture, Round, Floor, Ceiling, Truncate, Negate, Add, Subtract, Multiply, Divide, Compare, CompareTo, Equals, ToInt32, ToInt64, GetBits, IsNegative and ToString.");
		return Zero;
	}

	/// <summary>
	/// <c>decimal.Parse</c> and <c>decimal.TryParse</c> of a string or a span of chars with a constant <c>NumberStyles</c>
	/// of the white space at either end, a leading sign and a point, and the invariant culture, which call the struct's
	/// method with the bits of the style. TryParse's out value is an array of one element.
	/// </summary>
	private Expr ParseDecimal(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var name = $"decimal.{method.Name}";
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

		if (parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Provider) is not { } provider)
		{
			Report(invocation, "culture", $"{name} parses with CultureInfo.InvariantCulture, as every target does. Give it the culture.");
			return Zero;
		}

		CheckFixed(method, provider, given[provider.Ordinal], invocation);
		var style = parameters.FirstOrDefault(parameter => IsNumberStyles(parameter.Type));
		var value = style is null ? null : given[style.Ordinal];
		var bits = style is null ? (int)NumberStyles.Number : value is null ? style.ExplicitDefaultValue : _model.GetConstantValue(value) is { HasValue: true } known ? known.Value : null;
		if (bits is not int styles || (styles & ~DecimalStyles) != 0)
		{
			Report(
				(SyntaxNode?)value ?? invocation, "call",
				$"{name} parses with a constant NumberStyles of AllowLeadingWhite, AllowTrailingWhite, AllowLeadingSign and AllowDecimalPoint. Thousands, a trailing sign, parentheses, a currency, an exponent and NumberStyles.Number, the default, have no lowering.");
			return Zero;
		}

		if (StructFeature(DecimalType) is not { } feature)
		{
			MapReplacedStruct(DecimalType, invocation);
			return Zero;
		}

		List<Expr> arguments = [];
		List<Triple> spans = [];
		if (isSpan)
		{
			var span = KindedSpanOf(given[0]!);
			spans.Add(span);
			arguments.AddRange([span.Array, span.Offset, span.Count]);
		}
		else
		{
			arguments.Add(LowerValue(given[0]!));
		}

		arguments.Add(new Literal(styles, IrType.Int));
		var isTry = method.Name == "TryParse";
		var target = feature.GetMembers(method.Name).OfType<IMethodSymbol>().First(found => found.IsStatic && found.Parameters.Length == (isTry ? 3 : 2) && IsCharSpan(found.Parameters[0].Type) == isSpan);
		if (isTry)
			arguments.Add(OutArgument(given[^1]!, parameters[^1]));
		var call = new Call(null, Owner(feature, invocation), target.Name, arguments, false, Map(target.ReturnType, invocation), Signature(target));
		return Dispatched(spans, arguments, (given, kinded) => WithTextBody(call with { Arguments = given }, kinded));
	}

	/// <summary>
	/// <c>decimal.Round(d, mode)</c> and <c>decimal.Round(d, decimals, mode)</c> of a constant <c>MidpointRounding</c>,
	/// which call the struct's <c>RoundIn</c> with the mode's value.
	/// </summary>
	private Expr RoundDecimal(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (GivenArguments(invocation, method, "decimal.Round") is not { } given)
			return Zero;
		var mode = method.Parameters.First(parameter => IsMidpointRounding(parameter.Type));
		if (_model.GetConstantValue(given[mode.Ordinal]!) is not { HasValue: true, Value: int rounding } || rounding is < 0 or > 4)
		{
			Report(given[mode.Ordinal]!, "call", "decimal.Round takes a constant MidpointRounding.");
			return Zero;
		}

		var digits = method.Parameters.Length == 3 ? LowerValue(given[1]!) : Zero;
		return DecimalCall("RoundIn", [LowerValue(given[0]!), digits, new Literal(rounding, IrType.Int)], invocation);
	}

	/// <summary>
	/// <c>ToString</c> of a decimal with the invariant culture, a constant format, or both: no format, <c>G</c> without a
	/// count of digits or an empty one, which write every digit, as <c>ToString()</c> does, and the custom format
	/// <c>0</c>, or <c>0.</c> then zeros then <c>#</c>s, which call the struct's <c>ToStringPlaces</c> with the count of
	/// each. A format without a culture writes the invariant culture's text, as <c>ToString()</c> does.
	/// </summary>
	private Expr DecimalText(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (GivenArguments(invocation, method, "decimal.ToString") is not { } given || invocation.Expression is not MemberAccessExpressionSyntax { Expression: var target })
			return Zero;
		if (method.Parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Provider) is { } provider)
			CheckFixed(method, provider, given[provider.Ordinal], invocation);
		var formatParameter = method.Parameters.FirstOrDefault(parameter => parameter.Type.SpecialType == SpecialType.System_String);
		var format = formatParameter is null ? null : given[formatParameter.Ordinal];
		var text = format is null ? "" : _model.GetConstantValue(format) is { HasValue: true, Value: var known } ? known as string ?? "" : null;
		var value = LowerValue(target);
		if (text is "" or "G" or "g")
			return DecimalMethod("ToUtf16String", value, [], invocation);
		if (text is ['0', ..] && (text.Length == 1 || text[1] == '.') && text.Skip(2).SkipWhile(c => c == '0').All(c => c == '#'))
		{
			var places = text.Length > 1 ? text.Length - 2 : 0;
			var least = text.Skip(2).TakeWhile(c => c == '0').Count();
			return DecimalMethod("ToStringPlaces", value, [new Literal(least, IrType.Int), new Literal(places, IrType.Int)], invocation);
		}

		Report(
			(SyntaxNode?)format ?? invocation, "format",
			"decimal.ToString takes a constant format of G, or 0, or 0. then zeros then #s, as 0.00##. Another format has no lowering.");
		return Zero;
	}

	/// <summary>A call of an instance method of the feature's struct on a decimal.</summary>
	private Expr DecimalMethod(string name, Expr receiver, IReadOnlyList<Expr> arguments, SyntaxNode at)
	{
		if (StructFeature(DecimalType) is not { } feature)
		{
			MapReplacedStruct(DecimalType, at);
			return Zero;
		}

		var method = feature.GetMembers(name).OfType<IMethodSymbol>().First(found => !found.IsStatic && found.Parameters.Length == arguments.Count);
		return new Call(receiver, Owner(feature, at), method.Name, arguments, false, Map(method.ReturnType, at), Signature(method));
	}
}
