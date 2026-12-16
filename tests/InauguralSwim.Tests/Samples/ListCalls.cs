namespace InauguralSwim.Tests.Samples;

/// <summary>A leg of a route, a positional record that a foreach deconstructs.</summary>
internal sealed record Leg(string Name, int Length);

/// <summary>A readonly positional struct that a foreach deconstructs.</summary>
internal readonly record struct Mark(int Row, int Column);

/// <summary>A node that a list searches by its reference.</summary>
internal sealed class Stop(int weight)
{
	public int Weight => weight;
}

/// <summary>A walker over a run of ints, as a struct whose GetEnumerator gives a copy of itself.</summary>
internal struct RunWalker
{
	private readonly int[] _items;
	private readonly int _end;
	private int _at;

	public RunWalker(int[] items, int start, int end)
	{
		_items = items;
		_at = start - 1;
		_end = end;
	}

	public readonly int Current => _items[_at];

	public readonly RunWalker GetEnumerator() => this;

	public bool MoveNext()
	{
		_at++;
		return _at < _end;
	}
}

/// <summary>A class whose GetEnumerator gives an enumerator of another class, whose Current is an auto-property.</summary>
internal sealed class Countdown(int from)
{
	public CountdownWalker GetEnumerator() => new(from);
}

internal sealed class CountdownWalker(int next)
{
	private int _next = next;

	public int Current { get; private set; }

	public bool MoveNext()
	{
		if (_next <= 0)
			return false;
		Current = _next;
		_next--;
		return true;
	}
}

/// <summary>
/// The members of List&lt;T&gt; that search, filter, convert and cut a list, Count in a property pattern, and foreach over
/// enumerators of the sources, strings, and the deconstructed records of lists and arrays.
/// </summary>
internal static class ListCalls
{
	public static int Searches()
	{
		List<int> values = [5, -3, 8, 1, 8, 0];
		var sum = values.Exists(v => v > 7) ? 1 : 2;
		sum = Mix(sum, values.Exists(v => v > 70) ? 1 : 2);
		Predicate<int> negative = IsNegative;
		sum = Mix(sum, values.Exists(negative) ? 1 : 2);
		sum = Mix(sum, values.TrueForAll(v => v > -5) ? 1 : 2);
		sum = Mix(sum, values.TrueForAll(v => v > 0) ? 1 : 2);
		sum = Mix(sum, new List<int>().TrueForAll(v => v > 0) ? 1 : 2);
		sum = Mix(sum, values.FindIndex(v => v == 8));
		sum = Mix(sum, values.FindIndex(v => v == 9));

		var asked = 0;
		sum = Mix(sum, values.FindIndex(v =>
		{
			asked++;
			return v < 0;
		}));
		sum = Mix(sum, asked);

		var stops = new List<Stop?>();
		stops.Add(new Stop(3));
		stops.Add(null);
		stops.Add(new Stop(9));
		var heavy = stops.Find(s => s is { Weight: > 5 });
		sum = Mix(sum, heavy?.Weight ?? -1);
		sum = Mix(sum, stops.Find(s => s is { Weight: > 50 }) is null ? 1 : 2);
		sum = Mix(sum, stops.Find(s => s is null) is null ? 1 : 2);

		List<string> names = ["ant", "bee", "cat"];
		var bee = names.Find(name => name[0] == 'b');
		return Mix(sum, bee?.Length ?? -1);
	}

	public static int Filters()
	{
		List<int> values = [5, -3, 8, 1, 8, 0];
		var big = values.FindAll(v => v > 1);
		var sum = Total(big) * 10 + big.Count;
		var doubled = values.ConvertAll(v => v * 2.5);
		var half = 0.0;
		foreach (var d in doubled)
			half += d;
		sum = Mix(sum, (int)half);
		Converter<int, string> named = v => v < 0 ? "minus" : "n" + v;
		var texts = values.ConvertAll(named);
		sum = Mix(sum, texts[1].Length + named(12).Length);
		var stops = values.ConvertAll(v => new Stop(v));
		sum = Mix(sum, stops[2].Weight);

		sum = Mix(sum, values.Remove(8) ? 1 : 2);
		sum = Mix(sum, values.Remove(42) ? 1 : 2);
		sum = Mix(sum, Total(values) + values.Count);
		var first = stops[0];
		sum = Mix(sum, stops.Remove(first) ? 1 : 2);
		sum = Mix(sum, stops.Remove(new Stop(5)) ? 1 : 2);
		sum = Mix(sum, stops.Count);

		var removed = values.RemoveAll(v => v % 2 == 0);
		sum = Mix(sum, removed * 100 + Total(values));
		return Mix(sum, values.RemoveAll(v => v > 100));
	}

	public static int Ranges()
	{
		List<int> values = [1, 2, 3, 4, 5, 6];
		var middle = values.GetRange(1, 3);
		middle[0] = 20;
		var sum = Total(middle) * 100 + values[1];
		sum = Mix(sum, values.GetRange(6, 0).Count);
		values.InsertRange(2, middle);
		sum = Mix(sum, Digits(values));
		values.InsertRange(0, values);
		sum = Mix(sum, Digits(values) % 1000003 + values.Count);
		values.Reverse(1, 4);
		sum = Mix(sum, Digits(values) % 1000003);
		values.RemoveRange(3, 5);
		sum = Mix(sum, Digits(values) % 1000003 + values.Count);
		values.RemoveRange(0, 0);
		values.Reverse(0, values.Count);
		List<int> unsorted = [7, -2, 9, 0, -2, 31, 4];
		unsorted.Sort();
		return Mix(Mix(sum, Digits(values) % 1000003), Digits(unsorted) % 1000003);
	}

	public static int Patterns()
	{
		List<int> some = [1, 2, 3];
		var none = Longer(some, 5);
		var counts = new Dictionary<string, int>(StringComparer.Ordinal);
		counts["a"] = 1;
		var seen = new HashSet<int>();
		var sum = some is { Count: >= 2 } ? 1 : 2;
		sum = Mix(sum, none is { Count: > 0 } ? 1 : 2);
		sum = Mix(sum, some is not { Count: 3 } ? 1 : 2);
		if (some is { Count: > 2 } held)
			sum = Mix(sum, held[2]);
		sum = Mix(sum, counts is { Count: 1 } ? 1 : 2);
		return Mix(sum, seen is { Count: 0 } ? 1 : 2);
	}

	public static int Walks()
	{
		var sum = 0;
		int[] items = [4, 5, 6, 7, 8];
		foreach (var item in new RunWalker(items, 1, 4))
		{
			if (item == 6)
				continue;
			sum = Mix(sum, item);
		}

		var walker = new RunWalker(items, 0, 5);
		foreach (var item in walker)
		{
			if (item > 6)
				break;
			sum = Mix(sum, item);
		}

		foreach (var item in walker)
			sum = Mix(sum, item * 3);
		foreach (var left in new Countdown(3))
		{
			foreach (var c in "ab")
				sum = Mix(sum, left * 1000 + c);
		}

		string text = "";
		foreach (var c in text)
			sum = Mix(sum, c);

		var legs = new List<Leg>();
		legs.Add(new Leg("north", 4));
		legs.Add(new Leg("east", 9));
		foreach (var (name, length) in legs)
			sum = Mix(sum, name.Length * 100 + length);
		foreach (var (_, length) in legs)
			sum = Mix(sum, length);

		Mark[] marks = [new Mark(1, 2), new Mark(3, 4)];
		foreach (var (row, column) in marks)
			sum = Mix(sum, row * 10 + column);
		return sum;
	}

	private static bool IsNegative(int value) => value < 0;

	private static List<int>? Longer(List<int> values, int count) => values.Count > count ? values : null;

	private static int Total(List<int> values)
	{
		var total = 0;
		foreach (var value in values)
			total += value;
		return total;
	}

	private static int Digits(List<int> values)
	{
		var digits = 0;
		foreach (var value in values)
			digits = unchecked(digits * 10 + value);
		return digits;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
