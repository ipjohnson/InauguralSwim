namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.Truncate</c> of a <c>double</c> as .NET has it, which Java has no method of: the whole part, toward zero, with
/// the sign of a value between -1 and 0 kept.
/// </summary>
internal static class MathTruncate
{
	public static double Truncate(double d) => d < 0.0 ? Math.Ceiling(d) : Math.Floor(d);
}
