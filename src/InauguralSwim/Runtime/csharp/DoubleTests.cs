namespace InauguralSwim.Features;

/// <summary>
/// <c>double.IsInteger</c> and <c>Equals</c> of two doubles as .NET has them. A whole number is finite, and -0.0 is one.
/// <c>Equals</c> is <c>==</c>, so -0.0 equals 0.0, except that NaN equals NaN.
/// </summary>
internal static class DoubleTests
{
	public static bool IsInteger(double d) => double.IsFinite(d) && d == Math.Floor(d);

	public static bool Equals(double value, double other) => value == other || (double.IsNaN(value) && double.IsNaN(other));
}
