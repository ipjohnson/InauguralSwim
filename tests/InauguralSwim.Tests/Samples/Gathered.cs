namespace InauguralSwim.Tests.Samples;

/// <summary>A pin that collection initializers and object initializers make.</summary>
internal sealed class Pin
{
	public string Id { get; set; } = "";

	public int Weight { get; set; }
}

/// <summary>A stop that with expressions copy.</summary>
internal sealed record Waypoint(int X, int Y);

/// <summary>
/// Collection expressions with spreads, collection initializers of lists, sets and dictionaries, object initializers
/// assigned to elements and in a conditional's branches, and spans made from collection expressions, constant strings,
/// static tables and slices whose end has a side effect.
/// </summary>
internal sealed class Gathered
{
	private const string Label = "label";

	private readonly List<int> _log = [];
	private int _calls;

	private static ReadOnlySpan<double> Scales => [0.5, 1.5, -2.25, 4.0];

	private static ReadOnlySpan<int> Steps => [3, 1, 4, 1, 5];

	public static int Spreads()
	{
		var gathered = new Gathered();
		List<int> head = [1, 2];
		int[] tail = [7, 8, 9];
		HashSet<int> seen = [5, 3, 5];
		List<int> all = [0, .. head, 4, .. tail, .. seen];
		var sum = Total(all);
		int[] copied = [.. all, 10];
		sum = Mix(sum, copied.Length * 100 + copied[^1]);
		double[] halves = [.. Halves(3), 0.25];
		sum = Mix(sum, halves.Length * 10 + (int)(halves[1] * 4) + (int)(halves[^1] * 8));
		string[] names = [.. Names(), "z"];
		HashSet<string> letters = ["b", .. Names(), "b"];
		sum = Mix(sum, letters.Count);
		foreach (var letter in letters)
			sum = Mix(sum, letter[0]);
		Pin[] pinned = [.. Pins(), new Pin()];
		sum = Mix(sum, pinned.Length * 10 + pinned[0]!.Weight);
		List<Pin?> again = [.. pinned, null];
		sum = Mix(sum, again.Count * 10 + names.Length + (again[^1] is null ? 1 : 0));
		List<List<int>> rows = [head, all];
		IReadOnlyList<IReadOnlyList<int>> grid = [.. rows];
		sum = Mix(sum, grid[1].Count);
		var maybe = gathered.Maybe(true);
		if (maybe is not null)
			sum = Mix(sum, Total([.. maybe, 6]));
		int[]? copy = head.Count > 1 ? [.. head] : null;
		sum = Mix(sum, copy is null ? -1 : copy.Length);
		List<int> order = [gathered.Note(1), .. gathered.Notes(2), gathered.Note(3)];
		sum = Mix(sum, Total(order));
		foreach (var noted in gathered._log)
			sum = Mix(sum, noted);
		return Mix(sum, Total(Joined(head, 11)));
	}

	public static int Initializers()
	{
		var gathered = new Gathered();
		var numbers = new List<int> { 4, 5, gathered.Next() };
		var made = new Pin { Id = "a" };
		var pins = new List<Pin>(2) { made, new() { Id = "b", Weight = gathered.Next() } };
		var seen = new HashSet<string>(StringComparer.Ordinal) { "x", "y", "x" };
		var counts = new Dictionary<string, int>(StringComparer.Ordinal) { ["a"] = 1, ["b"] = gathered.Next(), ["a"] = 3 };
		var sum = Total(numbers);
		sum = Mix(sum, pins.Count * 10 + pins[1].Weight);
		foreach (var pin in pins)
			sum = Mix(sum, pin.Id[0]);
		sum = Mix(sum, seen.Count);
		foreach (var item in seen)
			sum = Mix(sum, item[0]);
		sum = Mix(sum, counts.Count * 100 + counts["a"] * 10 + counts["b"]);
		var first = pins[0];
		var weights = new Dictionary<Pin, int>(ReferenceEqualityComparer.Instance) { [first] = 7, [pins[1]] = 8 };
		sum = Mix(sum, weights[first] * 10 + weights[pins[1]]);
		sum = Mix(sum, Size(new Dictionary<int, string> { [1] = "one", [2] = "three" }));
		return Mix(sum, gathered._calls);
	}

	public static int Placed()
	{
		var pins = new Pin?[3];
		for (var i = 0; i < pins.Length; i++)
			pins[i] = new Pin { Id = "p", Weight = i * 2 + 1 };
		var byName = new Dictionary<string, Pin>(StringComparer.Ordinal);
		var name = "q";
		byName[name] = new Pin { Id = name, Weight = 5 };
		var stops = new List<Waypoint> { new(1, 2), new(3, 4) };
		var at = 1;
		stops[at] = stops[0] with { Y = 9 };
		var sum = 0;
		foreach (var pin in pins)
			sum = Mix(sum, pin!.Weight);
		sum = Mix(sum, byName["q"].Weight);
		foreach (var stop in stops)
			sum = Mix(sum, stop.X * 10 + stop.Y);
		for (var i = 0; i < 2; i++)
		{
			var far = i == 1;
			var moved = far ? stops[0] with { X = 7 } : stops[1];
			sum = Mix(sum, moved.X * 10 + moved.Y);
			stops.Add(far ? moved with { Y = 0 } : new Waypoint(5, 5));
			moved = far ? moved with { X = 8 } : moved with { X = 6 };
			sum = Mix(sum, moved.X * 10 + stops[^1].Y);
		}

		return Mix(sum, stops.Count);
	}

	public static int Spans()
	{
		var sum = 0;
		for (var i = 0; i < Steps.Length; i++)
			sum = Mix(sum, Steps[i]);
		var scales = Scales;
		foreach (var scale in scales)
			sum = Mix(sum, (int)(scale * 4));
		sum = Mix(sum, (int)(Sum(Scales.Slice(1, 2)) * 4));
		ReadOnlySpan<double> pair = [Scales[0], Scales[3] + 0.5];
		sum = Mix(sum, (int)(Sum(pair) * 4));
		Span<int> scratch = [1, 2, 3];
		scratch[0] = 9;
		sum = Mix(sum, Count(scratch));
		foreach (var value in (ReadOnlySpan<int>)[sum % 7, 4])
			sum = Mix(sum, value);
		sum = Mix(sum, Count([5, 6, 7]));
		sum = Mix(sum, Letters("abc") * 10 + Letters(Label));
		Span<char> buffer = stackalloc char[8];
		var text = new string(buffer[..Write(buffer, 42)]);
		sum = Mix(sum, text.Length * 1000 + text[0]);
		scoped ReadOnlySpan<char> part;
		if (text.Length > 1)
			part = buffer[..Write(buffer, 315)];
		else
			part = buffer[..1];
		return Mix(sum, part.Length * 1000 + part[2]);
	}

	private int Next() => ++_calls;

	private int Note(int value)
	{
		_log.Add(value);
		return value;
	}

	private List<int> Notes(int value)
	{
		_log.Add(value);
		return [value, value * 10];
	}

	private List<int>? Maybe(bool given) => given ? [8, 9] : null;

	private static List<int> Joined(List<int> head, int last) => [.. head, last];

	private static List<string> Names() => ["c", "a"];

	private static List<Pin> Pins() => [new Pin { Id = "m", Weight = 3 }];

	private static List<double> Halves(int count)
	{
		var halves = new List<double>();
		for (var i = 0; i < count; i++)
			halves.Add(i * 0.5);
		return halves;
	}

	private static int Total(IReadOnlyList<int> values)
	{
		var total = 0;
		foreach (var value in values)
			total = Mix(total, value);
		return total;
	}

	private static int Size(Dictionary<int, string> names) => names.Count * 10 + names[2].Length;

	private static double Sum(ReadOnlySpan<double> values)
	{
		var sum = 0.0;
		foreach (var value in values)
			sum += value;
		return sum;
	}

	private static int Count(ReadOnlySpan<int> values)
	{
		var sum = 0;
		foreach (var value in values)
			sum = Mix(sum, value);
		return sum;
	}

	private static int Letters(ReadOnlySpan<char> text) => text.Length;

	/// <summary>Writes the decimal digits of a positive number, the last first, and gives their count.</summary>
	private static int Write(Span<char> buffer, int value)
	{
		var count = 0;
		var rest = value;
		while (rest > 0)
		{
			buffer[count] = (char)('0' + rest % 10);
			count++;
			rest /= 10;
		}

		return count;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
