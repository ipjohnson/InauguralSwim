namespace InauguralSwim.Tests.Samples;

/// <summary>
/// SortedSet&lt;T&gt; and SortedDictionary&lt;TKey, TValue&gt;, the classes of the features sorted_set and sorted_dictionary
/// in every target, ordered as .NET's default comparer orders ints, longs, uints, chars, bools, doubles and tuples of them.
/// Each walk mixes what it reads in order.
/// </summary>
internal static class SortedWork
{
	public static int ProbeSortedCollections()
	{
		var sum = 0;
		sum = Mix(sum, Lookups([7, 3, 9, 3, 1, 7, 12]));
		sum = Mix(sum, Kerning([(5, 2, -40), (1, 9, 15), (5, 1, -10), (1, 9, 20), (0, 3, 7)]));
		sum = Mix(sum, Pairs());
		sum = Mix(sum, Missing());
		sum = Mix(sum, Doubles());
		sum = Mix(sum, Others());
		return sum;
	}

	/// <summary>A sorted set of ints filled out of order, with Add of a duplicate, Contains, Remove, Count and foreach in order.</summary>
	private static int Lookups(int[] indices)
	{
		var result = new SortedSet<int>();
		var sum = 0;
		foreach (var index in indices)
			sum = Mix(sum, result.Add(index) ? 1 : 2);
		sum = Mix(sum, result.Count);
		sum = Mix(sum, result.Contains(9) ? 1 : 2);
		sum = Mix(sum, result.Remove(9) ? 1 : 2);
		sum = Mix(sum, result.Remove(9) ? 1 : 2);
		sum = Mix(sum, result.Contains(9) ? 1 : 2);
		foreach (var index in result)
			sum = Mix(sum, index);
		result.Clear();
		return Mix(sum, result.Count);
	}

	/// <summary>The pairs of a table, by glyph, in which a later pair's value replaces an earlier one's, as STM's kern table reads them.</summary>
	public static SortedDictionary<(int Left, int Right), int> KernPairs((int Left, int Right, int Value)[] table)
	{
		var pairs = new SortedDictionary<(int, int), int>();
		foreach (var (left, right, value) in table)
			pairs[(left, right)] = value;
		return pairs;
	}

	/// <summary>A sorted dictionary of tuple keys, read with Count and walked in order with a nested deconstruction.</summary>
	private static int Kerning((int Left, int Right, int Value)[] table)
	{
		var pairs = KernPairs(table);
		var sum = pairs.Count;
		var keys = new int[pairs.Count];
		var i = 0;
		foreach (var ((left, right), value) in pairs)
		{
			keys[i] = (left << 16) | right;
			sum = Mix(sum, keys[i]);
			sum = Mix(sum, value);
			i++;
		}

		return sum;
	}

	/// <summary>
	/// The indexer read and written, Add, ContainsKey, TryGetValue, Remove and Clear of a sorted dictionary, and foreach
	/// over its pairs with Key and Value and over a deconstruction that discards the key.
	/// </summary>
	private static int Pairs()
	{
		var counts = new SortedDictionary<(int Row, int Column), int>();
		var sum = 0;
		for (var n = 0; n < 12; n++)
		{
			var key = (n % 3, 4 - (n % 4));
			counts[key] = counts.TryGetValue(key, out var held) ? held + n : n;
		}

		counts.Add((-1, 0), 99);
		sum = Mix(sum, counts[(2, 1)]);
		sum = Mix(sum, counts.ContainsKey((0, 4)) ? 1 : 2);
		sum = Mix(sum, counts.ContainsKey((7, 7)) ? 1 : 2);
		sum = Mix(sum, counts.TryGetValue((7, 7), out var none) ? 1 : 2);
		sum = Mix(sum, none);
		sum = Mix(sum, counts.Remove((1, 3)) ? 1 : 2);
		sum = Mix(sum, counts.Remove((1, 3)) ? 1 : 2);
		foreach (var pair in counts)
		{
			sum = Mix(sum, pair.Key.Row * 10 + pair.Key.Column);
			sum = Mix(sum, pair.Value);
		}

		foreach (var (_, value) in counts)
			sum = Mix(sum, value);
		var rows = new SortedDictionary<int, List<string>>();
		string[] tables = ["kern", "gpos", "cmap", "glyf", "head"];
		foreach (var word in tables)
		{
			int first = word[0];
			if (!rows.TryGetValue(first, out var row))
			{
				row = [];
				rows[first] = row;
			}

			row.Add(word);
		}

		foreach (var (letter, words) in rows)
			sum = Mix(sum, letter * 100 + words.Count);
		counts.Clear();
		return Mix(sum, counts.Count);
	}

	/// <summary>The indexer of a missing key throws KeyNotFoundException, and Add of a key the dictionary holds throws ArgumentException.</summary>
	private static int Missing()
	{
		var named = new SortedDictionary<long, string>();
		named[5_000_000_000L] = "far";
		named[-3L] = "near";
		var sum = 0;
		try
		{
			sum = Mix(sum, named[4L].Length);
		}
		catch (KeyNotFoundException)
		{
			sum = Mix(sum, 17);
		}

		try
		{
			named.Add(-3L, "again");
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 23);
		}

		foreach (var pair in named)
			sum = Mix(sum, pair.Value.Length + (pair.Key < 0 ? 1 : 2));
		return sum;
	}

	/// <summary>
	/// A sorted set of doubles, in which NaN is equal to NaN and before every other value, and -0.0 is equal to 0.0, and a
	/// sorted dictionary of tuples of a double and a bool.
	/// </summary>
	private static int Doubles()
	{
		var values = new SortedSet<double>();
		var sum = 0;
		double[] added = [2.5, double.NaN, -0.0, double.NegativeInfinity, 0.0, double.NaN, -7.25, double.PositiveInfinity];
		foreach (var value in added)
			sum = Mix(sum, values.Add(value) ? 1 : 2);
		foreach (var value in values)
			sum = Mix(sum, Rank(value));
		var flagged = new SortedDictionary<(double Weight, bool Bold), string>();
		flagged[(1.5, true)] = "a";
		flagged[(1.5, false)] = "b";
		flagged[(double.NaN, true)] = "c";
		flagged[(-1.0, true)] = "d";
		flagged[(1.5, true)] = "e";
		var text = "";
		foreach (var (_, letter) in flagged)
			text += letter;
		return Mix(sum, text == "cdbe" ? 1 : 2);
	}

	/// <summary>Sorted sets of uints above int.MaxValue, chars, bools and shorts, each in .NET's order.</summary>
	private static int Others()
	{
		var sum = 0;
		var large = new SortedSet<uint>();
		large.Add(4_000_000_000u);
		large.Add(7u);
		large.Add(2_147_483_648u);
		foreach (var value in large)
			sum = Mix(sum, (int)(value % 1000u));
		var letters = new SortedSet<char>();
		foreach (var letter in "kerning")
			letters.Add(letter);
		foreach (var letter in letters)
			sum = Mix(sum, letter);
		var flags = new SortedSet<bool>();
		flags.Add(true);
		flags.Add(false);
		flags.Add(true);
		foreach (var flag in flags)
			sum = Mix(sum, flag ? 1 : 2);
		var offsets = new SortedSet<short>();
		offsets.Add(300);
		offsets.Add(-300);
		offsets.Add(0);
		foreach (var offset in offsets)
			sum = Mix(sum, offset);
		return sum;
	}

	private static int Rank(double value) => double.IsNaN(value) ? 9 : value < 0 ? -1 : value > 0 ? 1 : 0;

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
