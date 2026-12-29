namespace InauguralSwim.Features;

/// <summary>
/// <c>ReadOnlyMemory&lt;char&gt;</c> of a string, as <c>AsMemory</c> makes it, which a field or a collection holds past
/// its statement where a span cannot be. It holds the string, and the start and the length of its run, as .NET's does, so
/// its zero, whose string is null in .NET and empty in the output, is the empty memory. Each constructor is an
/// <c>AsMemory</c> of a string and throws where it throws, and each member gives what .NET's gives. A readonly struct
/// declares no <c>ToString</c>, so .NET's is <c>ToUtf16String</c>.
/// </summary>
internal readonly struct CharMemory
{
	/// <summary>
	/// The string, which a caller reads to rebuild the span that Span returns, so its name has no underscore, which
	/// would make it private to its library in Dart.
	/// </summary>
	internal readonly string Text;
	private readonly int _start;
	private readonly int _length;

	/// <summary>The empty memory, which the output makes for the zero.</summary>
	public CharMemory()
	{
		Text = "";
		_start = 0;
		_length = 0;
	}

	public CharMemory(string? text)
	{
		Text = text ?? "";
		_start = 0;
		_length = Text.Length;
	}

	public CharMemory(string? text, int start)
	{
		Text = text ?? "";
		if (start < 0 || start > Text.Length)
			throw new ArgumentOutOfRangeException(nameof(start));
		_start = start;
		_length = Text.Length - start;
	}

	public CharMemory(string? text, int start, int length)
	{
		Text = text ?? "";
		if (start < 0 || length < 0 || start > Text.Length - length)
			throw new ArgumentOutOfRangeException(nameof(start));
		_start = start;
		_length = length;
	}

	public static CharMemory Empty => new("");

	public int Length => _length;

	public bool IsEmpty => _length == 0;

	public ReadOnlySpan<char> Span => Text.AsSpan(_start, _length);

	public string ToUtf16String() => _length == 0 ? "" : Text.Substring(_start, _length);

	public static CharMemory[] NewArray(int count)
	{
		var made = new CharMemory[count];
		var zero = new CharMemory("");
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}
}
