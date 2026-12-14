namespace InauguralSwim.Tests.Samples;

/// <summary>long and uint: a sum past 2^53, a 64-bit generator that wraps, and a 32-bit hash that wraps.</summary>
internal static class LongMath
{
	/// <summary>2^53, past which a double does not hold every integer.</summary>
	public const long DoubleExact = 1L << 53;

	/// <summary>The sum of the cubes of 1 to n, which passes 2^53 once n passes 13,800.</summary>
	public static long SumOfCubes(int n)
	{
		long sum = 0;
		for (var i = 1; i <= n; i++)
		{
			long value = i;
			sum += value * value * value;
		}

		return sum;
	}

	/// <summary>Knuth's MMIX generator, whose product and sum wrap to 64 bits.</summary>
	public static long Next(long state) => unchecked(state * 6364136223846793005L + 1442695040888963407L);

	/// <summary>FNV-1a of a text's UTF-16 units, whose product wraps to 32 bits.</summary>
	public static uint Fnv(ReadOnlySpan<char> text)
	{
		var hash = 2166136261u;
		foreach (var c in text)
		{
			hash ^= c;
			hash = unchecked(hash * 16777619u);
		}

		return hash;
	}

	public static int High(long value) => (int)(value >> 32);

	public static int Low(long value) => unchecked((int)value);

	public static int Bits(uint value) => unchecked((int)value);

	/// <summary>The low 32 bits of a long, read as unsigned.</summary>
	public static long Unsigned(long value) => unchecked((uint)value);

	/// <summary>A uint and an int, which C# adds as longs.</summary>
	public static long Mixed(uint a, int b) => a + b;

	public static bool Below(uint a, uint b) => a < b;

	public static uint Halve(uint value) => value / 2 + (value >> 3) % 5;

	/// <summary>A rotation by 7, then the bits flipped.</summary>
	public static uint Spread(uint value) => unchecked((value << 7) | (value >> 25)) ^ ~value;

	public static double Ratio(long a, long b) => (double)a / b;

	public static long Divide(long a, long b) => a / b;

	public static long Rest(long a, long b) => a % b;

	public static long Truncated(double value) => (long)value;

	public static long Shifted(long value, int by) => value << by;

	public static uint Fold(long value) => unchecked((uint)(value ^ (value >> 32)));

	public static uint Grown(uint value)
	{
		value += 3;
		value <<= 2;
		value |= 1;
		value >>= 1;
		value /= 3;
		return value;
	}
}
