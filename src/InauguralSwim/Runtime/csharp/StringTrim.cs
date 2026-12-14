namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Trim()</c> as .NET has it: it takes from both ends each char that <c>char.IsWhiteSpace</c> takes, the chars of
/// Unicode's White_Space. TypeScript's and Dart's trim take U+FEFF too, TypeScript's leaves U+0085, and Java's takes
/// each char up to U+0020.
/// </summary>
internal static class StringTrim
{
	public static string Trim(string text)
	{
		var start = 0;
		var end = text.Length;
		while (start < end && IsWhiteSpace(text[start]))
			start++;
		while (end > start && IsWhiteSpace(text[end - 1]))
			end--;
		if (start == 0 && end == text.Length)
			return text;
		return text.Substring(start, end - start);
	}

	private static bool IsWhiteSpace(char c) =>
		c == ' ' || (c >= '\t' && c <= '\r') || c == '\u0085' || c == '\u00A0' || c == '\u1680' || (c >= '\u2000' && c <= '\u200A')
		|| c == '\u2028' || c == '\u2029' || c == '\u202F' || c == '\u205F' || c == '\u3000';
}
