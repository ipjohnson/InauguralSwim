namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.ScaleB</c> as .NET has it, a port of musl's <c>scalbn</c>: x times 2^n, rounded once. A result below the least
/// normal double is reached in steps of 2^-969, so its one rounding is the last multiplication. TypeScript and Dart have
/// no such method.
/// </summary>
internal static class MathScaleB
{
	public static double ScaleB(double x, int n)
	{
		var y = x;
		if (n > 1023)
		{
			y *= 8.98846567431158E+307;
			n -= 1023;
			if (n > 1023)
			{
				y *= 8.98846567431158E+307;
				n -= 1023;
				if (n > 1023)
					n = 1023;
			}
		}
		else if (n < -1022)
		{
			y *= 2.004168360008973E-292;
			n += 1022 - 53;
			if (n < -1022)
			{
				y *= 2.004168360008973E-292;
				n += 1022 - 53;
				if (n < -1022)
					n = -1022;
			}
		}

		return y * PowerOfTwo(n);
	}

	/// <summary>2^n of an n from -1022 to 1023, which is a normal double, as a product of exact powers of two.</summary>
	private static double PowerOfTwo(int n)
	{
		var result = 1.0;
		var factor = n < 0 ? 0.5 : 2.0;
		var rest = n < 0 ? -n : n;
		while (rest > 0)
		{
			if ((rest & 1) != 0)
				result *= factor;
			factor *= factor;
			rest >>= 1;
		}

		return result;
	}
}
