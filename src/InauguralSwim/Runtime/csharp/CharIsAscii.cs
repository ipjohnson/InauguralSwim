namespace InauguralSwim.Features;

/// <summary><c>char.IsAsciiDigit</c>, <c>IsAsciiLetter</c> and <c>IsAsciiLetterLower</c>, which no target has of a UTF-16 unit.</summary>
internal static class CharIsAscii
{
	public static bool IsAsciiDigit(char c) => c >= '0' && c <= '9';

	public static bool IsAsciiLetter(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

	public static bool IsAsciiLetterLower(char c) => c >= 'a' && c <= 'z';
}
