namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>MemoryExtensions</c> of a span of chars, compared as <c>StringComparison.Ordinal</c> compares, or as
/// <c>OrdinalIgnoreCase</c> by the methods whose names end with <c>IgnoreCase</c>. A char of the second compares by
/// <c>char.ToUpperInvariant</c>, except U+017F, which .NET keeps, and a surrogate pair by its code point's upper case. An
/// empty value is found at the start by <c>IndexOf</c> and at the end by <c>LastIndexOf</c>, and <c>Trim</c> of no chars
/// trims white space, as in .NET.
/// </summary>
internal static class CharSpan
{
	public static bool StartsWith(ReadOnlySpan<char> span, ReadOnlySpan<char> value) =>
		value.Length <= span.Length && Same(span, 0, value);

	public static bool StartsWith(ReadOnlySpan<char> span, char value) => span.Length > 0 && span[0] == value;

	public static bool StartsWithIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> value) =>
		value.Length <= span.Length && SameIgnoreCase(span, 0, value);

	public static bool EndsWith(ReadOnlySpan<char> span, ReadOnlySpan<char> value) =>
		value.Length <= span.Length && Same(span, span.Length - value.Length, value);

	public static bool EndsWith(ReadOnlySpan<char> span, char value) => span.Length > 0 && span[span.Length - 1] == value;

	public static bool EndsWithIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> value) =>
		value.Length <= span.Length && SameIgnoreCase(span, span.Length - value.Length, value);

	public static bool SequenceEqual(ReadOnlySpan<char> span, ReadOnlySpan<char> other) =>
		span.Length == other.Length && Same(span, 0, other);

	public static bool SequenceEqualIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> other) =>
		span.Length == other.Length && SameIgnoreCase(span, 0, other);

	public static int IndexOf(ReadOnlySpan<char> span, ReadOnlySpan<char> value)
	{
		for (var i = 0; i + value.Length <= span.Length; i++)
		{
			if (Same(span, i, value))
				return i;
		}

		return -1;
	}

	public static int IndexOfIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> value)
	{
		for (var i = 0; i + value.Length <= span.Length; i++)
		{
			if (SameIgnoreCase(span, i, value))
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(ReadOnlySpan<char> span, char value)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (span[i] == value)
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(ReadOnlySpan<char> span, ReadOnlySpan<char> value)
	{
		for (var i = span.Length - value.Length; i >= 0; i--)
		{
			if (Same(span, i, value))
				return i;
		}

		return -1;
	}

	public static int LastIndexOfIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> value)
	{
		for (var i = span.Length - value.Length; i >= 0; i--)
		{
			if (SameIgnoreCase(span, i, value))
				return i;
		}

		return -1;
	}

	public static bool Contains(ReadOnlySpan<char> span, char value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				return true;
		}

		return false;
	}

	public static bool Contains(ReadOnlySpan<char> span, ReadOnlySpan<char> value) => IndexOf(span, value) >= 0;

	public static bool ContainsIgnoreCase(ReadOnlySpan<char> span, ReadOnlySpan<char> value) => IndexOfIgnoreCase(span, value) >= 0;

	public static int IndexOfAny(ReadOnlySpan<char> span, char value0, char value1)
	{
		for (var i = 0; i < span.Length; i++)
		{
			var c = span[i];
			if (c == value0 || c == value1)
				return i;
		}

		return -1;
	}

	public static int IndexOfAny(ReadOnlySpan<char> span, char value0, char value1, char value2)
	{
		for (var i = 0; i < span.Length; i++)
		{
			var c = span[i];
			if (c == value0 || c == value1 || c == value2)
				return i;
		}

		return -1;
	}

	public static int IndexOfAny(ReadOnlySpan<char> span, ReadOnlySpan<char> values)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (Contains(values, span[i]))
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExcept(ReadOnlySpan<char> span, char value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] != value)
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExcept(ReadOnlySpan<char> span, char value0, char value1)
	{
		for (var i = 0; i < span.Length; i++)
		{
			var c = span[i];
			if (c != value0 && c != value1)
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExcept(ReadOnlySpan<char> span, char value0, char value1, char value2)
	{
		for (var i = 0; i < span.Length; i++)
		{
			var c = span[i];
			if (c != value0 && c != value1 && c != value2)
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExcept(ReadOnlySpan<char> span, ReadOnlySpan<char> values)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (!Contains(values, span[i]))
				return i;
		}

		return -1;
	}

	public static bool ContainsAny(ReadOnlySpan<char> span, char value0, char value1) => IndexOfAny(span, value0, value1) >= 0;

	public static bool ContainsAny(ReadOnlySpan<char> span, char value0, char value1, char value2) => IndexOfAny(span, value0, value1, value2) >= 0;

	public static bool ContainsAny(ReadOnlySpan<char> span, ReadOnlySpan<char> values) => IndexOfAny(span, values) >= 0;

	public static bool ContainsAnyExcept(ReadOnlySpan<char> span, char value) => IndexOfAnyExcept(span, value) >= 0;

	public static bool ContainsAnyExcept(ReadOnlySpan<char> span, char value0, char value1) => IndexOfAnyExcept(span, value0, value1) >= 0;

	public static bool ContainsAnyExcept(ReadOnlySpan<char> span, char value0, char value1, char value2) => IndexOfAnyExcept(span, value0, value1, value2) >= 0;

	public static bool ContainsAnyExcept(ReadOnlySpan<char> span, ReadOnlySpan<char> values) => IndexOfAnyExcept(span, values) >= 0;

	public static int Count(ReadOnlySpan<char> span, char value)
	{
		var count = 0;
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				count++;
		}

		return count;
	}

	/// <summary>The runs of <paramref name="value"/> that do not overlap, from the start. An empty value has none.</summary>
	public static int Count(ReadOnlySpan<char> span, ReadOnlySpan<char> value)
	{
		if (value.Length == 0)
			return 0;
		var count = 0;
		var i = 0;
		while (i + value.Length <= span.Length)
		{
			if (Same(span, i, value))
			{
				count++;
				i += value.Length;
			}
			else
			{
				i++;
			}
		}

		return count;
	}

	public static ReadOnlySpan<char> Trim(ReadOnlySpan<char> span)
	{
		var start = Start(span, 0, span.Length);
		return span.Slice(start, End(span, start, span.Length) - start);
	}

	public static ReadOnlySpan<char> Trim(ReadOnlySpan<char> span, char trimChar)
	{
		var start = StartOf(span, trimChar);
		return span.Slice(start, EndOf(span, start, trimChar) - start);
	}

	public static ReadOnlySpan<char> Trim(ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars)
	{
		var start = trimChars.Length == 0 ? Start(span, 0, span.Length) : StartOf(span, trimChars);
		var end = trimChars.Length == 0 ? End(span, start, span.Length) : EndOf(span, start, trimChars);
		return span.Slice(start, end - start);
	}

	public static ReadOnlySpan<char> TrimStart(ReadOnlySpan<char> span) => span.Slice(Start(span, 0, span.Length));

	public static ReadOnlySpan<char> TrimStart(ReadOnlySpan<char> span, char trimChar) => span.Slice(StartOf(span, trimChar));

	public static ReadOnlySpan<char> TrimStart(ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars) =>
		span.Slice(trimChars.Length == 0 ? Start(span, 0, span.Length) : StartOf(span, trimChars));

	public static ReadOnlySpan<char> TrimEnd(ReadOnlySpan<char> span) => span.Slice(0, End(span, 0, span.Length));

	public static ReadOnlySpan<char> TrimEnd(ReadOnlySpan<char> span, char trimChar) => span.Slice(0, EndOf(span, 0, trimChar));

	public static ReadOnlySpan<char> TrimEnd(ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars) =>
		span.Slice(0, trimChars.Length == 0 ? End(span, 0, span.Length) : EndOf(span, 0, trimChars));

	/// <summary>Whether <paramref name="value"/> is the run of <paramref name="span"/> at <paramref name="at"/>, which fits in it.</summary>
	private static bool Same(ReadOnlySpan<char> span, int at, ReadOnlySpan<char> value)
	{
		for (var i = 0; i < value.Length; i++)
		{
			if (span[at + i] != value[i])
				return false;
		}

		return true;
	}

	private static bool SameIgnoreCase(ReadOnlySpan<char> span, int at, ReadOnlySpan<char> value)
	{
		for (var i = 0; i < value.Length; i++)
		{
			var x = span[at + i];
			var y = value[i];
			if (i + 1 < value.Length && IsPair(x, span[at + i + 1]) && IsPair(y, value[i + 1]))
			{
				if (span.Slice(at + i, 2).ToString().ToUpperInvariant() != value.Slice(i, 2).ToString().ToUpperInvariant())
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

	private static int Start(ReadOnlySpan<char> span, int start, int end)
	{
		while (start < end && char.IsWhiteSpace(span[start]))
			start++;
		return start;
	}

	private static int End(ReadOnlySpan<char> span, int start, int end)
	{
		while (end > start && char.IsWhiteSpace(span[end - 1]))
			end--;
		return end;
	}

	private static int StartOf(ReadOnlySpan<char> span, char trimChar)
	{
		var start = 0;
		while (start < span.Length && span[start] == trimChar)
			start++;
		return start;
	}

	private static int EndOf(ReadOnlySpan<char> span, int start, char trimChar)
	{
		var end = span.Length;
		while (end > start && span[end - 1] == trimChar)
			end--;
		return end;
	}

	private static int StartOf(ReadOnlySpan<char> span, ReadOnlySpan<char> trimChars)
	{
		var start = 0;
		while (start < span.Length && Contains(trimChars, span[start]))
			start++;
		return start;
	}

	private static int EndOf(ReadOnlySpan<char> span, int start, ReadOnlySpan<char> trimChars)
	{
		var end = span.Length;
		while (end > start && Contains(trimChars, span[end - 1]))
			end--;
		return end;
	}
}
