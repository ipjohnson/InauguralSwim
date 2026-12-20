namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Globalization.TextElementEnumerator</c> of a string from its start, as <c>StringInfo.GetTextElementEnumerator</c>
/// makes it: <c>MoveNext</c>, <c>GetTextElement</c> and <c>ElementIndex</c>, which throw .NET's exception before the first
/// <c>MoveNext</c> and after the last. The feature string_info gives each element's length.
/// </summary>
internal sealed class TextElementEnumerator
{
	private const string NotStarted = "Enumeration has either not started or has already finished.";

	private readonly string _str;

	private int _offset;

	private int _length;

	internal TextElementEnumerator(string str)
	{
		_str = str;
		_offset = str.Length;
		_length = -str.Length;
	}

	public int ElementIndex
	{
		get
		{
			if (_offset >= _str.Length)
				throw new InvalidOperationException(NotStarted);
			return _offset;
		}
	}

	public bool MoveNext()
	{
		_offset += _length;
		_length = 0;
		if (_offset >= _str.Length)
			return false;
		_length = StringInfo.LengthAt(_str, _offset);
		return true;
	}

	public string GetTextElement()
	{
		if (_offset >= _str.Length)
			throw new InvalidOperationException(NotStarted);
		return _str.Substring(_offset, _length);
	}
}
