namespace InauguralSwim.Features;

/// <summary>
/// <c>ReadOnlyMemory&lt;char&gt;</c> of a string, as <c>AsMemory</c> makes it, which a field or a collection holds past
/// its statement where a span cannot be. It holds a copy of the run's chars, because the output's span of chars is an
/// array, and its length, so its zero, whose array is null in .NET and empty in the output, is the empty memory. Each constructor is an
/// <c>AsMemory</c> of a string and throws where it throws, and each member gives what .NET's gives. A readonly struct
/// declares no <c>ToString</c>, so .NET's is <c>ToUtf16String</c>.
/// </summary>
internal readonly struct CharMemory
{
	/// <summary>
	/// The run's chars, which a caller reads to rebuild the span that Span returns, so its name has no underscore, which
	/// would make it private to its library in Dart.
	/// </summary>
	internal readonly char[] Chars;
	private readonly int _length;

	/// <summary>The empty memory, which the output makes for the zero, because Dart reads no array field that is not set.</summary>
	public CharMemory()
	{
		Chars = [];
		_length = 0;
	}

	public CharMemory(string? text)
	{
		Chars = text.AsSpan().ToArray();
		_length = Chars.Length;
	}

	public CharMemory(string? text, int start)
	{
		Chars = text.AsSpan(start).ToArray();
		_length = Chars.Length;
	}

	public CharMemory(string? text, int start, int length)
	{
		Chars = text.AsSpan(start, length).ToArray();
		_length = length;
	}

	public static CharMemory Empty => new("");

	public int Length => _length;

	public bool IsEmpty => _length == 0;

	public ReadOnlySpan<char> Span => Chars.AsSpan(0, _length);

	public string ToUtf16String() => _length == 0 ? "" : new string(Chars, 0, _length);

	public static CharMemory[] NewArray(int count)
	{
		var made = new CharMemory[count];
		var zero = new CharMemory("");
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}
}
