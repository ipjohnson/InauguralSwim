namespace InauguralSwim.Tests.Samples;

/// <summary>A point of a route, a readonly record struct that lists, arrays and spans hold.</summary>
internal readonly record struct RouteMark(double X, double Y);

/// <summary>A flag of a run, a class compared by its reference.</summary>
internal sealed class Pennant(string name)
{
	public string Name => name;

	public int Raised { get; set; }
}

/// <summary>
/// The members of List&lt;T&gt; and Array that SplashTheMusical's app calls: FindLastIndex, ForEach, Find and FindLast of
/// values, Contains, IndexOf and Remove of doubles, CopyTo a span, a cast of a list interface to List&lt;T&gt;, Array.Reverse,
/// Array.Exists, Array.TrueForAll, Array.IndexOf and Array.LastIndexOf, arrays of chars, bools and longs made with a spread
/// or ToArray, and lists and sets made of a dictionary's keys and values and of a set.
/// </summary>
internal static class ListLookups
{
	public static int Probe()
	{
		var sum = 0;
		sum = Mix(sum, Searches());
		sum = Mix(sum, Actions());
		sum = Mix(sum, Values());
		sum = Mix(sum, Doubles());
		sum = Mix(sum, Copies());
		sum = Mix(sum, Arrays());
		sum = Mix(sum, Spreads());
		sum = Mix(sum, Collections());
		return sum;
	}

	/// <summary>FindLastIndex from the last element, of ints and of objects, with the elements its predicate was asked.</summary>
	private static int Searches()
	{
		List<int> values = [4, 9, 2, 9, 5];
		var asked = new List<int>();
		var sum = values.FindLastIndex(v =>
		{
			asked.Add(v);
			return v == 9;
		});
		sum = Mix(sum, values.FindLastIndex(v => v > 100));
		sum = Mix(sum, new List<int>().FindLastIndex(v => true));
		foreach (var v in asked)
			sum = Mix(sum, v);
		var pennants = new List<Pennant> { new("a"), new("b"), new("a") };
		sum = Mix(sum, pennants.FindLastIndex(p => p.Name == "a"));
		Predicate<Pennant> named = p => p.Name == "b";
		return Mix(sum, pennants.FindLastIndex(named));
	}

	/// <summary>ForEach of a lambda and of a method group, in order, and the throw of an action that adds to the list.</summary>
	private static int Actions()
	{
		var pennants = new List<Pennant> { new("a"), new("bb"), new("ccc") };
		var order = new List<string>();
		pennants.ForEach(p =>
		{
			p.Raised += p.Name.Length;
			order.Add(p.Name);
		});
		pennants.ForEach(Raise);
		var sum = 0;
		foreach (var p in pennants)
			sum = Mix(sum, p.Raised);
		foreach (var name in order)
			sum = Mix(sum, name.Length);
		List<int> grown = [1, 2];
		var calls = 0;
		try
		{
			grown.ForEach(v =>
			{
				calls++;
				grown.Add(v);
			});
			sum = Mix(sum, -2);
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, -1);
		}

		return Mix(Mix(sum, calls), grown.Count);
	}

	/// <summary>Find and FindLast of ints, doubles, structs, tuples and pairs, which give the element type's default where nothing matches.</summary>
	private static int Values()
	{
		List<int> ints = [3, 8, 5, 8];
		var sum = ints.Find(v => v > 4);
		sum = Mix(sum, ints.FindLast(v => v < 8));
		sum = Mix(sum, ints.Find(v => v > 40));
		List<double> doubles = [1.5, 2.5];
		sum = Mix(sum, (int)(doubles.FindLast(v => v > 1) * 10));
		sum = Mix(sum, (int)(doubles.Find(v => v > 10) * 10) + 7);
		List<RouteMark> points = [new(1, 2), new(3, 4), new(5, 6)];
		var found = points.Find(p => p.X > 2);
		var none = points.FindLast(p => p.X > 20);
		sum = Mix(sum, (int)(found.X + found.Y));
		sum = Mix(sum, none == default ? 1 : 2);
		sum = Mix(sum, (int)(none.X + none.Y));
		List<(int Rank, string? Name)> ranked = [(1, "ant"), (2, null), (3, "cat")];
		var hit = ranked.FindLast(r => r.Rank < 3);
		var miss = ranked.Find(r => r.Rank > 3);
		sum = Mix(sum, hit.Rank * 10 + (hit.Name is null ? 1 : 2));
		sum = Mix(sum, miss.Rank * 10 + (miss.Name is null ? 1 : 2));
		List<KeyValuePair<int, string?>> pairs = [new(1, "one"), new(2, "two")];
		var pair = pairs.Find(p => p.Key == 2);
		var absent = pairs.FindLast(p => p.Key == 9);
		sum = Mix(sum, pair.Key + (pair.Value?.Length ?? -1));
		return Mix(sum, absent.Key + (absent.Value?.Length ?? -1));
	}

	/// <summary>Contains, IndexOf and Remove of doubles, which find NaN and find -0.0 and 0.0 equal, as double.Equals does.</summary>
	private static int Doubles()
	{
		List<double> values = [1.5, double.NaN, -0.0, 4];
		var sum = values.Contains(double.NaN) ? 1 : 2;
		sum = Mix(sum, values.Contains(0.0) ? 1 : 2);
		sum = Mix(sum, values.Contains(2.5) ? 1 : 2);
		sum = Mix(sum, values.IndexOf(double.NaN));
		sum = Mix(sum, values.IndexOf(0.0));
		sum = Mix(sum, values.IndexOf(4));
		IList<double> read = values;
		sum = Mix(sum, read.IndexOf(4));
		ICollection<double> held = values;
		sum = Mix(sum, held.Contains(double.NaN) ? 1 : 2);
		var maybe = Doubled(true, values);
		var none = Doubled(false, values);
		sum = Mix(sum, (maybe?.Contains(double.NaN) ?? false) ? 1 : 2);
		sum = Mix(sum, (none?.Contains(double.NaN) ?? false) ? 1 : 2);
		sum = Mix(sum, maybe?.IndexOf(0.0) ?? -5);
		sum = Mix(sum, values.IndexOf(item: double.NaN));
		sum = Mix(sum, (maybe?.Remove(0.0) ?? false) ? 1 : 2);
		sum = Mix(sum, values.Remove(item: 0.0) ? 1 : 2);
		sum = Mix(sum, values.Remove(double.NaN) ? 1 : 2);
		var distinct = new List<double>();
		foreach (var v in values)
		{
			if (!distinct.Contains(v))
				distinct.Add(v);
		}

		return Mix(Mix(sum, values.Count), distinct.Count);
	}

	/// <summary>CopyTo a span from a list, of structs and of ints at an offset, after ?., and the throw of a span too short.</summary>
	private static int Copies()
	{
		List<RouteMark> points = [new(1, 2), new(3, 4)];
		Span<RouteMark> held = stackalloc RouteMark[points.Count];
		points.CopyTo(held);
		points[0] = new RouteMark(9, 9);
		var sum = (int)(held[0].X * 10 + held[1].Y);
		List<int> ints = [7, 8];
		var array = new int[5];
		ints.CopyTo(array.AsSpan(2));
		foreach (var v in array)
			sum = Mix(sum, v);
		var missing = Held(false, ints);
		Span<int> spare = stackalloc int[2];
		missing?.CopyTo(spare);
		var present = Held(true, ints);
		present?.CopyTo(spare);
		sum = Mix(sum, spare[0] * 10 + spare[1]);
		try
		{
			ints.CopyTo(array.AsSpan(4));
			sum = Mix(sum, -2);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, -1);
		}

		return Mix(sum, array[4]);
	}

	/// <summary>Array.Reverse, Exists, TrueForAll, IndexOf and LastIndexOf of arrays of ints, chars, bools, strings, structs and objects.</summary>
	private static int Arrays()
	{
		int[] ints = [1, 2, 3, 4, 5];
		Array.Reverse(ints);
		var sum = Digits(ints);
		Array.Reverse(ints, 1, 3);
		sum = Mix(sum, Digits(ints));
		try
		{
			Array.Reverse(ints, 3, 3);
			sum = Mix(sum, -2);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, -1);
		}

		RouteMark[] points = [new(1, 0), new(2, 0), new(3, 0)];
		Array.Reverse(points);
		sum = Mix(sum, (int)(points[0].X * 100 + points[1].X * 10 + points[2].X));
		string[] names = ["ant", "", "cat"];
		Array.Reverse(names);
		sum = Mix(sum, names[0].Length);
		sum = Mix(sum, Array.Exists(names, n => n.Length == 0) ? 1 : 2);
		sum = Mix(sum, Array.TrueForAll(names, n => n.Length < 4) ? 1 : 2);
		bool[] flags = [true, true, false];
		sum = Mix(sum, Array.TrueForAll(flags, f => f) ? 1 : 2);
		sum = Mix(sum, Array.Exists(flags, f => !f) ? 1 : 2);
		sum = Mix(sum, Array.IndexOf(flags, false));
		sum = Mix(sum, Array.IndexOf(flags, true, 1));
		sum = Mix(sum, Array.LastIndexOf(flags, true));
		sum = Mix(sum, Array.TrueForAll(new int[0], v => v > 0) ? 1 : 2);
		char[] chars = ['a', '~', 'b', '~', 'c', '~', 'd'];
		var first = Array.IndexOf(chars, '~');
		var last = Array.LastIndexOf(chars, '~');
		while (first != -1 && last != -1 && first != last)
		{
			chars[first] = '<';
			chars[last] = '>';
			first = Array.IndexOf(chars, '~');
			last = Array.LastIndexOf(chars, '~');
		}

		sum = Mix(sum, new string(chars).Length * 100 + first * 10 + last);
		sum = Mix(sum, chars[1] + chars[5]);
		sum = Mix(sum, Array.LastIndexOf(ints, 4, 2));
		sum = Mix(sum, Array.LastIndexOf(ints, 5, 3, 2));
		sum = Mix(sum, Array.LastIndexOf(new int[0], 5));
		double[] doubles = [double.NaN, 1, double.NaN];
		sum = Mix(sum, Array.LastIndexOf(doubles, double.NaN));
		string?[] texts = ["a", null, "a"];
		sum = Mix(sum, Array.LastIndexOf(texts, "a") * 10 + Array.LastIndexOf(texts, null));
		var shared = new Pennant("x");
		Pennant[] pennants = [new("x"), shared, new("x")];
		sum = Mix(sum, Array.IndexOf(pennants, shared));
		var other = new Pennant("x");
		return Mix(sum, Array.IndexOf(pennants, other));
	}

	/// <summary>Arrays of chars, bools and longs made with a spread or by ToArray of a list.</summary>
	private static int Spreads()
	{
		List<char> letters = ['x', 'y'];
		char[] chars = ['a', .. letters, 'z'];
		List<bool> marks = [true, false];
		bool[] flags = [.. marks, true];
		List<long> bigs = [5_000_000_000, -3];
		long[] longs = [.. bigs, 1];
		long[] again = [.. longs];
		again[0] = 7;
		var sum = new string(chars).Length * 100 + chars[1] + chars[3];
		sum = Mix(sum, flags.Length * 10 + (flags[1] ? 1 : 2) + (flags[2] ? 10 : 20));
		sum = Mix(sum, (int)(longs[0] / 1000) + (int)longs[1] + (int)longs[2] + (int)again[0]);
		var copied = letters.ToArray();
		letters[0] = 'q';
		sum = Mix(sum, copied[0] + copied.Length);
		var marked = marks.ToArray();
		sum = Mix(sum, marked.Length + (marked[0] ? 1 : 2));
		var held = bigs.ToArray();
		return Mix(sum, (int)(held[0] % 1000) + held.Length);
	}

	/// <summary>A cast of a list interface to List&lt;T&gt;, and lists and sets made of a dictionary's keys and values and of a set.</summary>
	private static int Collections()
	{
		var children = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
		(string Parent, string Child)[] edges = [("a", "b"), ("a", "c"), ("d", "e")];
		foreach (var (parent, child) in edges)
		{
			if (!children.TryGetValue(parent, out var members))
				children[parent] = members = new List<string>();
			((List<string>)members).Add(child);
		}

		var sum = children["a"].Count * 10 + children["d"].Count;
		var keys = new List<string>(children.Keys);
		keys.Add("z");
		sum = Mix(sum, keys.Count * 10 + keys[1][0]);
		var counts = new Dictionary<string, int>(StringComparer.Ordinal) { ["one"] = 1, ["two"] = 2, ["three"] = 3 };
		var values = new List<int>(counts.Values);
		sum = Mix(sum, Digits([.. values]));
		var seen = new HashSet<string>(counts.Keys, StringComparer.Ordinal);
		sum = Mix(sum, seen.Contains("two") ? seen.Count : -1);
		var picked = new HashSet<string>(StringComparer.Ordinal) { "q", "r" };
		var listed = new List<string>(picked);
		listed.AddRange(picked);
		listed.AddRange(counts.Keys);
		foreach (var item in listed)
			sum = Mix(sum, item[0]);
		var copy = new HashSet<int>(counts.Values);
		return Mix(sum, copy.Count);
	}

	private static void Raise(Pennant pennant) => pennant.Raised *= 3;

	private static List<int>? Held(bool given, List<int> list) => given ? list : null;

	private static List<double>? Doubled(bool given, List<double> list) => given ? list : null;

	private static int Digits(int[] values)
	{
		var sum = 0;
		foreach (var v in values)
			sum = sum * 10 + v;
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
