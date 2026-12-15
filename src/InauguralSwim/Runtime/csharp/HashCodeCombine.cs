namespace InauguralSwim.Features;

/// <summary>
/// <c>HashCode.Combine</c> of up to eight values, as a hash that every target and .NET give alike, where .NET's own
/// hash takes a seed at random for each process. The transpiler hashes each value to an int first: an int, a char, an
/// enum and a bool as their values, a string, a double and a long with <see cref="Hash(string)"/>,
/// <see cref="Hash(double)"/> and <see cref="Hash(long)"/>, and an object with its <c>GetHashCode</c>. Each int is mixed in
/// as xxHash32 mixes the last words of an input shorter than 16 bytes, from the seed 0, and the end is xxHash32's.
/// </summary>
internal static class HashCodeCombine
{
	private const int Prime1 = unchecked((int)2654435761U);
	private const int Prime2 = unchecked((int)2246822519U);
	private const int Prime3 = unchecked((int)3266489917U);
	private const int Prime4 = 668265263;
	private const int Prime5 = 374761393;

	public static int Combine(int value1) => Finish(Add(Prime5, value1), 1);

	public static int Combine(int value1, int value2) => Finish(Add(Add(Prime5, value1), value2), 2);

	public static int Combine(int value1, int value2, int value3) => Finish(Add(Add(Add(Prime5, value1), value2), value3), 3);

	public static int Combine(int value1, int value2, int value3, int value4) => Finish(Add(Add(Add(Add(Prime5, value1), value2), value3), value4), 4);

	public static int Combine(int value1, int value2, int value3, int value4, int value5) =>
		Finish(Add(Add(Add(Add(Add(Prime5, value1), value2), value3), value4), value5), 5);

	public static int Combine(int value1, int value2, int value3, int value4, int value5, int value6) =>
		Finish(Add(Add(Add(Add(Add(Add(Prime5, value1), value2), value3), value4), value5), value6), 6);

	public static int Combine(int value1, int value2, int value3, int value4, int value5, int value6, int value7) =>
		Finish(Add(Add(Add(Add(Add(Add(Add(Prime5, value1), value2), value3), value4), value5), value6), value7), 7);

	public static int Combine(int value1, int value2, int value3, int value4, int value5, int value6, int value7, int value8) =>
		Finish(Add(Add(Add(Add(Add(Add(Add(Add(Prime5, value1), value2), value3), value4), value5), value6), value7), value8), 8);

	/// <summary>The hash of a string's UTF-16 units, and 0 of null.</summary>
	public static int Hash(string? text)
	{
		if (text is null)
			return 0;
		var hash = Prime5;
		for (var i = 0; i < text.Length; i++)
			hash = Add(hash, text[i]);
		return Finish(hash, text.Length);
	}

	/// <summary>
	/// The hash of a double, which is the same for -0.0 and 0.0 and for every NaN, as .NET's Equals of a double compares
	/// them. A finite double is an odd integer times a power of 2, and the hash is of the two. Scaling by a power of 2 is
	/// exact in IEEE 754, so every target finds the same two.
	/// </summary>
	public static int Hash(double value)
	{
		if (double.IsNaN(value))
			return Prime1;
		if (value == 0.0)
			return 0;
		if (double.IsInfinity(value))
			return value > 0.0 ? Prime2 : Prime3;
		var exponent = 0;
		while (value != Math.Floor(value))
		{
			value *= 4294967296.0;
			exponent -= 32;
		}

		while (value % 4294967296.0 == 0.0)
		{
			value /= 4294967296.0;
			exponent += 32;
		}

		while (value % 2.0 == 0.0)
		{
			value /= 2.0;
			exponent++;
		}

		return Finish(Add(Add(Prime5, Hash((long)value)), exponent), 2);
	}

	/// <summary>The hash of a long, its two halves combined as .NET's GetHashCode of a long combines them.</summary>
	public static int Hash(long value) => unchecked((int)value ^ (int)(value >> 32));

	private static int Add(int hash, int value) => unchecked(Rotate(hash + value * Prime3, 17) * Prime4);

	private static int Finish(int hash, int count)
	{
		hash = unchecked(hash + count * 4);
		hash ^= Shift(hash, 15);
		hash = unchecked(hash * Prime2);
		hash ^= Shift(hash, 13);
		hash = unchecked(hash * Prime3);
		hash ^= Shift(hash, 16);
		return hash;
	}

	private static int Rotate(int value, int count) => (value << count) | Shift(value, 32 - count);

	private static int Shift(int value, int count) => unchecked((int)((uint)value >> count));
}
