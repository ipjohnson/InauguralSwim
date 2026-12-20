namespace InauguralSwim.Tests.Samples;

/// <summary>A size that a spread of rods adds to a list of these, as STM spreads its looks into a list of their interface.</summary>
internal interface IMeasured
{
	int Size { get; }
}

internal sealed class Rod(int size) : IMeasured
{
	public int Size => size;
}

internal sealed class Plate : IMeasured
{
	public int Size => 100;
}

/// <summary>
/// Lists, dictionaries and sets made with a capacity that has a side effect, which runs in C#'s order, the Capacity of a
/// list set, spreads of collections whose element type is the collection's under other tuple names or a class that
/// implements it, of a span, of a sorted set and of a sorted dictionary's keys and values, and Sort of lists of TimeSpans,
/// tuples, longs and chars by .NET's default comparer and of strings by StringComparer.Ordinal.
/// </summary>
internal static class Gathering
{
	public static int ProbeGathering()
	{
		var sum = Capacities();
		sum = Mix(sum, TupleSpreads());
		sum = Mix(sum, ClassSpreads());
		sum = Mix(sum, SpanSpreads(3, 1, 4));
		sum = Mix(sum, Words("pear", "fig"));
		sum = Mix(sum, SortedSpreads());
		sum = Mix(sum, Sorts());
		return sum;
	}

	private static int Logged(List<int> log, int value)
	{
		log.Add(value);
		return value;
	}

	/// <summary>
	/// Each capacity is read once, before the elements of an initializer, and a capacity that is set below the count throws.
	/// The log gives the order each ran in.
	/// </summary>
	private static int Capacities()
	{
		var log = new List<int>();
		var first = new List<int>(Logged(log, 3)) { Logged(log, 1), Logged(log, 2) };
		var empty = new List<string>(Math.Max(0, first.Count - 5));
		var show = first.Count > 1;
		var shown = new List<int>(show ? Logged(log, 9) : 0);
		var counts = new Dictionary<string, int>(Logged(log, 4), StringComparer.Ordinal);
		var seen = new HashSet<int>(Logged(log, 5));
		counts["a"] = first.Count;
		seen.Add(empty.Count);
		shown.Add(seen.Count);
		first.Capacity = Logged(log, 8);
		var given = first.Capacity = first.Count + 1;
		try
		{
			first.Capacity = Logged(log, 1);
			log.Add(-2);
		}
		catch (ArgumentException)
		{
			log.Add(-1);
		}

		var sum = Mix(given, counts["a"]);
		sum = Mix(sum, shown[0]);
		foreach (var step in log)
			sum = Mix(sum, step);
		return Mix(sum, first.Count);
	}

	private static int Named(string suffix, params (string Name, string Value)[] attributes)
	{
		var sum = suffix.Length;
		foreach (var (name, value) in attributes)
			sum = Mix(Mix(sum, name[0]), value.Length);
		return sum;
	}

	/// <summary>Spreads of tuples whose elements C# names otherwise, into an array, a list and an argument.</summary>
	private static int TupleSpreads()
	{
		(string, string)[] common = [("units", "user"), ("width", "12")];
		var sum = Named("-head", [("refX", "9"), .. common]);
		sum = Mix(sum, Named("-end", [.. common, ("refY", "5"), .. common]));
		var pairs = new List<(int, int)> { (2, 1), (0, 3) };
		(int A, int B)[] nth = [.. pairs, (7, 7)];
		foreach (var (a, b) in nth)
			sum = Mix(sum, (a * 10) + b);
		List<(string Name, char Operator, string? Value)> tests = [.. new List<(string, char, string?)> { ("id", '=', null), ("lang", '~', "en") }];
		foreach (var (name, op, value) in tests)
			sum = Mix(Mix(Mix(sum, name.Length), op), value?.Length ?? -1);
		return sum;
	}

	/// <summary>Spreads of rods into lists of their interface: a list, an array, and a dictionary's values.</summary>
	private static int ClassSpreads()
	{
		IReadOnlyList<Rod> rods = [new Rod(3), new Rod(5)];
		Rod[] more = [new Rod(7)];
		var byName = new Dictionary<string, Rod> { ["b"] = new Rod(11), ["a"] = new Rod(13) };
		List<IMeasured> all = [new Plate(), .. rods, .. more, .. byName.Values];
		var sum = all.Count;
		foreach (var item in all)
			sum = Mix(sum, item.Size);
		return sum;
	}

	/// <summary>A spread of a span of ints, and of a span of rods, each copied as ToArray copies it.</summary>
	private static int SpanSpreads(params ReadOnlySpan<int> sizes)
	{
		List<int> copied = [0, .. sizes, .. sizes[1..]];
		var sum = 0;
		foreach (var size in copied)
			sum = Mix(sum, size);
		return Mix(sum, Rods(new Rod(2), new Rod(4)).Count);
	}

	private static List<Rod> Rods(params ReadOnlySpan<Rod> rods) => [.. rods, new Rod(6)];

	/// <summary>A spread of a span of strings into a list of strings that are not null.</summary>
	private static int Words(params ReadOnlySpan<string> words)
	{
		List<string> all = ["plum", .. words];
		var sum = 0;
		foreach (var word in all)
			sum = Mix(sum, word.Length);
		return sum;
	}

	/// <summary>A spread of a sorted set of TimeSpans, and of the keys and the values of a sorted dictionary, in the order of the keys.</summary>
	private static int SortedSpreads()
	{
		var times = new SortedSet<TimeSpan>();
		times.Add(TimeSpan.FromMilliseconds(250));
		times.Add(TimeSpan.FromSeconds(-1));
		times.Add(TimeSpan.FromMilliseconds(250));
		times.Add(TimeSpan.Zero);
		List<TimeSpan> ordered = [.. times, TimeSpan.FromTicks(1)];
		var sum = 0;
		foreach (var time in ordered)
			sum = Mix(sum, (int)(time.Ticks % 1000003));

		var lanes = new SortedDictionary<int, Rod>();
		lanes[4] = new Rod(40);
		lanes[-1] = new Rod(10);
		lanes[2] = new Rod(20);
		List<IMeasured> values = [.. lanes.Values];
		int[] keys = [.. lanes.Keys];
		foreach (var value in values)
			sum = Mix(sum, value.Size);
		foreach (var key in keys)
			sum = Mix(sum, key);
		return sum;
	}

	/// <summary>Sort of lists by .NET's default comparer, with elements that compare equal, and of strings by their UTF-16 units.</summary>
	private static int Sorts()
	{
		var times = new List<TimeSpan> { TimeSpan.FromSeconds(2), TimeSpan.FromMilliseconds(-5), TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromTicks(3) };
		times.Sort();
		var sum = 0;
		foreach (var time in times)
			sum = Mix(sum, (int)(time.Ticks % 1000003));

		var spans = new List<(int Start, int End)> { (5, 9), (1, 4), (5, 2), (1, 4), (-3, 0), (5, 2) };
		spans.Sort();
		foreach (var (start, end) in spans)
			sum = Mix(Mix(sum, start), end);

		var stamps = new List<long> { 40_000_000_000L, -2, 7, -2 };
		stamps.Sort();
		foreach (var stamp in stamps)
			sum = Mix(sum, (int)(stamp % 1000003));

		var letters = new List<char> { 'b', 'A', 'a', 'Z', '0' };
		letters.Sort();
		foreach (var letter in letters)
			sum = Mix(sum, letter);

		var names = new List<string> { "beta", "Alpha", "alpha", "", "été", "zeta", "Beta", "a-b", "ab" };
		names.Sort(StringComparer.Ordinal);
		for (var i = 0; i < names.Count; i++)
			sum = Mix(Mix(sum, i), names[i].Length > 0 ? names[i][0] : -1);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
