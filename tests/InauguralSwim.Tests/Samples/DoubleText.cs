using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The text of doubles as .NET writes it, through the feature double_to_string in every target: ToString(), "R" and
/// "G" in the invariant culture, a double in an interpolated string and in +, and TryFormat into a span of chars. The
/// doubles are at each bound of the layout without an exponent, powers of ten, subnormals, integers above 2^53, zeros of
/// each sign, NaN and the infinities.
/// </summary>
internal static class DoubleText
{
	/// <summary>The bounds of the layout without an exponent, from 0.0001 to 1E+17, and the doubles beside them.</summary>
	public static int ProbeDoubleTextBounds() => Texts(
	[
		0.0001, 0.00001, 0.000099999999999999991, 0.00012345, 0.0000123456789, 1e14, 1e15, 1e16, 999999999999999.9, 123456789012345.6,
		1234567890123456.7, 12345678901234567.0, 99999999999999984.0, 1e17, 123456789012345680.0, 100000000000000.5, 1.0, 10.0, 100.0, 0.1, 0.5, 1.5, -2.25, 1e21, 1e-7, 1e-5,
	]);

	/// <summary>Powers of ten from 1E-324 to 1E+308 by sevens, and their negatives.</summary>
	public static int ProbeDoubleTextPowers()
	{
		var sum = 0;
		var power = 1e-300;
		for (var i = 0; i < 25; i++)
		{
			sum = Mix(sum, Text(power));
			sum = Mix(sum, Text(-power * 3.0));
			power *= 1e25;
		}

		return Mix(sum, Texts([1e-323, 1e-322, 1e308, 1.7976931348623157e308, 2.2250738585072014e-308, 2.2250738585072009e-308]));
	}

	/// <summary>
	/// The least subnormals, of which Java writes two digits where .NET writes one, and every subnormal of 1 to 300 times
	/// the least.
	/// </summary>
	public static int ProbeDoubleTextSubnormals()
	{
		var sum = 0;
		for (var k = 1; k <= 300; k++)
			sum = Mix(sum, Text(double.Epsilon * k));
		return Mix(sum, Texts([double.Epsilon, -double.Epsilon, 4.9e-324, 1e-323, 1.5e-323, 2.5e-323, 5e-323]));
	}

	/// <summary>Integers at and above 2^53, whose last digits a double does not keep, and the extremes and specials.</summary>
	public static int ProbeDoubleTextIntegers() => Texts(
	[
		9007199254740992.0, 9007199254740994.0, 9007199254740996.0, 18014398509481988.0, 123456789012345678.0, 1e17, 1e18,
		9223372036854775807.0, 18446744073709551615.0, double.MaxValue, double.MinValue, 0.0, -0.0, double.NaN, double.PositiveInfinity,
		double.NegativeInfinity, 1.0 / 3.0, 2.0 / 3.0, 0.1 + 0.2,
	]);

	/// <summary>
	/// Each way to write a double's text, which all write the same text, and TryFormat into a short and a long span. The
	/// ways that read the current culture in .NET take finite values only.
	/// </summary>
	public static int ProbeDoubleTextForms()
	{
		var sum = 0;
		double[] values = [0.0, -0.0, 0.1 + 0.2, -1234.5, 1e-7, 1e21, double.NaN, double.NegativeInfinity, double.Epsilon];
		Span<char> wide = stackalloc char[32];
		Span<char> narrow = stackalloc char[4];
		foreach (var value in values)
		{
			var text = value.ToString(CultureInfo.InvariantCulture);
			sum = Mix(sum, Same(text, value.ToString("R", CultureInfo.InvariantCulture)));
			sum = Mix(sum, Same(text, value.ToString("G", CultureInfo.InvariantCulture)));
			// .NET reads the current culture in these, whose infinity is ∞ in many cultures.
			if (double.IsFinite(value))
			{
				sum = Mix(sum, Same(text, value.ToString()));
				sum = Mix(sum, Same(text, $"{value}"));
				sum = Mix(sum, Same("x" + text, "x" + value));
				sum = Mix(sum, Same(text + "px", value + "px"));
				sum = Mix(sum, Same($"({text}, {text})", $"({value}, {value})"));
			}

			var fits = value.TryFormat(wide, out var written, "R", CultureInfo.InvariantCulture);
			sum = Mix(Mix(sum, fits ? written : -1), Same(text, new string(wide[..written])));
			fits = value.TryFormat(narrow, out written, default, CultureInfo.InvariantCulture);
			sum = Mix(Mix(sum, fits ? 1 : 0), written);
			sum = Mix(sum, Hash(text));
		}

		return sum;
	}

	private static int Texts(double[] values)
	{
		var sum = 0;
		foreach (var value in values)
			sum = Mix(Mix(sum, Text(value)), Text(-value));
		return sum;
	}

	private static int Text(double value) => Hash(value.ToString(CultureInfo.InvariantCulture));

	private static int Same(string a, string b) => a == b ? 1 : 0;

	private static int Hash(string text)
	{
		var sum = text.Length;
		for (var i = 0; i < text.Length; i++)
			sum = Mix(sum, text[i]);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
