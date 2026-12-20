namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Remove</c> as .NET has it: the text without its chars from an index, or without a run of them. An index or a
/// count out of the text throws <c>ArgumentException</c>, of which .NET's <c>ArgumentOutOfRangeException</c> is a kind,
/// and a run of no chars gives the text itself.
/// </summary>
internal static class StringRemove
{
	public static string Remove(string text, int startIndex)
	{
		if (startIndex < 0 || startIndex > text.Length)
			throw new ArgumentException("startIndex must be less than length of string.");
		return text.Substring(0, startIndex);
	}

	public static string Remove(string text, int startIndex, int count)
	{
		if (startIndex < 0 || count < 0 || count > text.Length - startIndex)
			throw new ArgumentException("Index and count must refer to a location within the string.");
		return count == 0 ? text : text.Substring(0, startIndex) + text.Substring(startIndex + count);
	}
}
