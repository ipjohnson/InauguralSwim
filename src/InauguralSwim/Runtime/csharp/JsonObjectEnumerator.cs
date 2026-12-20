namespace InauguralSwim.Features;

/// <summary>
/// <c>JsonElement.ObjectEnumerator</c> as .NET has it: the properties of an object of the document of the feature
/// json_document in order, a duplicate name included. A struct that is not readonly, as .NET's is, and GetEnumerator gives
/// a copy from the start, so each foreach over one walks every property. Its zero has no document and no property.
/// </summary>
internal struct JsonObjectEnumerator
{
	private readonly JsonDocument? _document;
	private readonly int _start;
	private int _current;

	internal JsonObjectEnumerator(JsonDocument document, int start)
	{
		_document = document;
		_start = start;
		_current = -1;
	}

	public JsonProperty Current
	{
		get
		{
			if (_document == null || _current < 0 || _current >= _document.EndOf(_start))
				throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
			return new JsonProperty(_document, _current);
		}
	}

	public JsonObjectEnumerator GetEnumerator()
	{
		var copy = this;
		copy._current = -1;
		return copy;
	}

	/// <summary>Moves to the next property's name, past the value of the one before, or past the end, where it stays.</summary>
	public bool MoveNext()
	{
		if (_document == null)
			return false;
		var end = _document.EndOf(_start);
		if (_current >= end)
			return false;
		_current = _current < 0 ? _start + 1 : _document.EndOf(_current + 1) + 1;
		return _current < end;
	}
}
