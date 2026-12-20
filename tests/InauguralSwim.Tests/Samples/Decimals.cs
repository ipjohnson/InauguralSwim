using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>A price of a line, a record compared by its fields, its decimal's value included.</summary>
internal sealed record Line(string Name, decimal Price);

/// <summary>
/// decimal as STM's durations use it, the struct of the feature decimal in every target: parsed from a span with a
/// point, multiplied by a constant of ticks, rounded half away from zero, compared with a long and cast to one, divided
/// and written with a custom format, and its arithmetic, rounding, text, overflows and places in records, lists,
/// arrays and dictionaries.
/// </summary>
internal static class Decimals
{
	private const decimal TicksPerSecond = TimeSpan.TicksPerSecond;
	private const decimal TicksPerMillisecond = TimeSpan.TicksPerMillisecond;

	public const decimal Rate = 0.075m;

	public static int Probe()
	{
		var sum = Durations();
		sum = Mix(sum, Arithmetic());
		sum = Mix(sum, Rounding());
		sum = Mix(sum, Texts());
		sum = Mix(sum, Holds());
		sum = Mix(sum, Overflows());
		return sum;
	}

	/// <summary>STM's TryDuration and ExactSeconds over seconds and milliseconds, and texts they refuse.</summary>
	private static int Durations()
	{
		var sum = 0;
		string[] texts = ["0.5s", "500ms", "1.23456789s", "0.00000005s", "0.00000004999s", "12.5ms", "3s", "x", "1.2.3s", "922337203685.4775807s", "922337203685.4775808s"];
		foreach (var text in texts)
		{
			if (TryDuration(text.AsSpan(), out var duration))
			{
				sum = Mix(sum, (int)(duration.Ticks % 1000003));
				sum = Mix(sum, Text(ExactSeconds(duration)));
			}
			else
			{
				sum = Mix(sum, 7);
			}
		}

		return sum;
	}

	private static bool TryDuration(ReadOnlySpan<char> text, out TimeSpan duration)
	{
		duration = default;
		decimal perUnit;
		if (text.EndsWith("ms", StringComparison.Ordinal))
		{
			perUnit = TicksPerMillisecond;
			text = text[..^2];
		}
		else if (text.EndsWith("s", StringComparison.Ordinal))
		{
			perUnit = TicksPerSecond;
			text = text[..^1];
		}
		else
		{
			return false;
		}

		if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
			return false;
		var ticks = decimal.Round(value * perUnit, MidpointRounding.AwayFromZero);
		if (ticks > TimeSpan.MaxValue.Ticks)
			return false;
		duration = TimeSpan.FromTicks((long)ticks);
		return true;
	}

	private static string ExactSeconds(TimeSpan time) =>
		(time.Ticks / TicksPerSecond).ToString("0.#######", CultureInfo.InvariantCulture) + "s";

	/// <summary>+, -, *, /, unary -, += and -=, widening from an int and a long, the orders, ==, !=, Equals and CompareTo.</summary>
	private static int Arithmetic()
	{
		var sum = 0;
		var a = 12.50m;
		var b = Parse("-3.125");
		long big = 9_000_000_000;
		decimal c = 7;
		sum = Mix(sum, Text((a + b).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((a - b).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((a * b).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((a / c).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((1m / 3m * 3m).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((-a + big).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text((a * Rate).ToString(CultureInfo.InvariantCulture)));
		var total = 0m;
		for (var i = 1; i <= 10; i++)
			total += 0.1m * i;
		total -= c;
		sum = Mix(sum, Text(total.ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, a > b ? 1 : 2);
		sum = Mix(sum, a < big ? 1 : 2);
		sum = Mix(sum, b <= -3.125m ? 1 : 2);
		sum = Mix(sum, a >= 12.5m ? 1 : 2);
		sum = Mix(sum, a == 12.5m ? 1 : 2);
		sum = Mix(sum, a != 12.5m ? 1 : 2);
		sum = Mix(sum, a.Equals(12.500m) ? 1 : 2);
		sum = Mix(sum, a.CompareTo(b) * 10 + b.CompareTo(a) * 3 + a.CompareTo(12.5000m));
		sum = Mix(sum, a is 12.5m ? 1 : 2);
		sum = Mix(sum, b is < 0m and > -4m ? 1 : 2);
		sum = Mix(sum, Kind(a) + Kind(0.00m) + Kind(b));
		sum = Mix(sum, Text(Scaled(a).ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text(Scaled(a, 0.5m).ToString(CultureInfo.InvariantCulture)));
		return sum;
	}

	private static int Kind(decimal value) => value switch
	{
		0m => 1,
		> 10m => 2,
		_ => 3,
	};

	private static decimal Scaled(decimal value, decimal by = 2) => value * by;

	/// <summary>Round with each mode and count of places, Round without either, Floor, Ceiling, Truncate, and casts to an int and a long.</summary>
	private static int Rounding()
	{
		var sum = 0;
		decimal[] values = [2.5m, -2.5m, 3.5m, 2.345m, -2.345m, 0.0049m, -0.0049m, 1.99999m, 123456789.987654321m];
		foreach (var value in values)
		{
			sum = Mix(sum, Text(decimal.Round(value).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, 2).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, 2, MidpointRounding.AwayFromZero).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, 1, MidpointRounding.ToZero).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, 1, MidpointRounding.ToNegativeInfinity).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Round(value, 1, MidpointRounding.ToPositiveInfinity).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Floor(value).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Ceiling(value).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(decimal.Truncate(value).ToString(CultureInfo.InvariantCulture)));
			sum = Mix(sum, (int)value);
			sum = Mix(sum, (int)((long)(value * 1000) % 1000003));
		}

		return sum;
	}

	/// <summary>ToString with and without a culture and a format, Parse with a style and the culture, and TryParse of texts it refuses.</summary>
	private static int Texts()
	{
		var sum = 0;
		decimal[] values = [1.50m, -0.00m, 0.000m, 100m, -7.0001m, 0.12345678m, 79228162514264337593543950335m];
		foreach (var value in values)
		{
			sum = Mix(sum, Text(value.ToString()));
			sum = Mix(sum, Text(value.ToString("0.#######", CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(value.ToString("0.00##", CultureInfo.InvariantCulture)));
			sum = Mix(sum, Text(value.ToString("0", CultureInfo.InvariantCulture)));
		}

		string[] texts = [" -12.340 ", "+.5", "5.", "1,000", "1e3", "-", "", " - 1", "0.000000000000000000000000000051", "79228162514264337593543950336"];
		foreach (var text in texts)
		{
			sum = Mix(sum, decimal.TryParse(text, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsed)
				? Text(parsed.ToString(CultureInfo.InvariantCulture))
				: 3);
		}

		try
		{
			sum = Mix(sum, Text(Parse("12x").ToString(CultureInfo.InvariantCulture)));
		}
		catch (FormatException)
		{
			sum = Mix(sum, 11);
		}

		return sum;
	}

	private static decimal Parse(string text) => decimal.Parse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

	/// <summary>A decimal in a record, a list, an array of zeros, a nullable local and a dictionary, whose keys 1.5 and 1.50 are one key.</summary>
	private static int Holds()
	{
		var sum = 0;
		var line = new Line("tea", 1.5m);
		sum = Mix(sum, line == new Line("tea", 1.50m) ? 1 : 2);
		sum = Mix(sum, line == new Line("tea", 1.51m) ? 1 : 2);
		var prices = new List<decimal> { 1.25m, 2m, 0.1m };
		var zeros = new decimal[3];
		zeros[1] = prices[0] + prices[2];
		var held = 0m;
		foreach (var price in prices)
			held += price;
		sum = Mix(sum, Text(held.ToString(CultureInfo.InvariantCulture)));
		sum = Mix(sum, Text(zeros[0].ToString(CultureInfo.InvariantCulture)) + Text(zeros[1].ToString(CultureInfo.InvariantCulture)));
		decimal? maybe = null;
		sum = Mix(sum, maybe is null ? 1 : 2);
		maybe = 2.5m;
		sum = Mix(sum, Text(maybe.Value.ToString(CultureInfo.InvariantCulture)));
		var counts = new Dictionary<decimal, int>();
		decimal[] keys = [1.5m, 1.50m, 2m, 2.0m, 1.500m];
		foreach (var key in keys)
			counts[key] = counts.TryGetValue(key, out var count) ? count + 1 : 1;
		sum = Mix(sum, counts.Count * 10 + counts[1.5m]);
		return sum;
	}

	/// <summary>Overflows of a sum, a product and casts, and a division by zero, which every target throws.</summary>
	private static int Overflows()
	{
		var sum = 0;
		var max = decimal.MaxValue;
		sum = Mix(sum, Throws(() => max + 1m));
		sum = Mix(sum, Throws(() => max * 1.1m));
		sum = Mix(sum, Throws(() => max / 0.5m));
		sum = Mix(sum, Throws(() => 1m / (max - max)));
		sum = Mix(sum, Throws(() => (decimal)(long)max));
		sum = Mix(sum, Throws(() => (decimal)(int)(max / max * 3000000000m)));
		sum = Mix(sum, Throws(() => max + 0.4m));
		return sum;
	}

	private static int Throws(Func<decimal> compute)
	{
		try
		{
			return Text(compute().ToString(CultureInfo.InvariantCulture));
		}
		catch
		{
			return 5;
		}
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
