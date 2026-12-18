namespace InauguralSwim.Features;

/// <summary>
/// <c>System.IO.MemoryStream</c> as .NET has it, which replaces <c>System.IO.Stream</c> too, because a memory stream is the
/// one stream the subset makes: an array whose start holds the stream's bytes, which grows as .NET's does, to the larger of
/// the length asked, 256 and twice its size. A stream made of an array has that array, which does not grow and which
/// GetBuffer does not give. After Dispose, reads, writes, Length and Position throw ObjectDisposedException, and ToArray
/// and GetBuffer still give the bytes, as in .NET.
/// </summary>
internal sealed class MemoryStream : IDisposable
{
	private const int ArrayMaxLength = 0x7FFFFFC7;

	private byte[] _buffer;
	private int _length;
	private int _position;
	private readonly bool _expandable;
	private readonly bool _exposable;
	private bool _open = true;

	public MemoryStream()
		: this(0)
	{
	}

	public MemoryStream(int capacity)
	{
		if (capacity < 0)
			throw new ArgumentOutOfRangeException(nameof(capacity), "The capacity is negative.");
		_buffer = new byte[capacity];
		_expandable = true;
		_exposable = true;
	}

	public MemoryStream(byte[] buffer)
	{
		ArgumentNullException.ThrowIfNull(buffer);
		_buffer = buffer;
		_length = buffer.Length;
		_expandable = false;
		_exposable = false;
	}

	public bool CanRead => _open;

	public bool CanSeek => _open;

	public bool CanWrite => _open;

	public long Length
	{
		get
		{
			EnsureOpen();
			return _length;
		}
	}

	public long Position
	{
		get
		{
			EnsureOpen();
			return _position;
		}
		set
		{
			if (value < 0)
				throw new ArgumentOutOfRangeException(nameof(value), "The position is negative.");
			EnsureOpen();
			if (value > int.MaxValue)
				throw new ArgumentOutOfRangeException(nameof(value), "The position is past the largest stream.");
			_position = (int)value;
		}
	}

	public int Capacity
	{
		get
		{
			EnsureOpen();
			return _buffer.Length;
		}
	}

	public byte[] GetBuffer()
	{
		if (!_exposable)
			throw new UnauthorizedAccessException("The stream's buffer is not given.");
		return _buffer;
	}

	public byte[] ToArray()
	{
		var copy = new byte[_length];
		Array.Copy(_buffer, copy, _length);
		return copy;
	}

	public void Write(byte[] buffer, int offset, int count)
	{
		CheckRange(buffer, offset, count);
		EnsureOpen();
		var end = unchecked(_position + count);
		if (end < 0)
			throw new IOException("The stream is longer than the largest stream.");
		if (end > _length)
		{
			var mustZero = _position > _length;
			if (end > _buffer.Length && Grow(end))
				mustZero = false;
			if (mustZero)
				Array.Clear(_buffer, _length, end - _length);
			_length = end;
		}

		Array.Copy(buffer, offset, _buffer, _position, count);
		_position = end;
	}

	public void WriteByte(byte value)
	{
		EnsureOpen();
		if (_position >= _length)
		{
			var end = unchecked(_position + 1);
			var mustZero = _position > _length;
			if (end > _buffer.Length && Grow(end))
				mustZero = false;
			if (mustZero)
				Array.Clear(_buffer, _length, _position - _length);
			_length = end;
		}

		_buffer[_position] = value;
		_position++;
	}

	public int Read(byte[] buffer, int offset, int count)
	{
		CheckRange(buffer, offset, count);
		EnsureOpen();
		var read = Math.Min(_length - _position, count);
		if (read <= 0)
			return 0;
		Array.Copy(_buffer, _position, buffer, offset, read);
		_position += read;
		return read;
	}

	public int ReadByte()
	{
		EnsureOpen();
		if (_position >= _length)
			return -1;
		var value = _buffer[_position];
		_position++;
		return value;
	}

	/// <summary>Writes the bytes from the position to the end into <paramref name="destination"/>, and moves the position to the end when it is before it.</summary>
	public void CopyTo(MemoryStream destination)
	{
		ArgumentNullException.ThrowIfNull(destination);
		EnsureOpen();
		destination.EnsureOpen();
		var start = _position;
		var count = _length - start;
		if (count <= 0)
			return;
		_position = _length;
		destination.Write(_buffer, start, count);
	}

	public void Flush()
	{
	}

	public void Dispose() => _open = false;

	private void EnsureOpen()
	{
		if (!_open)
			throw new ObjectDisposedException("MemoryStream");
	}

	private static void CheckRange(byte[] buffer, int offset, int count)
	{
		ArgumentNullException.ThrowIfNull(buffer);
		if (offset < 0)
			throw new ArgumentOutOfRangeException(nameof(offset), "The offset is negative.");
		if (count < 0 || buffer.Length - offset < count)
			throw new ArgumentOutOfRangeException(nameof(count), "The count is negative or past the array's end.");
	}

	/// <summary>
	/// Makes the array at least <paramref name="needed"/> long, as .NET's EnsureCapacity does, and gives whether it made a
	/// new one, whose bytes past the length are zero. A stream made of an array throws NotSupportedException instead.
	/// </summary>
	private bool Grow(int needed)
	{
		if (!_expandable)
			throw new NotSupportedException("The stream is not expandable.");
		var size = Math.Max(needed, 256);
		var doubled = (long)_buffer.Length * 2;
		if (doubled > ArrayMaxLength)
			size = Math.Max(needed, ArrayMaxLength);
		else if (size < doubled)
			size = (int)doubled;
		var grown = new byte[size];
		Array.Copy(_buffer, grown, _length);
		_buffer = grown;
		return true;
	}
}
