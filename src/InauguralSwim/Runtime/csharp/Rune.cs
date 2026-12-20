namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Rune</c> as .NET has it: a Unicode scalar value, a code point of 0 to 0x10FFFF that is not a surrogate,
/// in an int. The subset declares no operator, so each operator of .NET's other than <c>==</c> and <c>!=</c> is a static
/// method named after it, as <c>LessThan</c> of <c>op_LessThan</c>, and a readonly struct declares no <c>ToString</c>, so
/// .NET's is <c>ToUtf16String</c>. Each result and each exception is .NET's.
/// </summary>
internal readonly struct Rune
{
	private const int MaxValue = 0x10FFFF;

	private readonly int _value;

	public Rune(int value)
	{
		if (!IsValid(value))
			throw new ArgumentOutOfRangeException(nameof(value));
		_value = value;
	}

	public Rune(char ch)
	{
		if (IsSurrogate(ch))
			throw new ArgumentOutOfRangeException(nameof(ch));
		_value = ch;
	}

	public Rune(char highSurrogate, char lowSurrogate)
	{
		if (highSurrogate < 0xD800 || highSurrogate > 0xDBFF)
			throw new ArgumentOutOfRangeException(nameof(highSurrogate));
		if (lowSurrogate < 0xDC00 || lowSurrogate > 0xDFFF)
			throw new ArgumentOutOfRangeException(nameof(lowSurrogate));
		_value = 0x10000 + ((highSurrogate - 0xD800) << 10) + (lowSurrogate - 0xDC00);
	}

	public static Rune ReplacementChar => new(0xFFFD);

	public int Value => _value;

	public bool IsAscii => _value <= 0x7F;

	public bool IsBmp => _value <= 0xFFFF;

	public int Plane => _value >> 16;

	public int Utf16SequenceLength => _value <= 0xFFFF ? 1 : 2;

	public int Utf8SequenceLength => _value <= 0x7F ? 1 : _value <= 0x7FF ? 2 : _value <= 0xFFFF ? 3 : 4;

	public static bool IsValid(int value) => value >= 0 && value <= MaxValue && !(value >= 0xD800 && value <= 0xDFFF);

	public int CompareTo(Rune other) => _value - other._value;

	/// <summary>The rune's chars, one or a surrogate pair, at the start of the destination, which throws when it is shorter.</summary>
	public int EncodeToUtf16(Span<char> destination)
	{
		var length = Utf16SequenceLength;
		if (destination.Length < length)
			throw new ArgumentException("Destination is too short.");
		if (length == 1)
		{
			destination[0] = (char)_value;
			return 1;
		}

		destination[0] = (char)(0xD800 + ((_value - 0x10000) >> 10));
		destination[1] = (char)(0xDC00 + ((_value - 0x10000) & 0x3FF));
		return 2;
	}

	/// <summary>The rune's bytes of UTF-8 at the start of the destination, which throws when it is shorter.</summary>
	public int EncodeToUtf8(Span<byte> destination)
	{
		var length = Utf8SequenceLength;
		if (destination.Length < length)
			throw new ArgumentException("Destination is too short.");
		switch (length)
		{
			case 1:
				destination[0] = (byte)_value;
				break;
			case 2:
				destination[0] = (byte)(0xC0 | (_value >> 6));
				destination[1] = (byte)(0x80 | (_value & 0x3F));
				break;
			case 3:
				destination[0] = (byte)(0xE0 | (_value >> 12));
				destination[1] = (byte)(0x80 | ((_value >> 6) & 0x3F));
				destination[2] = (byte)(0x80 | (_value & 0x3F));
				break;
			default:
				destination[0] = (byte)(0xF0 | (_value >> 18));
				destination[1] = (byte)(0x80 | ((_value >> 12) & 0x3F));
				destination[2] = (byte)(0x80 | ((_value >> 6) & 0x3F));
				destination[3] = (byte)(0x80 | (_value & 0x3F));
				break;
		}

		return length;
	}

	/// <summary><c>ToString</c> of .NET's Rune: its one char, or its surrogate pair.</summary>
	public string ToUtf16String()
	{
		if (_value <= 0xFFFF)
			return ((char)_value).ToString();
		var high = (char)(0xD800 + ((_value - 0x10000) >> 10));
		var low = (char)(0xDC00 + ((_value - 0x10000) & 0x3FF));
		return high.ToString() + low.ToString();
	}

	public static bool LessThan(Rune left, Rune right) => left._value < right._value;

	public static bool LessThanOrEqual(Rune left, Rune right) => left._value <= right._value;

	public static bool GreaterThan(Rune left, Rune right) => left._value > right._value;

	public static bool GreaterThanOrEqual(Rune left, Rune right) => left._value >= right._value;

	/// <summary><c>new Rune[count]</c>, whose elements are U+0000, where an array of a readonly struct holds null.</summary>
	public static Rune[] NewArray(int count)
	{
		var made = new Rune[count];
		var zero = new Rune(0);
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}

	/// <summary>
	/// The rune at <paramref name="index"/> of a string as <c>string.EnumerateRunes</c> gives it: the scalar of a surrogate
	/// pair, <see cref="ReplacementChar"/> for a surrogate that is not in a pair, or the char.
	/// </summary>
	public static Rune EnumeratedAt(string text, int index)
	{
		var first = text[index];
		if (first >= 0xD800 && first <= 0xDBFF && index + 1 < text.Length && text[index + 1] >= 0xDC00 && text[index + 1] <= 0xDFFF)
			return new Rune(first, text[index + 1]);
		return IsSurrogate(first) ? ReplacementChar : new Rune(first);
	}

	private static bool IsSurrogate(char c) => c >= 0xD800 && c <= 0xDFFF;
}
