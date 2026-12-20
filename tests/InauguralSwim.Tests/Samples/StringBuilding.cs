using System.Globalization;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The members of string and StringBuilder that SplashTheMusical's diagrams call to build and search text: new string of a
/// char and a count, LastIndexOf, IndexOfAny and Remove, ToLowerInvariant of spans, Concat and Join of strings given one by one or as a list, longs
/// and formatted holes in interpolations, the runs, joins, removals and replacements of a StringBuilder, char? and uint?,
/// double.TryParse with the styles of SplashTheMusical's parsers, and double.ToString with the formats they write.
/// </summary>
internal static class StringBuilding
{
	public static int ProbeRepeatedStrings()
	{
		var sum = Text(0, new string('-', 3));
		sum = Text(sum, new string('=', 0));
		var width = 2;
		sum = Text(sum, "a" + new string('.', width + 1) + "b");
		sum = Text(sum, string.Concat("line", "\n", new string('-', width * 2), "^"));
		try
		{
			sum = Text(sum, new string('x', width - 3));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 41);
		}

		return sum;
	}

	public static int ProbeStringSearches()
	{
		var sum = 0;
		foreach (var text in new[] { "", "a.b.c", "(x)(y)", "~a~", "no marks", "}}" })
		{
			sum = Mix(sum, text.LastIndexOf('.'));
			sum = Mix(sum, text.LastIndexOf(')'));
			sum = Mix(sum, text.Length > 1 ? text.LastIndexOf('~', text.Length - 2) : -9);
			sum = Mix(sum, text.Length > 0 ? text.LastIndexOf('(', text.Length - 1) : -9);
			sum = Mix(sum, text.IndexOfAny(['#', '<', '.']));
			sum = Mix(sum, text.IndexOfAny(['}', ')', '~']));
			sum = Mix(sum, text.IndexOfAny([]));
			if (text.Length > 1)
			{
				sum = Text(sum, text.Remove(1));
				sum = Text(sum, text.Remove(0, 1));
				sum = Text(sum, text.Remove(1, text.Length - 1));
				sum = Text(sum, text.Remove(text.Length - 1, 0));
			}
		}

		try
		{
			sum = Text(sum, "abc".Remove(2, 2));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 43);
		}

		var buffer = new char[6];
		var written = "#A0\u00C9\U00010400".AsSpan().ToLowerInvariant(buffer);
		sum = Text(Mix(sum, written), new string(buffer, 0, written));
		written = "ab\u00DF".AsSpan().ToUpperInvariant(buffer.AsSpan(1));
		sum = Text(Mix(sum, written), new string(buffer));
		return Mix(sum, "toolong".AsSpan().ToLowerInvariant(buffer));
	}

	public static int ProbeConcatsAndJoins()
	{
		var name = "task";
		string? missing = null;
		var number = 7;
		var sum = Text(0, string.Concat("M", name, ",", missing, "V", "H", name));
		sum = Text(sum, string.Concat(Letter(1), Letter(2)));
		sum = Text(sum, string.Concat("x", 'y', number, true));
		string[] runs = ["a", "b", "", "c"];
		sum = Text(sum, string.Concat(runs));
		List<string> output = ["<", "b", ">"];
		sum = Text(sum, string.Concat(output));
		IReadOnlyList<string> lines = ["one", "two"];
		sum = Text(sum, string.Concat(lines));
		sum = Text(sum, string.Join(' ', $"M{number},{number}", "L1,2", missing, "Z"));
		sum = Text(sum, string.Join(", ", "a", "b"));
		List<StringBuilder> built = [new StringBuilder("x"), new StringBuilder().Append(number)];
		return Text(sum, string.Join('\n', built));
	}

	public static int ProbeFormattedHoles()
	{
		long count = 1234567;
		long small = -42;
		long zero = 0;
		long most = long.MaxValue;
		var sum = Text(0, $"{count} > {small}, {zero}, {most}, {long.MinValue}");
		sum = Text(sum, "n" + count + small);
		sum = Text(sum, $"{count:N0} > {small:N0}, {zero:N0}, {most:N0}, {long.MinValue:N0}, {999L:N0}, {-1000L:N0}");
		var red = 10;
		byte green = 255;
		ushort blue = 7;
		sum = Text(sum, $"#{red:x2}{green:x2}{blue:X2}{-1:x}{red:D4}{-red:D3}");
		sum = Text(sum, string.Create(CultureInfo.InvariantCulture, $"#{Channel(0.4):x2}{Channel(254.6):x2}"));
		var half = 0.5;
		sum = Text(sum, $"{half:R}, {half * 3:G}");
		return Text(sum, FormattableString.Invariant($"translate({half}, {red})"));
	}

	public static int ProbeBuilderMembers()
	{
		var text = "say hello world";
		var output = new StringBuilder();
		output.Append(text, 4, 5).Append('|').Append(text, 0, 0).Append((string?)null, 0, 0);
		var min = 3;
		output.Append(CultureInfo.InvariantCulture, $"{min}..{min + 1}");
		List<string> styles = ["fill:#f00", "stroke:#0f0"];
		output.Append(' ').AppendJoin(',', styles).Append(';');
		List<string> people = [];
		output.AppendJoin(", ", people).AppendJoin(", ", new List<string> { "Ann", "Bo" });
		var sum = Text(0, output.ToString());
		var start = 4;
		sum = Text(sum, output.ToString(start, output.Length - start));
		sum = Text(sum, output.ToString(0, 0));
		output.Remove(3, 2);
		sum = Text(sum, output.ToString());
		output.Clear().Append("a<b>\r\nc\r");
		sum = Text(sum, output.Replace("<", "&lt;").Replace(">", "&gt;").Replace("\r\n", "\n").Replace('\r', '\n').ToString());
		sum = Text(sum, output.Replace("zz", null).Replace('q', 'r').ToString());
		try
		{
			output.Append(text, 10, 10);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 45);
		}

		try
		{
			sum = Text(sum, output.ToString(1, 100));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 47);
		}

		try
		{
			output.Replace("", "x");
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 49);
		}

		return sum;
	}

	public static int ProbeNullableCharsAndUInts()
	{
		var sum = 0;
		var body = "ab:c";
		for (var at = 0; at <= body.Length; at++)
		{
			var next = Next(body, at);
			sum = Mix(sum, next.HasValue ? next.Value : -1);
			sum = Mix(sum, next ?? '-');
			sum = Mix(sum, Next(body, at) is not { } found || found == ':' ? 1 : 0);
		}

		char? none = null;
		sum = Mix(sum, none is null ? 3 : 4);
		var options = new SeedOptions();
		sum = Mix(sum, (int)(options.Seed ?? 0));
		options.Seed = 4000000000;
		uint seed = options.Seed ?? 0;
		sum = Mix(sum, (int)(seed % 1000));
		var missing = seed > 0 ? null : options;
		return Mix(sum, (int)(missing?.Seed ?? 5));
	}

	public static int ProbeParsedStyles()
	{
		var sum = 0;
		foreach (var text in new[]
		{
			"0", "1", "-1", "+1", " 1", "1 ", "1.5", ".5", "5.", "-.5", "1e3", "1E-2", "-1.5e+2", "1,000", "1,000.5", "", "-", ".", "e5",
			"NaN", "-NaN", "+Infinity", "-infinity", " NaN ", "1\0", "1 \0", "-0", "-0.0", "00.10", "1.2.3", "1e", "1e+", "\t-2\n",
		})
		{
			sum = Read(sum, double.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var none), none);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var point), point);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var sign), sign);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var signed), signed);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var exponent), exponent);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var scaled), scaled);
			sum = Read(
				sum, double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture, out var all), all);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var white), white);
			sum = Read(sum, double.TryParse(text, NumberStyles.AllowThousands | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var grouped), grouped);
			try
			{
				sum = Mix(sum, Bits(double.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture)));
			}
			catch
			{
				sum = Mix(sum, -2);
			}

			try
			{
				sum = Mix(sum, Bits(double.Parse(text.AsSpan(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture)));
			}
			catch
			{
				sum = Mix(sum, -3);
			}
		}

		return sum;
	}

	public static int ProbeDoubleFormats()
	{
		var sum = 0;
		var decimals = 2;
		foreach (var value in new[] { 0.0, -0.0, 0.5, 1.5, 2.5, -2.5, 0.125, 1.0005, 2.0005, 1e20, 1e-7, 123.456, 999999.5, -0.0001, 1234567890123455, 1.0 / 3.0, double.NaN, double.NegativeInfinity })
		{
			sum = Text(sum, value.ToString("0.###", CultureInfo.InvariantCulture) + " " + value.ToString("0.######", CultureInfo.InvariantCulture) + " " + value.ToString("0.###############", CultureInfo.InvariantCulture));
			sum = Text(sum, value.ToString("0.##", CultureInfo.InvariantCulture) + " " + value.ToString("0", CultureInfo.InvariantCulture) + " " + value.ToString("G6", CultureInfo.InvariantCulture) + " " + value.ToString("G15", CultureInfo.InvariantCulture));
			sum = Text(sum, value.ToString("F0", CultureInfo.InvariantCulture) + " " + value.ToString("F3", CultureInfo.InvariantCulture) + " " + value.ToString("F", CultureInfo.InvariantCulture));
			sum = Text(sum, value.ToString("F" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
		}

		return sum;
	}

	private static char Letter(int side) => side == 1 ? 'T' : 'B';

	private static int Channel(double value) => (int)Math.Clamp(Math.Round(value, MidpointRounding.AwayFromZero), 0, 255);

	private static char? Next(string body, int at) => at < body.Length ? body[at] : null;

	private static int Read(int sum, bool parsed, double value) => Mix(Mix(sum, parsed ? 1 : 0), Bits(value));

	/// <summary>The bits of a double, and 1 for NaN, whose bits differ between .NET and the targets.</summary>
	private static int Bits(double value)
	{
		if (double.IsNaN(value))
			return 1;
		var bits = BitConverter.DoubleToInt64Bits(value);
		return unchecked((int)(bits ^ (bits >> 32)));
	}

	private static int Text(int sum, string text)
	{
		sum = Mix(sum, text.Length);
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}

/// <summary>Options with a seed that may be missing, as SplashTheMusical's MermaidOptions has.</summary>
internal sealed class SeedOptions
{
	public uint? Seed { get; set; }
}
