using InauguralSwim.Tests.Helpers;

namespace InauguralSwim.Tests.Samples;

/// <summary>A positional record, which a deconstruction reads by its properties.</summary>
internal sealed record Stretch(int Start, int End);

/// <summary>A record compared by value whose fields hold a tuple of doubles and a nullable tuple.</summary>
internal sealed record Marked(string Name, (double X, double Y) At, (int Row, int Column)? Cell);

/// <summary>A readonly struct compared by value with a tuple field.</summary>
internal readonly struct Corner
{
	public Corner(int row, int column)
	{
		Cell = (row, column);
	}

	public (int Row, int Column) Cell { get; }
}

/// <summary>A class whose fields a deconstruction and an out argument write.</summary>
internal sealed class Memo
{
	public int Count;

	public string Unit = "";
}

/// <summary>Reads digits through out arguments of an element of an array, a field of another object and a field of its own.</summary>
internal sealed class OutDigits
{
	private int _last;

	public int Calls { get; private set; }

	private bool Digit(char c, out int value)
	{
		Calls++;
		value = c - '0';
		return c is >= '0' and <= '9';
	}

	/// <summary>Out arguments of an element of an array after || and in a chain of &amp;, and of fields.</summary>
	public int Read()
	{
		var numbers = new int[3];
		var count = 0;
		foreach (var c in "4x72")
		{
			if (count == numbers.Length || !Digit(c, out numbers[count]))
				continue;
			count++;
		}

		var both = Digit('5', out numbers[0]) & Digit('y', out numbers[1]) & Digit('8', out numbers[2]);
		var memo = new Memo();
		Digit('6', out memo.Count);
		Digit('9', out _last);
		return numbers[0] + numbers[1] * 10 + numbers[2] * 1000 + count * 100000 + (both ? 1 : 0) + memo.Count * 1000000 + _last * 10000000 + Calls * 100000000;
	}

	/// <summary>Out arguments of elements of a span local and of a span parameter.</summary>
	public int ReadSpans()
	{
		Span<int> digits = stackalloc int[3];
		Digit('2', out digits[1]);
		return Fill("736", digits) + digits[1] * 1000;
	}

	private int Fill(string text, Span<int> into)
	{
		var read = 0;
		for (var i = 0; i < text.Length && i < into.Length; i++)
		{
			if (!Digit(text[i], out into[i]))
				return -1;
			read += into[i] * (i + 1);
		}

		return read;
	}
}

/// <summary>Counts the calls that the places of a deconstruction make.</summary>
internal sealed class PlaceCounter
{
	public int Calls { get; private set; }

	public Memo MemoOf(Memo[] memos, int index)
	{
		Calls++;
		return memos[index];
	}

	public int NextSlot()
	{
		Calls++;
		return 1;
	}
}

/// <summary>
/// Tuples through out values and TryGetValue, out arguments of an element of an array and of a field, tuple members of
/// another unit, tuple fields of types compared by value, tuples converted element by element, deconstructions of a
/// record and into members, and local functions that return tuples.
/// </summary>
internal static class TuplePlaces
{
	/// <summary>An out tuple, which the method writes whole.</summary>
	public static bool Split(string text, out (string Head, string Tail) parts)
	{
		var at = text.IndexOf(':');
		if (at < 0)
		{
			parts = (text, "");
			return false;
		}

		parts = (text.Substring(0, at), text.Substring(at + 1));
		return true;
	}

	/// <summary>An out nullable tuple, null when there is no cell.</summary>
	public static bool Cell(int at, out (int Row, int Column)? cell)
	{
		cell = at > 0 ? (at, at + 1) : null;
		return at > 0;
	}

	/// <summary>An out tuple parameter passed on.</summary>
	public static bool SplitAgain(string text, out (string Head, string Tail) parts) => Split(text, out parts);

	/// <summary>
	/// Tuples that TryGetValue writes, found and not found, into a local out var declares, one declared before and one that
	/// out var declares in a lambda's expression, and nullable tuples, found, found null and not found.
	/// </summary>
	public static int ProbeTupleRanges()
	{
		var ranges = new Dictionary<string, (double Start, double End)> { ["a"] = (1.5, 3), ["b"] = (2, 2.25) };
		var sum = 0.0;
		if (ranges.TryGetValue("a", out var a))
			sum += a.End - a.Start;
		if (!ranges.TryGetValue("z", out var missing))
			sum += missing.Start + missing.End + 10;
		(double Start, double End) b;
		if (ranges.TryGetValue("b", out b))
		{
			var (start, end) = b;
			sum += start * end;
		}

		Func<string, double> length = key => ranges.TryGetValue(key, out var found) ? found.End - found.Start : -1;
		sum += length("a") + length("q");
		var names = new Dictionary<int, (string Name, int Size)> { [1] = ("one", 3) };
		var read = names.TryGetValue(1, out var named) ? named.Name.Length + named.Size : 0;
		var maybes = new Dictionary<int, (int Low, int High)?> { [1] = (2, 3), [2] = null };
		var found = maybes.TryGetValue(1, out var some) && some.HasValue ? some.Value.High : 0;
		found += maybes.TryGetValue(2, out var empty) && !empty.HasValue ? 10 : 0;
		found += !maybes.TryGetValue(3, out var absent) && !absent.HasValue ? 100 : 0;
		return (int)(sum * 100) + read * 1000 + found * 100000;
	}

	/// <summary>Out tuples and nullable tuples of a method, read by element, deconstructed, returned and captured.</summary>
	public static int ProbeTupleOutParts()
	{
		var total = 0;
		if (Split("key:value", out var parts))
			total += parts.Head.Length * 10 + parts.Tail.Length;
		if (!SplitAgain("plain", out var plain))
			total += plain.Head.Length * 100;
		var (head, tail) = parts;
		Func<int> length = () => parts.Tail.Length;
		var cells = Cell(3, out var cell) && cell.HasValue ? cell.Value.Column : 0;
		cells += !Cell(0, out var none) && !none.HasValue ? 10 : 0;
		return total + head.Length * 1000 + tail.Length * 10000 + length() * 100000 + (Split("a:b", out _) ? 1000000 : 0) + cells * 10000000;
	}

	/// <summary>Out arguments of an element of an array and of fields.</summary>
	public static int ProbeOutElements() => new OutDigits().Read();

	/// <summary>Out arguments of elements of spans.</summary>
	public static int ProbeOutSpanElements() => new OutDigits().ReadSpans();

	/// <summary>A tuple of another unit's method read whole, and another unit's members whose types hold tuples.</summary>
	public static int ProbeSharedTuples()
	{
		var range = TupleShelf.Range([4, 1, 9]);
		var scores = TupleShelf.Scores();
		scores.Add(("cc", 5));
		var total = TupleShelf.Total(scores);
		var shelf = new TupleRack();
		shelf.Cells.Add(TupleShelf.Pair(3));
		shelf.Cells.Add((7, 8));
		var corner = shelf.Corner;
		shelf.Corner = TupleShelf.Pair(5);
		return range.Low + range.High * 10 + total * 100 + shelf.Cells[0].Item2 * 10000 + corner.Column * 100000 + shelf.Corner.Row * 1000000;
	}

	/// <summary>Records and a readonly struct with tuple fields, compared by value, NaN equal to itself as .NET's tuple has it.</summary>
	public static int ProbeTupleFields()
	{
		var first = new Marked("m", (1.5, double.NaN), (2, 3));
		var same = new Marked("m", (1.5, double.NaN), (2, 3));
		var moved = new Marked("m", (1.5, 2), (2, 3));
		var bare = new Marked("m", (1.5, double.NaN), null);
		var bareToo = new Marked("m", (1.5, double.NaN), null);
		var cornered = new Corner(1, 2).Equals(new Corner(1, 2));
		var apart = new Corner(1, 2).Equals(new Corner(2, 1));
		return (first == same ? 1 : 0) + (first == moved ? 10 : 0) + (first == bare ? 100 : 0) + (bare == bareToo ? 1000 : 0) + (cornered ? 10000 : 0) + (apart ? 100000 : 0);
	}

	/// <summary>
	/// Tuples whose elements C# converts: an int to a double and a long, a struct to a nullable one, and a literal with null
	/// to a nullable tuple.
	/// </summary>
	public static int ProbeTupleConversions()
	{
		var pair = (3, 4);
		(double X, long Y) wide = pair;
		var stretch = new Stretch(1, 2);
		var held = (stretch.End, Extent: new Extent(5, 6));
		(int, Extent?) maybe = held;
		(double low, double high) = TupleShelf.Range([2, 8]);
		var second = maybe.Item2;
		(double? Width, double? Height)? sized = (wide.X, null);
		return (int)(wide.X * 10) + (int)wide.Y * 100 + (second is { } extent ? extent.Y * 1000 : 0) + (int)(low + high) * 10000 + (sized is { } size && size.Height is null ? 100000 : 0);
	}

	/// <summary>Deconstructions of a positional record, and into fields of a call's object and an element at a call's index.</summary>
	public static int ProbeDeconstructions()
	{
		var counter = new PlaceCounter();
		var (start, end) = new Stretch(3, 7);
		var memos = new[] { new Memo(), new Memo() };
		(counter.MemoOf(memos, 1).Count, counter.MemoOf(memos, 1).Unit) = (4, "ms");
		var slots = new int[3];
		bool flag;
		(slots[counter.NextSlot()], flag) = (9, slots.Length > 2);
		(slots[0], memos[0].Count) = (start, end);
		return start + end * 10 + memos[1].Count * 100 + memos[1].Unit.Length * 1000 + slots[1] * 10000 + (flag ? 100000 : 0) + slots[0] * 1000000 + memos[0].Count * 10000000 + counter.Calls * 100000000;
	}

	/// <summary>A deconstruction whose values change the index of a place, which C# finds before them.</summary>
	public static int ProbeDeconstructionOrder()
	{
		var k = 0;
		var steps = new[] { 1, 2, 3 };
		(steps[k], steps[2]) = (steps[0] * 10, k++);
		return steps[0] * 100 + steps[1] * 10 + steps[2] + k * 10000;
	}

	/// <summary>Local functions that return tuples, one static and one that captures.</summary>
	public static int ProbeLocalTupleReturns()
	{
		var total = 0;
		var scale = 2;
		for (var i = 0; i < 3; i++)
		{
			var (quotient, remainder) = DivRem(17 + i, 5);
			var scaled = Scaled(quotient, remainder);
			total += scaled.Big * 10 + scaled.Small;
		}

		return total;

		static (int Quotient, int Remainder) DivRem(int a, int b) => (a / b, a % b);

		(int Big, int Small) Scaled(int big, int small)
		{
			return (big * scale, small);
		}
	}
}
