namespace InauguralSwim.Features;

/// <summary>
/// <c>MemoryExtensions.StartsWith</c>, <c>EndsWith</c> and <c>SequenceEqual</c> of two spans of <c>int</c> or
/// <c>double</c>, and <c>IndexOf</c> of a span of <c>int</c> in another, which compare each element as its <c>Equals</c>
/// does, so NaN equals NaN and -0.0 equals 0.0. A span of <c>byte</c>, <c>sbyte</c>, <c>short</c> or <c>ushort</c> is an
/// array of ints in every target, so the transpiler calls the methods of ints for it.
/// </summary>
internal static class SpanSequence
{
	public static bool StartsWith(ReadOnlySpan<int> span, ReadOnlySpan<int> value) => value.Length <= span.Length && Same(span, 0, value);

	public static bool EndsWith(ReadOnlySpan<int> span, ReadOnlySpan<int> value) => value.Length <= span.Length && Same(span, span.Length - value.Length, value);

	public static bool SequenceEqual(ReadOnlySpan<int> span, ReadOnlySpan<int> other) => span.Length == other.Length && Same(span, 0, other);

	public static bool StartsWith(ReadOnlySpan<double> span, ReadOnlySpan<double> value) => value.Length <= span.Length && Same(span, 0, value);

	public static bool EndsWith(ReadOnlySpan<double> span, ReadOnlySpan<double> value) => value.Length <= span.Length && Same(span, span.Length - value.Length, value);

	public static bool SequenceEqual(ReadOnlySpan<double> span, ReadOnlySpan<double> other) => span.Length == other.Length && Same(span, 0, other);

	/// <summary>The index of the first run of <paramref name="span"/> equal to <paramref name="value"/>, 0 for an empty value, or -1.</summary>
	public static int IndexOf(ReadOnlySpan<int> span, ReadOnlySpan<int> value)
	{
		for (var at = 0; at <= span.Length - value.Length; at++)
		{
			if (Same(span, at, value))
				return at;
		}

		return -1;
	}

	private static bool Same(ReadOnlySpan<double> span, int at, ReadOnlySpan<double> value)
	{
		for (var i = 0; i < value.Length; i++)
		{
			var a = span[at + i];
			var b = value[i];
			if (a != b && !(double.IsNaN(a) && double.IsNaN(b)))
				return false;
		}

		return true;
	}

	private static bool Same(ReadOnlySpan<int> span, int at, ReadOnlySpan<int> value)
	{
		for (var i = 0; i < value.Length; i++)
		{
			if (span[at + i] != value[i])
				return false;
		}

		return true;
	}
}
