namespace InauguralSwim.Features;

/// <summary>
/// The text of an int, a uint or a long as .NET writes it with the invariant culture: <c>TryFormat</c> into a span of
/// chars without a format, which writes nothing and gives false when the span is too short, and <c>ToString</c> with the
/// format <c>D</c> or <c>d</c>, which pads the digits with zeros to a least count after the sign, and <c>X</c> or
/// <c>x</c>, the hexadecimal digits of the value's bits in upper or lower case, padded the same way, and <c>N0</c> of a
/// long, its digits in groups of three.
/// </summary>
internal static class NumberFormat
{
	/// <summary>Reads the digits of the value as negative remainders, which hold those of int.MinValue.</summary>
	public static bool TryFormat(int value, Span<char> destination, out int charsWritten)
	{
		var count = value < 0 ? 1 : 0;
		var rest = value;
		do
		{
			count++;
			rest /= 10;
		}
		while (rest != 0);

		if (count > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		if (value < 0)
			destination[0] = '-';
		rest = value;
		var at = count - 1;
		do
		{
			var digit = rest % 10;
			destination[at] = (char)('0' + (digit < 0 ? -digit : digit));
			at--;
			rest /= 10;
		}
		while (rest != 0);

		charsWritten = count;
		return true;
	}

	/// <summary><c>TryFormat</c> of a uint, whose name is its own because Java holds a uint as an int.</summary>
	public static bool TryFormatUInt(uint value, Span<char> destination, out int charsWritten)
	{
		var count = 0;
		var rest = value;
		do
		{
			count++;
			rest /= 10u;
		}
		while (rest != 0u);

		if (count > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		rest = value;
		for (var at = count - 1; at >= 0; at--)
		{
			destination[at] = (char)('0' + (int)(rest % 10u));
			rest /= 10u;
		}

		charsWritten = count;
		return true;
	}

	public static bool TryFormat(long value, Span<char> destination, out int charsWritten)
	{
		if (value < ExactLimit() && value > -ExactLimit())
			return TryFormatExact((double)value, destination, out charsWritten);

		var count = value < 0 ? 1 : 0;
		var rest = value;
		do
		{
			count++;
			rest /= 10;
		}
		while (rest != 0);

		if (count > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		if (value < 0)
			destination[0] = '-';
		rest = value;
		var at = count - 1;
		do
		{
			var digit = (int)(rest % 10);
			destination[at] = (char)('0' + (digit < 0 ? -digit : digit));
			at--;
			rest /= 10;
		}
		while (rest != 0);

		charsWritten = count;
		return true;
	}

	/// <summary>
	/// <c>TryFormat</c> of a whole number whose magnitude is below 2^53. One past an int is written from two ints, its last
	/// nine digits and those before them. Its quotient by 1e9 rounds to no whole number above it, so the cast of the
	/// quotient gives the digits before.
	/// </summary>
	private static bool TryFormatExact(double value, Span<char> destination, out int charsWritten)
	{
		if (value >= int.MinValue && value <= int.MaxValue)
			return TryFormat((int)value, destination, out charsWritten);

		var magnitude = value < 0.0 ? -value : value;
		var high = (int)(magnitude / 1e9);
		var low = (int)(magnitude - high * 1e9);
		var count = value < 0.0 ? 10 : 9;
		var rest = high;
		while (rest != 0)
		{
			count++;
			rest /= 10;
		}

		if (count > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		if (value < 0.0)
			destination[0] = '-';
		for (var at = count - 1; at >= count - 9; at--)
		{
			destination[at] = (char)('0' + low % 10);
			low /= 10;
		}

		for (var at = count - 10; high != 0; at--)
		{
			destination[at] = (char)('0' + high % 10);
			high /= 10;
		}

		charsWritten = count;
		return true;
	}

	/// <summary>
	/// The magnitude below which a long is written from a double: 2^53 in TypeScript, whose long is a bigint. It is 0, which
	/// no magnitude is below, in Dart and Java, where the digits of a long take less time than those of a double.
	/// </summary>
	[Bind("ts", "9007199254740992n")]
	[Bind("dart", "0")]
	[Bind("java", "0L")]
	private static long ExactLimit() => 9007199254740992;

	/// <summary><c>value.ToString("D" + digits)</c>: a minus sign of a negative value, then its digits padded with zeros to <paramref name="digits"/>.</summary>
	public static string ToDecimal(int value, int digits)
	{
		var text = value < 0 ? (value == int.MinValue ? "2147483648" : (-value).ToString()) : value.ToString();
		while (text.Length < digits)
			text = "0" + text;
		return value < 0 ? "-" + text : text;
	}

	/// <summary><c>value.ToString("x" + digits)</c>, or <c>"X"</c> with <paramref name="upper"/>: the hexadecimal digits of the bits.</summary>
	public static string ToHex(int value, int digits, bool upper) => ToHexUInt(unchecked((uint)value), digits, upper);

	public static string ToHexUInt(uint value, int digits, bool upper)
	{
		var letters = upper ? "0123456789ABCDEF" : "0123456789abcdef";
		var text = "";
		var rest = value;
		do
		{
			text = letters[(int)(rest & 15u)] + text;
			rest >>= 4;
		}
		while (rest != 0u);

		while (text.Length < digits)
			text = "0" + text;
		return text;
	}

	/// <summary><c>value.ToString("N0")</c> of a long: a minus sign of a negative value, then its digits with a comma before each group of three.</summary>
	public static string ToGrouped(long value)
	{
		var text = "";
		var rest = value;
		var count = 0;
		do
		{
			if (count > 0 && count % 3 == 0)
				text = "," + text;
			var digit = (int)(rest % 10L);
			text = (char)('0' + (digit < 0 ? -digit : digit)) + text;
			rest /= 10L;
			count++;
		}
		while (rest != 0L);

		return value < 0L ? "-" + text : text;
	}
}
