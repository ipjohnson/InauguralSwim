namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>System.Text.Ascii</c> of chars and bytes: whether text is ASCII, its copy between UTF-16 and bytes,
/// and its comparison that ignores the case of ASCII letters. Each result is .NET's.
/// </summary>
internal static class Ascii
{
	public static bool IsValid(ReadOnlySpan<char> value)
	{
		foreach (var c in value)
		{
			if (c > 0x7F)
				return false;
		}

		return true;
	}

	public static bool IsValid(ReadOnlySpan<byte> value)
	{
		foreach (var b in value)
		{
			if (b > 0x7F)
				return false;
		}

		return true;
	}

	public static bool IsValid(char value) => value <= 0x7F;

	public static bool IsValid(byte value) => value <= 0x7F;

	/// <summary>
	/// The source's chars as bytes, up to its first that is not ASCII or the end of the destination: Done when it copied
	/// every char, InvalidData when it met one that is not ASCII, and DestinationTooSmall when the destination ended first.
	/// </summary>
	public static System.Buffers.OperationStatus FromUtf16(ReadOnlySpan<char> source, Span<byte> destination, out int bytesWritten)
	{
		var count = Math.Min(source.Length, destination.Length);
		var i = 0;
		while (i < count && source[i] <= 0x7F)
		{
			destination[i] = (byte)source[i];
			i++;
		}

		bytesWritten = i;
		if (i < count)
			return System.Buffers.OperationStatus.InvalidData;
		return destination.Length >= source.Length ? System.Buffers.OperationStatus.Done : System.Buffers.OperationStatus.DestinationTooSmall;
	}

	/// <summary>The source's bytes as chars, as <see cref="FromUtf16"/> copies chars as bytes.</summary>
	public static System.Buffers.OperationStatus ToUtf16(ReadOnlySpan<byte> source, Span<char> destination, out int charsWritten)
	{
		var count = Math.Min(source.Length, destination.Length);
		var i = 0;
		while (i < count && source[i] <= 0x7F)
		{
			destination[i] = (char)source[i];
			i++;
		}

		charsWritten = i;
		if (i < count)
			return System.Buffers.OperationStatus.InvalidData;
		return destination.Length >= source.Length ? System.Buffers.OperationStatus.Done : System.Buffers.OperationStatus.DestinationTooSmall;
	}

	/// <summary>Whether the two are of the same ASCII chars, a letter of either case equal to the other case, and false where either is not ASCII.</summary>
	public static bool EqualsIgnoreCase(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
	{
		if (left.Length != right.Length)
			return false;
		for (var i = 0; i < left.Length; i++)
		{
			var a = left[i];
			var b = right[i];
			if (a > 0x7F || b > 0x7F)
				return false;
			if (a != b && Lower(a) != Lower(b))
				return false;
		}

		return true;
	}

	private static char Lower(char c) => c >= 'A' && c <= 'Z' ? (char)(c + 32) : c;
}
