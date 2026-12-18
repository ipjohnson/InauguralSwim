using System.Globalization;
using System.Numerics;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// BigInteger, ulong and uint[]: exact fractions of doubles and their digits past 2^64, a 64-bit hash that wraps, the
/// unsigned order, division and text of ulongs, and a search of a sorted array of uints.
/// </summary>
internal static class BigNumbers
{
	private const ulong MaxExact = 1UL << 53;

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int MixText(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>The exact value of a finite, non-negative double as a fraction.</summary>
	private static (BigInteger Numerator, BigInteger Denominator) Exact(double x)
	{
		var bits = BitConverter.DoubleToInt64Bits(x);
		var exponent = (int)((bits >> 52) & 0x7FF);
		var fraction = bits & 0xF_FFFF_FFFF_FFFF;
		if (exponent == 0)
			exponent = 1;
		else
			fraction |= 1L << 52;

		exponent -= 1075;
		return exponent >= 0 ? (new BigInteger(fraction) << exponent, BigInteger.One) : (new BigInteger(fraction), BigInteger.One << -exponent);
	}

	/// <summary>The integer nearest to numerator / denominator, the larger of two.</summary>
	private static BigInteger RoundDivide(BigInteger numerator, BigInteger denominator)
	{
		var quotient = BigInteger.DivRem(numerator, denominator, out var remainder);
		return remainder * 2 >= denominator ? quotient + 1 : quotient;
	}

	/// <summary>JavaScript's <c>x.toFixed(digits)</c> of a non-negative double.</summary>
	public static string ToFixed(double x, int digits)
	{
		var (numerator, denominator) = Exact(x);
		var n = RoundDivide(numerator * BigInteger.Pow(10, digits), denominator).ToString(CultureInfo.InvariantCulture);
		if (digits == 0)
			return n;
		while (n.Length < digits + 1)
			n = "0" + n;
		return n[..^digits] + "." + n[^digits..];
	}

	/// <summary>The digits of a non-negative integer in a radix up to 16.</summary>
	public static string Radix(BigInteger n, int radix)
	{
		if (n.IsZero)
			return "0";
		var text = "";
		while (!n.IsZero)
		{
			n = BigInteger.DivRem(n, radix, out var digit);
			text = "0123456789abcdef"[(int)digit] + text;
		}

		return text;
	}

	/// <summary>Truncating division, remainder, shifts and order of BigIntegers of either sign past 2^64.</summary>
	public static int Arithmetic()
	{
		var big = BigInteger.Pow(2, 70) + 12345;
		var negative = -big * 3;
		var sum = MixText(0, big.ToString());
		sum = MixText(sum, negative.ToString(CultureInfo.InvariantCulture));
		sum = MixText(sum, (negative / 7).ToString());
		sum = MixText(sum, (negative % 7).ToString());
		sum = MixText(sum, (big / -1000).ToString());
		sum = MixText(sum, (negative >> 3).ToString());
		sum = MixText(sum, (big << 65).ToString());
		sum = MixText(sum, (big - negative).ToString());
		sum = MixText(sum, (BigInteger.Zero - BigInteger.MinusOne).ToString());
		sum = Mix(sum, negative < big ? 1 : 2);
		sum = Mix(sum, big <= big + 1 ? 3 : 4);
		sum = Mix(sum, negative > 0 ? 5 : 6);
		sum = Mix(sum, big == BigInteger.Pow(2, 70) + 12345 ? 7 : 8);
		sum = Mix(sum, big != negative ? 9 : 10);
		sum = Mix(sum, (int)(big % 1000));
		sum = Mix(sum, (int)((long)(big >> 40) % 100000));
		var total = BigInteger.Zero;
		for (var i = 1; i <= 30; i++)
			total += BigInteger.Pow(i, 15);
		sum = MixText(sum, total.ToString());
		var counted = new BigInteger(long.MaxValue);
		counted *= counted;
		return MixText(sum, counted.ToString());
	}

	/// <summary>FNV-1a of a text's UTF-16 units in 64 bits, whose product wraps.</summary>
	public static ulong Fnv(string text)
	{
		var hash = 14695981039346656037UL;
		foreach (var c in text)
		{
			hash ^= c;
			hash = unchecked(hash * 1099511628211UL);
		}

		return hash;
	}

	/// <summary>Reads digits into a ulong while they are exact, as SplashTheMusical's JsNumberParse does.</summary>
	public static double Digits(string text)
	{
		ulong digits = 0;
		foreach (var c in text)
		{
			if (digits > (MaxExact - 9) / 10)
				return -1;
			digits = (digits * 10) + (uint)(c - '0');
		}

		return digits * 0.5;
	}

	private static double Wide(ulong value) => value;

	/// <summary>Order, division, remainder, shifts, conversions and text of ulongs past 2^63.</summary>
	public static int Unsigned(long minus, int negative, uint top)
	{
		var high = Fnv("SplashTheMusical");
		var low = Fnv("a");
		var sum = MixText(0, high.ToString());
		sum = MixText(sum, low.ToString(CultureInfo.InvariantCulture));
		sum = Mix(sum, high > low ? 1 : 2);
		sum = Mix(sum, high < 5UL ? 3 : 4);
		sum = MixText(sum, (high / 1000).ToString());
		sum = MixText(sum, (high % 1000).ToString());
		sum = MixText(sum, (high >> 60).ToString());
		sum = MixText(sum, unchecked(high << 4).ToString());
		sum = MixText(sum, unchecked(high + low).ToString());
		sum = MixText(sum, unchecked(low - high).ToString());
		sum = MixText(sum, (high & 0xFFFF).ToString());
		sum = MixText(sum, (~high).ToString());
		sum = MixText(sum, ulong.MaxValue.ToString());
		sum = Mix(sum, unchecked((int)high));
		sum = Mix(sum, unchecked((int)(uint)high));
		sum = Mix(sum, (int)(unchecked((long)high) >> 40));
		sum = MixText(sum, unchecked((ulong)minus).ToString());
		sum = MixText(sum, unchecked((ulong)negative).ToString());
		var widened = (ulong)top + 1;
		sum = MixText(sum, widened.ToString());
		sum = Mix(sum, (int)(high / 1e10));
		sum = Mix(sum, (int)(Wide(ulong.MaxValue) / 1e15));
		sum = Mix(sum, (int)(Wide((1UL << 63) + 1024) / 1e10));
		sum = Mix(sum, (int)(Wide((1UL << 63) + 3072) / 1e10));
		sum = Mix(sum, (int)(Wide(MaxExact + 1) - 9007199254740992.0));
		sum = MixText(sum, new BigInteger(17) * high + 3 == (BigInteger)high * 17 + 3 ? "same" : "differ");
		sum = MixText(sum, ((BigInteger)high * high).ToString());
		var step = high >> 8;
		step += 1;
		step *= 3;
		step /= 2;
		sum = MixText(sum, step.ToString());
		sum = Mix(sum, (int)Digits("9007199254740991"));
		return Mix(sum, (int)Digits("19007199254740993"));
	}

	/// <summary>Pairs of glyphs as uint keys, sorted and searched as SplashTheMusical's GlyphPairs are.</summary>
	public static int Pairs()
	{
		var keys = new uint[6];
		var glyphs = new[] { 3, 9, 40, 41, 50000, 65535 };
		for (var i = 0; i < keys.Length; i++)
			keys[i] = ((uint)glyphs[i] << 16) | (uint)(i + 1);
		uint[] more = [1u, 0x8000_0000u, 0xFFFF_FFFFu];
		var sum = 0;
		foreach (var glyph in glyphs)
			sum = Mix(sum, Array.BinarySearch(keys, ((uint)glyph << 16) | 2u));
		sum = Mix(sum, Array.BinarySearch(keys, (65535u << 16) | 6u));
		sum = Mix(sum, Array.BinarySearch(keys, 1, 3, (40u << 16) | 3u));
		sum = Mix(sum, Array.BinarySearch(more, 0x9000_0000u));
		sum = Mix(sum, Array.BinarySearch(more, 0xFFFF_FFFFu));
		ReadOnlySpan<uint> part = keys.AsSpan(1, 3);
		foreach (var key in part[1..])
			sum = Mix(sum, (int)(key >> 16));
		sum = Mix(sum, unchecked((int)keys[5]));
		return Mix(sum, (int)(more[1] >> 16));
	}

	public static int Probe()
	{
		var sum = MixText(0, ToFixed(0.1, 30));
		sum = MixText(sum, ToFixed(1e21, 2));
		sum = MixText(sum, ToFixed(2.5, 0));
		sum = MixText(sum, ToFixed(5e-324, 20));
		sum = MixText(sum, Radix(Exact(1e30).Numerator, 16));
		sum = MixText(sum, Radix(BigInteger.Pow(3, 50), 7));
		sum = Mix(sum, Arithmetic());
		sum = Mix(sum, Unsigned(-5L, -7, 0xFFFF_FFF0u));
		return Mix(sum, Pairs());
	}
}
