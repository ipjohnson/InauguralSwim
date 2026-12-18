namespace InauguralSwim.Features;

/// <summary>
/// <c>char.IsWhiteSpace</c> of a UTF-16 unit as .NET has it: the chars of Unicode's White_Space. TypeScript's and Dart's
/// own tests take U+FEFF, and Java's takes other chars. <c>string.IsNullOrWhiteSpace</c> tests each char with it.
/// </summary>
internal static class CharIsWhiteSpace
{
	public static bool IsWhiteSpace(char c) =>
		c == ' ' || (c >= '\t' && c <= '\r') || c == '\u0085' || c == '\u00A0' || c == '\u1680' || (c >= '\u2000' && c <= '\u200A')
		|| c == '\u2028' || c == '\u2029' || c == '\u202F' || c == '\u205F' || c == '\u3000';

	public static bool IsNullOrWhiteSpace(string? value)
	{
		if (value is null)
			return true;
		for (var i = 0; i < value.Length; i++)
		{
			if (!IsWhiteSpace(value[i]))
				return false;
		}

		return true;
	}
}
