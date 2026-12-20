namespace InauguralSwim.Features;

/// <summary>
/// <c>System.IO.StringReader</c> as .NET has it, which replaces <c>System.IO.TextReader</c> too, because a string reader is
/// the one text reader the subset makes: a string and the place of the next char. A line ends at <c>"\n"</c>,
/// <c>"\r"</c> or <c>"\r\n"</c>. After Dispose, a read throws ObjectDisposedException, as in .NET.
/// </summary>
internal sealed class StringReader : IDisposable
{
	private readonly string _text;
	private int _position;
	private bool _open = true;

	public StringReader(string s)
	{
		ArgumentNullException.ThrowIfNull(s);
		_text = s;
	}

	public int Peek()
	{
		EnsureOpen();
		return _position < _text.Length ? _text[_position] : -1;
	}

	public int Read()
	{
		EnsureOpen();
		if (_position >= _text.Length)
			return -1;
		var c = _text[_position];
		_position++;
		return c;
	}

	public string? ReadLine()
	{
		EnsureOpen();
		if (_position >= _text.Length)
			return null;
		var start = _position;
		for (var i = start; i < _text.Length; i++)
		{
			var c = _text[i];
			if (c == '\r' || c == '\n')
			{
				_position = i + 1;
				if (c == '\r' && _position < _text.Length && _text[_position] == '\n')
					_position++;
				return _text.Substring(start, i - start);
			}
		}

		_position = _text.Length;
		return _text.Substring(start);
	}

	public string ReadToEnd()
	{
		EnsureOpen();
		var rest = _text.Substring(_position);
		_position = _text.Length;
		return rest;
	}

	public void Dispose() => _open = false;

	private void EnsureOpen()
	{
		if (!_open)
			throw new ObjectDisposedException("StringReader");
	}
}
