namespace InauguralSwim.Features;

/// <summary>
/// The reads of <c>System.Buffers.Binary.BinaryPrimitives</c> of a 16-bit or a 32-bit value from the start of a span of
/// bytes, little-endian or big-endian. A span shorter than the value throws <c>ArgumentOutOfRangeException</c>.
/// </summary>
internal static class BinaryPrimitives
{
	public static short ReadInt16LittleEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 2);
		return unchecked((short)(source[0] | (source[1] << 8)));
	}

	public static short ReadInt16BigEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 2);
		return unchecked((short)((source[0] << 8) | source[1]));
	}

	public static ushort ReadUInt16LittleEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 2);
		return (ushort)(source[0] | (source[1] << 8));
	}

	public static ushort ReadUInt16BigEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 2);
		return (ushort)((source[0] << 8) | source[1]);
	}

	public static uint ReadUInt32LittleEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 4);
		return unchecked((uint)(source[0] | (source[1] << 8) | (source[2] << 16) | (source[3] << 24)));
	}

	public static uint ReadUInt32BigEndian(ReadOnlySpan<byte> source)
	{
		Require(source, 4);
		return unchecked((uint)((source[0] << 24) | (source[1] << 16) | (source[2] << 8) | source[3]));
	}

	private static void Require(ReadOnlySpan<byte> source, int size)
	{
		if (source.Length < size)
			throw new ArgumentOutOfRangeException(nameof(source));
	}
}
