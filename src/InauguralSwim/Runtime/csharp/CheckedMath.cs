namespace InauguralSwim.Features;

/// <summary>
/// <c>+</c>, <c>-</c> and <c>*</c> of ints and <c>+</c> and <c>-</c> of longs in <c>checked(...)</c> as .NET has
/// them: a result past the type throws <c>OverflowException</c>. A double holds each sum and difference of two ints
/// exactly, and a product past 2^53 is past an int however it rounds. A sum of longs overflows when its sign differs
/// from the signs of both operands, and a difference when the operands' signs differ and its sign is not the first's.
/// </summary>
internal static class CheckedMath
{
	public static int Add(int a, int b) => Fit((double)a + b);

	public static int Subtract(int a, int b) => Fit((double)a - b);

	public static int Multiply(int a, int b) => Fit((double)a * b);

	public static long Add(long a, long b)
	{
		var sum = unchecked(a + b);
		if (((a ^ sum) & (b ^ sum)) < 0)
			throw new OverflowException("Arithmetic operation resulted in an overflow.");
		return sum;
	}

	public static long Subtract(long a, long b)
	{
		var difference = unchecked(a - b);
		if (((a ^ b) & (a ^ difference)) < 0)
			throw new OverflowException("Arithmetic operation resulted in an overflow.");
		return difference;
	}

	private static int Fit(double value)
	{
		if (value < int.MinValue || value > int.MaxValue)
			throw new OverflowException("Arithmetic operation resulted in an overflow.");
		return (int)value;
	}
}
