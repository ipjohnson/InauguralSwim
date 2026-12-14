namespace InauguralSwim.Tests.Samples;

/// <summary>Tuples that methods return, which a caller deconstructs or reads by element, and a swap by deconstruction.</summary>
internal static class Pairs
{
	public static (int Quotient, int Remainder) DivMod(int value, int by) => (value / by, value % by);

	/// <summary>The least and the most of the values and their count, all 0 for no values.</summary>
	public static (int Least, int Most, int Count) Range(int[] values)
	{
		if (values.Length == 0)
			return (0, 0, 0);
		var least = values[0];
		var most = values[0];
		foreach (var value in values)
		{
			if (value < least)
				least = value;
			if (value > most)
				most = value;
		}

		return (least, most, values.Length);
	}

	public static (string Name, long Total) Named(string name, int count)
	{
		var pair = (name, (long)count * 3000000000L);
		pair.Item2 += 1;
		return pair;
	}

	/// <summary>Euclid's algorithm, whose step is a swap by deconstruction.</summary>
	public static int Gcd(int a, int b)
	{
		while (b != 0)
			(a, b) = (b, a % b);
		return a;
	}

	public static (int Index, Point At) Nearest(Point a, Point b)
	{
		if (a.Manhattan <= b.Manhattan)
			return (0, a);
		return (1, b);
	}

	public static (int Quotient, int Remainder) BySeven(int value) => DivMod(value, 7);
}
