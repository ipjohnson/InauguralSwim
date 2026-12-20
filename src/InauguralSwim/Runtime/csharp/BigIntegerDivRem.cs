using System.Numerics;

namespace InauguralSwim.Features;

/// <summary>
/// <c>BigInteger.DivRem(dividend, divisor, out remainder)</c> as .NET has it: the quotient truncated toward zero, and the
/// remainder with the sign of the dividend.
/// </summary>
internal static class BigIntegerDivRem
{
	public static BigInteger DivRem(BigInteger dividend, BigInteger divisor, out BigInteger remainder)
	{
		remainder = dividend % divisor;
		return dividend / divisor;
	}
}
