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

	public static int LastIndexOfAny(ReadOnlySpan<char> span, char value0, char value1)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			var c = span[i];
			if (c == value0 || c == value1)
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAny(ReadOnlySpan<char> span, char value0, char value1, char value2)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			var c = span[i];
			if (c == value0 || c == value1 || c == value2)
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAny(ReadOnlySpan<char> span, ReadOnlySpan<char> values)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (Contains(values, span[i]))
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (InRange(span[i], lowInclusive, highInclusive))
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExceptInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (!InRange(span[i], lowInclusive, highInclusive))
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAnyInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (InRange(span[i], lowInclusive, highInclusive))
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAnyExceptInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (!InRange(span[i], lowInclusive, highInclusive))
				return i;
		}

		return -1;
	}

	public static bool ContainsAnyInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive) => IndexOfAnyInRange(span, lowInclusive, highInclusive) >= 0;

	public static bool ContainsAnyExceptInRange(ReadOnlySpan<char> span, char lowInclusive, char highInclusive) =>
		IndexOfAnyExceptInRange(span, lowInclusive, highInclusive) >= 0;

	/// <summary>Whether every char is white space, as <c>char.IsWhiteSpace</c> gives. An empty span is.</summary>
	public static bool IsWhiteSpace(ReadOnlySpan<char> span)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (!char.IsWhiteSpace(span[i]))
				return false;
		}

		return true;
	}

	public static void Reverse(Span<char> span)
	{
		var i = 0;
		var j = span.Length - 1;
		while (i < j)
		{
			var c = span[i];
			span[i] = span[j];
			span[j] = c;
			i++;
			j--;
		}
	}

	/// <summary>
	/// <c>TryWrite</c> of an interpolated string, whose text <paramref name="text"/> is: it copies the text to the start of
	/// the destination and gives true, or writes nothing and gives false with no chars written when the destination is
	/// shorter.
	/// </summary>
	public static bool TryWrite(Span<char> destination, string text, out int charsWritten)
	{
		if (text.Length > destination.Length)
		{
			charsWritten = 0;
			return false;
		}

		text.AsSpan().CopyTo(destination);
		charsWritten = text.Length;
		return true;
	}

	/// <summary>
	/// <c>Overlaps</c> of the span of <paramref name="array"/> at <paramref name="offset"/> of <paramref name="length"/>
	/// chars and the span of <paramref name="other"/> at <paramref name="otherOffset"/>: they overlap when they view one
	/// array and share a char, and the offset is where the second starts from the start of the first. An empty span
	/// overlaps none.
	/// </summary>
	public static bool Overlaps(char[] array, int offset, int length, char[] other, int otherOffset, int otherLength, out int elementOffset)
	{
		var distance = otherOffset - offset;
		if (length == 0 || otherLength == 0 || !ReferenceEquals(array, other) || distance >= length || distance <= -otherLength)
		{
			elementOffset = 0;
			return false;
		}

		elementOffset = distance;
		return true;
	}

	public static bool Overlaps(char[] array, int offset, int length, char[] other, int otherOffset, int otherLength) =>
		Overlaps(array, offset, length, other, otherOffset, otherLength, out _);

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

	/// <summary>Whether the span is the string, as a constant pattern of a string tests a span of chars.</summary>
	public static bool IsText(ReadOnlySpan<char> span, string text)
	{
		if (span.Length != text.Length)
			return false;
		for (var i = 0; i < text.Length; i++)
		{
			if (span[i] != text[i])
				return false;
		}

		return true;
	}

	/// <summary>
	/// <c>Split</c> of a char into ranges, with the options <c>RemoveEmptyEntries</c> and <c>TrimEntries</c> as two bools.
	/// It writes the range of each part until the destination's last slot, which takes the rest of the source, and gives
	/// the number it wrote, as .NET's does.
	/// </summary>
	public static int Split(ReadOnlySpan<char> source, Span<Range> destination, char separator, bool removeEmpty, bool trim) =>
		SplitParts(source, destination, separator, [], 0, removeEmpty, trim);

	/// <summary><c>Split</c> of a run of chars into ranges. An empty run splits nothing.</summary>
	public static int Split(ReadOnlySpan<char> source, Span<Range> destination, ReadOnlySpan<char> separator, bool removeEmpty, bool trim) =>
		SplitParts(source, destination, '\0', separator, 1, removeEmpty, trim);

	/// <summary><c>SplitAny</c> of chars into ranges. No chars split at white space, as <c>char.IsWhiteSpace</c> gives it.</summary>
	public static int SplitAny(ReadOnlySpan<char> source, Span<Range> destination, ReadOnlySpan<char> separators, bool removeEmpty, bool trim) =>
		SplitParts(source, destination, '\0', separators, 2, removeEmpty, trim);

	/// <summary>
	/// The parts of a split, whose separator is one char of <paramref name="kind"/> 0, the run <paramref name="separators"/>
	/// of kind 1, or any char of it of kind 2. With <paramref name="removeEmpty"/>, the separators after the last slot but
	/// one that would make empty parts are skipped before the rest.
	/// </summary>
	private static int SplitParts(ReadOnlySpan<char> source, Span<Range> destination, char separator, ReadOnlySpan<char> separators, int kind, bool removeEmpty, bool trim)
	{
		if (destination.Length == 0)
			return 0;
		if (source.Length == 0)
		{
			if (removeEmpty)
				return 0;
			destination[0] = default;
			return 1;
		}

		var count = 0;
		var start = 0;
		if (destination.Length > 1 && !(kind == 1 && separators.Length == 0))
		{
			var at = 0;
			while (at < source.Length)
			{
				var length = SeparatorAt(source, at, separator, separators, kind);
				if (length == 0)
				{
					at++;
					continue;
				}

				var first = start;
				var last = at;
				if (trim)
				{
					first = Start(source, first, last);
					last = End(source, first, last);
				}

				start = at + length;
				at = start;
				if (first != last || !removeEmpty)
				{
					destination[count] = first..last;
					count++;
					if (count == destination.Length - 1)
					{
						start = SkipEmpty(source, start, separator, separators, kind, removeEmpty, trim);
						break;
					}
				}
			}
		}

		var from = start;
		var end = source.Length;
		if (trim)
		{
			from = Start(source, from, end);
			end = End(source, from, end);
		}

		if (from != end || !removeEmpty)
		{
			destination[count] = from..end;
			count++;
		}

		return count;
	}

	/// <summary>
	/// Where the part of a split that starts at <paramref name="start"/> ends, as the enumerator that <c>Split</c> of a char
	/// gives it to <c>foreach</c>: the index of the next separator at or after it, or the length.
	/// </summary>
	public static int SplitEnd(ReadOnlySpan<char> source, int start, char separator) => PartEnd(source, start, separator, [], 0);

	/// <summary>The end of a part of <c>Split</c> of a run of chars. An empty run splits nothing, so the part ends at the length.</summary>
	public static int SplitEnd(ReadOnlySpan<char> source, int start, ReadOnlySpan<char> separator) =>
		separator.Length == 0 ? source.Length : PartEnd(source, start, '\0', separator, 1);

	/// <summary>The end of a part of <c>SplitAny</c> of chars. No chars split at white space, as <c>char.IsWhiteSpace</c> gives it.</summary>
	public static int SplitAnyEnd(ReadOnlySpan<char> source, int start, ReadOnlySpan<char> separators) => PartEnd(source, start, '\0', separators, 2);

	private static int PartEnd(ReadOnlySpan<char> source, int start, char separator, ReadOnlySpan<char> separators, int kind)
	{
		for (var at = start; at < source.Length; at++)
		{
			if (SeparatorAt(source, at, separator, separators, kind) > 0)
				return at;
		}

		return source.Length;
	}

	/// <summary>Where the rest of a split starts after the separators that would make empty parts, when those are removed.</summary>
	private static int SkipEmpty(ReadOnlySpan<char> source, int start, char separator, ReadOnlySpan<char> separators, int kind, bool removeEmpty, bool trim)
	{
		while (removeEmpty && start < source.Length)
		{
			var skipped = start;
			if (trim)
			{
				while (skipped < source.Length && char.IsWhiteSpace(source[skipped]) && SeparatorAt(source, skipped, separator, separators, kind) == 0)
					skipped++;
			}

			var next = skipped < source.Length ? SeparatorAt(source, skipped, separator, separators, kind) : 0;
			if (next == 0)
				return start;
			start = skipped + next;
		}

		return start;
	}

	/// <summary>The length of the separator of a split at a position, or 0 when none starts there.</summary>
	private static int SeparatorAt(ReadOnlySpan<char> source, int at, char separator, ReadOnlySpan<char> separators, int kind)
	{
		if (kind == 0)
			return source[at] == separator ? 1 : 0;
		if (kind == 2)
		{
			if (separators.Length == 0)
				return char.IsWhiteSpace(source[at]) ? 1 : 0;
			return Contains(separators, source[at]) ? 1 : 0;
		}

		return at + separators.Length <= source.Length && Same(source, at, separators) ? separators.Length : 0;
	}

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

	/// <summary>Whether a char is in the range as .NET tests it, by 16-bit differences, so a range whose high is below its low wraps.</summary>
	private static bool InRange(char c, char lowInclusive, char highInclusive) => ((c - lowInclusive) & 0xFFFF) <= ((highInclusive - lowInclusive) & 0xFFFF);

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
