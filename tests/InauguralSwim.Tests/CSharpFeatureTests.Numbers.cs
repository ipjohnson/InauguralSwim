using System.Globalization;
using System.Numerics;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features of C# of numbers to the members of .NET they replace: int.Parse, int.TryParse, uint.Parse and
/// uint.TryParse of a style, TryFormat and ToString of a format of an int, a uint and a long, Math.Round with digits and a
/// MidpointRounding, Math.Min and Math.Max of longs and uints, BitOperations.PopCount, double.IsInteger, double.Equals,
/// double.IsNegative, checked arithmetic of ints, ushort.Parse, Enum.ToString and
/// Convert.FromBase64String.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>The styles the subset parses with: the white space, the sign and the hexadecimal digits, alone and together.</summary>
	private static readonly NumberStyles[] Styles =
	[
		NumberStyles.None, NumberStyles.AllowLeadingWhite, NumberStyles.AllowTrailingWhite, NumberStyles.AllowLeadingSign,
		NumberStyles.AllowLeadingWhite | NumberStyles.AllowLeadingSign, NumberStyles.Integer, NumberStyles.AllowHexSpecifier, NumberStyles.HexNumber,
	];

	private static readonly MidpointRounding[] Modes =
	[
		MidpointRounding.ToEven, MidpointRounding.AwayFromZero, MidpointRounding.ToZero, MidpointRounding.ToNegativeInfinity, MidpointRounding.ToPositiveInfinity,
	];

	/// <summary>
	/// The feature int_parse gives the result, the value and the exception of int.Parse, int.TryParse, uint.Parse and
	/// uint.TryParse of each style, of a string and of a span, for each text of up to four chars of signs, digits, letters,
	/// white space and others, and for the bounds of an int and a uint in decimal and in hexadecimal.
	/// </summary>
	[VerifyTest]
	public void TheFeatureIntParseOfAStyleGivesTheResultsOfIntAndUIntParse()
	{
		char[] alphabet = [' ', '\t', '-', '+', '0', '1', '9', 'a', 'F', 'g', '\0', ' '];
		var texts = new List<string>
		{
			"2147483647", "2147483648", "-2147483648", "-2147483649", "4294967295", "4294967296", "-0", "-00", "99999999999", "99999999999x",
			" 0042 \0", "1\0 ", "7fffffff", "80000000", "ffffffff", "0ffffffff", "100000000", "FFFFFFFFF ", "00000000000000000001",
		};
		for (var length = 0; length <= 4; length++)
			texts.AddRange(Words(alphabet, length));
		var differ = new List<string>();
		foreach (var style in Styles)
		{
			var styles = (int)style;
			foreach (var text in texts)
			{
				var where = $"({Show(text)}, {style})";
				Same($"int.TryParse{where}", (IntParse.TryParse(text, styles, out var a), a), (int.TryParse(text, style, CultureInfo.InvariantCulture, out var b), b));
				Same($"int.TryParse of a span{where}", (IntParse.TryParse(text.AsSpan(), styles, out var c), c), (int.TryParse(text.AsSpan(), style, CultureInfo.InvariantCulture, out var d), d));
				Same($"int.Parse{where}", Thrown(() => IntParse.Parse(text, styles)), Thrown(() => int.Parse(text, style, CultureInfo.InvariantCulture)));
				Same($"int.Parse of a span{where}", Thrown(() => IntParse.Parse(text.AsSpan(), styles)), Thrown(() => int.Parse(text.AsSpan(), style, CultureInfo.InvariantCulture)));
				Same($"uint.TryParse{where}", (IntParse.TryParseUInt(text, styles, out var e), e), (uint.TryParse(text, style, CultureInfo.InvariantCulture, out var f), f));
				Same($"uint.TryParse of a span{where}", (IntParse.TryParseUInt(text.AsSpan(), styles, out var g), g), (uint.TryParse(text.AsSpan(), style, CultureInfo.InvariantCulture, out var h), h));
				Same($"uint.Parse{where}", Thrown(() => unchecked((int)IntParse.ParseUInt(text, styles))), Thrown(() => unchecked((int)uint.Parse(text, style, CultureInfo.InvariantCulture))));
				Same($"uint.Parse of a span{where}", Thrown(() => unchecked((int)IntParse.ParseUInt(text.AsSpan(), styles))), Thrown(() => unchecked((int)uint.Parse(text.AsSpan(), style, CultureInfo.InvariantCulture))));
			}

			Same($"int.TryParse(null, {style})", (IntParse.TryParse(null, styles, out var n), n), (int.TryParse((string?)null, style, CultureInfo.InvariantCulture, out var m), m));
			Same($"int.Parse(null, {style})", Thrown(() => IntParse.Parse(null!, styles)), Thrown(() => int.Parse((string)null!, style, CultureInfo.InvariantCulture)));
			Same($"uint.TryParse(null, {style})", (IntParse.TryParseUInt(null, styles, out var p), p), (uint.TryParse((string?)null, style, CultureInfo.InvariantCulture, out var q), q));
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));

		void Same<T>(string call, T actual, T expected)
		{
			if (!EqualityComparer<T>.Default.Equals(actual, expected))
				differ.Add($"{call} is {actual}, and .NET gives {expected}.");
		}
	}

	/// <summary>
	/// The feature number_format writes the text of TryFormat of an int, a uint and a long into each length of span, or
	/// gives false and writes nothing when it is too short, and the text of ToString of an int with D, d, X and x and a count.
	/// </summary>
	[VerifyTest]
	public void TheFeatureNumberFormatGivesTheTextOfTryFormatAndToString()
	{
		long[] longs = [long.MinValue, long.MinValue + 1, int.MinValue - 1L, -1000, -10, -9, -1, 0, 1, 9, 10, 99, 100, int.MaxValue + 1L, long.MaxValue];
		var differ = new List<string>();
		foreach (var value in Ints.Concat([-10, 10, 99, 100, -99, 123456789]))
		{
			foreach (var length in Enumerable.Range(0, 13))
			{
				var expected = new char[length];
				var actual = new char[length];
				var given = value.TryFormat(expected, out var expectedCount, default, CultureInfo.InvariantCulture);
				if ((NumberFormat.TryFormat(value, actual, out var count), count, new string(actual)) != (given, expectedCount, new string(expected)))
					differ.Add($"TryFormat({value}) into {length} chars differs.");
				var unsigned = unchecked((uint)value);
				given = unsigned.TryFormat(expected, out expectedCount, default, CultureInfo.InvariantCulture);
				if ((NumberFormat.TryFormatUInt(unsigned, actual, out count), count, new string(actual)) != (given, expectedCount, new string(expected)))
					differ.Add($"TryFormat({unsigned}u) into {length} chars differs.");
			}

			foreach (var format in new[] { "D", "d", "D1", "D5", "d12", "X", "x", "X2", "x4", "X8", "x10" })
			{
				var digits = format.Length == 1 ? 0 : int.Parse(format[1..], CultureInfo.InvariantCulture);
				var text = format[0] is 'D' or 'd' ? NumberFormat.ToDecimal(value, digits) : NumberFormat.ToHex(value, digits, format[0] == 'X');
				if (text != value.ToString(format, CultureInfo.InvariantCulture))
					differ.Add($"ToString({value}, \"{format}\") is {text}, and .NET gives {value.ToString(format, CultureInfo.InvariantCulture)}.");
			}
		}

		foreach (var value in longs)
		{
			foreach (var length in Enumerable.Range(0, 22))
			{
				var expected = new char[length];
				var actual = new char[length];
				var given = value.TryFormat(expected, out var expectedCount, default, CultureInfo.InvariantCulture);
				if ((NumberFormat.TryFormat(value, actual, out var count), count, new string(actual)) != (given, expectedCount, new string(expected)))
					differ.Add($"TryFormat({value}L) into {length} chars differs.");
			}
		}

		foreach (var value in new uint[] { 0, 1, 15, 16, 255, 0x7FFFFFFF, 0x80000000, uint.MaxValue })
		{
			if (NumberFormat.ToHexUInt(value, 2, false) != value.ToString("x2", CultureInfo.InvariantCulture))
				differ.Add($"ToString({value}u, \"x2\") differs.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature number_format gives the text of TryFormat of a long at 2^53, at the ends of the last nine digits and at
	/// each power of ten, one to each side of them, and of longs of each length, for a value of each sign, into a span that
	/// the text fits and into one that is a char short.
	/// </summary>
	[VerifyTest]
	public void TheFeatureNumberFormatGivesTheTextOfALongAtItsLimits()
	{
		const long exact = 9007199254740992;
		var limits = new List<long> { 0, exact, int.MaxValue, uint.MaxValue, exact / 1_000_000_000 * 1_000_000_000, 8388608L * 1_000_000_000, 123456789000000000, long.MaxValue - 1 };
		for (var power = 1L; power <= long.MaxValue / 10; power *= 10)
			limits.Add(power);
		var values = limits.SelectMany(limit => new[] { limit - 1, limit, limit + 1 }).Append(long.MinValue).ToList();
		var random = new Random(53);
		for (var i = 0; i < 100_000; i++)
			values.Add(random.NextInt64() >> random.Next(63));
		for (var high = exact / 1_000_000_000; high > 8_900_000; high -= 7)
			values.AddRange([high * 1_000_000_000, high * 1_000_000_000 - 1]);

		var differ = new List<string>();
		foreach (var value in values.Concat(values.Select(value => unchecked(-value))))
		{
			var text = value.ToString(CultureInfo.InvariantCulture);
			foreach (var length in new[] { text.Length, text.Length - 1 })
			{
				var expected = new char[length];
				var actual = new char[length];
				var given = value.TryFormat(expected, out var expectedCount, default, CultureInfo.InvariantCulture);
				if ((NumberFormat.TryFormat(value, actual, out var count), count, new string(actual)) != (given, expectedCount, new string(expected)))
					differ.Add($"TryFormat({value}L) into {length} chars gives {new string(actual)}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature math_round gives the bits of Math.Round with each count of digits from 0 to 15 and each
	/// MidpointRounding, or throws its exception for a count or a mode out of range.
	/// </summary>
	[VerifyTest]
	public void TheFeatureMathRoundGivesTheBitsOfMathRoundWithDigitsAndAMode()
	{
		var values = Edges.Concat(Doubles).Concat(RandomDoubles(4, 3000)).Concat(RandomDecimals(5, 3000))
			.Concat(Enumerable.Range(-50, 101).SelectMany(half => new[] { half + 0.5, (half + 0.5) / 100, (half + 0.5) / 1000, half * 0.125 + 0.0625 })).ToList();
		var differ = new List<string>();
		foreach (var value in values)
		{
			for (var digits = -1; digits <= 16; digits++)
			{
				if (Outcome(() => MathRound.Round(value, digits)) != Outcome(() => Math.Round(value, digits)))
					differ.Add($"Round({value:R}, {digits}) is {Outcome(() => MathRound.Round(value, digits))}, and Math.Round gives {Outcome(() => Math.Round(value, digits))}.");
				foreach (var mode in Modes.Append((MidpointRounding)5))
				{
					if (Outcome(() => MathRound.RoundIn(value, digits, (int)mode)) != Outcome(() => Math.Round(value, digits, mode)))
						differ.Add($"Round({value:R}, {digits}, {mode}) is {Outcome(() => MathRound.RoundIn(value, digits, (int)mode))}, and Math.Round gives {Outcome(() => Math.Round(value, digits, mode))}.");
				}
			}

			foreach (var mode in Modes)
			{
				if (Bits(MathRound.RoundIn(value, 0, (int)mode)) != Bits(Math.Round(value, mode)))
					differ.Add($"Round({value:R}, {mode}) is {MathRound.RoundIn(value, 0, (int)mode):R}, and Math.Round gives {Math.Round(value, mode):R}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature big_integer_div_rem gives BigInteger.DivRem's quotient and remainder for each sign of the dividend and
	/// the divisor, past 2^64, and throws DivideByZeroException as it does for a divisor of 0.
	/// </summary>
	[VerifyTest]
	public void TheFeatureBigIntegerDivRemGivesTheQuotientAndRemainderOfDivRem()
	{
		var differ = new List<string>();
		BigInteger[] values = [0, 1, -1, 7, -7, 1000, -1000, BigInteger.Pow(2, 64) + 3, -BigInteger.Pow(3, 50), BigInteger.Pow(10, 30) - 1];
		foreach (var dividend in values)
		{
			foreach (var divisor in values)
			{
				if (divisor.IsZero)
				{
					try
					{
						BigIntegerDivRem.DivRem(dividend, divisor, out _);
						differ.Add($"DivRem({dividend}, 0) does not throw.");
					}
					catch (DivideByZeroException)
					{
					}

					continue;
				}

				var quotient = BigIntegerDivRem.DivRem(dividend, divisor, out var remainder);
				var expected = BigInteger.DivRem(dividend, divisor, out var expectedRemainder);
				if (quotient != expected || remainder != expectedRemainder)
					differ.Add($"DivRem({dividend}, {divisor}) is {quotient} and {remainder}, and BigInteger.DivRem gives {expected} and {expectedRemainder}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The features bit_count, math_min_max and double_tests give BitOperations.PopCount, Math.Min and Math.Max of longs
	/// and uints, double.IsInteger and double.Equals.
	/// </summary>
	[VerifyTest]
	public void TheFeaturesOfBitsAndDoublesGiveTheResultsOfDotNet()
	{
		var differ = new List<string>();
		var random = new Random(6);
		foreach (var value in new uint[] { 0, 1, 2, 3, 0xFF, 0x80000000, 0x7FFFFFFF, uint.MaxValue }.Concat(Enumerable.Range(0, 1000).Select(_ => (uint)random.NextInt64(0, 1L << 32))))
		{
			if (BitCount.PopCount(value) != BitOperations.PopCount(value))
				differ.Add($"PopCount({value}) is {BitCount.PopCount(value)}, and BitOperations.PopCount gives {BitOperations.PopCount(value)}.");
		}

		long[] longs = [long.MinValue, -1, 0, 1, long.MaxValue];
		foreach (var a in longs)
		{
			foreach (var b in longs)
			{
				if ((MathMinMax.Min(a, b), MathMinMax.Max(a, b)) != (Math.Min(a, b), Math.Max(a, b)))
					differ.Add($"Min and Max of {a} and {b} differ from Math's.");
			}
		}

		uint[] uints = [0, 1, 0x7FFFFFFF, 0x80000000, uint.MaxValue];
		foreach (var a in uints)
		{
			foreach (var b in uints)
			{
				if ((MathMinMax.Min(a, b), MathMinMax.Max(a, b)) != (Math.Min(a, b), Math.Max(a, b)))
					differ.Add($"Min and Max of {a}u and {b}u differ from Math's.");
			}
		}

		var doubles = Edges.Concat(Doubles).Concat(RandomDoubles(7, 2000)).ToList();
		foreach (var value in doubles)
		{
			if (DoubleTests.IsInteger(value) != double.IsInteger(value))
				differ.Add($"IsInteger({value:R}) is {DoubleTests.IsInteger(value)}, and double.IsInteger gives {double.IsInteger(value)}.");
			foreach (var other in Edges.Concat(Doubles))
			{
				if (DoubleTests.Equals(value, other) != value.Equals(other))
					differ.Add($"Equals({value:R}, {other:R}) is {DoubleTests.Equals(value, other)}, and double.Equals gives {value.Equals(other)}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature double_tests gives double.IsNegative of each double that is not NaN, and of double.NaN, whose sign bit
	/// .NET sets. The feature checked_math gives the result or the OverflowException of checked +, - and * of ints and of
	/// checked + and - of longs.
	/// </summary>
	[VerifyTest]
	public void TheFeaturesOfSignsComparesAndCheckedArithmeticGiveTheResultsOfDotNet()
	{
		var differ = new List<string>();
		foreach (var value in Edges.Concat(Doubles).Concat(RandomDoubles(8, 2000)).Where(value => !double.IsNaN(value)).Append(double.NaN))
		{
			if (DoubleTests.IsNegative(value) != double.IsNegative(value))
				differ.Add($"IsNegative({value:R}) is {DoubleTests.IsNegative(value)}, and double.IsNegative gives {double.IsNegative(value)}.");
		}

		var random = new Random(9);
		int[] ints = [int.MinValue, int.MinValue + 1, -65536, -46341, -46340, -32768, -2, -1, 0, 1, 2, 32768, 46340, 46341, 65535, 65536, int.MaxValue - 1, int.MaxValue];
		foreach (var a in ints.Concat(Enumerable.Range(0, 50).Select(_ => random.Next(int.MinValue, int.MaxValue))))
		{
			foreach (var b in ints)
			{
				Same($"CheckedMath.Add({a}, {b})", Thrown(() => CheckedMath.Add(a, b)), Thrown(() => checked(a + b)));
				Same($"CheckedMath.Subtract({a}, {b})", Thrown(() => CheckedMath.Subtract(a, b)), Thrown(() => checked(a - b)));
				Same($"CheckedMath.Multiply({a}, {b})", Thrown(() => CheckedMath.Multiply(a, b)), Thrown(() => checked(a * b)));
			}
		}

		long[] longs = [long.MinValue, long.MinValue + 1, -1L << 62, -2, -1, 0, 1, 2, 1L << 62, long.MaxValue - 1, long.MaxValue];
		foreach (var a in longs)
		{
			foreach (var b in longs)
			{
				Same($"CheckedMath.Add({a}L, {b}L)", Outcome(() => CheckedMath.Add(a, b)), Outcome(() => checked(a + b)));
				Same($"CheckedMath.Subtract({a}L, {b}L)", Outcome(() => CheckedMath.Subtract(a, b)), Outcome(() => checked(a - b)));
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));

		static string Outcome(Func<long> call)
		{
			try
			{
				return call().ToString(CultureInfo.InvariantCulture);
			}
			catch (OverflowException)
			{
				return "OverflowException";
			}
		}

		void Same(string call, string actual, string expected)
		{
			if (actual != expected)
				differ.Add($"{call} is {actual}, and .NET gives {expected}.");
		}
	}

	/// <summary>
	/// The feature int_parse gives the result, the value and the exception of ushort.Parse and ushort.TryParse of each
	/// style, of a string and of a span, for each text of up to four chars of signs, digits, letters and white space, and
	/// for the bounds of a ushort in decimal and in hexadecimal.
	/// </summary>
	[VerifyTest]
	public void TheFeatureIntParseGivesTheResultsOfUShortParse()
	{
		char[] alphabet = [' ', '-', '+', '0', '1', '9', 'a', 'F', 'g', '\0'];
		var texts = new List<string> { "65535", "65536", "-0", "-1", "ffff", "10000", "0ffff", "99999999999", " 0042 \0" };
		for (var length = 0; length <= 4; length++)
			texts.AddRange(Words(alphabet, length));
		var differ = new List<string>();
		foreach (var style in Styles)
		{
			var styles = (int)style;
			foreach (var text in texts)
			{
				var where = $"({Show(text)}, {style})";
				Same($"ushort.TryParse{where}", (IntParse.TryParseUShort(text, styles, out var a), a), (ushort.TryParse(text, style, CultureInfo.InvariantCulture, out var b), b));
				Same($"ushort.TryParse of a span{where}", (IntParse.TryParseUShort(text.AsSpan(), styles, out var c), c), (ushort.TryParse(text.AsSpan(), style, CultureInfo.InvariantCulture, out var d), d));
				Same($"ushort.Parse{where}", Thrown(() => IntParse.ParseUShort(text, styles)), Thrown(() => ushort.Parse(text, style, CultureInfo.InvariantCulture)));
				Same($"ushort.Parse of a span{where}", Thrown(() => IntParse.ParseUShort(text.AsSpan(), styles)), Thrown(() => ushort.Parse(text.AsSpan(), style, CultureInfo.InvariantCulture)));
			}

			Same($"ushort.TryParse(null, {style})", (IntParse.TryParseUShort(null, styles, out var n), n), (ushort.TryParse((string?)null, style, CultureInfo.InvariantCulture, out var m), m));
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));

		void Same<T>(string call, T actual, T expected)
		{
			if (!EqualityComparer<T>.Default.Equals(actual, expected))
				differ.Add($"{call} is {actual}, and .NET gives {expected}.");
		}
	}

	/// <summary>
	/// The feature enum_text gives Enum.ToString of each value of a range around the names of an enum with [Flags] and of
	/// one without, whose values include a negative one, and of each combination of the flags.
	/// </summary>
	[VerifyTest]
	public void TheFeatureEnumTextGivesTheTextOfEnumToString()
	{
		var differ = new List<string>();
		var flagValues = Enum.GetValues<Corners>().Select(value => (int)value).ToArray();
		var flagNames = Enum.GetValues<Corners>().Select(value => value.ToString()).ToArray();
		var plainValues = Enum.GetValues<Stroke>().Select(value => (int)value).ToArray();
		var plainNames = Enum.GetValues<Stroke>().Select(value => value.ToString()).ToArray();
		var values = Enumerable.Range(-70, 140).Concat([int.MinValue, int.MinValue + 1, int.MinValue + 33, int.MaxValue, 0x40000000, 0x40000003]);
		foreach (var value in values)
		{
			if (EnumText.Flags(value, flagValues, flagNames) != ((Corners)value).ToString())
				differ.Add($"Flags({value}) is {EnumText.Flags(value, flagValues, flagNames)}, and .NET gives {(Corners)value}.");
			if (EnumText.Name(value, plainValues, plainNames) != ((Stroke)value).ToString())
				differ.Add($"Name({value}) is {EnumText.Name(value, plainValues, plainNames)}, and .NET gives {(Stroke)value}.");
		}

		if (EnumText.Flags(0, [1, 2], ["A", "B"]) != "0")
			differ.Add("Flags(0) of an enum without a name of 0 is not \"0\".");
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>Corners of a box, with names of several flags, a name of the sign bit and one of 0.</summary>
	[Flags]
	private enum Corners
	{
		None = 0,
		TopLeft = 1,
		TopRight = 2,
		Top = 3,
		BottomLeft = 4,
		Left = 5,
		BottomRight = 8,
		All = 15,
		Wide = 32,
		Sign = int.MinValue,
	}

	/// <summary>A stroke, with a negative value and values out of order.</summary>
	private enum Stroke
	{
		Dashed = 4,
		Solid = 1,
		Hidden = -3,
	}

	/// <summary>
	/// The feature base64 gives the bytes of Convert.FromBase64String, or the name of its exception, for each text of up to
	/// six chars of letters, digits, padding, white space and others, for null and for the encoding of random bytes.
	/// </summary>
	[VerifyTest]
	public void TheFeatureBase64GivesTheBytesOfFromBase64String()
	{
		char[] alphabet = ['A', 'Q', 'z', '/', '=', ' ', '\n', '*'];
		var texts = new List<string?> { null, "QUJD", "QUI=", "QQ==", "QR==", "QUJ=", "Q===", "====", "QQ==QQ==", "Q Q = =", " QUJD\r\n\tQUJD ", "QQ==\0" };
		for (var length = 0; length <= 6; length++)
			texts.AddRange(Words(alphabet, length));
		var random = new Random(8);
		for (var length = 0; length <= 40; length++)
		{
			var bytes = new byte[length];
			random.NextBytes(bytes);
			texts.Add(System.Convert.ToBase64String(bytes));
			texts.Add(System.Convert.ToBase64String(bytes, Base64FormattingOptions.InsertLineBreaks));
		}

		var differ = new List<string>();
		foreach (var text in texts)
		{
			var expected = Decoded(() => System.Convert.FromBase64String(text!));
			var actual = Decoded(() => Base64.FromBase64String(text!));
			if (actual != expected)
				differ.Add($"FromBase64String({Show(text)}) is {actual}, and Convert.FromBase64String gives {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));

		static string Decoded(Func<byte[]> call)
		{
			try
			{
				return System.Convert.ToHexString(call());
			}
			catch (Exception exception) when (exception is ArgumentException or FormatException)
			{
				return exception.GetType().Name;
			}
		}
	}

	/// <summary>Decimals of up to 6 places, which Math.Round with digits rounds at a tie or near one.</summary>
	private static IEnumerable<double> RandomDecimals(int seed, int count)
	{
		var random = new Random(seed);
		for (var i = 0; i < count; i++)
			yield return random.Next(-2_000_000, 2_000_000) / Math.Pow(10, random.Next(0, 7));
	}
}
