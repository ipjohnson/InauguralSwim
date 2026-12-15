namespace InauguralSwim.Features;

/// <summary>
/// <c>MemoryExtensions.IndexOf</c> of a span of <c>int</c>, <c>double</c> or <c>char</c> and one value, compared as
/// <c>Array.IndexOf</c> compares, so NaN finds NaN and -0.0 finds 0.0. It gives the index in the span.
/// </summary>
internal static class SpanIndexOf
{
	public static int IndexOf(ReadOnlySpan<int> span, int value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				return i;
		}

		return -1;
	}

	public static int IndexOf(ReadOnlySpan<double> span, double value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			var a = span[i];
			if (a == value || (double.IsNaN(a) && double.IsNaN(value)))
				return i;
		}

		return -1;
	}

	public static int IndexOf(ReadOnlySpan<char> span, char value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				return i;
		}

		return -1;
	}
}
