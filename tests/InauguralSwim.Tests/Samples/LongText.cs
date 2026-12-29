using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// TryFormat of longs, which the feature number_format writes from a double where one holds the long, below 2^53, and from
/// the long elsewhere.
/// </summary>
internal static class LongText
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>
	/// Longs of each sign at 2^53, at the most of an int, at each power of ten and at the ends of the last nine digits, one
	/// to each side of them, and the least and the most long.
	/// </summary>
	public static int ProbeLongTextLimits()
	{
		var sum = Text(Text(0, long.MinValue), long.MaxValue);
		sum = Text(Text(sum, long.MinValue + 1L), long.MaxValue - 1L);
		long[] limits = [0L, 2147483647L, 2147483648L, 4294967295L, 8388608000000000L, 9007199000000000L, 9007199254740992L, 123456789000000000L];
		foreach (var limit in limits)
			sum = Around(sum, limit);
		var power = 1L;
		for (var i = 0; i < 18; i++)
		{
			power *= 10L;
			sum = Around(sum, power);
		}

		return sum;
	}

	private static int Around(int sum, long limit)
	{
		for (var value = limit - 1L; value <= limit + 1L; value++)
			sum = Text(Text(sum, value), -value);
		return sum;
	}

	/// <summary>The text into a span that it fits, compared with ToString's, and into one that is a char short.</summary>
	private static int Text(int sum, long value)
	{
		var text = value.ToString(CultureInfo.InvariantCulture);
		var room = new char[24];
		var fits = value.TryFormat(room.AsSpan(1, text.Length), out var written, provider: CultureInfo.InvariantCulture);
		sum = Mix(Mix(sum, fits ? 1 : 0), written);
		sum = Mix(sum, new string(room, 1, written) == text ? 1 : 0);
		for (var i = 0; i < room.Length; i++)
			sum = Mix(sum, room[i]);
		var tight = new char[24];
		fits = value.TryFormat(tight.AsSpan(0, text.Length - 1), out written, provider: CultureInfo.InvariantCulture);
		return Mix(Mix(Mix(sum, fits ? 1 : 0), written), tight[0]);
	}
}
