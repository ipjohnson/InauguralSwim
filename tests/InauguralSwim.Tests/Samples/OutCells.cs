using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Out and ref parameters of a double, an int, a long, a bool, a string and an object of a class, which TypeScript passes
/// through scratch cells, called recursively, from lambdas and local functions, in a loop's condition, inside other
/// expressions and with discards, and the cases that keep the array of one element: an out of a field, a call inside a
/// try, a local that a lambda captures and the callee runs, one local passed twice, a callee with a finally and an
/// override. Spans that methods return from nested calls keep their tuple.
/// </summary>
internal sealed class OutCells
{
	private int _kept;
	private double _scale = 1.5;

	/// <summary>The sum of a number's digits, and their count through the out parameter, by recursion on the out parameter.</summary>
	private static int DigitSum(int value, out int count)
	{
		if (value < 10)
		{
			count = 1;
			return value;
		}

		var sum = DigitSum(value / 10, out count) + value % 10;
		count++;
		return sum;
	}

	/// <summary>The depth of a recursion that a ref parameter counts, returned from a call of itself.</summary>
	private static int Descend(int levels, ref long visited)
	{
		visited += levels;
		if (levels == 0)
			return 0;
		return Descend(levels - 1, ref visited) + 1;
	}

	/// <summary>The high and the low part of a sum, as the double-double helpers of JsMath give them.</summary>
	private static void TwoSum(double a, double b, out double sum, out double error)
	{
		sum = a + b;
		var virtualB = sum - a;
		error = (a - (sum - virtualB)) + (b - virtualB);
	}

	/// <summary>A sum of three doubles through two calls that each give two doubles.</summary>
	private static double Sum3(double a, double b, double c, out double error)
	{
		TwoSum(a, b, out var high, out var low);
		TwoSum(high, c, out var sum, out var more);
		error = low + more;
		return sum;
	}

	/// <summary>The first word of a text and whether there was one, with the index after it through a ref parameter.</summary>
	private static bool NextWord(string text, ref int at, out string? word, out bool last)
	{
		while (at < text.Length && text[at] == ' ')
			at++;
		if (at == text.Length)
		{
			word = null;
			last = true;
			return false;
		}

		var start = at;
		while (at < text.Length && text[at] != ' ')
			at++;
		word = text.Substring(start, at - start);
		last = at == text.Length;
		return true;
	}

	/// <summary>A leaf of a tree, which an out parameter of a class gives, or null.</summary>
	private static bool Find(Node? node, int key, out Node? found)
	{
		if (node is null)
		{
			found = null;
			return false;
		}

		if (node.Key == key)
		{
			found = node;
			return true;
		}

		return Find(key < node.Key ? node.Left : node.Right, key, out found);
	}

	/// <summary>The count of a number's digits, which a caller writes to a field.</summary>
	private static void CountDigits(int value, out int count)
	{
		count = 1;
		while (value >= 10)
		{
			value /= 10;
			count++;
		}
	}

	/// <summary>An out value that a catch returns after the try wrote it.</summary>
	private static bool Guarded(int[] values, int index, out int value)
	{
		value = -1;
		try
		{
			value = values[index % values.Length];
			if (index >= values.Length)
				throw new InvalidOperationException("past the end");
			return true;
		}
		catch (InvalidOperationException)
		{
			return false;
		}
	}

	/// <summary>A callee that writes its out parameter and then throws, which its caller's catch sees.</summary>
	private static void WriteThenThrow(int value, out int written)
	{
		written = value;
		if (value > 2)
			throw new InvalidOperationException("over");
		written = value * 10;
	}

	/// <summary>A callee that runs a callback after it writes its out parameter, which the callback's local sees.</summary>
	private static void WriteThenCall(int value, out int written, Func<int> callback)
	{
		written = value;
		written += callback();
	}

	/// <summary>Two out parameters that a caller may pass one local to, which then holds the one written last.</summary>
	private static void Both(out int first, out int second)
	{
		first = 3;
		second = 4;
	}

	/// <summary>An out parameter that a finally changes after a return evaluates its value.</summary>
	private static int Finally(out int value)
	{
		value = 1;
		try
		{
			return value;
		}
		finally
		{
			value = 2;
		}
	}

	/// <summary>An instance method that reads a field, which gives a double through an out parameter.</summary>
	private bool Scaled(int value, out double scaled)
	{
		scaled = value * _scale;
		return value > 0;
	}

	public static int ProbeRecursion()
	{
		var sum = DigitSum(904315, out var count);
		long visited = 0;
		var depth = Descend(4, ref visited);
		var total = Sum3(1e16, 1.0, -1e16, out var error);
		var parts = DigitSum(77, out var first) * 100 + DigitSum(5, out var second);
		return SpanReturns.Mix(SpanReturns.Mix(SpanReturns.Mix(SpanReturns.Mix(sum * 10 + count, depth * 100 + (int)visited), (int)(total * 1000) + (int)error),
			parts), first * 10 + second);
	}

	public static int ProbeCallers()
	{
		var sum = 0;
		Func<int, int> digits = value => DigitSum(value, out var count) * 10 + count;
		sum = SpanReturns.Mix(sum, digits(1234));

		int Words(string text)
		{
			var at = 0;
			var words = 0;
			while (NextWord(text, ref at, out var word, out var last))
			{
				words += word!.Length * (last ? 100 : 1);
			}

			return words;
		}

		sum = SpanReturns.Mix(sum, Words(" one two  three "));
		sum = SpanReturns.Mix(sum, DigitSum(55, out _) + DigitSum(999, out var nines) + nines);
		var cells = new OutCells();
		sum = SpanReturns.Mix(sum, cells.Scaled(4, out var scaled) ? (int)(scaled * 10) : -1);
		sum = SpanReturns.Mix(sum, cells.Scaled(-4, out scaled) ? -1 : (int)(scaled * 10));
		var tree = new Node(5, new Node(2, null, new Node(3, null, null)), new Node(8, null, null));
		sum = SpanReturns.Mix(sum, Find(tree, 3, out var found) ? found!.Key : -1);
		sum = SpanReturns.Mix(sum, Find(tree, 7, out found) || found is not null ? -1 : 7);
		sum = SpanReturns.Mix(sum, Guarded([4, 5], 1, out var guarded) ? guarded : -guarded);
		sum = SpanReturns.Mix(sum, Guarded([4, 5], 2, out guarded) ? guarded : -guarded);
		var at = 0;
		var counted = 0;
		for (; NextWord("a bb ccc", ref at, out _, out var end) && !end;)
			counted++;
		return SpanReturns.Mix(sum, counted * 10 + at);
	}

	public static int ProbeKept()
	{
		var cells = new OutCells();
		CountDigits(12345, out cells._kept);
		var sum = cells._kept;
		var written = 0;
		try
		{
			WriteThenThrow(7, out written);
		}
		catch (InvalidOperationException)
		{
			sum = SpanReturns.Mix(sum, written);
		}

		var seen = 0;
		var held = 0;
		WriteThenCall(6, out held, () => seen = held);
		sum = SpanReturns.Mix(sum, held * 100 + seen);
		int once;
		Both(out once, out once);
		sum = SpanReturns.Mix(sum, once);
		sum = SpanReturns.Mix(sum, Finally(out var changed) * 10 + changed);
		SidedShape shape = new SidedSquare(3);
		sum = SpanReturns.Mix(sum, shape.Area(out var sides) * 10 + sides);
		return sum;
	}

	public static int ProbeLookups()
	{
		var ages = new Dictionary<string, int> { ["ada"] = 36, ["alan"] = 41 };
		var names = new Dictionary<int, string> { [1] = "one", [2] = "two" };
		var sum = ages.TryGetValue("ada", out var age) ? age : -1;
		sum = SpanReturns.Mix(sum, ages.TryGetValue("bob", out age) ? -1 : age + 1);
		sum = SpanReturns.Mix(sum, names.TryGetValue(2, out var name) ? name.Length : -1);
		sum = SpanReturns.Mix(sum, names.TryGetValue(3, out _) ? -1 : 3);
		Func<string, int> lookup = key => ages.TryGetValue(key, out var found) ? found : 0;
		sum = SpanReturns.Mix(sum, lookup("alan") + lookup("eve"));
		var total = 0;
		foreach (var key in new[] { "ada", "x", "alan" })
		{
			if (ages.TryGetValue(key, out var value) && names.TryGetValue(value % 2 + 1, out var word))
				total += value + word.Length;
		}

		sum = SpanReturns.Mix(sum, total);
		var parsed = double.TryParse("2.5", NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : -1;
		var failed = double.TryParse("x", NumberStyles.Float, CultureInfo.InvariantCulture, out number) ? -1 : number;
		return SpanReturns.Mix(sum, (int)(parsed * 10) + (int)failed);
	}

	/// <summary>The word of a text at an index, as a slice of the text.</summary>
	private static ReadOnlySpan<char> Word(ReadOnlySpan<char> text, int index)
	{
		for (var i = 0; i < index; i++)
		{
			var space = text.IndexOf(' ');
			if (space < 0)
				return [];
			text = text[(space + 1)..];
		}

		var end = text.IndexOf(' ');
		return end < 0 ? text : text[..end];
	}

	/// <summary>A word without its first and last char, from a nested call that returns a span.</summary>
	private static ReadOnlySpan<char> Inner(ReadOnlySpan<char> text, int index)
	{
		var word = Word(text, index);
		return word.Length < 2 ? word : word[1..^1];
	}

	public static int ProbeSpans()
	{
		var text = "alpha beta gamma";
		var sum = 0;
		for (var i = 0; i < 4; i++)
		{
			var inner = Inner(text, i);
			sum = SpanReturns.Mix(sum, inner.Length * 100 + (inner.Length > 0 ? inner[0] : 0));
		}

		return SpanReturns.Mix(sum, Word(Inner(text, 2), 0).Length);
	}

	/// <summary>A node of a binary tree of keys.</summary>
	private sealed class Node(int key, Node? left, Node? right)
	{
		public int Key { get; } = key;

		public Node? Left { get; } = left;

		public Node? Right { get; } = right;
	}
}

/// <summary>A shape whose area an override gives with its count of sides through an out parameter.</summary>
internal abstract class SidedShape
{
	public abstract int Area(out int sides);
}

internal sealed class SidedSquare(int side) : SidedShape
{
	public override int Area(out int sides)
	{
		sides = 4;
		return side * side;
	}
}
