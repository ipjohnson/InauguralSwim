namespace InauguralSwim.Tests.Samples;

/// <summary>A struct of the sources that a span holds as a nullable value.</summary>
internal readonly record struct ArrowSize(int Size);

/// <summary>A lexer over the source and a table of keywords, whose span fields its constructors set, as STM's lexers do.</summary>
internal readonly ref struct KeywordTable
{
	private readonly ReadOnlySpan<char> _source;
	private readonly ReadOnlySpan<(string Word, int Kind)> _keywords;

	public KeywordTable(ReadOnlySpan<char> source, ReadOnlySpan<(string Word, int Kind)> keywords)
	{
		_source = source;
		_keywords = keywords;
	}

	private KeywordTable(ReadOnlySpan<char> source) => _source = source;

	public static int Length(ReadOnlySpan<char> source)
	{
		var table = new KeywordTable(source);
		return table.Source.Length;
	}

	private ReadOnlySpan<char> Source => _source;

	/// <summary>The kind of the keyword at the start of the source, or 0.</summary>
	public int First()
	{
		foreach (var keyword in _keywords)
		{
			if (_source.StartsWith(keyword.Word, StringComparison.Ordinal))
				return keyword.Kind;
		}

		return 0;
	}
}

/// <summary>A reader over a span of chars, whose field its primary constructor sets.</summary>
internal ref struct DigitReader(ReadOnlySpan<char> text)
{
	private readonly ReadOnlySpan<char> _text = text;
	private int _at;

	public int Next()
	{
		var value = 0;
		while (_at < _text.Length && _text[_at] is >= '0' and <= '9')
			value = value * 10 + (_text[_at++] - '0');
		_at++;
		return value;
	}
}

/// <summary>
/// Spans of tuples, of a type parameter, of nullable structs and of lists, in parameters, params, locals assigned later
/// and fields set in a constructor, stackalloc of other elements, and ReadOnlyMemory of chars, as a sample the
/// transpiler's tests run in every target.
/// </summary>
internal static class SpanElements
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>The declarations of a rule, as STM's styles pass them.</summary>
	public static string Rule(string selector, params ReadOnlySpan<(string Property, string Value)> declarations)
	{
		var text = selector + "{";
		for (var i = 0; i < declarations.Length; i++)
			text += declarations[i].Property + ":" + declarations[i].Value + ";";
		return text + "}";
	}

	public static double Length(ReadOnlySpan<(double X, double Y)> points)
	{
		var length = 0.0;
		for (var i = 1; i < points.Length; i++)
		{
			var (p0, p1) = (points[i - 1], points[i]);
			length += Math.Abs(p1.X - p0.X) + Math.Abs(p1.Y - p0.Y);
		}

		return length;
	}

	/// <summary>A zigzag of points in a stackalloc span of tuples.</summary>
	public static int Zigzag(int segments)
	{
		Span<(double X, double Y)> points = stackalloc (double, double)[segments + 1];
		for (var i = 0; i <= segments; i++)
			points[i] = (i * 2.0, i % 2 == 0 ? 0.0 : 3.0);
		return (int)Length(points);
	}

	private static void Add(Span<(int Channel, double Value)> changes, ref int count, int channel, double amount)
	{
		if (amount != 0)
			changes[count++] = (channel, amount);
	}

	public static int Changes(double h, double s, double l)
	{
		Span<(int Channel, double Value)> changes = stackalloc (int, double)[3];
		var count = 0;
		Add(changes, ref count, 1, h);
		Add(changes, ref count, 2, s);
		Add(changes, ref count, 3, l);
		var sum = count;
		foreach (var change in changes[..count])
			sum = Mix(sum, change.Channel * 100 + (int)change.Value);
		return sum;
	}

	/// <summary>The kind of the word in a table of keywords, a span local of tuples.</summary>
	public static int Keyword(string word)
	{
		ReadOnlySpan<(string Word, int Kind)> keywords = [("evolve", 1), ("anchor", 2), ("note", 3)];
		foreach (var keyword in keywords)
		{
			if (keyword.Word == word)
				return keyword.Kind;
		}

		return 0;
	}

	/// <summary>A span local of tuples assigned in a statement of its own, after its declaration.</summary>
	public static int Chosen(bool wide)
	{
		ReadOnlySpan<(string Word, int Kind)> chosen;
		if (wide)
			chosen = new[] { ("a", 1), ("bb", 2), ("ccc", 3) };
		else
			chosen = new[] { ("z", 9) };
		var sum = chosen.Length;
		foreach (var pair in chosen)
			sum = Mix(sum, pair.Word.Length * 10 + pair.Kind);
		return sum;
	}

	/// <summary>The index of the first item the test matches, in a span of a type parameter.</summary>
	public static int Find<T>(ReadOnlySpan<T> items, Func<T, bool> test)
	{
		for (var i = 0; i < items.Length; i++)
		{
			if (test(items[i]))
				return i;
		}

		return -1;
	}

	/// <summary>The items after the mark, as a span local of a type parameter that is assigned later.</summary>
	public static List<T> After<T>(T[] stack, int mark)
	{
		ReadOnlySpan<T> items;
		items = stack.AsSpan()[mark..];
		var list = new List<T>(items.Length);
		foreach (var item in items)
			list.Add(item);
		return list;
	}

	public static int Sizes()
	{
		ArrowSize? missing = null;
		var sum = 0;
		foreach (var marker in (ReadOnlySpan<ArrowSize?>)[new ArrowSize(3), missing, new ArrowSize(5)])
			sum = Mix(sum, marker is { } found ? found.Size : -1);
		return sum;
	}

	public static int Lists(List<int> first, List<int> second)
	{
		var sum = 0;
		foreach (var list in (ReadOnlySpan<List<int>>)[first, second])
			sum = Mix(sum, list.Count);
		return sum;
	}

	public static int Longs(int count)
	{
		Span<long> values = stackalloc long[4];
		for (var i = 0; i < values.Length; i++)
			values[i] = (1L << 40) + i * count;
		var buffer = count <= 4 ? stackalloc int[4] : new int[count];
		for (var i = 0; i < count; i++)
			buffer[i] = i + 1;
		var sum = (int)(values[3] >> 32);
		foreach (var value in buffer)
			sum = Mix(sum, value);
		return sum;
	}

	private static int Joined(string[] heads, ReadOnlySpan<int> values) => heads[0].Length * 100 + values.Length * 10 + values[0];

	/// <summary>Spreads into spans, one after an argument that is a new array, as STM's styles pass them.</summary>
	public static int Spread(List<int> values)
	{
		ReadOnlySpan<int> all = [.. values, 100];
		var empty = ReadOnlySpan<int>.Empty;
		var sum = Joined(["h" + values.Count], [.. values]);
		return Mix(sum, all.Length * 10 + empty.Length + all[^1]);
	}

	/// <summary>Whether the name is among the memories, as STM's BlockDb keeps the names it found.</summary>
	public static bool IsDefined(ReadOnlySpan<ReadOnlyMemory<char>> defined, string id)
	{
		foreach (var name in defined)
		{
			if (name.Span.SequenceEqual(id))
				return true;
		}

		return false;
	}

	public static int Memories()
	{
		var kept = new List<ReadOnlyMemory<char>> { "root".AsMemory(), "a-b-c".AsMemory(2) };
		ReadOnlyMemory<char>[] defined = [kept[0], kept[1], "xyz!".AsMemory(1, 2), default];
		var sum = Mix(defined[1].Length, defined[2].Span[0]);
		sum = Mix(sum, IsDefined(defined, "root") ? 1 : 0);
		sum = Mix(sum, IsDefined(defined, "b-c") ? 1 : 0);
		sum = Mix(sum, IsDefined(defined, "yz") ? 1 : 0);
		sum = Mix(sum, IsDefined(defined, "xyz") ? 1 : 0);
		sum = Mix(sum, IsDefined(defined.AsSpan(0, 3), "") ? 1 : 0);
		sum = Mix(sum, defined[3].IsEmpty ? 1 : 0);
		sum = Mix(sum, defined[3].Length + defined[3].Span.Length);
		return Mix(sum, defined[1].ToString().Length * 10 + defined[3].ToString().Length);
	}

	public static int Probe()
	{
		var sum = Rule(".a", ("fill", "#fff"), ("stroke", "none")).Length;
		sum = Mix(sum, Rule(".b").Length);
		sum = Mix(sum, Zigzag(4));
		sum = Mix(sum, Changes(10, 0, 30));
		sum = Mix(sum, Keyword("anchor") * 10 + Keyword("other"));
		sum = Mix(sum, Chosen(true));
		sum = Mix(sum, Chosen(false));
		sum = Mix(sum, Find<string>(["x", "yy", "zzz"], text => text.Length == 2));
		sum = Mix(sum, Find<(int, int)>([(1, 2), (3, 4)], pair => pair.Item1 == 3));
		var after = After(["p", "q", "r", "s"], 1);
		sum = Mix(sum, after.Count * 10 + after[0][0]);
		sum = Mix(sum, Sizes());
		sum = Mix(sum, Lists([1, 2], [3]));
		sum = Mix(sum, Longs(3));
		sum = Mix(sum, Longs(6));
		sum = Mix(sum, Spread([4, 5, 6]));
		sum = Mix(sum, Memories());
		var table = new KeywordTable("anchor 12", [("note", 3), ("anchor", 2)]);
		sum = Mix(sum, table.First());
		sum = Mix(sum, KeywordTable.Length("abcd"));
		var digits = new DigitReader("12,345,6");
		sum = Mix(sum, digits.Next());
		sum = Mix(sum, digits.Next());
		return Mix(sum, digits.Next());
	}
}
