using System.Collections.Frozen;

namespace InauguralSwim.Tests.Samples;

/// <summary>A lane of a diagram, held as a dictionary's value.</summary>
internal sealed class SwimLane(int index, string label)
{
	public int Index { get; } = index;

	public string Label { get; } = label;
}

/// <summary>A tag that compares by its name, which a method of a type parameter finds in a set.</summary>
internal sealed class NamedTag(string name)
{
	public string Name { get; } = name;

	public override bool Equals(object? obj) => obj is NamedTag other && other.Name == Name;

	public override int GetHashCode() => Name.Length * 31 + Name[0];
}

/// <summary>
/// The Keys and the Values of dictionaries copied into lists and sets, of a frozen dictionary read as a list, Keys.Count and
/// Keys.CopyTo, ContainsValue, SetEquals, TryAdd and loops over the Keys and the Values of a sorted dictionary, and keys of
/// long, uint and bool, of a tuple that holds an array and of a type parameter, as STM's app reads and searches them.
/// </summary>
internal sealed class DictionaryViews
{
	private static readonly FrozenDictionary<string, int> Sizes = MakeSizes();

	private readonly Dictionary<string, SwimLane> _bySource = new(StringComparer.Ordinal);
	private readonly OrderedDictionary<string, string> _classes = new(StringComparer.Ordinal);

	public IEnumerable<string> SourceIds => new List<string>(_bySource.Keys);

	public IEnumerable<string> Classes => new List<string>(_classes.Values);

	public static IReadOnlyCollection<string> SizeNames => Sizes.Keys;

	public static int ProbeDictionaryViews()
	{
		var sum = Views();
		sum = Mix(sum, Collections());
		sum = Mix(sum, Copied());
		sum = Mix(sum, Searched());
		sum = Mix(sum, Sorted());
		sum = Mix(sum, NumberKeys());
		return Mix(sum, GenericKeys());
	}

	/// <summary>Keys and Values copied by the constructor of a list or a set, the Keys of a frozen dictionary returned as an IReadOnlyCollection, and Keys counted.</summary>
	private static int Views()
	{
		var views = new DictionaryViews();
		views._bySource["delta"] = new SwimLane(4, "Delta");
		views._bySource["alpha"] = new SwimLane(1, "Alpha");
		views._bySource["charlie"] = new SwimLane(3, "Charlie");
		views._classes["b"] = "bold";
		views._classes["i"] = "italic";
		views._classes["u"] = "bold";
		var names = new List<string>(views._bySource.Keys);
		names.Sort(StringComparer.Ordinal);
		var sum = Text(0, string.Join(",", names));
		var lanes = new List<SwimLane>(views._bySource.Values);
		lanes.Sort((a, b) => a.Index.CompareTo(b.Index));
		foreach (var lane in lanes)
			sum = Text(sum, lane.Label);
		var distinct = new HashSet<string>(views._classes.Values, StringComparer.Ordinal);
		sum = Mix(sum, distinct.Count * 10 + views._classes.Keys.Count);
		foreach (var id in views.SourceIds)
			sum = Text(sum, id);
		foreach (var name in views.Classes)
			sum = Text(sum, name);
		foreach (var size in SizeNames)
			sum = Mix(sum, Sizes[size]);
		sum = Mix(sum, SizeNames.Count);
		foreach (var key in new List<string>(views._classes.Keys))
			views._classes[key] = key + "!";
		return Text(sum, string.Join(",", views.Classes));
	}

	/// <summary>A set, a dictionary's pairs and the Values of dictionaries copied into lists.</summary>
	private static int Collections()
	{
		var wanted = new HashSet<string>(StringComparer.Ordinal) { "gamma", "alpha", "beta" };
		var unnamed = new List<string>(wanted);
		unnamed.Sort(StringComparer.Ordinal);
		var sum = Text(0, string.Join(",", unnamed));
		sum = Mix(sum, Total(new List<string>(wanted)));
		var icons = new Dictionary<string, int>(StringComparer.Ordinal) { ["cloud"] = 5, ["disk"] = 7 };
		sum = Mix(sum, Weigh(new List<KeyValuePair<string, int>>(icons)));
		sum = Mix(sum, Sum(new List<int>(icons.Values)));
		foreach (var group in Groups())
			sum = Text(sum, string.Join("+", group));
		var options = new OrderedDictionary<string, string?>(StringComparer.Ordinal) { ["a"] = "1", ["b"] = null };
		return Mix(sum, Present(new List<KeyValuePair<string, string?>>(options)));
	}

	/// <summary>Keys.CopyTo of long keys into an array, at an index, and into an array without room, which throws.</summary>
	private static int Copied()
	{
		var heights = new Dictionary<long, double>();
		heights[30L] = 1.5;
		heights[10L] = 2.5;
		heights[20L] = 0.5;
		var rows = new long[heights.Count + 1];
		heights.Keys.CopyTo(rows, 1);
		var sum = 0;
		foreach (var row in rows)
			sum = Mix(sum, (int)row);
		var values = new double[3];
		heights.Values.CopyTo(values, 0);
		sum = Mix(sum, (int)(values[0] * 10 + values[1] * 100 + values[2] * 1000));
		try
		{
			heights.Keys.CopyTo(new long[2], 0);
			sum = Mix(sum, 1);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 2);
		}

		return sum;
	}

	/// <summary>ContainsValue of strings and of objects, and SetEquals of sets of strings and of tags with a list.</summary>
	private static int Searched()
	{
		var made = new Dictionary<int, string> { [1] = "n#2", [2] = "n#3" };
		var sum = (made.ContainsValue("n#2") ? 1 : 0) + (made.ContainsValue("n#4") ? 2 : 0);
		var first = new SwimLane(1, "one");
		var byName = new OrderedDictionary<string, SwimLane>(StringComparer.Ordinal) { ["one"] = first };
		sum = Mix(sum, (byName.ContainsValue(first) ? 4 : 0) + (byName.ContainsValue(new SwimLane(1, "one")) ? 8 : 0));
		var lit = new HashSet<string>(StringComparer.Ordinal) { "a", "b" };
		sum = Mix(sum, (lit.SetEquals(["b", "a", "b"]) ? 1 : 0) + (lit.SetEquals(["a"]) ? 2 : 0) + (lit.SetEquals(["a", "b", "c"]) ? 4 : 0));
		var tags = new HashSet<NamedTag> { new("x"), new("y") };
		List<NamedTag> same = [new("y"), new("x"), new("y")];
		return Mix(sum, (tags.SetEquals(same) ? 1 : 0) + (new HashSet<NamedTag>(same).SetEquals(tags) ? 2 : 0) + (lit.SetEquals(made.Values) ? 4 : 0));
	}

	/// <summary>TryAdd of a sorted dictionary, and loops over its Keys and its Values in the order of the keys.</summary>
	private static int Sorted()
	{
		var lanes = new SortedDictionary<int, string>();
		var sum = 0;
		foreach (var index in new[] { 30, 10, 20, 10 })
			sum = Mix(sum, lanes.TryAdd(index, "lane" + index) ? 1 : 0);
		foreach (var index in lanes.Keys)
			sum = Mix(sum, index);
		foreach (var label in lanes.Values)
			sum = Text(sum, label);
		return sum;
	}

	/// <summary>Dictionaries and sets of long, uint and bool keys, read with keys of int expressions too.</summary>
	private static int NumberKeys()
	{
		var positions = new Dictionary<long, string>();
		long position = 0;
		foreach (var name in new[] { "a", "b", "c" })
		{
			positions[position] = name;
			position += 1L << 33;
		}

		var three = 3;
		var sum = Text(0, positions[1L << 33]) + (positions.ContainsKey(0) ? 1 : 0) + (positions.ContainsKey(three) ? 2 : 0);
		var flags = new Dictionary<uint, int> { [4000000000u] = 1, [7u] = 2 };
		sum = Mix(sum, flags[4000000000u] * 10 + (flags.TryGetValue(7u, out var seven) ? seven : -1));
		var seen = new HashSet<bool> { true, true };
		sum = Mix(sum, seen.Count * 10 + (seen.Contains(false) ? 1 : 0));
		foreach (var key in positions.Keys)
			sum = Mix(sum, (int)(key >> 33));
		return sum;
	}

	/// <summary>A set and a dictionary of keys of a type parameter passed in, and a tuple key that holds an array.</summary>
	private static int GenericKeys()
	{
		var tags = new HashSet<NamedTag> { new("a"), new("b") };
		var sum = Found(tags, [new NamedTag("a"), new NamedTag("c"), new NamedTag("b")]);
		var cache = new Dictionary<string, int>(StringComparer.Ordinal) { ["a"] = 1, ["b"] = 2, ["c"] = 3 };
		sum = Mix(sum, Bound(cache, "b") * 10 + cache.Count);
		var dashes = new[] { 2.0, 1.0 };
		var folded = new Dictionary<(double[] Dashes, double Offset), string> { [(dashes, 0.5)] = "first" };
		sum = Mix(sum, folded.ContainsKey((dashes, 0.5)) ? 1 : 0);
		sum = Mix(sum, folded.ContainsKey((new[] { 2.0, 1.0 }, 0.5)) ? 1 : 0);
		folded[(dashes, -0.0)] = "zero";
		return Text(sum, folded[(dashes, 0.0)]);
	}

	private static FrozenDictionary<string, int> MakeSizes()
	{
		var sizes = new Dictionary<string, int>(StringComparer.Ordinal) { ["small"] = 1, ["large"] = 3, ["medium"] = 2 };
		return sizes.ToFrozenDictionary(StringComparer.Ordinal);
	}

	private static int Found<T>(HashSet<T> seen, List<T> values)
	{
		var found = 0;
		foreach (var value in values)
			found = found * 2 + (seen.Contains(value) ? 1 : 0);
		return found;
	}

	private static int Bound<TKey, TValue>(Dictionary<TKey, TValue> cache, TKey key)
		where TKey : notnull
	{
		var found = cache.ContainsKey(key) ? 1 : 0;
		if (cache.Count > 2)
			cache.Clear();
		return found;
	}

	private static int Total(IEnumerable<string> names)
	{
		var total = 0;
		foreach (var name in names)
			total += name.Length;
		return total;
	}

	private static int Weigh(IEnumerable<KeyValuePair<string, int>> icons)
	{
		var total = 0;
		foreach (var (name, weight) in icons)
			total = total * 7 + name.Length * weight;
		return total;
	}

	private static int Sum(IEnumerable<int> values)
	{
		var total = 0;
		foreach (var value in values)
			total = total * 3 + value;
		return total;
	}

	private static IEnumerable<List<string>> Groups()
	{
		var flattened = new OrderedDictionary<string, List<string>>(StringComparer.Ordinal);
		flattened["left"] = ["a", "b"];
		flattened["right"] = ["c"];
		flattened["left"].Add("d");
		return new List<List<string>>(flattened.Values);
	}

	private static int Present(IReadOnlyList<KeyValuePair<string, string?>> options)
	{
		var count = 0;
		for (var i = 0; i < options.Count; i++)
			count = count * 10 + (options[i].Value is null ? 1 : 2);
		return count;
	}

	private static int Text(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
