namespace InauguralSwim.Tests.Samples;

/// <summary>A count of each key, whose indexer reads 0 for a key it has not seen and -1 for the empty key.</summary>
internal sealed class KeyCount
{
	private readonly Dictionary<string, int> _counts = new(StringComparer.Ordinal);

	public int Keys => _counts.Count;

	public int this[string key]
	{
		get => key is { Length: > 0 } named ? _counts.GetValueOrDefault(named) : -1;
		set => _counts[key] = value;
	}

	public void Bump(string key) => this[key]++;
}

/// <summary>A generic store whose indexer gives and takes a value of its type parameter, and throws for a slot it has not.</summary>
internal sealed class Slots<T>
{
	private readonly List<T> _values = [];

	public void Add(T value) => _values.Add(value);

	public T this[int at]
	{
		get => at is { } slot && slot < _values.Count ? _values[slot] : throw new ArgumentException("no slot");
		set => _values[at] = value;
	}
}

/// <summary>A readonly struct whose indexer of two indexes reads a table with its rows turned around.</summary>
internal readonly struct Turn(int[][] rows, bool reversed)
{
	public int this[int row, int column] => rows[reversed ? rows.Length - 1 - row : row][column];
}

/// <summary>Two numbers that an index of 0 or 1 reads, as an array would, and any other index throws for.</summary>
internal sealed class Pair2(double x, double y)
{
	public double this[int index] => index switch
	{
		0 => x,
		1 => y,
		_ => throw new ArgumentOutOfRangeException(nameof(index)),
	};
}

/// <summary>An exception of the sources, which a throw expression throws with a message it makes.</summary>
internal sealed class SlotException(string message) : Exception(message);

/// <summary>A weighted value that may be unknown, as a barycenter is.</summary>
internal sealed class Center
{
	public double? Value { get; set; }

	public double Weight { get; set; }
}

/// <summary>A counter whose method a delegate calls.</summary>
internal sealed class Counter2
{
	public int Count;

	public void Add() => Count++;
}

/// <summary>Indexers, throw expressions, lifted operators of nullable values, sbyte arithmetic and Invoke of a delegate.</summary>
internal static class Indexed
{
	public static int Counts()
	{
		var counts = new KeyCount();
		counts["a"] = 2;
		counts["a"] += 5;
		counts["b"]++;
		--counts["b"];
		counts["c"]--;
		counts.Bump("c");
		counts.Bump("d");
		var sum = counts["a"];
		sum = Mix(sum, counts["b"]);
		sum = Mix(sum, counts["c"]);
		sum = Mix(sum, counts["d"]);
		sum = Mix(sum, counts["none"]);
		sum = Mix(sum, counts[""]);
		return Mix(sum, counts.Keys);
	}

	public static int Slotted()
	{
		var flags = new Slots<bool>();
		flags.Add(false);
		flags[0] = true;
		var counts = new Slots<int>();
		counts.Add(4);
		counts[0] += 3;
		var sum = flags[0] ? 1 : 0;
		sum = Mix(sum, counts[0]);
		try
		{
			sum = Mix(sum, counts[5]);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, -1);
		}

		var turn = new Turn(new[] { new[] { 1, 2 }, new[] { 3, 4 } }, true);
		sum = Mix(sum, turn[0, 1]);
		sum = Mix(sum, turn[1, 0]);
		var pair = new Pair2(1.5, -2.5);
		sum = Mix(sum, (int)(pair[0] * 10) + (int)(pair[1] * 10));
		try
		{
			sum = Mix(sum, (int)pair[2]);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, -2);
		}

		return sum;
	}

	public static int Thrown()
	{
		var sum = Attempt(null, 0);
		sum = Mix(sum, Attempt("abc", 0));
		sum = Mix(sum, Attempt("abc", -1));
		sum = Mix(sum, Attempt("", 2));
		return Mix(sum, Attempt("abc", 5));
	}

	public static int Lifted()
	{
		var known = new Center { Value = 2.5, Weight = 4 };
		var unknown = new Center { Weight = 2 };
		var sum = Merged(known, unknown);
		sum = Mix(sum, Merged(known, known));
		sum = Mix(sum, Ordered(known, unknown));
		sum = Mix(sum, Ordered(unknown, known));
		sum = Mix(sum, Ordered(known, known));
		int? count = 7;
		int? none = null;
		sum = Mix(sum, (count * 3 - 1) ?? -1);
		sum = Mix(sum, (none + 1) ?? -1);
		sum = Mix(sum, (count / 2) ?? -1);
		sum = Mix(sum, count > 5 ? 1 : 0);
		sum = Mix(sum, none < 5 ? 1 : 0);
		return Mix(sum, none >= 5 ? 1 : 0);
	}

	/// <summary>sbyte arithmetic, unchecked as C# runs it by default, because the tests' project checks overflow.</summary>
	public static int Bytes()
	{
		unchecked
		{
			sbyte small = 120;
			small += 10;
			var sum = (int)small;
			small++;
			sum = Mix(sum, small);
			--small;
			sum = Mix(sum, small);
			var big = 200;
			var flags = new sbyte[3];
			flags[0] = (sbyte)big;
			flags[1] = (sbyte)(flags[0] * 3);
			flags[2] = (sbyte)-1;
			flags[2]--;
			foreach (var flag in flags)
				sum = Mix(sum, flag);
			long wide = 0x1_0000_0081;
			flags[0] = (sbyte)wide;
			sum = Mix(sum, flags[0]);
			sbyte lowest = sbyte.MinValue;
			lowest--;
			sum = Mix(sum, lowest);
			return Mix(sum, flags[1] < 0 ? 1 : 0);
		}
	}

	public static int Invoked()
	{
		var counter = new Counter2();
		Action tick = counter.Add;
		var none = Maybe(null);
		tick.Invoke();
		tick?.Invoke();
		none?.Invoke();
		Func<int, int> twice = value => value * 2;
		return Mix(counter.Count, twice.Invoke(counter.Count));
	}

	private static Action? Maybe(Action? action) => action;

	private static int Attempt(string? text, int at)
	{
		try
		{
			return Picked(text, at);
		}
		catch (SlotException failure)
		{
			return failure.Message.Length;
		}
		catch (ArgumentException)
		{
			return -1;
		}
		catch (InvalidOperationException)
		{
			return -2;
		}
		catch
		{
			return -3;
		}
	}

	private static int Picked(string? text, int at)
	{
		var given = text ?? throw new ArgumentException("no text");
		var length = Measure(given) ?? throw new InvalidOperationException("empty");
		var index = at >= 0 ? at : throw new SlotException($"negative {at}");
		return Mix(length, index < given.Length ? given[index] : throw new FormatException("past the end"));
	}

	private static int? Measure(string text) => text.Length == 0 ? null : text.Length;

	private static int Merged(Center target, Center other)
	{
		var merged = ((target.Value * target.Weight) + (other.Value * other.Weight)) / (target.Weight + other.Weight);
		return merged.HasValue ? (int)(merged.Value * 100) : -1;
	}

	private static int Ordered(Center a, Center b) =>
		(a.Value < b.Value ? 1 : 0) + (a.Value >= b.Value ? 2 : 0) + (a.Value * 2 > 4 ? 4 : 0) + (a.Value is null || b.Value is null || a.Value <= b.Value ? 8 : 0);

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
