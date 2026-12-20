namespace InauguralSwim.Features;

/// <summary>
/// <c>double.IsInteger</c>, <c>double.IsNegative</c> and <c>Equals</c> of two doubles as .NET has them. A whole number
/// is finite, and -0.0 is one. <c>Equals</c> is <c>==</c>, so -0.0 equals 0.0, except that NaN equals NaN.
/// <c>IsNegative</c> is true of -0.0 and of NaN, whose sign bit .NET's <c>double.NaN</c> sets. A NaN that .NET makes on
/// Arm64 has no sign bit, and its <c>IsNegative</c> is false there. No target keeps a NaN's sign.
/// </summary>
internal static class DoubleTests
{
	public static bool IsInteger(double d) => double.IsFinite(d) && d == Math.Floor(d);

	public static bool IsNegative(double d) => d < 0 || (d == 0 && 1 / d < 0) || double.IsNaN(d);

	public static bool Equals(double value, double other) => value == other || (double.IsNaN(value) && double.IsNaN(other));
}
