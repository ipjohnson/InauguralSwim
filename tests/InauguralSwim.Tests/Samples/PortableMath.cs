namespace InauguralSwim.Tests.Samples;

/// <summary>
/// JsMath of InauguralSwim.Portable: each of its functions of a table of arguments, which every target writes as a call
/// of the feature js_math. An argument of 2^53 or more reaches the reduction of fdlibm's __kernel_rem_pio2. A probe mixes
/// the bits of each result, and NaN as one value.
/// </summary>
internal static class PortableMath
{
	private static readonly double[] Arguments =
	[
		0.0, -0.0, 1e-300, 1e-9, 0.1, -0.25, 0.5, 0.7853981633974483, 1.0, -1.0, 1.5, 2.0, 3.141592653589793, 10.0, -42.5,
		1000.0, 123456.789, 1e9, -3.7e15, 1e22, 1.7976931348623157e308, double.PositiveInfinity,
	];

	private static readonly double[] Exponents = [-2.5, -1.0, -0.5, 0.0, 0.5, 0.3333333333333333, 2.0, 3.0, 7.5, 1000.0];

	public static int ProbeTrigonometry()
	{
		var hash = 17;
		foreach (var x in Arguments)
		{
			hash = Mix(hash, JsMath.Sin(x));
			hash = Mix(hash, JsMath.Cos(x));
			hash = Mix(hash, JsMath.Tan(x));
		}

		return hash;
	}

	public static int ProbeInverseTrigonometry()
	{
		var hash = 17;
		foreach (var x in Arguments)
		{
			hash = Mix(hash, JsMath.Asin(x));
			hash = Mix(hash, JsMath.Acos(x));
			hash = Mix(hash, JsMath.Atan(x));
			foreach (var y in Exponents)
				hash = Mix(hash, JsMath.Atan2(x, y));
		}

		return hash;
	}

	public static int ProbeLogarithms()
	{
		var hash = 17;
		foreach (var x in Arguments)
		{
			hash = Mix(hash, JsMath.Log(x));
			hash = Mix(hash, JsMath.Log2(x));
			hash = Mix(hash, JsMath.Log10(x));
		}

		return hash;
	}

	public static int ProbePowers()
	{
		var hash = 17;
		foreach (var x in Arguments)
		{
			hash = Mix(hash, JsMath.Round(x));
			foreach (var y in Exponents)
			{
				hash = Mix(hash, JsMath.Pow(x, y));
				hash = Mix(hash, JsMath.Hypot(x, y));
			}
		}

		return hash;
	}

	public static int ProbeChromium()
	{
		var hash = 17;
		foreach (var x in Arguments)
		{
			hash = Mix(hash, JsMath.ChromiumSin(x));
			hash = Mix(hash, JsMath.ChromiumCos(x));
			foreach (var y in Exponents)
				hash = Mix(hash, JsMath.ChromiumPow(x, y));
		}

		return hash;
	}

	private static int Mix(int hash, double value)
	{
		var bits = double.IsNaN(value) ? 1L : BitConverter.DoubleToInt64Bits(value);
		return unchecked((hash * 31) + (int)(bits ^ (bits >> 32)));
	}
}
