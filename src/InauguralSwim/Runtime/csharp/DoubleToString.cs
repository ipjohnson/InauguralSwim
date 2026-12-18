using System.Globalization;

namespace InauguralSwim.Features;

/// <summary>
/// The text of a <c>double</c> as .NET Core 3.0 and later write it with <c>ToString()</c> and <c>"R"</c> in the invariant
/// culture: the shortest digits that read back as the double, and of those the closest to it. The text has no exponent
/// when the decimal point falls from 3 zeros before the first digit to the 17th digit or the last digit, whichever is
/// further, and is <c>d.dddE+XX</c> otherwise. A zero is <c>0</c> or <c>-0</c>, and the others are <c>NaN</c>,
/// <c>Infinity</c> and <c>-Infinity</c>. Each target's own text gives the digits in a layout of its own: TypeScript's
/// <c>String</c>, Dart's <c>toString</c> and Java's <c>Double.toString</c> from JDK 19 on, which this class reads.
/// </summary>
internal static class DoubleToString
{
	// The least normal double. Below it, Java's Double.toString writes two digits where one digit reads back but two are closer.
	private const double LeastNormal = 2.2250738585072014E-308;

	public static string Format(double value)
	{
		if (double.IsNaN(value))
			return "NaN";
		if (double.IsPositiveInfinity(value))
			return "Infinity";
		if (double.IsNegativeInfinity(value))
			return "-Infinity";
		if (value == 0.0)
			return 1.0 / value < 0.0 ? "-0" : "0";
		var magnitude = value < 0.0 ? -value : value;
		return Layout(value < 0.0, magnitude, Shortest(magnitude));
	}

	public static bool TryFormat(double value, Span<char> destination, out int charsWritten)
	{
		var text = Format(value);
		if (text.Length > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		for (var i = 0; i < text.Length; i++)
			destination[i] = text[i];
		charsWritten = text.Length;
		return true;
	}

	/// <summary>
	/// The text of a finite magnitude other than zero, with a sign when <paramref name="negative"/>, from
	/// <paramref name="shortest"/>, the target's own text of its shortest digits: digits with a decimal point or none, and
	/// an exponent of <c>e</c> or <c>E</c> with a sign or none, as each target writes it.
	/// </summary>
	internal static string Layout(bool negative, double magnitude, string shortest)
	{
		var digits = new char[shortest.Length];
		var count = 0;
		// The magnitude is 0.d1d2...dn times 10 to the power of scale.
		var scale = 0;
		var point = false;
		var at = 0;
		while (at < shortest.Length && shortest[at] != 'e' && shortest[at] != 'E')
		{
			var c = shortest[at];
			at++;
			if (c == '.')
			{
				point = true;
			}
			else if (count == 0 && c == '0')
			{
				if (point)
					scale--;
			}
			else
			{
				digits[count] = c;
				count++;
				if (!point)
					scale++;
			}
		}

		if (at < shortest.Length)
		{
			at++;
			var minus = shortest[at] == '-';
			if (shortest[at] == '-' || shortest[at] == '+')
				at++;
			var exponent = 0;
			while (at < shortest.Length)
			{
				exponent = exponent * 10 + (shortest[at] - '0');
				at++;
			}

			scale += minus ? -exponent : exponent;
		}

		while (digits[count - 1] == '0')
			count--;
		if (count == 2 && magnitude < LeastNormal)
		{
			var lower = digits[0] - '0';
			var nearer = digits[1] - '0' < 5 ? lower : lower + 1;
			var further = nearer == lower ? lower + 1 : lower;
			var one = ReadsBack(nearer, scale, magnitude) ? nearer : ReadsBack(further, scale, magnitude) ? further : 0;
			if (one == 10)
			{
				digits[0] = '1';
				count = 1;
				scale++;
			}
			else if (one > 0)
			{
				digits[0] = (char)('0' + one);
				count = 1;
			}
		}

		var text = new char[32];
		var length = 0;
		if (negative)
		{
			text[length] = '-';
			length++;
		}

		var most = count > 17 ? count : 17;
		if (scale > most || scale < -3)
		{
			text[length] = digits[0];
			length++;
			if (count > 1)
			{
				text[length] = '.';
				length++;
				for (var i = 1; i < count; i++)
				{
					text[length] = digits[i];
					length++;
				}
			}

			var power = scale - 1;
			text[length] = 'E';
			text[length + 1] = power < 0 ? '-' : '+';
			length += 2;
			if (power < 0)
				power = -power;
			if (power >= 100)
			{
				text[length] = (char)('0' + power / 100);
				length++;
				power %= 100;
			}

			text[length] = (char)('0' + power / 10);
			text[length + 1] = (char)('0' + power % 10);
			length += 2;
			return new string(text, 0, length);
		}

		if (scale > 0)
		{
			for (var i = 0; i < scale; i++)
			{
				text[length] = i < count ? digits[i] : '0';
				length++;
			}
		}
		else
		{
			text[length] = '0';
			length++;
		}

		var whole = scale > 0 ? scale : 0;
		if (count > whole)
		{
			text[length] = '.';
			length++;
			for (var i = scale; i < 0; i++)
			{
				text[length] = '0';
				length++;
			}

			for (var i = whole; i < count; i++)
			{
				text[length] = digits[i];
				length++;
			}
		}

		return new string(text, 0, length);
	}

	/// <summary>Whether <paramref name="digit"/> times 10 to the power of scale - 1 reads back as <paramref name="magnitude"/>.</summary>
	private static bool ReadsBack(int digit, int scale, double magnitude) =>
		double.Parse(digit + "E" + (scale - 1), NumberStyles.Float, CultureInfo.InvariantCulture) == magnitude;

	/// <summary>The shortest digits of a finite magnitude other than zero, which read back as it, in the target's own layout.</summary>
	[Bind("ts", "String({0})")]
	[Bind("dart", "{0}.toString()")]
	[Bind("java", "Double.toString({0})")]
	private static string Shortest(double magnitude) => magnitude.ToString("R", CultureInfo.InvariantCulture);
}
