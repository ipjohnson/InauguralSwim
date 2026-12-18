using System.Collections.ObjectModel;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// An OrderedDictionary read by index with IndexOf and GetAt, its entries removed with their values and walked as
/// KeyValuePairs, KeyValuePairs made, held in a list, deconstructed and returned, copies of a dictionary read as an
/// IReadOnlyDictionary, spreads of a dictionary's keys, values and pairs, Array.BinarySearch, List.FindLast, and lists
/// read through ReadOnlyCollection.
/// </summary>
internal sealed class OrderedPairs
{
	private readonly OrderedDictionary<string, int> _entries;

	private OrderedPairs(OrderedDictionary<string, int> entries) => _entries = entries;

	public IReadOnlyDictionary<string, int> Entries => _entries;

	public int Count => _entries.Count;

	public static int ProbeOrderedPairs()
	{
		var sum = Indexed();
		sum = Mix(sum, Removed());
		sum = Mix(sum, Walked());
		sum = Mix(sum, Copied());
		sum = Mix(sum, Same(Make("b", "a", "c"), Make("b", "a", "c")) ? 1 : 2);
		sum = Mix(sum, Same(Make("b", "a", "c"), Make("a", "b", "c")) ? 4 : 8);
		sum = Mix(sum, Searched());
		sum = Mix(sum, Last());
		return Mix(sum, Wrapped());
	}

	public int IndexOfKey(string key) => _entries.IndexOf(key);

	public KeyValuePair<string, int> EntryAt(int index) => _entries.GetAt(index);

	private static OrderedPairs Make(params string[] keys)
	{
		var entries = new OrderedDictionary<string, int>(StringComparer.Ordinal);
		for (var i = 0; i < keys.Length; i++)
			entries[keys[i]] = (i + 1) * 10;
		return new OrderedPairs(entries);
	}

	/// <summary>IndexOf and GetAt follow the order of insertion, and GetAt throws outside the dictionary.</summary>
	private static int Indexed()
	{
		var pairs = Make("delta", "alpha", "charlie", "bravo");
		var sum = pairs.IndexOfKey("charlie") * 10 + pairs.IndexOfKey("delta");
		sum = Mix(sum, pairs.IndexOfKey("echo"));
		for (var i = 0; i < pairs.Count; i++)
		{
			var (key, value) = pairs.EntryAt(i);
			sum = Mix(sum, key.Length * 100 + value);
		}

		sum = Mix(sum, pairs.EntryAt(2).Value + pairs.EntryAt(3).Key.Length);
		try
		{
			sum = Mix(sum, pairs.EntryAt(4).Value);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 77);
		}

		return sum;
	}

	/// <summary>Remove with its value removes a key that is there, and writes the default of one that is not.</summary>
	private static int Removed()
	{
		var entries = new OrderedDictionary<string, int>(StringComparer.Ordinal) { ["a"] = 1, ["b"] = 2, ["c"] = 3 };
		var sum = entries.Remove("b", out var removed) ? removed : -1;
		sum = Mix(sum, entries.Remove("b", out removed) ? 100 : removed - 5);
		sum = Mix(sum, entries.IndexOf("c"));
		entries["a"] = 9;
		entries["d"] = 4;
		sum = Mix(sum, entries.IndexOf("a") * 10 + entries.IndexOf("d"));
		var counts = new Dictionary<int, string> { [1] = "one", [2] = "two" };
		sum = Mix(sum, counts.Remove(2, out var name) ? name.Length : 0);
		sum = Mix(sum, counts.Remove(2, out var none) ? 1 : none is null ? 2 : 3);
		return Mix(sum, counts.Count);
	}

	/// <summary>The pairs of a dictionary walked in a foreach, spread into a list, made and deconstructed.</summary>
	private static int Walked()
	{
		var entries = Make("x", "yy", "zzz")._entries;
		var sum = 0;
		foreach (var (key, value) in entries)
			sum = Mix(sum, key.Length + value);
		var held = new List<KeyValuePair<string, int>>();
		foreach (var pair in entries)
		{
			held.Add(pair);
			sum = Mix(sum, pair.Value);
		}

		sum = Mix(sum, held[2].Key.Length * 10 + held.Count);
		List<KeyValuePair<string, int>> pairs = [.. entries];
		pairs.Add(KeyValuePair.Create("wwww", 40));
		pairs.Add(new KeyValuePair<string, int>("vvvvv", 50));
		pairs.Insert(0, new("u", 0));
		foreach (var (key, value) in pairs)
			sum = Mix(sum, key.Length * 1000 + value);
		foreach (var pair in pairs)
			sum = Mix(sum, pair.Value - pair.Key.Length);
		var first = pairs[0];
		sum = Mix(sum, first.Key == "u" ? 3 : 4);
		List<string> keys = [.. entries.Keys, "end"];
		int[] values = [.. entries.Values];
		sum = Mix(sum, keys.Count * 100 + keys[3].Length);
		return Mix(sum, values[0] + values[2]);
	}

	/// <summary>A dictionary read as an IReadOnlyDictionary is copied, in its order, into an OrderedDictionary and a Dictionary.</summary>
	private static int Copied()
	{
		var pairs = Make("p", "q", "r");
		var ordered = new OrderedDictionary<string, int>(pairs.Entries, StringComparer.Ordinal);
		var plain = new Dictionary<string, int>(pairs.Entries);
		ordered["p"] = 5;
		var sum = pairs.Entries["p"] + ordered["p"] + plain["r"];
		foreach (var (key, value) in ordered)
			sum = Mix(sum, key[0] + value);
		return Mix(sum, ordered.IndexOf("r"));
	}

	/// <summary>Two dictionaries hold the same keys and values in the same order, as STM's MermaidValue compares them.</summary>
	private static bool Same(OrderedPairs one, OrderedPairs other)
	{
		if (one.Count != other.Count)
			return false;
		for (var i = 0; i < one.Count; i++)
		{
			var (key, value) = one._entries.GetAt(i);
			var (otherKey, otherValue) = other._entries.GetAt(i);
			if (key != otherKey || value != otherValue)
				return false;
		}

		return true;
	}

	/// <summary>Array.BinarySearch finds a value, or gives the complement of where it would go, whole or in a run.</summary>
	private static int Searched()
	{
		int[] ints = [-7, -2, 0, 0, 0, 5, 9];
		ushort[] seconds = [3, 8, 40000, 2, 9, 60000];
		string[] names = ["base", "dark", "default", "forest", "neo"];
		var sum = Array.BinarySearch(ints, 0) * 10 + Array.BinarySearch(ints, 9);
		sum = Mix(sum, Array.BinarySearch(ints, 1));
		sum = Mix(sum, Array.BinarySearch(ints, -9));
		short[] shorts = [-300, -2, 7, 7, 900];
		sum = Mix(sum, Array.BinarySearch(shorts, (short)900) * 10 + Array.BinarySearch(shorts, (short)8));
		sum = Mix(sum, Array.BinarySearch(seconds, 3, 3, (ushort)9) * 10 + Array.BinarySearch(seconds, 0, 3, (ushort)40001));
		sum = Mix(sum, Array.BinarySearch(names, "default", StringComparer.Ordinal) * 10 + Array.BinarySearch(names, "dash", StringComparer.Ordinal));
		try
		{
			sum = Mix(sum, Array.BinarySearch(ints, 4, 4, 0));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 55);
		}

		return sum;
	}

	/// <summary>FindLast gives the last match, or null where nothing matches.</summary>
	private static int Last()
	{
		List<Leg> legs = [new("a", 3), new("b", 5), new("c", 3), new("d", 1)];
		var last = legs.FindLast(leg => leg.Length == 3);
		var none = legs.FindLast(leg => leg.Length > 5);
		return (last?.Name == "c" ? 1 : 2) + (none is null ? 10 : 20);
	}

	/// <summary>A ReadOnlyCollection is the list it wraps, which sees what the list gains after.</summary>
	private static int Wrapped()
	{
		List<string> names = ["a", "bb"];
		var wrapped = names.AsReadOnly();
		IReadOnlyList<string> made = new ReadOnlyCollection<string>(names);
		names.Add("ccc");
		var sum = wrapped.Count * 10 + made.Count;
		sum = Mix(sum, wrapped.IndexOf("bb") + (wrapped.Contains("ccc") ? 10 : 20));
		return Mix(sum, made[2].Length + wrapped[1].Length);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private sealed class Leg(string name, int length)
	{
		public string Name { get; } = name;

		public int Length { get; } = length;
	}
}
