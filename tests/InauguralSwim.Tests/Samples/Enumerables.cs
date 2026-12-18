namespace InauguralSwim.Tests.Samples;

/// <summary>A mark of a text, held in an array of nullable marks.</summary>
internal readonly struct TextMark(int at, int width)
{
	public int At { get; } = at;

	public int Width { get; } = width;
}

/// <summary>A record that a list finds by its fields and that a comparison sorts by its weight alone.</summary>
internal sealed record Weighed(string Name, int Weight);

/// <summary>
/// The enumerables STM loops over: a method's IEnumerable&lt;T&gt;, arrays made in the loop's header, Split and SplitAny
/// of a span of chars, EnumerateRunes of a string, arrays of KeyValuePair, of nullable KeyValuePair and of a nullable
/// struct, and the spread of an array of strings. It sorts by a comparison, by StringComparer.Ordinal and keys with
/// their items, as .NET's introsort orders ties, and finds records in a list by their fields. Each loop mixes what it
/// reads in order.
/// </summary>
internal static class Enumerables
{
	public static int ProbeEnumerables()
	{
		var sum = 0;
		sum = Mix(sum, Generated(5));
		sum = Mix(sum, Headers(3, 4));
		sum = Mix(sum, Parts("ab,,cde,", ','));
		sum = Mix(sum, Parts("", ';'));
		sum = Mix(sum, Parts("one", ' '));
		sum = Mix(sum, AnyParts("a b\tcc  d"));
		sum = Mix(sum, Offsets("x y zz"));
		sum = Mix(sum, Runes("a😀b\uD800c"));
		sum = Mix(sum, Pairs());
		sum = Mix(sum, Maybe(new KeyValuePair<string, string>("key", "value")));
		sum = Mix(sum, Maybe(null));
		sum = Mix(sum, Marks());
		sum = Mix(sum, Spread(["p", "qq"]));
		sum = Mix(sum, SortedByWeight(5));
		sum = Mix(sum, SortedByWeight(40));
		sum = Mix(sum, SortedOrder(30));
		sum = Mix(sum, SortedTexts());
		sum = Mix(sum, SortedKeys(25));
		sum = Mix(sum, Found());
		return sum;
	}

	private static IEnumerable<int> Evens(int count)
	{
		var made = new List<int>();
		for (var i = 0; i < count; i++)
			made.Add(i * 2);
		return made;
	}

	/// <summary>foreach over the IEnumerable&lt;int&gt; a method returns.</summary>
	private static int Generated(int count)
	{
		var sum = 0;
		foreach (var even in Evens(count))
			sum = Mix(sum, even);
		return sum;
	}

	/// <summary>foreach over new[] of values, of tuples deconstructed, and over collection expressions cast to arrays.</summary>
	private static int Headers(int a, int b)
	{
		var sum = 0;
		foreach (var value in new[] { a, b, a + b })
			sum = Mix(sum, value);
		foreach (var (left, right) in new[] { (a, "x"), (b, "yy") })
			sum = Mix(sum, left * right.Length);
		foreach (var text in (string[])["one", "three"])
			sum = Mix(sum, text.Length);
		foreach (var value in (double[])[1.5, 2.5])
			sum = Mix(sum, (int)(value * 2));
		return sum;
	}

	/// <summary>Split of a span by a char, with its empty parts, a continue, and the start of each part.</summary>
	private static int Parts(string text, char separator)
	{
		ReadOnlySpan<char> body = text;
		var sum = 0;
		foreach (var range in body.Split(separator))
		{
			var part = body[range];
			sum = Mix(sum, range.Start.GetOffset(body.Length));
			if (part.IsEmpty)
				continue;
			sum = Mix(sum, part.Length);
			sum = Mix(sum, part[0]);
		}

		return sum;
	}

	/// <summary>SplitAny of a span by chars given one by one and by a string.</summary>
	private static int AnyParts(string text)
	{
		var sum = 0;
		var value = text.AsSpan();
		foreach (var range in value.SplitAny(' ', '\t'))
			sum = Mix(sum, value[range].Length);
		foreach (var range in value.SplitAny("b "))
			sum = Mix(sum, range.End.Value - range.Start.Value);
		return sum;
	}

	/// <summary>The ends of the parts of a string's span, and AsSpan and the substring of the string by each part.</summary>
	private static int Offsets(string text)
	{
		var sum = 0;
		foreach (var range in text.AsSpan().Split(' '))
		{
			sum = Mix(sum, range.End.GetOffset(text.Length));
			sum = Mix(sum, text.AsSpan(range).Length);
			sum = Mix(sum, text[range].Length > 0 ? text[range][0] : -1);
		}

		return sum;
	}

	/// <summary>EnumerateRunes of a string with a surrogate pair and a surrogate that is not in a pair.</summary>
	private static int Runes(string text)
	{
		var sum = 0;
		foreach (var rune in text.EnumerateRunes())
		{
			sum = Mix(sum, rune.Utf16SequenceLength);
			if (rune.Value == 'b')
				continue;
			sum = Mix(sum, rune.Value);
		}

		return sum;
	}

	/// <summary>An array of KeyValuePair, written by index and read by foreach and by Key and Value.</summary>
	private static int Pairs()
	{
		var pairs = new KeyValuePair<string, string>[3];
		pairs[0] = new KeyValuePair<string, string>("a", "bb");
		pairs[1] = new("ccc", "d");
		pairs[2] = pairs[0];
		KeyValuePair<string, string>[] more = [new("e", "ff")];
		var sum = 0;
		foreach (var pair in pairs)
			sum = Mix(sum, (pair.Key.Length * 10) + pair.Value.Length);
		foreach (var pair in more)
			sum = Mix(sum, pair.Value.Length);
		return Mix(sum, pairs[1].Key.Length);
	}

	/// <summary>A nullable KeyValuePair, tested and read, and its Key and Value read with ?.</summary>
	private static int Maybe(KeyValuePair<string, string>? property)
	{
		var held = new KeyValuePair<string, string>?[] { property, null };
		var sum = held[1].HasValue ? 1 : 2;
		sum = Mix(sum, (property?.Key ?? "none").Length + (property?.Value ?? "-").Length);
		if (property is { } pair)
			return Mix(sum, pair.Key.Length + pair.Value.Length);
		return Mix(sum, property.HasValue ? 3 : 4);
	}

	/// <summary>An array of a nullable struct, which holds null until it is written, cleared by writing null.</summary>
	private static int Marks()
	{
		var marks = new TextMark?[4];
		marks[1] = new TextMark(3, 5);
		marks[3] = new TextMark(7, 1);
		marks[3] = null;
		var sum = 0;
		foreach (var mark in marks)
			sum = Mix(sum, mark is { } held ? held.At + held.Width : -1);
		return Mix(sum, marks[1]!.Value.Width);
	}

	/// <summary>The spread of an array of strings into a list and an array.</summary>
	private static int Spread(string[] words)
	{
		List<string> all = [.. words, "rr"];
		string[] copied = [.. words];
		var sum = 0;
		foreach (var word in all)
			sum = Mix(sum, word.Length);
		return Mix(sum, copied.Length);
	}

	/// <summary>
	/// Records sorted by a comparison of their weights alone, which tie, so the order of each tie is .NET's introsort's:
	/// an array, then a run of it as a span.
	/// </summary>
	private static int SortedByWeight(int count)
	{
		var items = new Weighed[count];
		for (var i = 0; i < count; i++)
			items[i] = new Weighed("w" + i, (i * 7) % 5);
		Array.Sort(items, (a, b) => a.Weight - b.Weight);
		var sum = 0;
		foreach (var item in items)
			sum = Mix(sum, item.Name.Length + (item.Weight * 100) + (item.Name[^1] * 3));
		items.AsSpan(1, count - 2).Sort((a, b) => b.Name.Length - a.Name.Length);
		foreach (var item in items)
			sum = Mix(sum, item.Name[^1]);
		return sum;
	}

	/// <summary>The indexes of keys, sorted by a comparison of their keys and then their indexes, as STM's stable sorts are.</summary>
	private static int SortedOrder(int count)
	{
		var keys = new double[count];
		var order = new int[count];
		for (var i = 0; i < count; i++)
		{
			keys[i] = (i * 13) % 7;
			order[i] = i;
		}

		Array.Sort(order, (a, b) =>
		{
			var byKey = keys[a].CompareTo(keys[b]);
			return byKey != 0 ? byKey : a.CompareTo(b);
		});
		var sum = 0;
		foreach (var index in order)
			sum = Mix(sum, index);
		Array.Sort(order, (a, b) => (int)keys[a] - (int)keys[b]);
		foreach (var index in order)
			sum = Mix(sum, index);
		return sum;
	}

	/// <summary>An array and a span of strings sorted by StringComparer.Ordinal, which orders by UTF-16 units and not by culture.</summary>
	private static int SortedTexts()
	{
		string[] texts = ["b", "B", "a", "ä", "A", "ab", "", "Z"];
		Array.Sort(texts, StringComparer.Ordinal);
		var sum = 0;
		foreach (var text in texts)
			sum = Mix(sum, text.Length == 0 ? -1 : text[0]);
		string[] more = ["d", "C", "c", "Cc"];
		more.AsSpan().Sort(StringComparer.Ordinal);
		foreach (var text in more)
			sum = Mix(sum, text[^1] + text.Length);
		return sum;
	}

	/// <summary>
	/// Double and long keys sorted with their int items, with ties and a NaN, which .NET moves to the front, and an array
	/// of longs sorted by their order.
	/// </summary>
	private static int SortedKeys(int count)
	{
		var at = new double[count];
		var order = new int[count + 2];
		for (var i = 0; i < count; i++)
		{
			at[i] = i == 3 ? double.NaN : (i * 5) % 4;
			order[i] = i;
		}

		Array.Sort(at, order);
		var sum = 0;
		for (var i = 0; i < count; i++)
			sum = Mix(sum, order[i]);
		Span<long> indexes = stackalloc long[count];
		Span<int> items = stackalloc int[count];
		for (var i = 0; i < count; i++)
		{
			indexes[i] = (i * 3) % 6;
			items[i] = i;
		}

		indexes.Sort(items);
		foreach (var item in items)
			sum = Mix(sum, item);
		long[] longs = [5, -1, 3, 3, 0, long.MaxValue, long.MinValue];
		Array.Sort(longs);
		foreach (var value in longs)
			sum = Mix(sum, (int)(value % 1000));
		return sum;
	}

	/// <summary>Contains and IndexOf of a list of records, which find a record by its fields, not by its reference.</summary>
	private static int Found()
	{
		var list = new List<Weighed> { new("a", 1), new("b", 2), new("a", 1) };
		var sum = list.Contains(new Weighed("b", 2)) ? 1 : 2;
		sum = Mix(sum, list.Contains(new Weighed("b", 3)) ? 1 : 2);
		sum = Mix(sum, list.IndexOf(new Weighed("a", 1)));
		IList<Weighed> seen = list;
		var probe = list[1];
		return Mix(sum, seen.Contains(probe) && !seen.Contains(new Weighed("c", 0)) ? 1 : 2);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
