namespace InauguralSwim.Features;

/// <summary>
/// <c>string.IndexOfAny</c> of an array of chars as .NET has it: the index of the first char of the text that is one of
/// the chars, or -1. No target's string has a search for any of several chars.
/// </summary>
internal static class StringSearch
{
	public static int IndexOfAny(string text, char[] anyOf)
	{
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			for (var j = 0; j < anyOf.Length; j++)
			{
				if (anyOf[j] == c)
					return i;
			}
		}

		return -1;
	}
}
