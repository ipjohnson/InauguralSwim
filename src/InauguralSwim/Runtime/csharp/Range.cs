namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Range</c> as .NET has it: a start and an end, each an <c>Index</c> of the feature index. <c>==</c> compares
/// the two, as of any readonly struct, and a readonly struct declares no <c>ToString</c>, so .NET's is
/// <c>ToUtf16String</c>. <c>SliceOf</c> and <c>MemoryOf</c> are what <c>text[range]</c> and <c>text.AsMemory(range)</c>
/// give. Each result and each exception is .NET's.
/// </summary>
internal readonly struct Range
{
	private readonly Index _start;
	private readonly Index _end;

	/// <summary>The zero, the range from 0 to 0 from the start, which the output makes, because Dart reads no field of a struct that is not set.</summary>
	public Range()
	{
		_start = Index.Start;
		_end = Index.Start;
	}

	public Range(Index start, Index end)
	{
		_start = start;
		_end = end;
	}

	public Index Start => _start;

	public Index End => _end;

	public static Range All => new(Index.Start, Index.End);

	public static Range StartAt(Index start) => new(start, Index.End);

	public static Range EndAt(Index end) => new(Index.Start, end);

	public string ToUtf16String() => _start.ToUtf16String() + ".." + _end.ToUtf16String();

	/// <summary>The run of a string that <c>text[range]</c> gives, which throws where the range is not inside the string.</summary>
	public string SliceOf(string text)
	{
		var start = Offset(text.Length);
		return text.Substring(start, _end.GetOffset(text.Length) - start);
	}

	/// <summary>The memory of a run of a string that <c>text.AsMemory(range)</c> gives, which throws as <see cref="SliceOf"/> does.</summary>
	public CharMemory MemoryOf(string text)
	{
		var start = Offset(text.Length);
		return new CharMemory(text, start, _end.GetOffset(text.Length) - start);
	}

	/// <summary>The start of the range in a run of the length, which throws where the range is not inside it, as <c>GetOffsetAndLength</c> does.</summary>
	public int OffsetIn(int length) => Offset(length);

	/// <summary>The length of the range in a run of the length, which throws as <see cref="OffsetIn"/> does.</summary>
	public int LengthIn(int length) => _end.GetOffset(length) - Offset(length);

	/// <summary><c>new Range[count]</c>, whose elements are the zero, the range from 0 to 0 from the start.</summary>
	public static Range[] NewArray(int count)
	{
		var made = new Range[count];
		var zero = new Range();
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}

	/// <summary>The start of the range in a collection of the length, as .NET's <c>GetOffsetAndLength</c> checks it.</summary>
	private int Offset(int length)
	{
		var start = _start.GetOffset(length);
		var end = _end.GetOffset(length);
		if (end < 0 || end > length || start < 0 || start > end)
			throw new ArgumentOutOfRangeException(nameof(length), "Specified argument was out of the range of valid values.");
		return start;
	}
}
