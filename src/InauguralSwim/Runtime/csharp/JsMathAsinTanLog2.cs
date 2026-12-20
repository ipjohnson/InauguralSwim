using System;

namespace InauguralSwim;

/// <summary>
/// <c>Math.asin</c>, <c>Math.tan</c>, <c>Math.log2</c> and <c>Math.log10</c> as V8's <c>src/base/ieee754.cc</c> computes
/// them, with the fused multiply-adds clang makes on macOS arm64. Chromium's V8 computes the first three with fdlibm too,
/// as Node's does.
/// </summary>
internal static partial class JsMath
{
	/// <summary><c>Math.asin</c>, fdlibm's <c>__ieee754_asin</c>.</summary>
	public static double Asin(double x)
	{
		const double pio4Hi = 7.85398163397448278999e-01;

		var hx = High(x);
		var ix = hx & 0x7fffffff;
		double t;
		if (ix >= 0x3ff00000)
		{
			if (((ix - 0x3ff00000) | unchecked((int)Low(x))) == 0)
			{
				return Fma(x, PiOver2Hi, x * PiOver2Lo);
			}

			return double.NaN;
		}

		if (ix < 0x3fe00000)
		{
			if (ix < 0x3e400000)
			{
				return x;
			}

			t = x * x;
			var w0 = AcosP(t) / AcosQ(t);
			return Fma(x, w0, x);
		}

		var w = 1.0 - Math.Abs(x);
		t = w * 0.5;
		var p = AcosP(t);
		var q = AcosQ(t);
		var s = Math.Sqrt(t);
		if (ix >= 0x3fef3333)
		{
			w = p / q;
			t = PiOver2Hi - Fma(2.0, Fma(s, w, s), -PiOver2Lo);
		}
		else
		{
			w = WithLow(s, 0);
			var c = Fma(-w, w, t) / (s + w);
			var r = p / q;
			p = Fma(2.0 * s, r, -Fma(-2.0, c, PiOver2Lo));
			q = Fma(-2.0, w, pio4Hi);
			t = pio4Hi - (p - q);
		}

		return hx > 0 ? t : -t;
	}

	/// <summary><c>Math.tan</c>, fdlibm's <c>tan</c>.</summary>
	public static double Tan(double x)
	{
		var ix = High(x) & 0x7fffffff;
		if (ix <= 0x3fe921fb)
		{
			return KernelTan(x, 0, 1);
		}

		if (ix >= 0x7ff00000)
		{
			return double.NaN;
		}

		var n = RemPio2(x, out var y0, out var y1);
		return KernelTan(y0, y1, 1 - ((n & 1) << 1));
	}

	// Coefficients of tan's odd polynomial, T[0] to T[12] of __kernel_tan.
	private static ReadOnlySpan<double> TanT =>
	[
		3.33333333333334091986e-01,
		1.33333333333201242699e-01,
		5.39682539762260521377e-02,
		2.18694882948595424599e-02,
		8.86323982359930005737e-03,
		3.59207910759131235356e-03,
		1.45620945432529025516e-03,
		5.88041240820264096874e-04,
		2.46463134818469906812e-04,
		7.81794442939557092300e-05,
		7.14072491382608190305e-05,
		-1.85586374855275456654e-05,
		2.59073051863633712884e-05,
	];

	// fdlibm's __kernel_tan: tan(x + y) for |x| up to pi/4 when iy is 1, and -1/tan(x + y) when iy is -1.
	private static double KernelTan(double x, double y, int iy)
	{
		const double pio4 = 7.85398163397448278999e-01;
		const double pio4Lo = 3.06161699786838301793e-17;

		var hx = High(x);
		var ix = hx & 0x7fffffff;
		double z;
		double v;
		double w;
		double s;
		if (ix < 0x3e300000 && (int)x == 0)
		{
			if ((ix | unchecked((int)Low(x)) | (iy + 1)) == 0)
			{
				return 1.0 / Math.Abs(x);
			}

			if (iy == 1)
			{
				return x;
			}

			w = x + y;
			z = WithLow(w, 0);
			v = y - (z - x);
			var a0 = -1.0 / w;
			var t0 = WithLow(a0, 0);
			s = Fma(t0, z, 1.0);
			return Fma(a0, Fma(t0, v, s), t0);
		}

		var big = ix >= 0x3fe59428;
		if (big)
		{
			if (hx < 0)
			{
				x = -x;
				y = -y;
			}

			z = pio4 - x;
			w = pio4Lo - y;
			x = z + w;
			y = 0.0;
		}

		var t = TanT;
		z = x * x;
		w = z * z;
		var r = Fma(w, Fma(w, Fma(w, Fma(w, Fma(w, t[11], t[9]), t[7]), t[5]), t[3]), t[1]);
		v = z * Fma(w, Fma(w, Fma(w, Fma(w, Fma(w, t[12], t[10]), t[8]), t[6]), t[4]), t[2]);
		s = z * x;
		r = Fma(z, Fma(s, r + v, y), y);
		r = Fma(t[0], s, r);
		w = x + r;
		if (big)
		{
			v = iy;
			return (1 - ((hx >> 30) & 2)) * Fma(-2.0, x - ((w * w / (w + v)) - r), v);
		}

		if (iy == 1)
		{
			return w;
		}

		z = WithLow(w, 0);
		v = r - (z - x);
		var a = -1.0 / w;
		var tl = WithLow(a, 0);
		s = Fma(tl, z, 1.0);
		return Fma(a, Fma(tl, v, s), tl);
	}

	/// <summary><c>Math.log2</c>, FreeBSD msun's <c>log2</c> as V8 has it.</summary>
	public static double Log2(double x)
	{
		const double two54 = 1.80143985094819840000e+16;
		const double ivln2Hi = 1.44269504072144627571e+00;
		const double ivln2Lo = 1.67517131648865118353e-10;

		var hx = High(x);
		var lx = Low(x);
		var k = 0;
		if (hx < 0x00100000)
		{
			if (((hx & 0x7fffffff) | unchecked((int)lx)) == 0)
			{
				return double.NegativeInfinity;
			}

			if (hx < 0)
			{
				return double.NaN;
			}

			k -= 54;
			x *= two54;
			hx = High(x);
		}

		if (hx >= 0x7ff00000)
		{
			return x + x;
		}

		if (hx == 0x3ff00000 && lx == 0)
		{
			return 0.0;
		}

		k += (hx >> 20) - 1023;
		hx &= 0x000fffff;
		var i = (hx + 0x95f64) & 0x100000;
		x = WithHigh(x, hx | (i ^ 0x3ff00000));
		k += i >> 20;
		var y = (double)k;
		var f = x - 1.0;
		var hfsq = 0.5 * f * f;
		var r = KernelLog1p(f);
		var hi = WithLow(f - hfsq, 0);
		var lo = (f - hi) - hfsq + r;
		var valHi = hi * ivln2Hi;
		var valLo = Fma(lo + hi, ivln2Lo, lo * ivln2Hi);
		var sum = y + valHi;
		valLo += (y - sum) + valHi;
		return valLo + sum;
	}

	/// <summary>
	/// <c>Math.log10</c>, fdlibm's <c>log10</c> as V8 12.4 has it: n log10(2) + log10(m) with x = 2^n m, where m is in
	/// [1, 2) for n of 0 or more and in [0.5, 1) below.
	/// </summary>
	public static double Log10(double x)
	{
		const double two54 = 1.80143985094819840000e+16;
		const double ivln10 = 4.34294481903251816668e-01;
		const double log10_2Hi = 3.01029995663611771306e-01;
		const double log10_2Lo = 3.69423907715893078616e-13;

		var hx = High(x);
		var lx = Low(x);
		var k = 0;
		if (hx < 0x00100000)
		{
			if (((hx & 0x7fffffff) | unchecked((int)lx)) == 0)
			{
				return double.NegativeInfinity;
			}

			if (hx < 0)
			{
				return double.NaN;
			}

			k -= 54;
			x *= two54;
			hx = High(x);
			lx = Low(x);
		}

		if (hx >= 0x7ff00000)
		{
			return x + x;
		}

		if (hx == 0x3ff00000 && lx == 0)
		{
			return 0.0;
		}

		k += (hx >> 20) - 1023;
		var i = k < 0 ? 1 : 0;
		hx = (hx & 0x000fffff) | ((0x3ff - i) << 20);
		var y = (double)(k + i);
		x = FromWords(hx, lx);
		var z = Fma(y, log10_2Lo, ivln10 * Log(x));
		return Fma(y, log10_2Hi, z);
	}

	// msun's k_log1p: log(1 + f) - f + f * f / 2 for 1 + f in [sqrt(2)/2, sqrt(2)].
	private static double KernelLog1p(double f)
	{
		const double lg1 = 6.666666666666735130e-01;
		const double lg2 = 3.999999999940941908e-01;
		const double lg3 = 2.857142874366239149e-01;
		const double lg4 = 2.222219843214978396e-01;
		const double lg5 = 1.818357216161805012e-01;
		const double lg6 = 1.531383769920937332e-01;
		const double lg7 = 1.479819860511658591e-01;

		var s = f / (2.0 + f);
		var z = s * s;
		var w = z * z;
		var t1 = w * Fma(w, Fma(w, lg6, lg4), lg2);
		var t2 = z * Fma(w, Fma(w, Fma(w, lg7, lg5), lg3), lg1);
		var hfsq = 0.5 * f * f;
		return s * (hfsq + (t2 + t1));
	}
}
