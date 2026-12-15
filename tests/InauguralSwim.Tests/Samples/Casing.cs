namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Strings and chars cased with the invariant culture, which every target maps with the table of the feature
/// invariant_case: a string's mapping maps a surrogate pair as its code point, and a char's maps one UTF-16 unit.
/// </summary>
internal static class Casing
{
	public static string UpperText(string text) => text.ToUpperInvariant();

	public static string LowerText(string text) => text.ToLowerInvariant();

	public static char UpperChar(char c) => char.ToUpperInvariant(c);

	public static char LowerChar(char c) => char.ToLowerInvariant(c);

	/// <summary>Whether two strings are equal when both are upper-cased, so U+00DF matches only itself.</summary>
	public static bool SameIgnoringCase(string a, string b) => a.ToUpperInvariant() == b.ToUpperInvariant();

	/// <summary>Each UTF-16 unit upper-cased on its own, which leaves each half of a surrogate pair as it is.</summary>
	public static string UpperEach(string text)
	{
		var chars = new char[text.Length];
		for (var i = 0; i < text.Length; i++)
			chars[i] = char.ToUpperInvariant(text[i]);
		return new string(chars);
	}

	/// <summary>The first char upper-cased and the rest lower-cased.</summary>
	public static string Title(string word) => word.Length == 0 ? word : char.ToUpperInvariant(word[0]) + word.Substring(1).ToLowerInvariant();
}
