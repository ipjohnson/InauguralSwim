namespace InauguralSwim.Tests.Samples;

/// <summary>A record that keys a dictionary, which C# compares by its fields.</summary>
internal sealed record Cell(int Row, string Name);

/// <summary>A readonly record struct that is an element of a set, with a double that may be NaN or -0.0.</summary>
internal readonly record struct Fix(double X, double Y);

/// <summary>
/// A class that overrides Equals and GetHashCode, whose hash is HashCode.Combine of its fields. A dictionary finds an
/// equal new object, and == compares references, as in C#.
/// </summary>
internal sealed class Tile
{
	public Tile(int row, string name)
	{
		Row = row;
		Name = name;
	}

	public int Row { get; }

	public string Name { get; }

	public override bool Equals(object? obj) => obj is Tile other && other.Row == Row && other.Name == Name;

	public override int GetHashCode() => HashCode.Combine(Row, Name);
}

/// <summary>
/// Dictionaries and sets whose keys C# compares by value: tuples, a record and a readonly record struct. An equal new key
/// finds what an earlier one put, and each enumerates in the order of insertion.
/// </summary>
internal static class ValueKeys
{
	/// <summary>A set of (int, int): equal new tuples are found and not added twice, and the set enumerates in order.</summary>
	public static int Pairs(int[] values)
	{
		var pairs = new HashSet<(int, int)>();
		for (var i = 0; i + 1 < values.Length; i++)
		{
			var v = values[i];
			var w = values[i + 1];
			pairs.Add(v < w ? (v, w) : (w, v));
		}

		var sum = pairs.Count;
		sum = Mix(sum, pairs.Contains((1, 4)) ? 1 : 0);
		var probe = (values[1], values[0]);
		sum = Mix(sum, pairs.Contains(probe) ? 1 : 0);
		sum = Mix(sum, pairs.Add((4, 1)) ? 1 : 0);
		foreach (var (a, b) in pairs)
			sum = Mix(sum, a * 100 + b);
		foreach (var pair in pairs)
			sum = Mix(sum, pair.Item1 - pair.Item2);
		sum = Mix(sum, pairs.Remove((1, 4)) ? 1 : 0);
		sum = Mix(sum, pairs.Remove((1, 4)) ? 1 : 0);
		HashSet<(int, int)> listed = [(1, 1), (2, 2), (1, 1)];
		return Mix(sum, listed.Count);
	}

	/// <summary>A dictionary keyed by a record: counted with TryGetValue, read by a new key, and enumerated in order.</summary>
	public static int Records()
	{
		var counts = new Dictionary<Cell, int>();
		string[] names = ["a", "b", "a", "c", "b", "a"];
		for (var i = 0; i < names.Length; i++)
		{
			var cell = new Cell(i % 2, names[i]);
			if (counts.TryGetValue(cell, out var count))
				counts[cell] = count + 1;
			else
				counts.Add(cell, 1);
		}

		var sum = counts.Count;
		sum = Mix(sum, counts[new Cell(0, "a")]);
		sum = Mix(sum, counts.ContainsKey(new Cell(1, "a")) ? 1 : 0);
		foreach (var (cell, count) in counts)
			sum = Mix(sum, cell.Row * 1000 + cell.Name[0] * 10 + count);
		foreach (var cell in counts.Keys)
			sum = Mix(sum, cell.Name.Length + cell.Row);
		List<Cell> repeated = [new(1, "z"), new(2, "y"), new(1, "z")];
		var distinct = new HashSet<Cell>(repeated);
		return Mix(sum, distinct.Contains(new Cell(2, "y")) ? distinct.Count : -1);
	}

	/// <summary>
	/// Tuples of a string and an enum, of doubles that C# converts from ints, and with a value that may be null, and a set
	/// of a readonly record struct, whose NaN equals NaN and whose -0.0 equals 0.0, as C# compares them.
	/// </summary>
	public static int Others()
	{
		var groups = new Dictionary<(string, Suit), int>();
		groups[("x", Suit.Clubs)] = 1;
		groups[("x", Suit.Hearts)] = 2;
		groups[("x", Suit.Clubs)] += 10;
		var sum = groups.Count * 100 + groups[("x", Suit.Clubs)];
		foreach (var ((name, suit), value) in groups)
			sum = Mix(sum, name.Length + (int)suit * 10 + value);
		foreach (var pair in groups)
			sum = Mix(sum, pair.Key.Item2 == Suit.Hearts ? pair.Value : (int)pair.Key.Item2);

		var cells = new Dictionary<(double, double), int>();
		cells[(0.0, 1.5)] = 1;
		sum = Mix(sum, cells.ContainsKey((-0.0, 1.5)) ? 1 : 0);
		int i = 2, j = 3;
		cells[(i, j)] = 7;
		sum = Mix(sum, cells[(2.0, 3.0)]);

		var named = new Dictionary<(int V, int W, string? Name), int>();
		named.Add((1, 2, null), 5);
		named.Add((1, 2, "e"), 6);
		sum = Mix(sum, named[(1, 2, null)] * 10 + named[(1, 2, "e")]);
		sum = Mix(sum, named.TryGetValue((2, 1, null), out var missing) ? 1 : missing);

		var places = new HashSet<Fix>();
		places.Add(new Fix(double.NaN, 1));
		sum = Mix(sum, places.Add(new Fix(double.NaN, 1)) ? 1 : 0);
		places.Add(new Fix(-0.0, 2));
		sum = Mix(sum, places.Contains(new Fix(0.0, 2)) ? 1 : 0);
		foreach (var place in places)
			sum = Mix(sum, (int)place.Y);
		return sum;
	}

	/// <summary>A dictionary and a set of a class that overrides Equals and GetHashCode, Equals called itself, and == of two objects.</summary>
	public static int Tiles()
	{
		var tiles = new Dictionary<Tile, string>();
		var first = new Tile(1, "a");
		tiles[first] = "x";
		var again = new Tile(1, "a");
		tiles[again] += "y";
		tiles[new Tile(2, "a")] = "z";
		var sum = tiles.Count * 100 + tiles[first].Length;
		foreach (var (tile, text) in tiles)
			sum = Mix(sum, tile.Row * 10 + text.Length);
		HashSet<Tile> seen = [first, again, new Tile(1, "b")];
		sum = Mix(sum, seen.Count);
		sum = Mix(sum, first.Equals(again) ? 1 : 0);
		sum = Mix(sum, first == again ? 1 : 0);
		return Mix(sum, first != again ? 1 : 0);
	}

	/// <summary>
	/// HashCode.Combine of each kind of value it takes, from one value to eight, and GetHashCode of a class that combines
	/// its fields. .NET's own HashCode takes a seed at random, so the tests hold this to the feature hash_code_combine.
	/// </summary>
	public static int Hashes()
	{
		var sum = HashCode.Combine(7);
		sum = Mix(sum, HashCode.Combine(-1, int.MaxValue));
		sum = Mix(sum, HashCode.Combine("", "ab", 'c'));
		sum = Mix(sum, HashCode.Combine(true, false, Suit.Spades, 3u));
		sum = Mix(sum, HashCode.Combine(1.5, -0.0, 0.0, double.NaN, 1e300));
		sum = Mix(sum, HashCode.Combine(double.Epsilon, double.PositiveInfinity, double.NegativeInfinity, -2.25, 0.1, 123456789.125));
		sum = Mix(sum, HashCode.Combine(3L, -1L, long.MinValue, 1L << 40, 5, 6, 7));
		sum = Mix(sum, HashCode.Combine(1, 2, 3, 4, 5, 6, 7, 8));
		string? none = null;
		sum = Mix(sum, HashCode.Combine(none, new Tile(4, "d")));
		return Mix(sum, new Tile(4, "d").GetHashCode());
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
