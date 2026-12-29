namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Trim</c>, <c>TrimStart</c> and <c>TrimEnd</c> as .NET has them. Without chars, or with chars that are null
/// or none, each takes the chars that <c>char.IsWhiteSpace</c> takes, the chars of Unicode's White_Space. TypeScript's and
/// Dart's trim take U+FEFF too, TypeScript's leaves U+0085, and Java's takes each char up to U+0020. A text that loses no
/// char is itself.
/// </summary>
internal static class StringTrim
{
	public static string Trim(string text) => Cut(text, Start(text, null), End(text, null));

	public static string Trim(string text, char trimChar) => Cut(text, Start(text, trimChar), End(text, trimChar));

	public static string Trim(string text, char[]? trimChars) => Cut(text, Start(text, trimChars), End(text, trimChars));

	public static string Trim(string text, ReadOnlySpan<char> trimChars) => Cut(text, StartIn(text, trimChars), EndIn(text, trimChars));

	public static string TrimStart(string text) => Cut(text, Start(text, null), text.Length);

	public static string TrimStart(string text, char trimChar) => Cut(text, Start(text, trimChar), text.Length);

	public static string TrimStart(string text, char[]? trimChars) => Cut(text, Start(text, trimChars), text.Length);

	public static string TrimStart(string text, ReadOnlySpan<char> trimChars) => Cut(text, StartIn(text, trimChars), text.Length);

	public static string TrimEnd(string text) => Cut(text, 0, End(text, null));

	public static string TrimEnd(string text, char trimChar) => Cut(text, 0, End(text, trimChar));

	public static string TrimEnd(string text, char[]? trimChars) => Cut(text, 0, End(text, trimChars));

	public static string TrimEnd(string text, ReadOnlySpan<char> trimChars) => Cut(text, 0, EndIn(text, trimChars));

	/// <summary>The run from <paramref name="start"/> to <paramref name="end"/>, empty when they cross, and the text itself when it is all of it.</summary>
	private static string Cut(string text, int start, int end)
	{
		if (start == 0 && end == text.Length)
			return text;
		return end <= start ? "" : text.Substring(start, end - start);
	}

	private static int Start(string text, char[]? trimChars)
	{
		var start = 0;
		while (start < text.Length && IsTrimmed(text[start], trimChars))
			start++;
		return start;
	}

	private static int End(string text, char[]? trimChars)
	{
		var end = text.Length;
		while (end > 0 && IsTrimmed(text[end - 1], trimChars))
			end--;
		return end;
	}

	private static int StartIn(string text, ReadOnlySpan<char> trimChars)
	{
		var start = 0;
		while (start < text.Length && IsTrimmedIn(text[start], trimChars))
			start++;
		return start;
	}

	private static int EndIn(string text, ReadOnlySpan<char> trimChars)
	{
		var end = text.Length;
		while (end > 0 && IsTrimmedIn(text[end - 1], trimChars))
			end--;
		return end;
	}

	private static int Start(string text, char trimChar)
	{
		var start = 0;
		while (start < text.Length && text[start] == trimChar)
			start++;
		return start;
	}

	private static int End(string text, char trimChar)
	{
		var end = text.Length;
		while (end > 0 && text[end - 1] == trimChar)
			end--;
		return end;
	}

	private static bool IsTrimmed(char c, char[]? trimChars)
	{
		if (trimChars is null || trimChars.Length == 0)
			return IsWhiteSpace(c);
		for (var i = 0; i < trimChars.Length; i++)
		{
			if (trimChars[i] == c)
				return true;
		}

		return false;
	}

	private static bool IsTrimmedIn(char c, ReadOnlySpan<char> trimChars)
	{
		for (var i = 0; i < trimChars.Length; i++)
		{
			if (trimChars[i] == c)
				return true;
		}

		return trimChars.Length == 0 && IsWhiteSpace(c);
	}

	private static bool IsWhiteSpace(char c) =>
		c == ' ' || (c >= '\t' && c <= '\r') || c == '\u0085' || c == '\u00A0' || c == '\u1680' || (c >= '\u2000' && c <= '\u200A')
		|| c == '\u2028' || c == '\u2029' || c == '\u202F' || c == '\u205F' || c == '\u3000';
}
