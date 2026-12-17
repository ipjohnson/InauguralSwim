namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.Min</c> and <c>Math.Max</c> of a <c>long</c> and of a <c>uint</c>, for a target whose own does not take them:
/// TypeScript's <c>Math.min</c> takes no bigint, and Java's compares the bits of a uint as a signed int.
/// </summary>
internal static class MathMinMax
{
	public static long Min(long val1, long val2) => val1 <= val2 ? val1 : val2;

	public static long Max(long val1, long val2) => val1 >= val2 ? val1 : val2;

	public static uint Min(uint val1, uint val2) => val1 <= val2 ? val1 : val2;

	public static uint Max(uint val1, uint val2) => val1 >= val2 ? val1 : val2;
}
