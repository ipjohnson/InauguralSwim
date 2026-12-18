namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Ranges of arrays, strings, lists and spans, with indexes from the end and indexes that choose between the start and
/// the end. A range of an array, a string or a list is a new one, so a later write to the original does not reach it. A
/// range of a span views the same array.
/// </summary>
internal static class Ranges
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Sum(int[] values)
	{
		var sum = 0;
		foreach (var value in values)
			sum = Mix(sum, value);
		return Mix(sum, values.Length);
	}

	private static int Sum(ReadOnlySpan<int> values)
	{
		var sum = 0;
		foreach (var value in values)
			sum = Mix(sum, value);
		return Mix(sum, values.Length);
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>Ranges of an array, which copy, written after.</summary>
	public static int Arrays()
	{
		int[] values = [1, 2, 3, 4, 5, 6];
		var middle = values[1..^1];
		var head = values[..2];
		var tail = values[4..];
		var last = values[^3..];
		var inner = values[^4..^2];
		var all = values[..];
		var at = 2;
		var run = values[at..(at + 3)];
		values[1] = 90;
		values[4] = 91;
		values[^1] = 92;
		var sum = Sum(middle);
		sum = Mix(sum, Sum(head));
		sum = Mix(sum, Sum(tail));
		sum = Mix(sum, Sum(last));
		sum = Mix(sum, Sum(inner));
		sum = Mix(sum, Sum(all));
		sum = Mix(sum, Sum(run));
		sum = Mix(sum, Sum(values));
		middle[0] = 70;
		return Mix(sum, values[1] + middle[0]);
	}

	private static string?[]? Tail(string?[]? names) => names?[1..];

	/// <summary>Ranges of a call's array and with a bound of a call, which run once and in C#'s order.</summary>
	public static int Calls()
	{
		var counter = new Counter();
		var rest = counter.Make()[1..];
		var end = counter.Make()[^2..];
		var fromNext = counter.Make()[counter.Next()..];
		var sum = Sum(rest);
		sum = Mix(sum, Sum(end));
		sum = Mix(sum, Sum(fromNext));
		string?[] names = ["a", "bb", "ccc"];
		var copied = Tail(names);
		var none = Tail(null);
		sum = Mix(sum, copied?.Length ?? -1);
		sum = Mix(sum, none?.Length ?? -1);
		return Mix(sum, counter.Calls);
	}

	/// <summary>Ranges of strings: substrings, from the start, to the end and from the end.</summary>
	public static int Strings()
	{
		var text = "\"quoted value\"";
		var inner = text[1..^1];
		var at = inner.IndexOf(' ');
		var first = inner[..at];
		var second = inner[(at + 1)..];
		var end = inner[^3..];
		var cut = inner[..^2];
		var lineEnd = -1;
		var line = inner[2..(lineEnd < 0 ? inner.Length : lineEnd)];
		var between = inner[(inner.IndexOf('u') + 1)..inner.IndexOf(' ')];
		text = "other";
		var sum = Text(inner);
		sum = Mix(sum, Text(first));
		sum = Mix(sum, Text(second));
		sum = Mix(sum, Text(end));
		sum = Mix(sum, Text(cut));
		sum = Mix(sum, Text(line));
		sum = Mix(sum, Text(between));
		sum = Mix(sum, Text(text));
		sum = Mix(sum, inner[^1]);
		string? maybe = inner;
		return Mix(sum, Text(maybe?[2..^2] ?? "none"));
	}

	/// <summary>Ranges of spans, which view the array, so a later write to it is read through them.</summary>
	public static int Spans()
	{
		int[] values = [1, 2, 3, 4, 5, 6];
		Span<int> span = values;
		var slice = span[1..^1];
		var head = span[..2];
		var last = span[^3..];
		values[1] = 80;
		values[^1] = 81;
		slice[^1] = 82;
		var sum = Sum(slice);
		sum = Mix(sum, Sum(head));
		sum = Mix(sum, Sum(last));
		sum = Mix(sum, Sum(values));
		ReadOnlySpan<char> chars = "range text";
		var word = chars[..5];
		var rest = chars[6..];
		sum = Mix(sum, Text(word.ToString()));
		sum = Mix(sum, Text(rest.ToString()));
		return Mix(sum, chars[^1]);
	}

	/// <summary>Ranges of a list, which copy, written after.</summary>
	public static int Lists()
	{
		List<string> words = ["a", "bb", "ccc", "dddd"];
		var head = words[..^1];
		var middle = words[1..3];
		words[1] = "changed";
		words.Add("e");
		var sum = head.Count;
		foreach (var word in head)
			sum = Mix(sum, word.Length);
		foreach (var word in middle)
			sum = Mix(sum, word.Length);
		sum = Mix(sum, string.Join(", ", words[..^1]).Length);
		head.Add("f");
		return Mix(Mix(sum, words.Count), head.Count);
	}

	private static int Edge(ReadOnlySpan<char> part, bool atStart) => part[atStart ? 0 : ^1];

	/// <summary>Indexes that choose between the start and the end, and from the end of a value C# is told is not null.</summary>
	public static int Indexes(bool first)
	{
		int[] values = [3, 5, 7, 9];
		int[]? maybe = first ? values : null;
		var text = "edge";
		Span<int> span = values;
		var sum = values[first ? 1 : ^1];
		sum = Mix(sum, values[!first ? 1 : ^2]);
		sum = Mix(sum, text[first ? 0 : ^1]);
		sum = Mix(sum, span[first ? ^3 : 0]);
		sum = Mix(sum, Edge(text, first));
		sum = Mix(sum, Edge(text, !first));
		return Mix(sum, maybe == null ? -1 : maybe![^1]);
	}

	/// <summary>Counts its calls, which a range of a call's array and a bound of a call each make once.</summary>
	private sealed class Counter
	{
		public int Calls;

		public int[] Make()
		{
			Calls++;
			return [10, 20, 30, 40, 50];
		}

		public int Next()
		{
			Calls++;
			return Calls;
		}
	}

	public static int Probe() => Mix(Mix(Mix(Mix(Mix(Arrays(), Calls()), Strings()), Spans()), Lists()), Mix(Indexes(true), Indexes(false)));
}
