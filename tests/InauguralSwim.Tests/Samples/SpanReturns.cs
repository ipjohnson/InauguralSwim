using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans of chars that an indexer, a local function and the arms of a switch expression give, and the members of
/// MemoryExtensions that SplashTheMusical's parsers and writers call on them, as a sample the transpiler's tests run in
/// every target.
/// </summary>
internal sealed class SpanReturns
{
	private readonly char[] _chars;
	private readonly int[] _starts = new int[8];
	private readonly int[] _lengths = new int[8];
	private int _calls;

	/// <summary>The words of a text, which the indexer gives as slices of one array of its chars.</summary>
	public SpanReturns(string text)
	{
		_chars = new char[text.Length];
		text.AsSpan().CopyTo(_chars);
		var start = 0;
		for (var i = 0; i <= text.Length; i++)
		{
			if (i == text.Length || text[i] == ' ')
			{
				_starts[Count] = start;
				_lengths[Count] = i - start;
				Count++;
				start = i + 1;
			}
		}
	}

	public int Count { get; private set; }

	public ReadOnlySpan<char> this[int index] => _chars.AsSpan(_starts[index], _lengths[index]);

	public static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static int Bit(bool value) => value ? 1 : 0;

	/// <summary>A word without its first char, a slice of what the indexer gives.</summary>
	public ReadOnlySpan<char> Tail(int index) => this[index].IsEmpty ? this[index] : this[index][1..];

	public string Word(int index) => this[index].ToString();

	public int IndexOf(ReadOnlySpan<char> word)
	{
		for (var i = 0; i < Count; i++)
		{
			if (this[i].SequenceEqual(word))
				return i;
		}

		return -1;
	}

	private ReadOnlySpan<char> Counted(ReadOnlySpan<char> text)
	{
		_calls++;
		return text;
	}

	private static ReadOnlySpan<char> Skip(ReadOnlySpan<char> text)
	{
		var at = 0;
		while (at < text.Length && text[at] == ' ')
			at++;
		return text[at..];
	}

	private static string Header(int notation) => notation == 0 ? "ebnf" : "abnf";

	/// <summary>The words of another map, read through its indexer, and an element of one in a loop's condition.</summary>
	public static int Words(SpanReturns words)
	{
		var sum = words.Count;
		for (var i = 0; i < words.Count; i++)
		{
			var word = words[i];
			sum = Mix(sum, word.Length);
			sum = Mix(sum, words.Tail(i).Length);
			sum = Mix(sum, words.IndexOf(word));
			sum = Mix(sum, words.Word(i).Length);
			sum = Mix(sum, $"<{words[i]}>".Length);
		}

		var first = words.Count > 0 ? words[0].Length : 0;
		var j = 0;
		while (j < first && words[0][j] != 'x')
			j++;
		sum = Mix(sum, j);
		return Mix(sum, words.IndexOf("swim"));
	}

	/// <summary>The numbers of a text, each a span that a local function returns as a slice of its parameter.</summary>
	public static int Numbers(string text)
	{
		var sum = 0;
		ReadOnlySpan<char> data = text;
		var at = 0;
		while (at < data.Length)
		{
			var number = Number(data, at);
			sum = Mix(sum, number.Length);
			sum = Mix(sum, Number(data, at).IsEmpty ? -1 : Number(data, at)[0]);
			at += number.Length + 1;
		}

		sum = Mix(sum, $"[{Head(data)}]".Length);
		return Mix(sum, Head(Number(data, 0)).Length);

		static ReadOnlySpan<char> Number(ReadOnlySpan<char> span, int start)
		{
			var end = start;
			while (end < span.Length && span[end] >= '0' && span[end] <= '9')
				end++;
			return end == start ? [] : span[start..end];
		}

		static ReadOnlySpan<char> Head(ReadOnlySpan<char> span) => span.Length > 2 ? span[..2] : span;
	}

	/// <summary>Spans that the arms of a switch expression give, and arms that call methods that return spans.</summary>
	public int Kinds(string text, int kind)
	{
		ReadOnlySpan<char> data = text;
		ReadOnlySpan<char> picked = kind switch
		{
			0 => data,
			1 => data[1..],
			2 when data.Length > 3 => data[..3],
			_ => [],
		};
		var sum = picked.Length;
		ReadOnlySpan<char> chosen = kind switch
		{
			0 => Skip(data),
			1 => Counted(data)[1..],
			_ => data.Trim(),
		};
		sum = Mix(sum, chosen.Length);
		var length = kind switch
		{
			0 => Skip(data).Length,
			1 => Counted(data).Trim().Length,
			_ => -1,
		};
		sum = Mix(sum, length);
		ReadOnlySpan<int> order = kind switch
		{
			0 => [1, 2, 3],
			_ => [3, 1],
		};
		foreach (var value in order)
			sum = Mix(sum, value);
		return Mix(sum, _calls);
	}

	/// <summary>A string argument with a side effect after a trimmed span, and a span cast from a slice of one that changes.</summary>
	public static int Detected(string text, int notation)
	{
		var sum = Bit(Detect(text, notation));
		Span<char> buffer = stackalloc char[8];
		var written = Math.Min(text.Length, 8);
		for (var i = 0; i < written; i++)
			buffer[i] = text[i];
		return Mix(sum, Width((ReadOnlySpan<char>)buffer[..written]));
	}

	private static bool Detect(ReadOnlySpan<char> text, int notation) => text.TrimStart().StartsWith(Header(notation), StringComparison.OrdinalIgnoreCase);

	private static int Width(ReadOnlySpan<char> text) => text.Length * 2 + text.IndexOf(' ');

	/// <summary>The searches of ranges of chars and of chars from the end, and whether a span is all white space.</summary>
	public static int Searched(string text)
	{
		var span = text.AsSpan();
		var sum = span.IndexOfAnyInRange('0', '9');
		sum = Mix(sum, span.IndexOfAnyExceptInRange('0', '9'));
		sum = Mix(sum, span.LastIndexOfAnyInRange('a', 'z'));
		sum = Mix(sum, span.LastIndexOfAnyExceptInRange('a', 'z'));
		sum = Mix(sum, Bit(span.ContainsAnyInRange('A', 'Z')));
		sum = Mix(sum, Bit(!span.ContainsAnyExceptInRange('0', '9')));
		sum = Mix(sum, span.IndexOfAnyInRange('z', 'a'));
		sum = Mix(sum, span.LastIndexOfAny('d', 'D'));
		sum = Mix(sum, span.LastIndexOfAny('1', '2', ' '));
		sum = Mix(sum, span.LastIndexOfAny("xyz"));
		sum = Mix(sum, Bit(span.IsWhiteSpace()));
		return Mix(sum, Bit(span[..Math.Min(1, span.Length)].IsWhiteSpace()));
	}

	/// <summary>Digits written into a span from the end and reversed, and ids written into a span with TryWrite.</summary>
	public static int Written(int value, int start, int end)
	{
		Span<char> whole = stackalloc char[12];
		var count = 0;
		while (true)
		{
			whole[count] = (char)('0' + value % 10);
			count++;
			value /= 10;
			if (value == 0)
				break;
		}

		whole[..count].Reverse();
		var sum = whole[..count].ToString().Length * 1000 + whole[0];
		Span<char> buffer = stackalloc char[10];
		var id = buffer.TryWrite(CultureInfo.InvariantCulture, $"L_{start}_{end}", out var length) ? buffer[..length].ToString() : "none";
		sum = Mix(sum, id.Length * 100 + id[id.Length - 1]);
		var fits = buffer.TryWrite($"g{start}", out var shortLength);
		sum = Mix(sum, Bit(fits) * 100 + shortLength);
		Span<char> small = stackalloc char[3];
		var ok = small.TryWrite(CultureInfo.InvariantCulture, $"{start}{end}", out var none);
		sum = Mix(sum, Bit(ok) * 100 + none);
		return Mix(sum, ok ? small[0] : 0);
	}

	/// <summary>Whether a span of the words' chars overlaps another, and where the second starts in the first.</summary>
	public int Overlapping(int first, int second)
	{
		var whole = _chars.AsSpan();
		var a = whole.Slice(_starts[first], _lengths[first]);
		var b = whole[_starts[second]..];
		var sum = Bit(a.Overlaps(b, out var offset)) * 100 + offset;
		sum = Mix(sum, Bit(b.Overlaps(a, out offset)) * 100 + offset);
		sum = Mix(sum, Bit(a.Overlaps(new char[4])));
		sum = Mix(sum, Bit(a.Overlaps(a[..0])));
		return Mix(sum, Bit(whole.Overlaps(a[(a.Length / 2)..], out offset)) * 100 + offset);
	}

	/// <summary>Contains of spans of strings and ints, and the comparisons of spans of bytes and ints.</summary>
	public static int Others(string name, int[] values)
	{
		string[] presets = ["walk", "build", "tour"];
		var sum = Bit(presets.AsSpan().Contains(name));
		ReadOnlySpan<string> members = ["a", "b", "a", name];
		for (var i = 0; i < members.Length; i++)
			sum = Mix(sum, Bit(members[..i].Contains(members[i])));
		sum = Mix(sum, Bit(values.AsSpan().Contains(3)) + 2 * Bit(values.AsSpan(1).Contains(values[0])));
		byte[] bytes = [0x89, 0x50, 0x4E, 0x47, 7];
		ReadOnlySpan<byte> signature = [0x89, 0x50, 0x4E];
		sum = Mix(sum, Bit(bytes.AsSpan().StartsWith(signature)) + 2 * Bit(bytes.AsSpan(1).StartsWith(signature)));
		ReadOnlySpan<byte> end = [0x47, 7];
		sum = Mix(sum, Bit(bytes.AsSpan().EndsWith(end)) + 2 * Bit(bytes.AsSpan(2, 2).SequenceEqual(bytes.AsSpan(2, 2))));
		sum = Mix(sum, bytes.AsSpan().IndexOf((byte)0x4E));
		ReadOnlySpan<int> head = [values.Length > 0 ? values[0] : 0];
		sum = Mix(sum, Bit(values.AsSpan().StartsWith(head)) + 2 * Bit(values.AsSpan().SequenceEqual(values)) + 4 * Bit(values.AsSpan().EndsWith(head)));
		return Mix(sum, Bit(members.Contains("b")) + 2 * Bit(members.Contains("z")));
	}

	public static int Probe()
	{
		var words = new SpanReturns("swim  lane x7 deep");
		var sum = Words(words);
		sum = Mix(sum, Words(new SpanReturns("")));
		sum = Mix(sum, Words(new SpanReturns("abc")));
		sum = Mix(sum, Numbers("12 345 x 6"));
		sum = Mix(sum, Numbers(""));
		sum = Mix(sum, words.Kinds(" swim", 0));
		sum = Mix(sum, words.Kinds(" swim", 1));
		sum = Mix(sum, words.Kinds("swim lane", 2));
		sum = Mix(sum, words.Kinds("ab", 2));
		sum = Mix(sum, words.Kinds("  ab ", 3));
		sum = Mix(sum, Detected("  EBNF rules", 0));
		sum = Mix(sum, Detected("abnf", 0));
		sum = Mix(sum, Detected("ab nf", 1));
		sum = Mix(sum, Searched("ab12cD 9"));
		sum = Mix(sum, Searched("2024"));
		sum = Mix(sum, Searched(" \t\n"));
		sum = Mix(sum, Searched(""));
		sum = Mix(sum, Written(1204, 3, 12));
		sum = Mix(sum, Written(0, 123, 45678));
		sum = Mix(sum, words.Overlapping(0, 1));
		sum = Mix(sum, words.Overlapping(2, 0));
		sum = Mix(sum, words.Overlapping(1, 1));
		sum = Mix(sum, Others("tour", [3, 4, 3]));
		return Mix(sum, Others("swim", [5]));
	}
}
