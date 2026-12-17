namespace InauguralSwim.Features;

/// <summary>
/// <c>SearchValues&lt;char&gt;</c> as .NET has it: a set of chars made once by <c>SearchValues.Create</c>, which
/// <c>Contains</c> tests and the members of <c>MemoryExtensions</c> of a span of chars search for. An ASCII char is found
/// in a table of 128, and another in the list of the others, which a set of chars to search for keeps short.
/// </summary>
internal sealed class SearchValues
{
	private readonly bool[] _ascii = new bool[128];
	private readonly char[] _others;

	public SearchValues(ReadOnlySpan<char> values)
	{
		var count = 0;
		for (var i = 0; i < values.Length; i++)
		{
			if (values[i] < 128)
				_ascii[values[i]] = true;
			else
				count++;
		}

		_others = new char[count];
		var at = 0;
		for (var i = 0; i < values.Length; i++)
		{
			if (values[i] >= 128)
			{
				_others[at] = values[i];
				at++;
			}
		}
	}

	/// <summary>
	/// The set of the chars of a string, which <c>SearchValues.Create</c> of a string that is not a name gives where its
	/// chars cannot be read into a local first, as in a static field's value.
	/// </summary>
	public static SearchValues OfText(string values) => new SearchValues(values);

	public bool Contains(char value)
	{
		if (value < 128)
			return _ascii[value];
		for (var i = 0; i < _others.Length; i++)
		{
			if (_others[i] == value)
				return true;
		}

		return false;
	}

	public static int IndexOfAny(ReadOnlySpan<char> span, SearchValues values)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (values.Contains(span[i]))
				return i;
		}

		return -1;
	}

	public static int IndexOfAnyExcept(ReadOnlySpan<char> span, SearchValues values)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (!values.Contains(span[i]))
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAny(ReadOnlySpan<char> span, SearchValues values)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (values.Contains(span[i]))
				return i;
		}

		return -1;
	}

	public static int LastIndexOfAnyExcept(ReadOnlySpan<char> span, SearchValues values)
	{
		for (var i = span.Length - 1; i >= 0; i--)
		{
			if (!values.Contains(span[i]))
				return i;
		}

		return -1;
	}

	public static bool ContainsAny(ReadOnlySpan<char> span, SearchValues values) => IndexOfAny(span, values) >= 0;

	public static bool ContainsAnyExcept(ReadOnlySpan<char> span, SearchValues values) => IndexOfAnyExcept(span, values) >= 0;
}
