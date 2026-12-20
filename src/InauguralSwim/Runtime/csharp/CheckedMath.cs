namespace InauguralSwim.Features;

/// <summary>
/// <c>+</c>, <c>-</c> and <c>*</c> of ints in <c>checked(...)</c> as .NET has them: a result past an int throws
/// <c>OverflowException</c>. A double holds each sum and difference of two ints exactly, and a product past 2^53 is
/// past an int however it rounds.
/// </summary>
internal static class CheckedMath
{
	public static int Add(int a, int b) => Fit((double)a + b);

	public static int Subtract(int a, int b) => Fit((double)a - b);

	public static int Multiply(int a, int b) => Fit((double)a * b);

	private static int Fit(double value)
	{
		if (value < int.MinValue || value > int.MaxValue)
			throw new OverflowException("Arithmetic operation resulted in an overflow.");
		return (int)value;
	}
}
