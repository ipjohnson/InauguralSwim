namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Index</c> as .NET has it: an index from the start of a collection, or from its end, in an int that holds the
/// index from the start, or the complement of the index from the end. A readonly struct declares no <c>ToString</c>, so
/// .NET's is <c>ToUtf16String</c>. Each result and each exception is .NET's.
/// </summary>
internal readonly struct Index
{
	private readonly int _value;

	public Index(int value, bool fromEnd = false)
	{
		if (value < 0)
			throw new ArgumentOutOfRangeException(nameof(value), "Non-negative number required.");
		_value = fromEnd ? ~value : value;
	}

	public static Index Start => new(0, false);

	public static Index End => new(0, true);

	public int Value => _value < 0 ? ~_value : _value;

	public bool IsFromEnd => _value < 0;

	public static Index FromStart(int value) => new(value, false);

	public static Index FromEnd(int value) => new(value, true);

	/// <summary>The index from the start of a collection of the length, which .NET does not check against it.</summary>
	public int GetOffset(int length) => _value < 0 ? length + _value + 1 : _value;

	public string ToUtf16String() => _value < 0 ? "^" + Value : "" + _value;

	/// <summary><c>new Index[count]</c>, whose elements are the zero, the index 0 from the start.</summary>
	public static Index[] NewArray(int count)
	{
		var made = new Index[count];
		var zero = new Index(0, false);
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}
}
