using System;

namespace InauguralSwim;

/// <summary>
/// The fast path of <see cref="ChromiumSin"/> and <see cref="ChromiumCos"/>, after Ziv's strategy. The argument is
/// reduced by pi/2 to a double-double, and the series is summed with its first three terms in double-double arithmetic
/// and the rest in doubles, to an error under 2^-62 of the result. When every value within the bound of
/// <see cref="FastRelativeError"/> and <see cref="FastReductionError"/> rounds to the same double, that double is the
/// correctly rounded result. Otherwise the exact sum of <see cref="ChromiumSinExact"/> and
/// <see cref="ChromiumCosExact"/> gives it.
/// </summary>
internal static partial class JsMath
{
	// The largest argument the fast path reduces, where n times the part of pi/2 past HalfPi3 is under 2^-180.
	private const double FastLimit = 1048576.0;

	// 2^-60 of the result, which holds the error of the series with a margin, and 2^-100 of the reduction's first terms,
	// which holds the error of its double-double sums.
	private const double FastRelativeError = 8.673617379884035e-19;
	private const double FastReductionError = 7.888609052210118e-31;

	// -1/3!, 1/4! and 1/5! as double-doubles.
	private const double ThirdHi = -0.16666666666666666;
	private const double ThirdLo = -9.25185853854297e-18;
	private const double FourthHi = 0.041666666666666664;
	private const double FourthLo = 2.3129646346357427e-18;
	private const double FifthHi = 0.008333333333333333;
	private const double FifthLo = 1.1564823173178714e-19;

	// The coefficients of r^7, r^9, ..., r^29 of the sine series.
	private static ReadOnlySpan<double> SineTail =>
	[
		-0.0001984126984126984, 2.7557319223985893e-06, -2.505210838544172e-08, 1.6059043836821613e-10,
		-7.647163731819816e-13, 2.8114572543455206e-15, -8.22063524662433e-18, 1.9572941063391263e-20,
		-3.868170170630684e-23, 6.446950284384474e-26, -9.183689863795546e-29, 1.1309962886447716e-31,
	];

	// The coefficients of r^6, r^8, ..., r^30 of the cosine series.
	private static ReadOnlySpan<double> CosineTail =>
	[
		-0.001388888888888889, 2.48015873015873e-05, -2.755731922398589e-07, 2.08767569878681e-09,
		-1.1470745597729725e-11, 4.779477332387385e-14, -1.5619206968586225e-16, 4.110317623312165e-19,
		-8.896791392450574e-22, 1.6117375710961184e-24, -2.4795962632247976e-27, 3.279889237069838e-30,
		-3.7699876288159054e-33,
	];

	/// <summary><c>Math.sin</c> as Chromium's V8 computes it, the correctly rounded sine.</summary>
	public static double ChromiumSin(double x) => TryChromiumFast(x, sine: true, out var result) ? result : ChromiumSinExact(x);

	/// <summary><c>Math.cos</c> as Chromium's V8 computes it, the correctly rounded cosine.</summary>
	public static double ChromiumCos(double x) => TryChromiumFast(x, sine: false, out var result) ? result : ChromiumCosExact(x);

	// The correctly rounded sine or cosine of x when the fast path can round it.
	private static bool TryChromiumFast(double x, bool sine, out double result)
	{
		result = 0;
		var magnitude = Math.Abs(x);
		if (!(magnitude < FastLimit) || magnitude < ChromiumTiny)
		{
			return false;
		}

		// x - n pi/2 as x - p0, which is exact, less the low part of n HalfPi0 and n times the other parts of pi/2,
		// each product split exactly into two doubles.
		var n = Math.Floor(Fma(x, 0.6366197723675814, 0.5));
		var p0 = n * HalfPi0;
		var a = x - p0;
		var p1 = n * HalfPi1;
		var p2 = n * HalfPi2;
		TwoSum(a, -Fma(n, HalfPi0, -p0), out var sum, out var error);
		AddDoubleDouble(sum, error, -p1, -Fma(n, HalfPi1, -p1), out var rHi, out var rLo);
		AddDoubleDouble(rHi, rLo, -p2, -Fma(n, HalfPi2, -p2) - (n * HalfPi3), out rHi, out rLo);
		var quadrant = (int)((long)n & 3);
		double hi;
		double lo;
		if (((quadrant & 1) == 0) == sine)
		{
			SineNear(rHi, rLo, out hi, out lo);
		}
		else
		{
			CosineNear(rHi, rLo, out hi, out lo);
		}

		var bound = (Math.Abs(hi) * FastRelativeError) + (FastReductionError * (Math.Abs(a) + Math.Abs(p1)));
		if (hi + (lo + bound) != hi || hi + (lo - bound) != hi)
		{
			return false;
		}

		var negative = sine ? quadrant >= 2 : quadrant is 1 or 2;
		result = negative ? -hi : hi;
		return true;
	}

	// sin r = r (1 - z/3! + z^2/5! + z^3 (r^7 tail)) with z = r^2, for r = rh + rl up to about pi/4.
	private static void SineNear(double rh, double rl, out double hi, out double lo)
	{
		var z = rh * rh;
		var zl = Fma(rh, rh, -z) + (2 * rh * rl);
		var z2 = z * z;
		var z2l = Fma(z, z, -z2) + (2 * z * zl);
		var tail = Horner(SineTail, z);
		var h1 = z * ThirdHi;
		var l1 = Fma(z, ThirdHi, -h1) + (z * ThirdLo) + (zl * ThirdHi);
		var h2 = z2 * FifthHi;
		var l2 = Fma(z2, FifthHi, -h2) + (z2 * FifthLo) + (z2l * FifthHi);
		QuickTwoSum(1.0, h1, out var a, out var ae);
		QuickTwoSum(a, h2, out var b, out var be);
		var rest = ae + be + l1 + l2 + (z2 * z * tail);
		var product = rh * b;
		QuickTwoSum(product, Fma(rh, b, -product) + (rh * rest) + (rl * b), out hi, out lo);
	}

	// cos r = 1 - z/2 + z^2/4! + z^3 (r^6 tail) with z = r^2, for r = rh + rl up to about pi/4.
	private static void CosineNear(double rh, double rl, out double hi, out double lo)
	{
		var z = rh * rh;
		var zl = Fma(rh, rh, -z) + (2 * rh * rl);
		var z2 = z * z;
		var z2l = Fma(z, z, -z2) + (2 * z * zl);
		var tail = Horner(CosineTail, z);
		var h2 = z2 * FourthHi;
		var l2 = Fma(z2, FourthHi, -h2) + (z2 * FourthLo) + (z2l * FourthHi);
		QuickTwoSum(1.0, -0.5 * z, out var a, out var ae);
		QuickTwoSum(a, h2, out var b, out var be);
		QuickTwoSum(b, ae + be + (-0.5 * zl) + l2 + (z2 * z * tail), out hi, out lo);
	}

	private static double Horner(ReadOnlySpan<double> coefficients, double z)
	{
		var sum = coefficients[^1];
		for (var k = coefficients.Length - 2; k >= 0; k--)
		{
			sum = Fma(sum, z, coefficients[k]);
		}

		return sum;
	}
}
