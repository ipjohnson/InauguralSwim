namespace InauguralSwim.Features;

/// <summary>
/// <c>string.PadLeft</c> and <c>string.PadRight</c> as .NET has them: the text with the char, a space when none is given,
/// before or after it until it is the total width long. A text that long or longer is the text itself, and a negative
/// width throws <c>ArgumentException</c>, of which .NET's <c>ArgumentOutOfRangeException</c> is a kind.
/// </summary>
internal static class StringPad
{
	public static string PadLeft(string text, int totalWidth) => PadLeft(text, totalWidth, ' ');

	public static string PadLeft(string text, int totalWidth, char paddingChar)
	{
		if (totalWidth < 0)
			throw new ArgumentException("Non-negative number required.");
		return totalWidth <= text.Length ? text : new string(paddingChar, totalWidth - text.Length) + text;
	}

	public static string PadRight(string text, int totalWidth) => PadRight(text, totalWidth, ' ');

	public static string PadRight(string text, int totalWidth, char paddingChar)
	{
		if (totalWidth < 0)
			throw new ArgumentException("Non-negative number required.");
		return totalWidth <= text.Length ? text : text + new string(paddingChar, totalWidth - text.Length);
	}
}
