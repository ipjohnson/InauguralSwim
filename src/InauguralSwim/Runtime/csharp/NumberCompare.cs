namespace InauguralSwim.Features;

/// <summary>
/// <c>CompareTo</c> of <c>int</c>, <c>uint</c>, <c>long</c> and <c>double</c> as .NET has it: -1, 0 or 1. NaN is less than every other double and
/// equal to NaN, and -0.0 equals 0.0. Java's and Dart's compare of doubles order -0.0 before 0.0 and NaN last.
/// </summary>
internal static class NumberCompare
{
	public static int CompareTo(int value, int other)
	{
		if (value < other)
			return -1;
		if (value > other)
			return 1;
		return 0;
	}

	public static int CompareTo(uint value, uint other)
	{
		if (value < other)
			return -1;
		if (value > other)
			return 1;
		return 0;
	}

	public static int CompareTo(long value, long other)
	{
		if (value < other)
			return -1;
		if (value > other)
			return 1;
		return 0;
	}

	public static int CompareTo(double value, double other)
	{
		if (value < other)
			return -1;
		if (value > other)
			return 1;
		if (value == other)
			return 0;
		if (double.IsNaN(value))
			return double.IsNaN(other) ? 0 : -1;
		return 1;
	}
}
