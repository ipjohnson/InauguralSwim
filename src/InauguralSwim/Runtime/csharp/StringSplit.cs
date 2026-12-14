namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Split(char)</c> as .NET has it: each run between two separators is a part, the empty runs at the ends
/// included. Java's split takes a regular expression and drops the empty parts at the end, so Java writes this feature.
/// </summary>
internal static class StringSplit
{
	public static string[] Split(string text, char separator)
	{
		var count = 1;
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == separator)
				count++;
		}

		var parts = new string[count];
		var at = 0;
		var start = 0;
		for (var i = 0; i < text.Length; i++)
		{
			if (text[i] == separator)
			{
				parts[at] = text.Substring(start, i - start);
				at++;
				start = i + 1;
			}
		}

		parts[at] = text.Substring(start);
		return parts;
	}
}
