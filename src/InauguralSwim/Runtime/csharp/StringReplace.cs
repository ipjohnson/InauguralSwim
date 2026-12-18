using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Replace</c> as .NET has it: each run of the old value that does not overlap one before it, from the start,
/// becomes the new value, which is empty when it is null. An empty old value throws <c>ArgumentException</c>. A text
/// without the old value is itself. TypeScript's replace takes the first run only and writes null as <c>null</c>, and
/// Java's <c>replaceAll</c> takes a regular expression.
/// </summary>
internal static class StringReplace
{
	public static string Replace(string text, string oldValue, string? newValue)
	{
		if (oldValue.Length == 0)
			throw new ArgumentException("String cannot be of zero length.");
		var at = text.IndexOf(oldValue, StringComparison.Ordinal);
		if (at < 0)
			return text;
		var replaced = new StringBuilder();
		var start = 0;
		while (at >= 0)
		{
			replaced.Append(text.Substring(start, at - start));
			replaced.Append(newValue);
			start = at + oldValue.Length;
			at = text.IndexOf(oldValue, start, StringComparison.Ordinal);
		}

		replaced.Append(text.Substring(start));
		return replaced.ToString();
	}

	public static string Replace(string text, char oldChar, char newChar)
	{
		if (oldChar == newChar || text.IndexOf(oldChar) < 0)
			return text;
		var chars = new char[text.Length];
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			chars[i] = c == oldChar ? newChar : c;
		}

		return new string(chars);
	}
}
