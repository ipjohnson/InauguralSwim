namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Split</c> as .NET has it: each run between two separators is a part, the empty runs at the ends included.
/// Java's split takes a regular expression and drops the empty parts at the end, so Java writes this feature. The
/// overloads with options take <c>StringSplitOptions.TrimEntries</c>, which trims each part of .NET's white space, and
/// <c>RemoveEmptyEntries</c>, which then leaves out each empty part. Separators that are null or none are .NET's white
/// space. <c>SplitOnText</c> splits on a string, and has a name of its own so that Java tells a null separator of chars
/// from it.
/// </summary>
internal static class StringSplit
{
	public static string[] Split(string text, char separator)
	{
		var count = 1;
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == separator)
				count++;
		}

		var parts = new string[count];
		var at = 0;
		var start = 0;
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == separator)
			{
				parts[at] = text.Substring(start, i - start);
				at++;
				start = i + 1;
			}
		}

		parts[at] = text.Substring(start);
		return parts;
	}

	public static string[] Split(string text, char separator, bool removeEmpty, bool trim)
	{
		var parts = new List<string>();
		var start = 0;
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == separator)
			{
				Add(parts, text.Substring(start, i - start), removeEmpty, trim);
				start = i + 1;
			}
		}

		Add(parts, text.Substring(start), removeEmpty, trim);
		return parts.ToArray();
	}

	public static string[] Split(string text, char[]? separators, bool removeEmpty, bool trim)
	{
		var parts = new List<string>();
		var start = 0;
		for (var i = 0; i < text.Length; i++)
		{
			if (IsSeparator(text[i], separators))
			{
				Add(parts, text.Substring(start, i - start), removeEmpty, trim);
				start = i + 1;
			}
		}

		Add(parts, text.Substring(start), removeEmpty, trim);
		return parts.ToArray();
	}

	public static string[] SplitOnText(string text, string? separator, bool removeEmpty, bool trim)
	{
		if (separator is null || separator.Length == 0)
		{
			var parts = new List<string>();
			Add(parts, text, removeEmpty, trim);
			return parts.ToArray();
		}

		var found = new List<string>();
		var start = 0;
		var at = 0;
		while (at + separator.Length <= text.Length)
		{
			if (IsAt(text, at, separator))
			{
				Add(found, text.Substring(start, at - start), removeEmpty, trim);
				at += separator.Length;
				start = at;
			}
			else
			{
				at++;
			}
		}

		Add(found, text.Substring(start), removeEmpty, trim);
		return found.ToArray();
	}

	private static void Add(List<string> parts, string part, bool removeEmpty, bool trim)
	{
		var kept = trim ? part.Trim() : part;
		if (!removeEmpty || kept.Length > 0)
			parts.Add(kept);
	}

	private static bool IsAt(string text, int at, string separator)
	{
		for (var i = 0; i < separator.Length; i++)
		{
			if (text[at + i] != separator[i])
				return false;
		}

		return true;
	}

	private static bool IsSeparator(char c, char[]? separators)
	{
		if (separators is null || separators.Length == 0)
			return char.IsWhiteSpace(c);
		for (var i = 0; i < separators.Length; i++)
		{
			if (separators[i] == c)
				return true;
		}

		return false;
	}
}
