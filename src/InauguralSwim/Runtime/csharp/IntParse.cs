namespace InauguralSwim.Features;

/// <summary>
/// <c>Parse</c> and <c>TryParse</c> of an <c>int</c>, a <c>uint</c> and a <c>ushort</c> of a string or a span of chars as
/// .NET parses them with the invariant culture: white space at either end where the style allows it, one sign where it
/// allows it, and the digits 0 to 9, or the hexadecimal digits with <c>AllowHexSpecifier</c>, after which only
/// <c>'\0'</c> may follow. A value past the type is an overflow. A style is the bits of <c>NumberStyles</c> of
/// <c>AllowLeadingWhite</c> (1), <c>AllowTrailingWhite</c> (2), <c>AllowLeadingSign</c> (4) and
/// <c>AllowHexSpecifier</c> (512). Each target's own parse takes other digits, other white space, a hexadecimal prefix
/// or wider values.
/// </summary>
internal static class IntParse
{
	private const int Parsed = 0;
	private const int Malformed = 1;
	private const int Overflowed = 2;

	private const int LeadingWhite = 1;
	private const int TrailingWhite = 2;
	private const int LeadingSign = 4;
	private const int Hex = 512;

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

	public static int Parse(string s, int styles)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		return Parse(s.AsSpan(), styles);
	}

	public static int Parse(ReadOnlySpan<char> s, int styles)
	{
		var outcome = ScanSpan(s, styles, true, out var magnitude, out var negative);
		if (outcome == Malformed)
			throw new FormatException("The input string was not in a correct format.");
		if (outcome == Overflowed)
			throw new OverflowException("Value was either too large or too small for an Int32.");
		return ToInt(magnitude, negative, styles);
	}

	public static bool TryParse(string? s, int styles, out int result)
	{
		if (s is null)
		{
			result = 0;
			return false;
		}

		return TryParse(s.AsSpan(), styles, out result);
	}

	public static bool TryParse(ReadOnlySpan<char> s, int styles, out int result)
	{
		if (ScanSpan(s, styles, true, out var magnitude, out var negative) != Parsed)
		{
			result = 0;
			return false;
		}

		result = ToInt(magnitude, negative, styles);
		return true;
	}

	public static uint ParseUInt(string s, int styles)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		return ParseUInt(s.AsSpan(), styles);
	}

	public static uint ParseUInt(ReadOnlySpan<char> s, int styles)
	{
		var outcome = ScanSpan(s, styles, false, out var magnitude, out _);
		if (outcome == Malformed)
			throw new FormatException("The input string was not in a correct format.");
		if (outcome == Overflowed)
			throw new OverflowException("Value was either too large or too small for a UInt32.");
		return magnitude;
	}

	public static bool TryParseUInt(string? s, int styles, out uint result)
	{
		if (s is null)
		{
			result = 0;
			return false;
		}

		return TryParseUInt(s.AsSpan(), styles, out result);
	}

	public static bool TryParseUInt(ReadOnlySpan<char> s, int styles, out uint result)
	{
		if (ScanSpan(s, styles, false, out var magnitude, out _) != Parsed)
		{
			result = 0;
			return false;
		}

		result = magnitude;
		return true;
	}

	public static ushort ParseUShort(string s, int styles)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		return ParseUShort(s.AsSpan(), styles);
	}

	public static ushort ParseUShort(ReadOnlySpan<char> s, int styles)
	{
		var outcome = ScanSpan(s, styles, false, out var magnitude, out _);
		if (outcome == Malformed)
			throw new FormatException("The input string was not in a correct format.");
		if (outcome == Overflowed || magnitude > 65535u)
			throw new OverflowException("Value was either too large or too small for a UInt16.");
		return (ushort)magnitude;
	}

	public static bool TryParseUShort(string? s, int styles, out ushort result)
	{
		if (s is null)
		{
			result = 0;
			return false;
		}

		return TryParseUShort(s.AsSpan(), styles, out result);
	}

	public static bool TryParseUShort(ReadOnlySpan<char> s, int styles, out ushort result)
	{
		if (ScanSpan(s, styles, false, out var magnitude, out _) != Parsed || magnitude > 65535u)
		{
			result = 0;
			return false;
		}

		result = (ushort)magnitude;
		return true;
	}

	/// <summary>The int of a magnitude that <see cref="ScanSpan"/> took, or of the bits of a hexadecimal one.</summary>
	private static int ToInt(uint magnitude, bool negative, int styles)
	{
		if ((styles & Hex) != 0)
			return unchecked((int)magnitude);
		if (!negative)
			return (int)magnitude;
		return magnitude == 2147483648u ? int.MinValue : -(int)magnitude;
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

	/// <summary>
	/// Reads the magnitude of a text of the style, and whether it has a minus sign. A signed decimal is in range up to
	/// 2^31, or 2^31 - 1 without a minus sign, an unsigned decimal up to 2^32 - 1, or 0 with a minus sign, and a
	/// hexadecimal one has at most 8 digits after its leading zeros. It reads on past an overflow, so text after the
	/// digits makes the outcome malformed and not overflowed, as .NET's does.
	/// </summary>
	private static int ScanSpan(ReadOnlySpan<char> s, int styles, bool signed, out uint magnitude, out bool negative)
	{
		magnitude = 0;
		negative = false;
		var at = 0;
		var end = s.Length;
		if ((styles & LeadingWhite) != 0)
		{
			while (at < end && IsWhite(s[at]))
				at++;
		}

		var hex = (styles & Hex) != 0;
		if (!hex && (styles & LeadingSign) != 0 && at < end && (s[at] == '-' || s[at] == '+'))
		{
			negative = s[at] == '-';
			at++;
		}

		if (at == end || HexDigit(s[at], hex) < 0)
			return Malformed;
		var sum = 0u;
		var overflowed = false;
		var significant = 0;
		while (at < end)
		{
			var digit = HexDigit(s[at], hex);
			if (digit < 0)
				break;
			if (hex)
			{
				if (significant > 0 || digit > 0)
					significant++;
				if (significant > 8)
					overflowed = true;
				else
					sum = (sum << 4) | (uint)digit;
			}
			else if (sum > 429496729u || (sum == 429496729u && digit > 5))
			{
				overflowed = true;
			}
			else if (!overflowed)
			{
				sum = sum * 10u + (uint)digit;
			}

			at++;
		}

		if (at < end && IsWhite(s[at]))
		{
			if ((styles & TrailingWhite) == 0)
				return Malformed;
			while (at < end && IsWhite(s[at]))
				at++;
		}

		while (at < end && s[at] == '\0')
			at++;
		if (at < end)
			return Malformed;
		if (!hex && signed && sum > (negative ? 2147483648u : 2147483647u))
			overflowed = true;
		if (!hex && !signed && negative && sum != 0u)
			overflowed = true;
		if (overflowed)
			return Overflowed;
		magnitude = sum;
		return Parsed;
	}

	/// <summary>The value of a decimal digit, or of a hexadecimal one with <paramref name="hex"/>, or -1.</summary>
	private static int HexDigit(char c, bool hex)
	{
		if (c >= '0' && c <= '9')
			return c - '0';
		if (!hex)
			return -1;
		if (c >= 'a' && c <= 'f')
			return c - 'a' + 10;
		if (c >= 'A' && c <= 'F')
			return c - 'A' + 10;
		return -1;
	}

	private static bool IsWhite(char c) => c == ' ' || (c >= '\t' && c <= '\r');

	private static bool IsDigit(char c) => c >= '0' && c <= '9';
}
