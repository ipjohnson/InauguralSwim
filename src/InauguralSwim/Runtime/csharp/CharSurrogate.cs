namespace InauguralSwim.Features;

/// <summary>
/// <c>char.IsSurrogate</c>, <c>IsHighSurrogate</c>, <c>IsLowSurrogate</c>, <c>ConvertToUtf32</c> of a pair and
/// <c>ConvertFromUtf32</c>, with .NET's exceptions and their parameter names. TypeScript's and Dart's own conversions take
/// a surrogate.
/// </summary>
internal static class CharSurrogate
{
	public static bool IsSurrogate(char c) => c >= 0xD800 && c <= 0xDFFF;

	public static bool IsHighSurrogate(char c) => c >= 0xD800 && c <= 0xDBFF;

	public static bool IsLowSurrogate(char c) => c >= 0xDC00 && c <= 0xDFFF;

	public static int ConvertToUtf32(char highSurrogate, char lowSurrogate)
	{
		if (!IsHighSurrogate(highSurrogate))
			throw new ArgumentOutOfRangeException(nameof(highSurrogate));
		if (!IsLowSurrogate(lowSurrogate))
			throw new ArgumentOutOfRangeException(nameof(lowSurrogate));
		return 0x10000 + ((highSurrogate - 0xD800) << 10) + (lowSurrogate - 0xDC00);
	}

	public static string ConvertFromUtf32(int utf32)
	{
		if (utf32 < 0 || utf32 > 0x10FFFF || (utf32 >= 0xD800 && utf32 <= 0xDFFF))
			throw new ArgumentOutOfRangeException(nameof(utf32));
		if (utf32 <= 0xFFFF)
			return ((char)utf32).ToString();
		var chars = new char[2];
		chars[0] = (char)(0xD800 + ((utf32 - 0x10000) >> 10));
		chars[1] = (char)(0xDC00 + ((utf32 - 0x10000) & 0x3FF));
		return new string(chars);
	}
}
