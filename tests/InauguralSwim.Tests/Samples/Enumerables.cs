namespace InauguralSwim.Tests.Samples;

/// <summary>A mark of a text, held in an array of nullable marks.</summary>
internal readonly struct TextMark(int at, int width)
{
	public int At { get; } = at;

	public int Width { get; } = width;
}

/// <summary>
/// The enumerables STM loops over: a method's IEnumerable&lt;T&gt;, arrays made in the loop's header, Split and SplitAny
/// of a span of chars, EnumerateRunes of a string, arrays of KeyValuePair, of nullable KeyValuePair and of a nullable
/// struct, and the spread of an array of strings. Each loop mixes what it reads in order.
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

	/// <summary>The ends of the parts of a string's span, and AsSpan of the string by each part.</summary>
	private static int Offsets(string text)
	{
		var sum = 0;
		foreach (var range in text.AsSpan().Split(' '))
		{
			sum = Mix(sum, range.End.GetOffset(text.Length));
			sum = Mix(sum, text.AsSpan(range).Length);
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

	/// <summary>A nullable KeyValuePair, tested and read.</summary>
	private static int Maybe(KeyValuePair<string, string>? property)
	{
		var held = new KeyValuePair<string, string>?[] { property, null };
		var sum = held[1].HasValue ? 1 : 2;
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

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
