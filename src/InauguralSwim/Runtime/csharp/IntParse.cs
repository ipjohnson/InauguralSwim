namespace InauguralSwim.Features;

/// <summary>
/// <c>int.Parse</c> and <c>int.TryParse</c> of a string as .NET parses it with <c>NumberStyles.Integer</c> and the
/// invariant culture: white space at either end, one sign, and the digits 0 to 9, after which only <c>'\0'</c> may follow
/// the white space. A value past an int is an overflow. Each target's own parse takes other digits, other white space,
/// a hexadecimal prefix or wider values.
/// </summary>
internal static class IntParse
{
	private const int Parsed = 0;
	private const int Malformed = 1;
	private const int Overflowed = 2;

	public static int Parse(string s)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		var outcome = Scan(s, out var value);
		if (outcome == Malformed)
			throw new FormatException("The input string was not in a correct format.");
		if (outcome == Overflowed)
			throw new OverflowException("Value was either too large or too small for an Int32.");
		return value;
	}

	public static bool TryParse(string? s, out int result)
	{
		if (s is null)
		{
			result = 0;
			return false;
		}

		return Scan(s, out result) == Parsed;
	}

	/// <summary>
	/// Reads the digits as a negative sum, which holds int.MinValue, and reads on past an overflow, so text after the
	/// digits makes the outcome malformed and not overflowed, as .NET's does.
	/// </summary>
	private static int Scan(string s, out int value)
	{
		value = 0;
		var at = 0;
		var end = s.Length;
		while (at < end && IsWhite(s[at]))
			at++;
		var negative = false;
		if (at < end && (s[at] == '-' || s[at] == '+'))
		{
			negative = s[at] == '-';
			at++;
		}

		if (at == end || !IsDigit(s[at]))
			return Malformed;
		var sum = 0;
		var overflowed = false;
		while (at < end && IsDigit(s[at]))
		{
			var digit = s[at] - '0';
			if (sum < -214748364 || (sum == -214748364 && digit > 8))
				overflowed = true;
			else if (!overflowed)
				sum = sum * 10 - digit;
			at++;
		}

		while (at < end && IsWhite(s[at]))
			at++;
		while (at < end && s[at] == '\0')
			at++;
		if (at < end)
			return Malformed;
		if (!negative && sum == -2147483648)
			overflowed = true;
		if (overflowed)
			return Overflowed;
		value = negative ? sum : -sum;
		return Parsed;
	}

	private static bool IsWhite(char c) => c == ' ' || (c >= '\t' && c <= '\r');

	private static bool IsDigit(char c) => c >= '0' && c <= '9';
}
