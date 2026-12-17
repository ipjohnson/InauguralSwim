using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// <c>StringBuilder.Append(char, int)</c> as .NET has it: the char that many times, and nothing for 0. A negative count
/// throws <c>ArgumentException</c>, of which .NET's <c>ArgumentOutOfRangeException</c> is a kind. Dart's repeat of a
/// negative count is empty.
/// </summary>
internal static class StringBuilderAppend
{
	public static StringBuilder Append(StringBuilder builder, char value, int repeatCount)
	{
		if (repeatCount < 0)
			throw new ArgumentException("Count cannot be less than zero.");
		for (var i = 0; i < repeatCount; i++)
			builder.Append(value);
		return builder;
	}
}
