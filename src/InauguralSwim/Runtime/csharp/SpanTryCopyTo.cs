namespace InauguralSwim.Features;

/// <summary>
/// <c>TryCopyTo</c> of a span of <c>int</c>, <c>double</c> or <c>char</c>: it copies the source to the start of the
/// destination and gives true, or copies nothing and gives false when the destination is shorter.
/// </summary>
internal static class SpanTryCopyTo
{
	public static bool TryCopyTo(ReadOnlySpan<int> source, Span<int> destination)
	{
		if (source.Length > destination.Length)
			return false;
		source.CopyTo(destination);
		return true;
	}

	public static bool TryCopyTo(ReadOnlySpan<double> source, Span<double> destination)
	{
		if (source.Length > destination.Length)
			return false;
		source.CopyTo(destination);
		return true;
	}

	public static bool TryCopyTo(ReadOnlySpan<char> source, Span<char> destination)
	{
		if (source.Length > destination.Length)
			return false;
		source.CopyTo(destination);
		return true;
	}
}
