using System.Globalization;
using System.Numerics;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature double_to_string to the text of a double that .NET writes.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature double_to_string writes the text of ToString(), of "R" and "G" in the invariant culture and of a double
	/// in a string: at each power of ten and its neighbours, at the bounds of the layout without an exponent, for
	/// subnormals, integers above 2^53, the extremes, zeros of each sign, NaN, the infinities and random bits.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDoubleToStringWritesTheTextOfToString()
	{
		var differ = new List<string>();
		foreach (var value in TextDoubles())
		{
			var expected = value.ToString(CultureInfo.InvariantCulture);
			var actual = DoubleToString.Format(value);
			if (actual != expected)
				differ.Add($"Format({Shown(value)}) is {actual}, and ToString gives {expected}.");
			if (value.ToString("R", CultureInfo.InvariantCulture) != expected || value.ToString("G", CultureInfo.InvariantCulture) != expected
				|| string.Create(CultureInfo.InvariantCulture, $"{value}") != expected)
				differ.Add($"\"R\", \"G\" or a string of {Shown(value)} differs from ToString().");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature reads the shortest digits in the layout each target writes them in, TypeScript's String, Dart's
	/// toString and Java's Double.toString, and writes .NET's text from them. Java writes two digits for a subnormal where
	/// one digit reads back and two are closer, as 4.9E-324 of double.Epsilon, which the feature writes as 5E-324.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDoubleToStringReadsTheLayoutOfEachTarget()
	{
		var differ = new List<string>();
		foreach (var value in TextDoubles().Where(value => double.IsFinite(value) && value != 0.0))
		{
			var expected = value.ToString(CultureInfo.InvariantCulture);
			var magnitude = Math.Abs(value);
			var (digits, scale) = ShortestDigits(magnitude);
			var (javaDigits, javaScale) = JavaDigits(magnitude, digits, scale);
			foreach (var (target, text) in new[] { ("ts", ScriptText(digits, scale)), ("dart", DartText(digits, scale)), ("java", JavaText(javaDigits, javaScale)) })
			{
				var actual = DoubleToString.Layout(value < 0.0, magnitude, text);
				if (actual != expected)
					differ.Add($"Layout of {target}'s {text} for {Shown(value)} is {actual}, and ToString gives {expected}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// Between the limits of each target, its own text without a final ".0" is .NET's text, for a value of each sign: from
	/// 1e-4 to below 1e17 in TypeScript and Dart, and from 1e-3 to below 1e7 in Java. Outside the limits of TypeScript and
	/// Dart it never is.
	/// </summary>
	[VerifyTest]
	public void TheTextOfEachTargetBetweenItsLimitsIsTheTextOfToString()
	{
		var differ = new List<string>();
		foreach (var value in TextDoubles().Where(value => double.IsFinite(value) && value != 0.0))
		{
			var expected = value.ToString(CultureInfo.InvariantCulture);
			var magnitude = Math.Abs(value);
			var sign = value < 0.0 ? "-" : "";
			var (digits, scale) = ShortestDigits(magnitude);
			var within = magnitude is >= 1e-4 and < 1e17;
			foreach (var (target, text) in new[] { ("ts", ScriptText(digits, scale)), ("dart", DartText(digits, scale)) })
			{
				var actual = DoubleToString.WithoutPointZero(sign + text);
				if ((actual == expected) != within)
					differ.Add($"{target}'s {text} for {Shown(value)} gives {actual}, and ToString gives {expected}.");
			}

			if (magnitude is >= 1e-3 and < 1e7 && DoubleToString.WithoutPointZero(sign + JavaText(digits, scale)) != expected)
				differ.Add($"java's {JavaText(digits, scale)} for {Shown(value)} differs from ToString's {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The text at both limits between which a target's own text is taken, one step to each side of them, for whole
	/// numbers and for zeros, by ToString, "R" and TryFormat of .NET and by the feature.
	/// </summary>
	[VerifyTest]
	[RowSource(nameof(LimitTexts))]
	public void TheFeatureDoubleToStringWritesTheTextAtItsLimits(double value, string text)
	{
		var expected = new char[32];
		var actual = new char[32];

		value.ToString(CultureInfo.InvariantCulture).Should().Be(text);
		value.ToString("R", CultureInfo.InvariantCulture).Should().Be(text);
		DoubleToString.Format(value).Should().Be(text);
		value.TryFormat(expected, out var expectedCount, "R", CultureInfo.InvariantCulture).Should().BeTrue();
		DoubleToString.TryFormat(value, actual, out var actualCount).Should().BeTrue();
		new string(expected, 0, expectedCount).Should().Be(text);
		new string(actual, 0, actualCount).Should().Be(text);
	}

	public static IEnumerable<(double Value, string Text)> LimitTexts()
	{
		foreach (var (magnitude, text) in new[]
		{
			(0.0, "0"), (Math.BitDecrement(1e-4), "9.999999999999999E-05"), (1e-4, "0.0001"), (Math.BitIncrement(1e-4), "0.00010000000000000002"),
			(Math.BitDecrement(1e-3), "0.0009999999999999998"), (1e-3, "0.001"), (Math.BitIncrement(1e-3), "0.0010000000000000002"),
			(Math.BitDecrement(1e7), "9999999.999999998"), (1e7, "10000000"), (Math.BitIncrement(1e7), "10000000.000000002"),
			(Math.BitDecrement(1e17), "99999999999999980"), (1e17, "1E+17"), (Math.BitIncrement(1e17), "1.0000000000000002E+17"),
			(1.0, "1"), (10.0, "10"), (100.0, "100"), (10.05, "10.05"), (9007199254740992.0, "9007199254740992"),
		})
		{
			yield return (magnitude, text);
			yield return (-magnitude, "-" + text);
		}
	}

	/// <summary>The layouts above of values whose text each target writes in a form of its own.</summary>
	[VerifyTest]
	[Row(1e21, "1e+21", "1e+21", "1.0E21")]
	[Row(1e-7, "1e-7", "1e-7", "1.0E-7")]
	[Row(100.0, "100", "100.0", "100.0")]
	[Row(0.001, "0.001", "0.001", "0.001")]
	[Row(1.5e300, "1.5e+300", "1.5e+300", "1.5E300")]
	[Row(double.Epsilon, "5e-324", "5e-324", "4.9E-324")]
	[Row(1e-323, "1e-323", "1e-323", "9.9E-324")]
	[Row(123456789012345680000.0, "123456789012345680000", "123456789012345680000.0", "1.2345678901234568E20")]
	public void TheLayoutOfEachTargetIsWhatTheTargetWrites(double value, string ts, string dart, string java)
	{
		var (digits, scale) = ShortestDigits(value);
		var (javaDigits, javaScale) = JavaDigits(value, digits, scale);

		ScriptText(digits, scale).Should().Be(ts);
		DartText(digits, scale).Should().Be(dart);
		JavaText(javaDigits, javaScale).Should().Be(java);
	}

	/// <summary>
	/// TryFormat of the feature writes the text into a span of each length from none to more than it needs, and gives
	/// what double.TryFormat gives: whether it fits, the count of chars written and the text.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDoubleToStringTryFormatGivesTheResultsOfTryFormat()
	{
		var differ = new List<string>();
		foreach (var value in new[] { 0.0, -0.0, 1.5, 100.0, -100.0, -1234.5678, 1e-4, Math.BitDecrement(1e-4), Math.BitDecrement(1e17), 1e17, 1e21, double.Epsilon, -double.MaxValue, double.NaN, double.NegativeInfinity })
		{
			for (var length = 0; length < 26; length++)
			{
				var expected = new char[length];
				var actual = new char[length];
				var fits = value.TryFormat(expected, out var expectedCount, default, CultureInfo.InvariantCulture);
				var written = DoubleToString.TryFormat(value, actual, out var actualCount);
				if (written != fits || actualCount != expectedCount || (fits && !actual.AsSpan(0, actualCount).SequenceEqual(expected.AsSpan(0, expectedCount))))
					differ.Add($"TryFormat({Shown(value)}) into {length} chars gives {written}, {actualCount}, and double.TryFormat gives {fits}, {expectedCount}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string Shown(double value) => $"{value.ToString("R", CultureInfo.InvariantCulture)} (0x{BitConverter.DoubleToInt64Bits(value):X16})";

	/// <summary>The doubles the tests of double_to_string write, each of both signs.</summary>
	private static IEnumerable<double> TextDoubles()
	{
		var values = new List<double>
		{
			0.0, double.NaN, double.PositiveInfinity, double.Epsilon, double.MaxValue, 2.2250738585072014E-308, 2.2250738585072009E-308,
			9007199254740992.0, 9007199254740994.0, 9007199254740996.0, 18014398509481988.0, 123456789012345678.0, 1234567890123456.7,
			12345678901234567.0, 100000000000000.5, 999999999999999.9, 0.1, 0.2, 0.3, 1.0 / 3.0, 2.0 / 3.0, Math.PI, Math.E,
		};
		for (var power = -324; power <= 308; power++)
		{
			var ten = double.Parse($"1e{power}", CultureInfo.InvariantCulture);
			values.AddRange([ten, Math.BitIncrement(ten), Math.BitDecrement(ten), 2 * ten, 5 * ten, 9.5 * ten, 9.999999999999998 * ten]);
		}

		for (var k = 1L; k <= 3000; k++)
			values.Add(BitConverter.Int64BitsToDouble(k));
		for (var power = 53; power < 70; power++)
		{
			for (var k = -4L; k <= 4; k++)
				values.Add(Math.Pow(2, power) + (k * Math.Pow(2, power - 52)));
		}

		var random = new Random(17);
		for (var i = 0; i < 200_000; i++)
			values.Add(BitConverter.Int64BitsToDouble(random.NextInt64() & 0x7FEFFFFFFFFFFFFF));
		for (var i = 0; i < 20_000; i++)
			values.Add(BitConverter.Int64BitsToDouble(random.NextInt64(1, 0x0010000000000000)));
		for (var i = 0; i < 20_000; i++)
			values.Add(Math.Round(random.NextDouble() * 100_000) / 100);
		return values.Where(value => !double.IsNaN(value)).Select(value => -value).Concat(values);
	}

	/// <summary>The shortest digits of a positive finite double, as .NET's "R" writes them, and the scale: the value is 0.digits times 10^scale.</summary>
	private static (string Digits, int Scale) ShortestDigits(double magnitude)
	{
		var round = magnitude.ToString("R", CultureInfo.InvariantCulture);
		var e = round.IndexOf('E', StringComparison.Ordinal);
		var mantissa = e < 0 ? round : round[..e];
		var exponent = e < 0 ? 0 : int.Parse(round[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
		var point = mantissa.IndexOf('.', StringComparison.Ordinal);
		var whole = point < 0 ? mantissa.Length : point;
		var all = mantissa.Replace(".", "", StringComparison.Ordinal);
		var leading = all.Length - all.TrimStart('0').Length;
		var digits = all.TrimStart('0').TrimEnd('0');
		return (digits, whole - leading + exponent);
	}

	/// <summary>
	/// The digits Java's Double.toString writes from JDK 19 on. Where the shortest digits that read back are one, Java takes
	/// the closest of the decimals of one or two digits that read back, and of two equally close the one whose last digit
	/// is even. For a normal double the one digit is that closest, and for a subnormal it need not be.
	/// </summary>
	private static (string Digits, int Scale) JavaDigits(double magnitude, string digits, int scale)
	{
		if (digits.Length != 1 || magnitude >= 2.2250738585072014E-308)
			return (digits, scale);
		var units = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
		var least = scale - 3;
		var (best, bestPower) = (units, scale - 1);
		var bestDistance = Distance(magnitude, best, bestPower, least);
		for (var power = scale - 3; power <= scale - 1; power++)
		{
			for (var c = 10; c <= 99; c++)
			{
				if (double.Parse($"{c}e{power}", CultureInfo.InvariantCulture) != magnitude)
					continue;
				var distance = Distance(magnitude, c, power, least);
				if (distance < bestDistance || (distance == bestDistance && c % 2 == 0))
					(best, bestPower, bestDistance) = (c, power, distance);
			}
		}

		var text = best.ToString(CultureInfo.InvariantCulture).TrimEnd('0');
		return (text, bestPower + best.ToString(CultureInfo.InvariantCulture).Length);
	}

	/// <summary>
	/// The distance from a subnormal to units times 10^power, in units of 2^-1074 times 10^-least, where least is negative
	/// and at most power, so distances of each power are compared at one scale.
	/// </summary>
	private static BigInteger Distance(double subnormal, BigInteger units, int power, int least) =>
		BigInteger.Abs((units * BigInteger.Pow(10, power - least) << 1074) - (BitConverter.DoubleToInt64Bits(subnormal) * BigInteger.Pow(10, -least)));

	/// <summary>The text of Number.prototype.toString of the ECMAScript specification, from the digits and the scale.</summary>
	private static string ScriptText(string digits, int n)
	{
		var k = digits.Length;
		if (k <= n && n <= 21)
			return digits + new string('0', n - k);
		if (0 < n && n <= 21)
			return digits[..n] + "." + digits[n..];
		if (-6 < n && n <= 0)
			return "0." + new string('0', -n) + digits;
		var exponent = n - 1;
		return digits[..1] + (k > 1 ? "." + digits[1..] : "") + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The text of Dart's toString, which is TypeScript's with ".0" after a whole number without an exponent.</summary>
	private static string DartText(string digits, int n)
	{
		var text = ScriptText(digits, n);
		return text.Contains('.', StringComparison.Ordinal) || text.Contains('e', StringComparison.Ordinal) ? text : text + ".0";
	}

	/// <summary>
	/// The text of Java's Double.toString: from 10^-3 to below 10^7 a whole part and a fraction of at least one digit, and
	/// otherwise one digit, a fraction of at least one digit and E with the exponent.
	/// </summary>
	private static string JavaText(string digits, int n)
	{
		if (n >= -2 && n <= 7)
		{
			var whole = n > 0 ? digits[..Math.Min(n, digits.Length)] + new string('0', Math.Max(0, n - digits.Length)) : "0";
			var fraction = n > 0 ? (n < digits.Length ? digits[n..] : "") : new string('0', -n) + digits;
			return whole + "." + (fraction.Length > 0 ? fraction : "0");
		}

		return digits[..1] + "." + (digits.Length > 1 ? digits[1..] : "0") + "E" + (n - 1).ToString(CultureInfo.InvariantCulture);
	}
}
