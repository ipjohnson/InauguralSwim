namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>string</c> with <c>StringComparison.OrdinalIgnoreCase</c>, as the feature char_span compares spans: a
/// char compares by <c>char.ToUpperInvariant</c>, except U+017F, which .NET keeps, and a surrogate pair by its code
/// point's upper case. Two strings that are null are equal, and null equals no string. An empty value is found at the
/// start of the search.
/// </summary>
internal static class StringIgnoreCase
{
	public static bool EqualsIgnoreCase(string? a, string? b)
	{
		if (a is null || b is null)
			return a is null && b is null;
		return a.Length == b.Length && Same(a, 0, b);
	}

	public static bool StartsWithIgnoreCase(string text, string value) => value.Length <= text.Length && Same(text, 0, value);

	public static bool EndsWithIgnoreCase(string text, string value) => value.Length <= text.Length && Same(text, text.Length - value.Length, value);

	public static int IndexOfIgnoreCase(string text, string value) => IndexOfIgnoreCase(text, value, 0);

	public static int IndexOfIgnoreCase(string text, string value, int startIndex)
	{
		for (var i = startIndex; i + value.Length <= text.Length; i++)
		{
			if (Same(text, i, value))
				return i;
		}

		return -1;
	}

	public static bool ContainsIgnoreCase(string text, string value) => IndexOfIgnoreCase(text, value, 0) >= 0;

	/// <summary>Whether <paramref name="value"/> is the run of <paramref name="text"/> at <paramref name="at"/>, ignoring case, which fits in it.</summary>
	private static bool Same(string text, int at, string value)
	{
		for (var i = 0; i < value.Length; i++)
		{
			var x = text[at + i];
			var y = value[i];
			if (i + 1 < value.Length && IsPair(x, text[at + i + 1]) && IsPair(y, value[i + 1]))
			{
				if (text.Substring(at + i, 2).ToUpperInvariant() != value.Substring(i, 2).ToUpperInvariant())
					return false;
				i++;
			}
			else if (x != y && Fold(x) != Fold(y))
			{
				return false;
			}
		}

		return true;
	}

	private static bool IsPair(char high, char low) => high >= '\uD800' && high <= '\uDBFF' && low >= '\uDC00' && low <= '\uDFFF';

	private static char Fold(char c) => c == 'ſ' ? c : char.ToUpperInvariant(c);
}
