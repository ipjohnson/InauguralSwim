using System;

namespace InauguralSwim;

/// <summary>
/// <c>Math.pow</c> as Chromium's V8 computes it. Chromium's V8 calls the platform's <c>pow</c>, which on the oracle's
/// macOS is Apple's libm, whose source is not published, and not fdlibm's as Node's V8 does. This computes the correctly
/// rounded power, which that <c>pow</c> also gives except on some arguments whose power lies within a small fraction of an
/// ulp of the middle of two doubles. The logarithm and the exponential are summed in double-double arithmetic, whose error
/// of about 2^-95 leaves the rounding wrong only for a power that close to the middle of two doubles. An integer power can
/// be exactly halfway, and may then round either way.
/// </summary>
internal static partial class JsMath
{
	// ln 2 as a double-double.
	private const double Ln2Hi = 6.93147180559945286227e-01;
	private const double Ln2Lo = 2.31904681384629955842e-17;

	/// <summary><c>Math.pow</c> as Chromium's V8 computes it, the correctly rounded power.</summary>
	public static double ChromiumPow(double x, double y)
	{
		// The powers whose results IEEE 754 and JavaScript fix, and those fdlibm computes with one rounded operation.
		if (!double.IsFinite(x) || !double.IsFinite(y) || x == 0 || x == 1 || y == 0 || y == 1 || y == -1 || y == 2 || y == 0.5)
		{
			return Pow(x, y);
		}

		var negative = false;
		if (x < 0)
		{
			if (Math.Floor(y) != y)
			{
				return double.NaN;
			}

			negative = Math.Abs(y) < 9007199254740992.0 && Math.Floor(y * 0.5) != y * 0.5;
			x = -x;
		}

		LogDoubleDouble(x, out var logHi, out var logLo);
		MultiplyDoubleDouble(logHi, logLo, y, 0, out var tHi, out var tLo);
		if (double.IsNaN(tHi))
		{
			// The product overflowed, and its error term made the sum NaN. Its sign gives the power's limit.
			tHi = logHi * y;
		}

		double result;
		if (tHi > 710)
		{
			result = double.PositiveInfinity;
		}
		else if (tHi < -746)
		{
			result = 0;
		}
		else
		{
			var n = Math.Floor(Fma(tHi, 1.4426950408889634, 0.5));
			MultiplyDoubleDouble(Ln2Hi, Ln2Lo, -n, 0, out var nLn2Hi, out var nLn2Lo);
			AddDoubleDouble(tHi, tLo, nLn2Hi, nLn2Lo, out var rHi, out var rLo);
			ExpSeries(rHi, rLo, out var eHi, out var eLo);
			result = TimesPowerOfTwo(eHi, eLo, (int)n);
		}

		return negative ? -result : result;
	}

	// ln x for a positive finite x: k ln 2 + ln m with m in [sqrt(2)/2, sqrt(2)], and ln m = 2 atanh(s) with
	// s = (m - 1) / (m + 1), summed to s^45.
	private static void LogDoubleDouble(double x, out double hi, out double lo)
	{
		var k = 0;
		if (x < 2.2250738585072014e-308)
		{
			x *= 18014398509481984.0;
			k = -54;
		}

		var hx = High(x);
		k += (hx >> 20) - 1023;
		var m = FromWords((hx & 0x000fffff) | 0x3ff00000, Low(x));
		if (m > 1.4142135623730951)
		{
			m *= 0.5;
			k++;
		}

		TwoSum(m, 1.0, out var denominatorHi, out var denominatorLo);
		Divide(m - 1.0, 0, denominatorHi, denominatorLo, out var sHi, out var sLo);
		MultiplyDoubleDouble(sHi, sLo, sHi, sLo, out var zHi, out var zLo);
		OddReciprocal(22, out var sumHi, out var sumLo);
		double productHi;
		double productLo;
		double termHi;
		double termLo;
		for (var i = 21; i >= 0; i--)
		{
			MultiplyDoubleDouble(sumHi, sumLo, zHi, zLo, out productHi, out productLo);
			OddReciprocal(i, out termHi, out termLo);
			AddDoubleDouble(productHi, productLo, termHi, termLo, out sumHi, out sumLo);
		}

		MultiplyDoubleDouble(sHi, sLo, 2 * sumHi, 2 * sumLo, out var lnMHi, out var lnMLo);
		MultiplyDoubleDouble(Ln2Hi, Ln2Lo, k, 0, out var kLn2Hi, out var kLn2Lo);
		AddDoubleDouble(kLn2Hi, kLn2Lo, lnMHi, lnMLo, out hi, out lo);
	}

	// 1 / (2i + 1) as a double-double.
	private static void OddReciprocal(int i, out double hi, out double lo)
	{
		var d = (2.0 * i) + 1;
		var reciprocal = 1.0 / d;
		hi = reciprocal;
		lo = Fma(-reciprocal, d, 1.0) / d;
	}

	// e^r for |r| up to ln 2 / 2, to r^24/24!.
	private static void ExpSeries(double rHi, double rLo, out double hi, out double lo)
	{
		var factorials = InverseFactorials;
		var sumHi = factorials[48];
		var sumLo = factorials[49];
		double productHi;
		double productLo;
		for (var k = 23; k >= 0; k--)
		{
			MultiplyDoubleDouble(sumHi, sumLo, rHi, rLo, out productHi, out productLo);
			AddDoubleDouble(productHi, productLo, factorials[2 * k], factorials[(2 * k) + 1], out sumHi, out sumLo);
		}

		hi = sumHi;
		lo = sumLo;
	}

	// e times 2^n, rounded once to the nearest double, normal or subnormal. e is near 1.
	private static double TimesPowerOfTwo(double eHi, double eLo, int n)
	{
		if (n > -1022)
		{
			return n > 1023 ? (eHi + eLo) * 2.0 * PowerOfTwo(n - 1) : (eHi + eLo) * PowerOfTwo(n);
		}

		// The result is a multiple of 2^-1074: round e times 2^(n + 1074) to an integer, with halves to even.
		var scale = PowerOfTwo(n + 1074);
		var u = eHi * scale;
		var whole = Math.Floor(u);
		var fraction = (u - whole) + (eLo * scale);
		if (fraction > 0.5 || (fraction == 0.5 && Math.Floor(whole * 0.5) != whole * 0.5))
		{
			whole++;
		}

		return whole * PowerOfTwo(-52) * PowerOfTwo(-1022);
	}

	// 2^n for n from -1022 to 1023.
	private static double PowerOfTwo(int n) => FromWords((n + 1023) << 20, 0);

	// The quotient of the double-doubles a and b.
	private static void Divide(double aHi, double aLo, double bHi, double bLo, out double hi, out double lo)
	{
		var q1 = aHi / bHi;
		MultiplyDoubleDouble(bHi, bLo, -q1, 0, out var pHi, out var pLo);
		AddDoubleDouble(aHi, aLo, pHi, pLo, out var rHi, out var rLo);
		var q2 = rHi / bHi;
		MultiplyDoubleDouble(bHi, bLo, -q2, 0, out pHi, out pLo);
		AddDoubleDouble(rHi, rLo, pHi, pLo, out rHi, out rLo);
		var q3 = rHi / bHi;
		TwoSum(q1, q2, out var sumHi, out var sumLo);
		AddDoubleDouble(sumHi, sumLo, q3, 0, out hi, out lo);
	}
}
