namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.Clamp</c> of <c>int</c> and <c>double</c> as .NET has it: a least past the most throws, a NaN value is NaN,
/// a NaN bound clamps nothing on its side, and -0.0 stays -0.0 against a bound of 0.0.
/// </summary>
internal static class MathClamp
{
	public static int Clamp(int value, int min, int max)
	{
		if (min > max)
			throw new ArgumentException("min is greater than max.");
		if (value < min)
			return min;
		if (value > max)
			return max;
		return value;
	}

	public static double Clamp(double value, double min, double max)
	{
		if (min > max)
			throw new ArgumentException("min is greater than max.");
		if (value < min)
			return min;
		if (value > max)
			return max;
		return value;
	}
}
