namespace InauguralSwim.Features;

/// <summary>
/// <c>MemoryExtensions.StartsWith</c>, <c>EndsWith</c> and <c>SequenceEqual</c> of two spans of <c>int</c>, which compare
/// each element by its value. A span of <c>byte</c>, <c>sbyte</c>, <c>short</c> or <c>ushort</c> is an array of ints in
/// every target, so the transpiler calls these methods for it.
/// </summary>
internal static class SpanSequence
{
	public static bool StartsWith(ReadOnlySpan<int> span, ReadOnlySpan<int> value) => value.Length <= span.Length && Same(span, 0, value);

	public static bool EndsWith(ReadOnlySpan<int> span, ReadOnlySpan<int> value) => value.Length <= span.Length && Same(span, span.Length - value.Length, value);

	public static bool SequenceEqual(ReadOnlySpan<int> span, ReadOnlySpan<int> other) => span.Length == other.Length && Same(span, 0, other);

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
