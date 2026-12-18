namespace InauguralSwim.Features;

/// <summary>
/// <c>char.IsAscii</c>, <c>IsAsciiDigit</c>, <c>IsAsciiHexDigit</c>, <c>IsAsciiLetter</c>, <c>IsAsciiLetterLower</c>,
/// <c>IsAsciiLetterUpper</c> and <c>IsAsciiLetterOrDigit</c>, which no target has of a UTF-16 unit.
/// </summary>
internal static class CharIsAscii
{
	public static bool IsAscii(char c) => c <= '\u007F';

	public static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';

	public static bool IsAsciiHexDigit(char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

	public static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

	public static bool IsAsciiLetterLower(char c) => c >= 'a' && c <= 'z';

	public static bool IsAsciiLetterUpper(char c) => c >= 'A' && c <= 'Z';

	public static bool IsAsciiLetterOrDigit(char c) => IsAsciiLetter(c) || IsAsciiDigit(c);
}
