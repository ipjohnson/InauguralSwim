namespace InauguralSwim.Tests.Samples;

/// <summary>
/// <c>StartsWith</c> of a span of chars and a literal, over a string, an array and either: an empty literal, literals of
/// up to 8 chars, the longest that a target compares in place, and longer ones, spans shorter than the literal, and
/// receivers with a side effect. A value that is no literal calls char_span, over a string and an array on each side. It
/// is a sample the transpiler's tests run in every target.
/// </summary>
internal static class SpanPrefixes
{
	private const string Arrow = "-->";

	/// <summary>The bits of the literals that a text and an array of its chars start with, for each cut of the text and each change of one of its chars.</summary>
	public static int ProbeLengths()
	{
		var sum = 17;
		foreach (var whole in new[] { "abcdefghijkl", "-->|x|", "\r\n\"$\\", "é\uD83D\uDE00z", "" })
		{
			for (var length = 0; length <= whole.Length; length++)
			{
				var text = whole.Substring(0, length);
				var units = text.ToCharArray();
				sum = Mix(Mix(sum, OfText(text)), OfChars(units));
				sum = Mix(Mix(sum, OfEither(text)), OfEither(units));
			}

			for (var at = 0; at < whole.Length; at++)
			{
				var chars = whole.ToCharArray();
				chars[at] = '?';
				sum = Mix(Mix(sum, OfText(new string(chars))), OfChars(chars));
			}
		}

		return sum;
	}

	/// <summary>A slice ends before the chars of the text that would complete the literal.</summary>
	public static int ProbeSlices()
	{
		var text = "x-->y-->";
		var chars = text.ToCharArray();
		var sum = 17;
		for (var start = 0; start <= text.Length; start++)
		{
			for (var length = 0; length <= text.Length - start; length++)
			{
				sum = Mix(sum, Bit(text.AsSpan(start, length).StartsWith("-->")) + 2 * Bit(chars.AsSpan(start, length).StartsWith("-->")));
				sum = Mix(sum, Bit(text.AsSpan()[start..][..length].StartsWith(Arrow)) + 2 * Bit(chars.AsSpan(start).Slice(0, length).StartsWith("")));
			}
		}

		return sum;
	}

	/// <summary>
	/// Each end of a text starts with each end of a value or does not, over each pair of kinds. The ends are the empty ones,
	/// which start where the string or the array has no char, those of one char, and those that differ first at the first, a
	/// middle and the last char.
	/// </summary>
	public static int ProbeValues()
	{
		var sum = 17;
		foreach (var text in new[] { "", "a", "abcd", "abcde", "xbcd", "axcd", "abxd", "abcx" })
		{
			foreach (var value in new[] { "", "a", "x", "abcd" })
			{
				var chars = text.ToCharArray();
				var values = value.ToCharArray();
				for (var at = 0; at <= text.Length; at++)
				{
					for (var from = 0; from <= value.Length; from++)
					{
						sum = Mix(sum, Bit(text.AsSpan(at).StartsWith(value.AsSpan(from))) + 2 * Bit(text.AsSpan(at).StartsWith(values.AsSpan(from))));
						sum = Mix(sum, Bit(chars.AsSpan(at).StartsWith(value.AsSpan(from))) + 2 * Bit(chars.AsSpan(at).StartsWith(values.AsSpan(from))));
					}
				}
			}
		}

		return sum;
	}

	/// <summary>A receiver with a side effect runs once, whether the literal is empty, in place or past the longest.</summary>
	public static int ProbeReceivers()
	{
		var texts = new SpanPrefixTexts(["-->a", "abcdefghijkl", "-->", "", "--"]);
		var sum = Bit(texts.Next().AsSpan().StartsWith("-->"));
		sum = Mix(sum, Bit(texts.Next().AsSpan().StartsWith("abcdefghi")));
		sum = Mix(sum, Bit(texts.Next().AsSpan().StartsWith("")));
		sum = Mix(sum, Bit(texts.Next().AsSpan().StartsWith("a")));
		if ("xb".AsSpan(texts.Step()).StartsWith("b"))
			sum = Mix(sum, 3);
		sum = Mix(sum, Bit(texts.NextChars().AsSpan(1).StartsWith("-")));
		sum = Mix(sum, texts.Reads * 100 + texts.Steps);

		var starts = new[] { 4, 1, 0 };
		var at = 0;
		while (at < starts.Length && !"-->a-->".AsSpan(starts[at]).StartsWith("-->a"))
			at++;
		sum = Mix(sum, at);
		string?[] some = [null, "-->"];
		for (var i = 0; i < some.Length; i++)
			sum = Mix(sum, Bit(some[i].AsSpan().StartsWith("-->")) + 2 * Bit(some[i].AsSpan().StartsWith("")));
		return sum;
	}

	/// <summary>The span field of a ref struct that a method assigns a span of the other kind, and a span that a conditional chooses.</summary>
	public static int ProbeFields()
	{
		var chars = "-->z".ToCharArray();
		var cursor = new SpanPrefixCursor("%%-->");
		var sum = 17;
		for (var i = 0; i < 6; i++)
			sum = Mix(sum, cursor.Read());
		cursor.Reset(chars);
		for (var i = 0; i < 5; i++)
			sum = Mix(sum, cursor.Read());
		for (var i = 0; i < 2; i++)
		{
			ReadOnlySpan<char> tail = chars.AsSpan(1);
			var chosen = i == 0 ? "-->" : tail;
			sum = Mix(sum, Bit(chosen.StartsWith("-->")) + 2 * Bit(chosen.StartsWith("->z")));
			sum = Mix(sum, Bit((i == 0 ? "->" : tail).StartsWith("->z")));
		}

		return sum;
	}

	private static int OfText(ReadOnlySpan<char> text) =>
		Bit(text.StartsWith("")) + 2 * Bit(text.StartsWith("a")) + 4 * Bit(text.StartsWith("abc")) + 8 * Bit(text.StartsWith("abcdefg")) + 16 * Bit(text.StartsWith("abcdefgh"))
		+ 32 * Bit(text.StartsWith("abcdefghi")) + 64 * Bit(text.StartsWith("abcdefghijkl")) + 128 * Bit(text.StartsWith(Arrow)) + 256 * Bit(text.StartsWith("\r\n\"$\\"))
		+ 512 * Bit(text.StartsWith("é\uD83D")) + 1024 * Bit(text.StartsWith("é\uD83D\uDE00z"));

	private static int OfChars(ReadOnlySpan<char> text) =>
		Bit(text.StartsWith("")) + 2 * Bit(text.StartsWith("a")) + 4 * Bit(text.StartsWith("abc")) + 8 * Bit(text.StartsWith("abcdefg")) + 16 * Bit(text.StartsWith("abcdefgh"))
		+ 32 * Bit(text.StartsWith("abcdefghi")) + 64 * Bit(text.StartsWith("abcdefghijkl")) + 128 * Bit(text.StartsWith(Arrow)) + 256 * Bit(text.StartsWith("\r\n\"$\\"))
		+ 512 * Bit(text.StartsWith("é\uD83D")) + 1024 * Bit(text.StartsWith("é\uD83D\uDE00z"));

	private static int OfEither(ReadOnlySpan<char> text)
	{
		var sum = Bit(text.StartsWith(""));
		if (text.StartsWith("abc") && !text.StartsWith("abcdefghi"))
			sum += 2;
		return text.StartsWith("abcdefgh") ? sum + 4 : sum;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Bit(bool value) => value ? 1 : 0;
}

/// <summary>Texts that a call gives one after the other, with the number of calls.</summary>
internal sealed class SpanPrefixTexts(string[] texts)
{
	public int Reads { get; private set; }

	public int Steps { get; private set; }

	public string Next() => texts[Reads++];

	public char[] NextChars() => texts[Reads++].ToCharArray();

	public int Step() => ++Steps;
}

/// <summary>A span field of either kind, which <see cref="Reset"/> assigns.</summary>
internal ref struct SpanPrefixCursor
{
	private ReadOnlySpan<char> _text;
	private int _at;

	public SpanPrefixCursor(ReadOnlySpan<char> text)
	{
		_text = text;
		_at = 0;
	}

	public void Reset(ReadOnlySpan<char> text)
	{
		_text = text;
		_at = 0;
	}

	public int Read()
	{
		var rest = _text[_at..];
		var found = _text.StartsWith("%%") ? 1 : 0;
		if (_text[_at..].StartsWith("-->"))
			found += 2;
		if (rest.StartsWith("->"))
			found += 4;
		if (_at < _text.Length)
			_at++;
		return found;
	}
}
