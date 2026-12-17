namespace InauguralSwim.Features;

/// <summary>
/// <c>ArrayBufferWriter&lt;byte&gt;</c> as .NET has it: an array whose start holds the bytes written. GetSpan grows it as
/// .NET's does, by the larger of the size asked and its length and to 256 from empty, so Capacity is .NET's. Write is
/// <c>BuffersExtensions.Write</c>, which fills the free span and asks for one more byte until the value is written.
/// </summary>
internal sealed class ArrayBufferWriter
{
	private const int DefaultInitialBufferSize = 256;
	private const int ArrayMaxLength = 0x7FFFFFC7;

	/// <summary>
	/// The array, which a caller reads to rebuild a span that WrittenSpan or GetSpan returns, so its name has no underscore,
	/// which would make it private to its library in Dart.
	/// </summary>
	internal byte[] Buffer = new byte[0];
	private int _index;

	public ArrayBufferWriter()
	{
	}

	public ArrayBufferWriter(int initialCapacity)
	{
		if (initialCapacity <= 0)
			throw new ArgumentException("The initial capacity is not positive.");
		Buffer = new byte[initialCapacity];
	}

	public ReadOnlySpan<byte> WrittenSpan => Buffer.AsSpan(0, _index);

	public int WrittenCount => _index;

	public int Capacity => Buffer.Length;

	public int FreeCapacity => Buffer.Length - _index;

	/// <summary>Zeroes the bytes written and starts again from the array's start.</summary>
	public void Clear()
	{
		Array.Clear(Buffer, 0, _index);
		_index = 0;
	}

	public void ResetWrittenCount() => _index = 0;

	public void Advance(int count)
	{
		if (count < 0)
			throw new ArgumentException("The count is negative.");
		if (_index > Buffer.Length - count)
			throw new InvalidOperationException($"Cannot advance past the end of the buffer, which has a size of {Buffer.Length}.");
		_index += count;
	}

	public Span<byte> GetSpan(int sizeHint = 0)
	{
		Grow(sizeHint);
		return Buffer.AsSpan(_index);
	}

	public void Write(ReadOnlySpan<byte> value)
	{
		var written = 0;
		while (true)
		{
			Grow(0);
			var size = Math.Min(Buffer.Length - _index, value.Length - written);
			value.Slice(written, size).CopyTo(Buffer.AsSpan(_index));
			_index += size;
			written += size;
			if (written == value.Length)
				return;
		}
	}

	/// <summary>
	/// Makes room for <paramref name="sizeHint"/> bytes, or one when it is 0. Past the largest array, where .NET throws
	/// OutOfMemoryException, it throws InvalidOperationException.
	/// </summary>
	private void Grow(int sizeHint)
	{
		if (sizeHint < 0)
			throw new ArgumentException("The size hint is negative.");
		var needed = sizeHint == 0 ? 1 : sizeHint;
		if (needed <= Buffer.Length - _index)
			return;
		var length = Buffer.Length;
		var growBy = Math.Max(needed, length);
		if (length == 0)
			growBy = Math.Max(growBy, DefaultInitialBufferSize);
		var size = length + growBy;
		if (growBy > int.MaxValue - length)
		{
			if (needed > ArrayMaxLength - _index)
				throw new InvalidOperationException($"Cannot grow the buffer past {ArrayMaxLength} bytes.");
			size = ArrayMaxLength;
		}

		Array.Resize(ref Buffer, size);
	}
}
