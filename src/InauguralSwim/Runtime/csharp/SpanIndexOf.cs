namespace InauguralSwim.Features;

/// <summary>
/// <c>MemoryExtensions.IndexOf</c> of a span of <c>int</c>, <c>double</c>, <c>char</c> or <c>string</c> and one value,
/// compared as <c>Array.IndexOf</c> compares, so NaN finds NaN, -0.0 finds 0.0 and a string is compared by its chars. It
/// gives the index in the span, and <c>Contains</c> is whether it is 0 or more. A span of <c>byte</c>, <c>sbyte</c>,
/// <c>short</c> or <c>ushort</c> is an array of ints in every target, so the transpiler calls the method of ints, and
/// <c>IndexOfAny</c> of two or three values of it.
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

	/// <summary><c>MemoryExtensions.IndexOfAny</c> of a span of ints and two values.</summary>
	public static int IndexOfAny(ReadOnlySpan<int> span, int first, int second)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == first || span[i] == second)
				return i;
		}

		return -1;
	}

	/// <summary><c>MemoryExtensions.IndexOfAny</c> of a span of ints and three values.</summary>
	public static int IndexOfAny(ReadOnlySpan<int> span, int first, int second, int third)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == first || span[i] == second || span[i] == third)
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

	public static int IndexOf(ReadOnlySpan<string> span, string value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				return i;
		}

		return -1;
	}
}
