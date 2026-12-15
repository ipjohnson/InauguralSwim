namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.Round</c> of a <c>double</c> as .NET has it: to the nearest whole number, and to the even one at a tie. A value
/// that rounds to zero keeps its sign, and NaN, an infinity and a value of 2^52 or more are their own rounding.
/// TypeScript's <c>Math.round</c> and Dart's <c>roundToDouble</c> round a tie away from even.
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
}
