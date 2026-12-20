namespace InauguralSwim.Features;

/// <summary>
/// <c>new string(char, int)</c> as .NET has it: the char that many times, and an empty string for 0. A negative count
/// throws <c>ArgumentException</c>, of which .NET's <c>ArgumentOutOfRangeException</c> is a kind.
/// </summary>
internal static class StringRepeat
{
	public static string Repeat(char c, int count)
	{
		if (count < 0)
			throw new ArgumentException("Non-negative number required.");
		var chars = new char[count];
		for (var i = 0; i < count; i++)
			chars[i] = c;
		return new string(chars);
	}
}
