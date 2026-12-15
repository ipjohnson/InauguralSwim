namespace InauguralSwim.Features;

/// <summary>
/// <c>Math.FusedMultiplyAdd</c> as .NET has it: x times y plus z, rounded once, which TypeScript and Dart have no method
/// of. It follows musl's <c>fma</c>: the product of the two significands is exact in two longs of 62 bits, z is shifted
/// to it with the bits it loses kept as one sticky bit, and the sum is rounded to 63 bits with a sticky bit, then once to
/// a double. A result below the least normal double is rounded once by <c>Math.ScaleB</c>.
/// </summary>
internal static class MathFusedMultiplyAdd
{
	private const long Low31 = 2147483647L;
	private const long Low62 = 4611686018427387903L;
	private const long Bit62 = 4611686018427387904L;

	public static double FusedMultiplyAdd(double x, double y, double z)
	{
		if (x == 0.0 || y == 0.0 || !double.IsFinite(x) || !double.IsFinite(y))
			return x * y + z;
		if (!double.IsFinite(z))
			return z;
		if (z == 0.0)
			return x * y;

		var mx = Significand(x, out var ex);
		var my = Significand(y, out var ey);
		var mz = Significand(z, out var ez);

		// The product, below 2^108, is high * 2^62 + low.
		var x1 = mx >> 31;
		var x0 = mx & Low31;
		var y1 = my >> 31;
		var y0 = my & Low31;
		var middle = x0 * y1 + x1 * y0;
		var low = x0 * y0 + ((middle & Low31) << 31);
		var high = x1 * y1 + (middle >> 31) + (low >> 62);
		low &= Low62;
		var e = ex + ey;

		// z as zHigh * 2^62 + zLow of the same exponent, or the product shifted down to z's, with the bits it loses kept as its last bit.
		long zHigh;
		long zLow;
		var d = ez - e;
		if (d >= 62)
		{
			zHigh = mz;
			zLow = 0L;
			e = ez - 62;
			var count = d - 62;
			if (count >= 124)
			{
				high = 0L;
				low = 1L;
			}
			else if (count >= 62)
			{
				var below = count - 62;
				var lost = low != 0L || (high & ((1L << below) - 1L)) != 0L;
				low = (high >> below) | (lost ? 1L : 0L);
				high = 0L;
			}
			else if (count > 0)
			{
				var lost = (low & ((1L << count) - 1L)) != 0L;
				low = (low >> count) | ((high & ((1L << count) - 1L)) << (62 - count)) | (lost ? 1L : 0L);
				high >>= count;
			}
		}
		else if (d > 0)
		{
			zHigh = mz >> (62 - d);
			zLow = (mz & ((1L << (62 - d)) - 1L)) << d;
		}
		else
		{
			zHigh = 0L;
			var count = -d;
			zLow = count >= 62 ? 1L : (mz >> count) | ((mz & ((1L << count) - 1L)) != 0L ? 1L : 0L);
		}

		var negative = (x < 0.0) != (y < 0.0);
		if (negative == (z < 0.0))
		{
			low += zLow;
			high += zHigh + (low >> 62);
			low &= Low62;
		}
		else
		{
			low -= zLow;
			high -= zHigh;
			if (low < 0L)
			{
				low += Bit62;
				high--;
			}

			if (high < 0L)
			{
				high = -high;
				low = -low;
				if (low < 0L)
				{
					low += Bit62;
					high--;
				}

				negative = !negative;
			}
		}

		if (high == 0L && low == 0L)
			return x * y + z;

		// The top 63 bits of the sum, the last of which is sticky, and the exponent of the last.
		var length = high != 0L ? 62 + BitLength(high) : BitLength(low);
		long top;
		if (length <= 63)
		{
			top = ((high << 62) | low) << (63 - length);
		}
		else
		{
			var shift = length - 63;
			var lost = low & ((1L << shift) - 1L);
			top = (high << (62 - shift)) | (low >> shift) | (lost != 0L ? 1L : 0L);
		}

		var exponent = e + length - 63;
		double result = top;
		if (exponent < -1085)
		{
			// The result is below the least normal double, where ScaleB rounds it once from 53 bits with a sticky bit.
			result = ((top >> 10) | ((top & 1023L) != 0L ? 1L : 0L)) << 10;
		}
		else if (exponent == -1085 && result != 9223372036854775808.0 && (top & 2047L) != 0L)
		{
			// The result has 52 bits, so a top bit added and taken away makes the conversion round at the 52nd.
			result = (top >> 1) | (top & 1L) | Bit62;
			result = 2.0 * result - 9223372036854775808.0;
		}

		return Math.ScaleB(negative ? -result : result, exponent);
	}

	/// <summary>The significand of a finite double that is not zero, from 2^53 to 2^54, whose last bit is 0, and its exponent.</summary>
	private static long Significand(double value, out int exponent)
	{
		var a = Math.Abs(value);
		exponent = 0;
		if (a < 7.458340731200207E-155)
		{
			a *= 1.3407807929942597E+154;
			exponent = -512;
		}

		var step = 512;
		var up = 1.3407807929942597E+154;
		var down = 7.458340731200207E-155;
		while (step > 0)
		{
			if (a * up < 18014398509481984.0)
			{
				a *= up;
				exponent -= step;
			}
			else if (a * down >= 9007199254740992.0)
			{
				a *= down;
				exponent += step;
			}

			step >>= 1;
			up = Math.Sqrt(up);
			down = Math.Sqrt(down);
		}

		return (long)a;
	}

	/// <summary>The number of bits of a long from 0 to 2^62.</summary>
	private static int BitLength(long value)
	{
		var length = 0;
		var width = 32;
		while (width > 0)
		{
			if (value >= 1L << width)
			{
				value >>= width;
				length += width;
			}

			width >>= 1;
		}

		return length + (int)value;
	}
}
