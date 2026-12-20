namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans of chars split into ranges, ranges as values, spans tested against string constants by patterns and switches,
/// the case of a span written into another, and ?? of a string and a span, as SplashTheMusical's parsers write them, as a
/// sample the transpiler's tests run in every target.
/// </summary>
internal static class SpanRanges
{
	public static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static int Bit(bool value) => value ? 1 : 0;

	/// <summary>The chars of a span, hashed, so a probe holds which run a range gives.</summary>
	public static int Hash(ReadOnlySpan<char> text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>The parts of a list split at commas into at most five ranges, trimmed and without the empty ones.</summary>
	public static int Parts(ReadOnlySpan<char> inner)
	{
		Span<Range> parts = stackalloc Range[5];
		var count = inner.Split(parts, ',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		var sum = count;
		for (var i = 0; i < count; i++)
			sum = Mix(sum, Hash(inner[parts[i]]));
		return sum;
	}

	/// <summary>Each way to split: by a char, a run of chars and any of chars, with each option, into each length.</summary>
	public static int Splits(string text)
	{
		var sum = 0;
		var ranges = new Range[4];
		foreach (var length in new[] { 0, 1, 2, 4 })
		{
			var into = ranges.AsSpan(0, length);
			sum = Mix(sum, Written(text, into, text.AsSpan().Split(into, ',')));
			sum = Mix(sum, Written(text, into, text.AsSpan().Split(into, ',', StringSplitOptions.RemoveEmptyEntries)));
			sum = Mix(sum, Written(text, into, text.AsSpan().Split(into, ", ", StringSplitOptions.TrimEntries)));
			sum = Mix(sum, Written(text, into, text.AsSpan().SplitAny(into, ",;", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)));
			sum = Mix(sum, Written(text, into, text.AsSpan().SplitAny(into, "")));
		}

		return sum;
	}

	private static int Written(string text, Span<Range> ranges, int count)
	{
		var sum = count;
		for (var i = 0; i < count; i++)
			sum = Mix(sum, Hash(text[ranges[i]]));
		return sum;
	}

	/// <summary>The ranges of the words of a text, written as values, up to the length of words, and their count.</summary>
	private static int Tokens(ReadOnlySpan<char> text, string separators, Span<Range> words)
	{
		var count = 0;
		var at = 0;
		while (at < text.Length)
		{
			while (at < text.Length && separators.Contains(text[at]))
				at++;
			var start = at;
			while (at < text.Length && !separators.Contains(text[at]))
				at++;
			if (at > start)
			{
				if (count < words.Length)
					words[count] = start..at;
				count++;
			}
		}

		return count;
	}

	/// <summary>A name and a value after a colon, as two ranges that an out value gives.</summary>
	private static bool Pair(ReadOnlySpan<char> text, out Range name, out Range value)
	{
		name = default;
		value = default;
		var colon = text.IndexOf(':');
		if (colon < 0)
			return false;
		name = ..colon;
		value = (colon + 1)..;
		return true;
	}

	public static int Ranges(string text)
	{
		Span<Range> words = stackalloc Range[3];
		var count = Tokens(text, " ,", words);
		var sum = count;
		for (var i = 0; i < Math.Min(count, words.Length); i++)
		{
			sum = Mix(sum, Hash(text.AsSpan()[words[i]]));
			sum = Mix(sum, Hash(words[i].ToString()));
		}

		var first = count > 0 ? text.AsSpan()[words[0]] : [];
		sum = Mix(sum, Bit(count > 1 && text.AsSpan()[words[1]].SequenceEqual("lane")));
		sum = Mix(sum, Hash(first));
		if (Pair(text, out var name, out var value))
		{
			sum = Mix(sum, Hash(text[name]));
			sum = Mix(sum, Hash(text.AsSpan()[value]));
		}

		Range[] ends = [1..^1, ^2.., (..), default];
		foreach (var range in ends)
		{
			if (text.Length >= 2)
				sum = Mix(sum, Hash(text[range]));
			sum = Mix(sum, Hash(range.ToString()));
		}

		sum = Mix(sum, Bit(ends[0].Equals(1..^1)));
		sum = Mix(sum, Bit(ends[2].Equals(ends[3])));
		var past = (text.Length + 1)..;
		try
		{
			sum = Mix(sum, Hash(text.AsSpan()[past]));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 7);
		}

		return sum;
	}

	/// <summary>The kind of a word, as a switch expression of string constants.</summary>
	public static int Kind(ReadOnlySpan<char> word) => word switch
	{
		"swim" or "dive" => 1,
		"lane" => 2,
		"" => 3,
		{ Length: > 6 } => 4,
		_ => 0,
	};

	/// <summary>The length of an arrow at the start of a span, as list patterns of its first chars and of its last.</summary>
	public static int Arrow(ReadOnlySpan<char> rest) => rest switch
	{
		['-', ')', ..] or ['(', '-', ..] or [')', ')', ..] => 2,
		['<' or '>' or '^', ..] => 1,
		[.., '-', '>'] => 3,
		['x'] => 4,
		_ => 0,
	};

	/// <summary>A span without its leading blanks, a slice of the parameter that TrimStart gives.</summary>
	public static ReadOnlySpan<char> SkipBlanks(ReadOnlySpan<char> text) => text.TrimStart(" \t");

	/// <summary>A switch statement of a span, whose sections test string constants and a pattern with a when.</summary>
	public static int Section(ReadOnlySpan<char> word, int depth)
	{
		switch (word)
		{
			case "a":
			case "b":
				return 1;
			case "c" when depth > 2:
				return 2;
			case "c":
				return 3;
			case not ("x" or "y"):
				return 4;
			default:
				return 5;
		}
	}

	/// <summary>A switch expression of a slice whose arms are spans, which the output chooses from by the slice's tests.</summary>
	public static ReadOnlySpan<char> Unit(ReadOnlySpan<char> text) => text[..Math.Min(2, text.Length)] switch
	{
		"px" => text[2..],
		"em" => text,
		_ => [],
	};

	public static int Patterns(string text)
	{
		var span = text.AsSpan();
		var sum = Bit(span is "swim");
		sum = Mix(sum, Bit(span is "swim" or "lane"));
		sum = Mix(sum, Bit(span is not ("swim" or "dive")));
		sum = Mix(sum, Bit(span.Trim() is "swim"));
		sum = Mix(sum, Bit(span.Trim().TrimEnd(';').Trim() is "lane"));
		sum = Mix(sum, Bit(span.Length > 1 && span.Slice(0, 2) is "sw" or "la"));
		sum = Mix(sum, Bit(span is { IsEmpty: true }));
		sum = Mix(sum, Bit(span is ""));
		var colon = span.IndexOf(':');
		sum = Mix(sum, Bit((colon < 0 ? span : span[..colon]).Trim() is not "white-space"));
		sum = Mix(sum, Kind(span));
		sum = Mix(sum, Kind(span.Trim()));
		sum = Mix(sum, Section(span, 1));
		sum = Mix(sum, Section(span, 3));
		sum = Mix(sum, Hash(Unit(span)));
		sum = Mix(sum, Arrow(span));
		sum = Mix(sum, Bit(span is [_, 'w', ..]));
		sum = Mix(sum, Hash(SkipBlanks(span)));
		return sum;
	}

	/// <summary>The case of a span written into a buffer, and -1 of a buffer too short.</summary>
	public static int Cases(string text)
	{
		Span<char> lower = stackalloc char[8];
		var sum = 0;
		var length = text.AsSpan().ToLowerInvariant(lower);
		sum = Mix(sum, length);
		if (length >= 0)
			sum = Mix(sum, Hash(lower[..length]));
		Span<char> upper = stackalloc char[8];
		length = text.AsSpan().ToUpperInvariant(upper);
		sum = Mix(sum, length);
		if (length >= 0)
			sum = Mix(sum, Hash(upper[..length]));
		return sum;
	}

	/// <summary>A |text| at the start or the end of a part, which it takes off the part it is given by ref.</summary>
	private static string? ReadText(ref ReadOnlySpan<char> part, bool atStart)
	{
		if (part.Length < 2 || part[atStart ? 0 : ^1] != '|')
			return null;
		string text;
		if (atStart)
		{
			var close = part[1..].IndexOf('|') + 1;
			if (close == 0)
				return null;
			text = part[1..close].Trim().ToString();
			part = part[(close + 1)..].Trim();
		}
		else
		{
			var open = part[..^1].LastIndexOf('|');
			if (open < 0)
				return null;
			text = part[(open + 1)..^1].Trim().ToString();
			part = part[..open].Trim();
		}

		return text;
	}

	/// <summary>The blocks of a text, each up to and past its }, which Block takes off the span that Blocks passes on by ref.</summary>
	private static int Blocks(ref ReadOnlySpan<char> css)
	{
		var count = 0;
		while (!css.IsEmpty && Block(ref css))
			count++;
		return count;
	}

	private static bool Block(ref ReadOnlySpan<char> css)
	{
		var close = css.IndexOf('}');
		if (close < 0)
			return false;
		css = css[(close + 1)..];
		return true;
	}

	/// <summary>The blocks of a text, which a span parameter passed by value passes on by ref, so Block moves it.</summary>
	private static int Rules(ReadOnlySpan<char> css)
	{
		var count = 0;
		while (!css.IsEmpty)
		{
			if (!Block(ref css))
				return -count - 1;
			count++;
		}

		return count;
	}

	/// <summary>The parts of a text that foreach over the enumerators of Split and SplitAny gives, as ranges of each part.</summary>
	public static int Enumerated(string text)
	{
		var span = text.AsSpan();
		var sum = 0;
		foreach (var range in span.Split(','))
			sum = Mix(sum, Hash(span[range]));
		foreach (var range in span.Split(", "))
		{
			if (range.Equals(..0))
				continue;
			sum = Mix(sum, Hash(text[range]));
		}

		foreach (var range in span.Split(""))
			sum = Mix(sum, Hash(span[range]));
		foreach (var range in span.SplitAny(' ', ';'))
			sum = Mix(sum, Hash(span[range]));
		foreach (var range in span.SplitAny(" \t"))
			sum = Mix(sum, Hash(span[range]));
		foreach (var range in span.SplitAny(""))
			sum = Mix(sum, Hash(span[range]));
		var parts = 0;
		foreach (var range in (text + ";").AsSpan().Split(';'))
		{
			if (++parts > 2)
				break;
			sum = Mix(sum, range.ToString().Length);
		}

		return Mix(sum, parts);
	}

	/// <summary>Writes a char through a ref span and moves the span past it.</summary>
	private static void Put(ref Span<char> room, char c)
	{
		room[0] = c;
		room = room[1..];
	}

	public static int Refs(string text)
	{
		var part = text.AsSpan().Trim();
		var sum = 0;
		var read = ReadText(ref part, atStart: true);
		if (read is null)
			read = ReadText(ref part, atStart: false);
		if (read is not null)
			sum = Mix(sum, Hash(read));
		sum = Mix(sum, Hash(part));
		var css = text.AsSpan();
		sum = Mix(sum, Rules(text));
		sum = Mix(sum, Blocks(ref css));
		sum = Mix(sum, Hash(css));
		var chars = new char[4];
		Span<char> room = chars;
		Put(ref room, 'a');
		Put(ref room, 'b');
		sum = Mix(sum, room.Length);
		return Mix(sum, Hash(chars));
	}

	/// <summary>?? of a string that may be null and a span, the span of the string or else the span.</summary>
	public static int Coalesced(string? shortened, string content)
	{
		var span = content.AsSpan(1);
		return Hash(shortened ?? span);
	}

	public static int Probe()
	{
		var sum = Parts(" 12, 7 ,,x , ");
		sum = Mix(sum, Parts(""));
		sum = Mix(sum, Parts("a,b,c,d,e,f,g"));
		sum = Mix(sum, Splits("a, b,,c ;d"));
		sum = Mix(sum, Splits(""));
		sum = Mix(sum, Splits(",, ;"));
		sum = Mix(sum, Ranges("swim lane,deep end"));
		sum = Mix(sum, Ranges("key:value"));
		sum = Mix(sum, Ranges(""));
		foreach (var text in new[] { "swim", " swim ", "lane;", "dive", "", "x", "c", "a", "b", "pxwide", "em", "white-space: nowrap", "somewhat long", "-)", "(-x", "))", "<", "^a", "a->", "\t ok" })
			sum = Mix(sum, Patterns(text));
		sum = Mix(sum, Cases("Swim LANE"));
		sum = Mix(sum, Cases("ÀÉÎ ǅ x"));
		sum = Mix(sum, Cases("\U00010400x"));
		foreach (var text in new[] { " |hit| A -> B ", "A -> B |miss|", "|x", "a{b}c{d}e", "{}{", "" })
		{
			sum = Mix(sum, Refs(text));
			sum = Mix(sum, Enumerated(text));
		}

		sum = Mix(sum, Enumerated("a, b,,c ;d\te "));
		sum = Mix(sum, Coalesced(null, "xswim"));
		return Mix(sum, Coalesced("lane", "xswim"));
	}
}
