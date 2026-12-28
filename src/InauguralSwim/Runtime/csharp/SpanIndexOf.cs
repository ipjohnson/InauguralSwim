namespace InauguralSwim.Features;

/// <summary>
/// <c>MemoryExtensions.IndexOf</c> of a span of <c>int</c>, <c>double</c>, <c>char</c> or <c>string</c> and one value,
/// compared as <c>Array.IndexOf</c> compares, so NaN finds NaN, -0.0 finds 0.0 and a string is compared by its chars. It
/// gives the index in the span, and <c>Contains</c> is whether it is 0 or more. A span of <c>byte</c>, <c>sbyte</c>,
/// <c>short</c> or <c>ushort</c> is an array of ints in every target, so the transpiler calls the method of ints, and
/// <c>IndexOfAny</c> of two or three values of it. A span of <c>byte</c> is a target's own array of bytes where its
/// profile has one, so it has methods of its own, named apart from those of ints, which a target that holds bytes as
/// ints would otherwise write with one signature.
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

	public static int IndexOfByte(ReadOnlySpan<byte> span, byte value)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == value)
				return i;
		}

		return -1;
	}

	/// <summary><c>MemoryExtensions.IndexOfAny</c> of a span of bytes and two values.</summary>
	public static int IndexOfAnyByte(ReadOnlySpan<byte> span, byte first, byte second)
	{
		for (var i = 0; i < span.Length; i++)
		{
			if (span[i] == first || span[i] == second)
				return i;
		}

		return -1;
	}

	/// <summary><c>MemoryExtensions.IndexOfAny</c> of a span of bytes and three values.</summary>
	public static int IndexOfAnyByte(ReadOnlySpan<byte> span, byte first, byte second, byte third)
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
