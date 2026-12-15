namespace InauguralSwim.Tests.Samples;

/// <summary>A node that keys a dictionary by its reference.</summary>
internal sealed class Knot
{
	public int Weight;
}

/// <summary>
/// GetValueOrDefault and TryAdd of dictionaries, dictionaries and sets made with a capacity, a copy and a comparer,
/// ??=, an index from the end, and patterns of values with a side effect.
/// </summary>
internal sealed class Lookups
{
	private List<int>? _cache;
	private int _calls;

	public static int Defaults()
	{
		var counts = new Dictionary<string, int>(4, StringComparer.Ordinal);
		counts["a"] = 3;
		counts["zero"] = 0;
		var sum = counts.GetValueOrDefault("a");
		sum = Mix(sum, counts.GetValueOrDefault("b"));
		sum = Mix(sum, counts.GetValueOrDefault("b", -5));
		sum = Mix(sum, counts.GetValueOrDefault("zero", 9));
		sum = Mix(sum, (counts.TryAdd("a", 7) ? 1 : 2));
		sum = Mix(sum, (counts.TryAdd("c", 7) ? 1 : 2));
		sum = Mix(sum, counts["c"]);

		var lists = new Dictionary<string, List<int>>(StringComparer.Ordinal);
		lists["x"] = [1, 2];
		sum = Mix(sum, (lists.GetValueOrDefault("x") ?? []).Count);
		sum = Mix(sum, (lists.GetValueOrDefault("y") ?? []).Count);
		sum = Mix(sum, (lists.GetValueOrDefault("y") is null ? 1 : 0));

		var names = new Dictionary<string, string?>(StringComparer.Ordinal);
		names["none"] = null;
		sum = Mix(sum, (names.GetValueOrDefault("none", "given") ?? "null").Length);
		sum = Mix(sum, (names.GetValueOrDefault("missing", "given") ?? "null").Length);

		var cells = new Dictionary<(int, int), int>();
		cells[(1, 2)] = 12;
		sum = Mix(sum, cells.GetValueOrDefault((1, 2)));
		return Mix(sum, cells.GetValueOrDefault((2, 1), -1));
	}

	public static int Copies()
	{
		var first = new Dictionary<string, int>(StringComparer.Ordinal);
		first["b"] = 2;
		first["a"] = 1;
		var copy = new Dictionary<string, int>(first, StringComparer.Ordinal);
		copy["c"] = 3;
		var plain = new Dictionary<string, int>(copy);
		plain.Remove("b");
		var sum = first.Count * 100 + copy.Count * 10 + plain.Count;
		foreach (var key in plain.Keys)
			sum = Mix(sum, key[0]);

		var keys = new Dictionary<(int, int), int>();
		keys[(1, 1)] = 5;
		var keyCopy = new Dictionary<(int, int), int>(keys);
		sum = Mix(sum, keyCopy.GetValueOrDefault((1, 1)));

		List<string> words = ["x", "y", "x"];
		var set = new HashSet<string>(words, StringComparer.Ordinal);
		var sized = new HashSet<int>(8);
		sized.Add(4);
		sum = Mix(sum, set.Count * 10 + sized.Count);

		var a = new Knot { Weight = 1 };
		var b = new Knot { Weight = 1 };
		var weights = new Dictionary<Knot, int>(ReferenceEqualityComparer.Instance);
		weights[a] = 10;
		weights[b] = 20;
		var seen = new HashSet<Knot>(ReferenceEqualityComparer.Instance);
		seen.Add(a);
		sum = Mix(sum, weights[a] + weights.Count);
		return Mix(sum, (seen.Contains(b) ? 1 : 2));
	}

	public static int Coalesced()
	{
		var lookups = new Lookups();
		var sum = lookups.Cache().Count;
		lookups.Cache().Add(4);
		sum = Mix(sum, lookups.Cache().Count);

		string? name = null;
		name ??= "first";
		name ??= "second";
		sum = Mix(sum, name.Length);

		List<int>? row = null;
		(row ??= []).Add(5);
		(row ??= []).Add(6);
		List<int>? other = null;
		var made = other ??= [7];
		string?[] slots = [null, "b"];
		var first = slots[0] ??= "a";
		slots[1] ??= "c";
		sum = Mix(sum, row.Count * 10 + made.Count);
		return Mix(sum, first[0] * 1000 + slots[0]![0] + slots[1]![0]);
	}

	private List<int> Cache() => _cache ??= [1, 2];

	public static int FromTheEnd()
	{
		int[] values = [3, 5, 8, 13];
		List<int> list = [1, 2, 3];
		var text = "abc";
		var sum = values[^1];
		sum = Mix(sum, values[^4]);
		sum = Mix(sum, list[^2]);
		list[^1] = 9;
		sum = Mix(sum, list[2]);
		sum = Mix(sum, text[^1]);
		ReadOnlySpan<int> span = values;
		sum = Mix(sum, span[^2]);
		var middle = span[1..^1];
		sum = Mix(sum, middle.Length * 100 + middle[0]);
		var tail = span[^3..];
		return Mix(sum, tail.Length * 100 + tail[^1]);
	}

	public static int Tested()
	{
		var lookups = new Lookups();
		var sum = 0;
		if (lookups.Count(5) is > 3 and < 10)
			sum += 1;
		if (lookups.Count(-2) is var negative and < 0)
			sum += negative * 10;
		if (lookups.Pick(true) is { } picked && picked.Length > 0)
			sum += picked.Length * 100;
		if (lookups.Pick(false) is not { } missing)
			sum += 1000;
		else
			sum += missing.Length;
		var n = 0;
		while (lookups.Count(n) is < 3 and var got)
			n = got + 1;
		sum = Mix(sum, n);
		return Mix(sum, lookups._calls);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private int Count(int value)
	{
		_calls++;
		return value;
	}

	private string? Pick(bool given)
	{
		_calls++;
		return given ? "pick" : null;
	}
}
