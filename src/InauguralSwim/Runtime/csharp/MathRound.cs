namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.Round</c> of a <c>double</c> as .NET has it: to the nearest whole number, and to the even one at a tie. A value
/// that rounds to zero keeps its sign, and NaN, an infinity and a value of 2^52 or more are their own rounding.
/// TypeScript's <c>Math.round</c> and Dart's <c>roundToDouble</c> round a tie away from even. With a number of digits
/// from 0 to 15 and a <c>MidpointRounding</c>, a value under 10^16 is multiplied by 10^digits, rounded in the mode and
/// divided again, each step rounded once, as .NET computes it. A mode is the value of <c>MidpointRounding</c>:
/// <c>ToEven</c> 0, <c>AwayFromZero</c> 1, <c>ToZero</c> 2, <c>ToNegativeInfinity</c> 3 and <c>ToPositiveInfinity</c> 4.
/// </summary>
internal static class MathRound
{
	public static double Round(double a)
	{
		if (!(Math.Abs(a) < 4503599627370496.0))
			return a;
		var floor = Math.Floor(a);
		var fraction = a - floor;
		var rounded = fraction < 0.5 || (fraction == 0.5 && floor % 2.0 == 0.0) ? floor : floor + 1.0;
		if (rounded == 0.0 && a < 0.0)
			return -rounded;
		return rounded;
	}

	public static double Round(double value, int digits) => RoundIn(value, digits, 0);

	/// <summary><c>Math.Round(value, digits, mode)</c>, and <c>Math.Round(value, mode)</c> with 0 digits.</summary>
	public static double RoundIn(double value, int digits, int mode)
	{
		if (digits < 0 || digits > 15)
			throw new ArgumentOutOfRangeException(nameof(digits), "Rounding digits must be between 0 and 15, inclusive.");
		if (!(Math.Abs(value) < 1e16))
			return value;
		if (mode < 0 || mode > 4)
			throw new ArgumentException("The value is not a valid MidpointRounding.", nameof(mode));
		// Each power of ten up to 10^15 is exact, so the products are exact.
		var power = 1.0;
		for (var i = 0; i < digits; i++)
			power *= 10.0;
		var scaled = value * power;
		if (mode == 0)
			scaled = Round(scaled);
		else if (mode == 1)
			scaled = Math.Truncate(scaled + (scaled < 0.0 || (scaled == 0.0 && 1.0 / scaled < 0.0) ? -0.49999999999999994 : 0.49999999999999994));
		else if (mode == 2)
			scaled = Math.Truncate(scaled);
		else if (mode == 3)
			scaled = Math.Floor(scaled);
		else
			scaled = Math.Ceiling(scaled);
		return scaled / power;
	}
}
