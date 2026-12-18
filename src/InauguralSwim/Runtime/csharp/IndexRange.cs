namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Range</c>, as <c>a..b</c>, <c>a..^b</c> and <c>..</c> make it and <c>MemoryExtensions.Split</c> writes it.
/// Each bound holds its value from the start, or the complement of its value from the end, as <c>System.Index</c> holds
/// it. Its zero is <c>0..0</c>, as .NET's default. A bound below 0 throws as <c>System.Index</c> throws, and
/// <see cref="Count"/> throws for a range outside the length, as <c>GetOffsetAndLength</c> throws. A readonly struct
/// declares no <c>ToString</c>, so .NET's is <c>ToUtf16String</c>.
/// </summary>
internal readonly struct IndexRange
{
	private readonly int _start;
	private readonly int _end;

	/// <summary>The range <c>0..0</c>, which the output makes for the zero, as the zero of each other struct.</summary>
	public IndexRange()
	{
		_start = 0;
		_end = 0;
	}

	public IndexRange(int start, bool startFromEnd, int end, bool endFromEnd)
	{
		if (start < 0 || end < 0)
			throw new ArgumentOutOfRangeException("value");
		_start = startFromEnd ? ~start : start;
		_end = endFromEnd ? ~end : end;
	}

	/// <summary>The start's offset in a run of <paramref name="length"/>, as <c>Start.GetOffset(length)</c> gives it.</summary>
	public int Offset(int length) => _start < 0 ? length + _start + 1 : _start;

	/// <summary>The range's length in a run of <paramref name="length"/>, as <c>GetOffsetAndLength(length)</c> gives it.</summary>
	public int Count(int length)
	{
		var start = Offset(length);
		var end = _end < 0 ? length + _end + 1 : _end;
		if (end < 0 || end > length || start < 0 || start > end)
			throw new ArgumentOutOfRangeException("length");
		return end - start;
	}

	public string ToUtf16String() => Bound(_start) + ".." + Bound(_end);

	private static string Bound(int bound) => bound < 0 ? "^" + (~bound) : "" + bound;

	public static IndexRange[] NewArray(int count)
	{
		var made = new IndexRange[count];
		var zero = new IndexRange();
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}
}
