using System.Globalization;
using System.Text;
using Exact = InauguralSwim.Features.Decimal;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature decimal, the struct that replaces System.Decimal, to .NET's decimal, bit for bit.</summary>
public sealed partial class CSharpFeatureTests
{
	private const int DecimalStyles = 1 | 2 | 4 | 32;

	/// <summary>
	/// The feature decimal holds the bits each decimal is made of, and gives what decimal gives for its text, its casts to
	/// a long and an int, each rounding with each mode and count of places, Floor, Ceiling, Truncate, negation, the custom
	/// formats it takes and the decimal of a long, or throws the exception decimal throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDecimalGivesWhatDecimalGivesOfOneValue()
	{
		var differ = new List<string>();
		var random = new Random(17);
		foreach (var value in DecimalValues(random))
		{
			var exact = ExactOf(value);
			CompareDecimal(differ, $"bits of {DecimalBits(value)}", () => DecimalBits(value), () => ExactBits(exact));
			CompareDecimal(differ, $"(long){value}", () => decimal.ToInt64(value).ToString(CultureInfo.InvariantCulture), () => Exact.ToInt64(exact).ToString(CultureInfo.InvariantCulture));
			CompareDecimal(differ, $"(int){value}", () => decimal.ToInt32(value).ToString(CultureInfo.InvariantCulture), () => Exact.ToInt32(exact).ToString(CultureInfo.InvariantCulture));
			for (var mode = 0; mode < 5; mode++)
			{
				var (places, rounding) = (random.Next(-1, 30), mode);
				CompareDecimal(differ, $"Round({DecimalBits(value)}, {places}, {mode})", () => DecimalBits(decimal.Round(value, places, (MidpointRounding)rounding)), () => ExactBits(Exact.RoundIn(exact, places, rounding)));
			}

			CompareDecimal(differ, $"Round({value})", () => DecimalBits(decimal.Round(value)), () => ExactBits(Exact.Round(exact)));
			CompareDecimal(differ, $"Floor({value})", () => DecimalBits(decimal.Floor(value)), () => ExactBits(Exact.Floor(exact)));
			CompareDecimal(differ, $"Ceiling({value})", () => DecimalBits(decimal.Ceiling(value)), () => ExactBits(Exact.Ceiling(exact)));
			CompareDecimal(differ, $"Truncate({value})", () => DecimalBits(decimal.Truncate(value)), () => ExactBits(Exact.Truncate(exact)));
			CompareDecimal(differ, $"-{value}", () => DecimalBits(-value), () => ExactBits(Exact.UnaryNegation(exact)));
			foreach (var (least, most, format) in new[] { (0, 0, "0"), (0, 7, "0.#######"), (2, 4, "0.00##"), (3, 3, "0.000"), (0, 1, "0.#") })
				CompareDecimal(differ, $"{DecimalBits(value)}.ToString({format})", () => value.ToString(format, CultureInfo.InvariantCulture), () => exact.ToStringPlaces(least, most));
			var whole = (long)(value % 1e18m);
			CompareDecimal(differ, $"new decimal({whole}L)", () => DecimalBits(new decimal(whole)), () => ExactBits(new Exact(whole)));
			var small = (int)(value % 1e9m);
			CompareDecimal(differ, $"new decimal({small})", () => DecimalBits(new decimal(small)), () => ExactBits(new Exact(small)));
		}

		CompareDecimal(differ, "long.MinValue", () => DecimalBits(new decimal(long.MinValue)), () => ExactBits(new Exact(long.MinValue)));
		CompareDecimal(differ, "int.MinValue", () => DecimalBits(new decimal(int.MinValue)), () => ExactBits(new Exact(int.MinValue)));
		CompareDecimal(differ, "MaxValue", () => DecimalBits(decimal.MaxValue), () => ExactBits(Exact.MaxValue));
		CompareDecimal(differ, "MinValue", () => DecimalBits(decimal.MinValue), () => ExactBits(Exact.MinValue));
		CompareDecimal(differ, "scale 29", () => DecimalThrown(() => new decimal(1, 0, 0, false, 29)), () => DecimalThrown(() => new Exact(1, 0, 0, false, 29)));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature decimal gives what decimal gives for +, -, *, /, Compare and equality of pairs of values: edges that
	/// cancel, overflow, lose places to 96 bits or to scale 28, and random ones, and throws where decimal throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDecimalComputesWhatDecimalComputes()
	{
		var differ = new List<string>();
		var random = new Random(23);
		decimal[] edges =
		[
			0m, new decimal(0, 0, 0, true, 0), 0.00m, new decimal(0, 0, 0, true, 5), 1m, 1.0m, 1.00m, -1.0m, 1e-28m, -1e-28m, 0.0000000000000123456789012345m,
			123456789012345678901234.5678m, decimal.MaxValue, decimal.MinValue, decimal.MaxValue / 10, 7922816251426433759354395033.5m, 0.5m, 2m, 3m, 10m,
			4294967295m, 4294967296m, 18446744073709551616m, 0.3333333333333333333333333333m, 7m, 1e28m, 0.1m, new decimal(-1, -1, 0, false, 28),
			new decimal(-1, -1, -1, false, 28), new decimal(-1, -1, -1, false, 14),
		];
		var pairs = new List<(decimal, decimal)>();
		foreach (var a in edges)
			pairs.AddRange(edges.Select(b => (a, b)));
		var values = DecimalValues(random).ToList();
		for (var i = 0; i < 1500; i++)
		{
			var a = values[random.Next(values.Count)];
			pairs.Add((a, values[random.Next(values.Count)]));
			pairs.Add((a, new decimal(random.Next(int.MinValue, int.MaxValue), random.Next(), 0, random.Next(2) == 0, (byte)random.Next(29))));
			pairs.Add((a, new decimal(random.Next(1, 20), 0, 0, false, (byte)random.Next(29))));
			pairs.Add((a, decimal.Round(a, random.Next(0, 29))));
		}

		foreach (var (a, b) in pairs)
		{
			var (x, y) = (ExactOf(a), ExactOf(b));
			var pair = $"{DecimalBits(a)} and {DecimalBits(b)}";
			CompareDecimal(differ, $"{pair}: +", () => DecimalBits(a + b), () => ExactBits(Exact.Addition(x, y)));
			CompareDecimal(differ, $"{pair}: -", () => DecimalBits(a - b), () => ExactBits(Exact.Subtraction(x, y)));
			CompareDecimal(differ, $"{pair}: *", () => DecimalBits(a * b), () => ExactBits(Exact.Multiply(x, y)));
			CompareDecimal(differ, $"{pair}: /", () => DecimalBits(a / b), () => ExactBits(Exact.Divide(x, y)));
			CompareDecimal(differ, $"{pair}: Compare", () => decimal.Compare(a, b).ToString(CultureInfo.InvariantCulture), () => Exact.Compare(x, y).ToString(CultureInfo.InvariantCulture));
			var orders = $"{a < b} {a <= b} {a > b} {a >= b} {a == b} {a != b}";
			var given = $"{Exact.LessThan(x, y)} {Exact.LessThanOrEqual(x, y)} {Exact.GreaterThan(x, y)} {Exact.GreaterThanOrEqual(x, y)} {x.Equals(y)} {Exact.Inequality(x, y)}";
			if (orders != given)
				differ.Add($"{pair}: the feature orders {given}, and decimal {orders}.");
			if (a == b && x.GetHashCode() != y.GetHashCode())
				differ.Add($"{pair}: equal values have the hashes {x.GetHashCode()} and {y.GetHashCode()}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature decimal parses what decimal parses with the invariant culture and each style of the white space, the
	/// sign and the point: signs, points, white space, '\0' after the text, digits past 96 bits and past 28 places, which
	/// round to even, and texts it refuses, with decimal's exceptions.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDecimalParsesWhatDecimalParses()
	{
		var differ = new List<string>();
		var random = new Random(29);
		var texts = new List<string>(DecimalTexts);
		for (var i = 0; i < 2000; i++)
		{
			var text = new StringBuilder();
			if (random.Next(3) == 0)
				text.Append('-');
			var count = random.Next(1, 45);
			var point = random.Next(-1, count + 1);
			for (var j = 0; j < count; j++)
			{
				if (j == point)
					text.Append('.');
				text.Append((char)('0' + (random.Next(4) == 0 ? random.Next(2) * 5 : random.Next(10))));
			}

			texts.Add(text.ToString());
		}

		foreach (var text in texts)
		{
			foreach (var style in new[] { 0, 1, 2, 3, 4, 32, DecimalStyles, 4 | 32, 1 | 32 })
			{
				var styles = (NumberStyles)style;
				CompareDecimal(differ, $"TryParse(\"{text}\", {styles})", () => decimal.TryParse(text, styles, CultureInfo.InvariantCulture, out var parsed) ? DecimalBits(parsed) : "false",
					() => Exact.TryParse(text, style, out var parsed) ? ExactBits(parsed) : "false");
				CompareDecimal(differ, $"Parse(\"{text}\", {styles})", () => DecimalBits(decimal.Parse(text, styles, CultureInfo.InvariantCulture)), () => ExactBits(Exact.Parse(text, style)));
				CompareDecimal(differ, $"Parse(span \"{text}\", {styles})", () => DecimalBits(decimal.Parse(text.AsSpan(), styles, CultureInfo.InvariantCulture)), () => ExactBits(Exact.Parse(text.AsSpan(), style)));
			}
		}

		CompareDecimal(differ, "TryParse(null)", () => decimal.TryParse((string?)null, NumberStyles.Integer, CultureInfo.InvariantCulture, out _).ToString(), () => Exact.TryParse(null, 7, out _).ToString());
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>NewArray of the feature decimal holds the zero in each element, as new decimal[n] does.</summary>
	[VerifyTest]
	public void TheFeatureDecimalMakesAnArrayOfZeros()
	{
		var made = Exact.NewArray(3);
		made.Should().HaveCount(3);
		made.Should().OnlyContain(element => ExactBits(element) == DecimalBits(0m));
	}

	private static readonly string[] DecimalTexts =
	[
		"0", "-0", "0.00", "-0.00", "1.", ".5", ".", "", " 1", "1 ", " - 1", "-1", "+1", "+-1", "1.2.3", "1\0", "1\0 ", "1 \0", "00012.3400",
		"0.000000000000000000000000000000001", "0.00000000000000000000000000005", "0.00000000000000000000000000015", "0.000000000000000000000000000050001",
		"79228162514264337593543950335", "79228162514264337593543950336", "79228162514264337593543950335.5", "7922816251426433759354395033.5",
		"7922816251426433759354395033.49999", "7922816251426433759354395033.55", "792281625142643375935439503354", "1.00000000000000000000000000000000000000",
		"123456789012345678901234567890", "12345678901234567890.123456789012345678901234567890", "0.1234567890123456789012345678949",
		"2.5000000000000000000000000000000000000001", "0.0000000000000000000000000000", "\t\n1\r", "1e5", "(1)", "1,000", "1-",
	];

	/// <summary>Edges of the coefficient, the scale, a long and an int, and random values of each size, sign and scale.</summary>
	private static IEnumerable<decimal> DecimalValues(Random random)
	{
		decimal[] edges =
		[
			0m, 1m, -1m, 0.5m, -0.5m, 1.5m, 2.5m, 0.0000000000000000000000000001m, decimal.MaxValue, decimal.MinValue, 79228162514264337593543950334m,
			7922816251426433759354395033.5m, 1.0000000000000000000000000000m, 0.1m, 12345.6789m, new decimal(0, 0, 0, true, 3), new decimal(0, 0, 0, false, 28),
			9223372036854775807m, 9223372036854775808m, -9223372036854775808m, -9223372036854775809m, 2147483647.9m, -2147483648.9m, 2147483648m, 4294967295m,
			4294967296m,
		];
		foreach (var edge in edges)
			yield return edge;
		for (var i = 0; i < 1500; i++)
		{
			int lo = random.Next(int.MinValue, int.MaxValue), mid = random.Next(int.MinValue, int.MaxValue), hi = random.Next(int.MinValue, int.MaxValue);
			switch (random.Next(5))
			{
				case 0:
					(mid, hi) = (0, 0);
					break;
				case 1:
					hi = 0;
					break;
				case 2:
					(lo, mid, hi) = (random.Next(0, 100), 0, 0);
					break;
				case 3:
					hi = random.Next(0, 5);
					break;
			}

			yield return new decimal(lo, mid, hi, random.Next(2) == 0, (byte)random.Next(29));
		}
	}

	private static Exact ExactOf(decimal value)
	{
		var bits = decimal.GetBits(value);
		return new Exact(bits[0], bits[1], bits[2], bits[3] < 0, (byte)((bits[3] >> 16) & 0xFF));
	}

	private static string DecimalBits(decimal value) => $"{string.Join(',', decimal.GetBits(value))} {value.ToString(CultureInfo.InvariantCulture)}";

	private static string ExactBits(Exact value) => $"{string.Join(',', Exact.GetBits(value))} {value.ToUtf16String()}";

	/// <summary>The type of the exception a call throws, whose message .NET gives with the value, which the feature's leaves out.</summary>
	private static string DecimalThrown(Action call)
	{
		try
		{
			call();
			return "none";
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}

	private static void CompareDecimal(List<string> differ, string call, Func<string> expected, Func<string> actual)
	{
		var (want, got) = (DecimalOutcome(expected), DecimalOutcome(actual));
		if (want != got)
			differ.Add($"{call}: the feature gives {got}, and decimal {want}.");
	}

	private static string DecimalOutcome(Func<string> call)
	{
		try
		{
			return call();
		}
		catch (Exception exception) when (exception is ArgumentException or OverflowException or FormatException or DivideByZeroException)
		{
			return $"{exception.GetType().Name}: {exception.Message}";
		}
	}
}
