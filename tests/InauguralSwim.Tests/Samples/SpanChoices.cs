using System.Buffers;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// SearchValues of chars, spans of conditional expressions, and calls that return spans on the right of &amp;&amp; and ||,
/// in a branch of a conditional and after arguments that are spans, as SplashTheMusical's lexers and writers write them,
/// as a sample the transpiler's tests run in every target.
/// </summary>
internal sealed class SpanChoices
{
	private static readonly SearchValues<char> Digits = SearchValues.Create("0123456789");
	private static readonly SearchValues<char> LineEnds = SearchValues.Create(['\n', '\r', (char)0x2028, (char)0x2029]);
	private static readonly SearchValues<char> Escapes = SearchValues.Create(Escaped("&<>\r"));
	private readonly SearchValues<char> _stops;
	private int _calls;

	public SpanChoices(string stops)
	{
		_stops = SearchValues.Create(stops.AsSpan());
	}

	public string Name { get; init; } = "";

	public int Width { get; init; }

	public static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static int Bit(bool value) => value ? 1 : 0;

	/// <summary>The chars a writer escapes and every char it rejects, as STM's SvgWriter makes its sets.</summary>
	private static string Escaped(string markup) => markup + "\u0000\u0001";

	/// <summary>The rest of a span after its leading spaces, a slice of its parameter.</summary>
	private static ReadOnlySpan<char> Skip(ReadOnlySpan<char> text)
	{
		var at = 0;
		while (at < text.Length && text[at] == ' ')
			at++;
		return text[at..];
	}

	/// <summary>A span with its quotes taken off, or the span when it has none, as a conditional of slices of the parameter.</summary>
	private static ReadOnlySpan<char> Unquote(ReadOnlySpan<char> text) => text.Length >= 2 && text[0] == '"' ? text[1..^1] : text;

	private ReadOnlySpan<char> Counted(ReadOnlySpan<char> text)
	{
		_calls++;
		return text;
	}

	private static int Sum(ReadOnlySpan<char> first, ReadOnlySpan<char> second) => first.Length * 10 + second.Length;

	private static (int Length, int Head) Ends(ReadOnlySpan<char> text) => (text.Length, text.IsEmpty ? -1 : text[0]);

	public static int Searched(ReadOnlySpan<char> text, SearchValues<char> values)
	{
		var sum = text.IndexOfAny(values);
		sum = Mix(sum, text.IndexOfAnyExcept(values));
		sum = Mix(sum, text.LastIndexOfAny(values));
		sum = Mix(sum, text.LastIndexOfAnyExcept(values));
		sum = Mix(sum, Bit(text.ContainsAny(values)));
		sum = Mix(sum, Bit(text.ContainsAnyExcept(values)));
		return Mix(sum, Bit(values.Contains('7')) + 2 * Bit(values.Contains('\u2028')) + 4 * Bit(values.Contains('\u00E9')));
	}

	/// <summary>The lines of a text, each a conditional span of the rest, with whether each holds a stop.</summary>
	public int Lines(string text)
	{
		var sum = 0;
		ReadOnlySpan<char> rest = text;
		while (true)
		{
			var end = rest.IndexOfAny(LineEnds);
			var line = end < 0 ? rest : rest[..end];
			sum = Mix(sum, line.Length * 2 + Bit(line.ContainsAny(_stops)));
			if (end < 0)
				return sum;
			rest = end + 1 < rest.Length ? rest[(end + 1)..] : default;
		}
	}

	public static int Chosen(string text, int comma)
	{
		var span = text.AsSpan();
		var part = (comma < 0 ? span : span[..comma]).Trim(" \t");
		var sum = part.Length;
		var number = text.EndsWith("px", StringComparison.Ordinal) ? span[..^2] : text.Length > 3 ? span[1..] : [];
		sum = Mix(sum, number.Length);
		var tail = comma < 0 ? default : span[(comma + 1)..];
		sum = Mix(sum, tail.Length);
		sum = Mix(sum, Unquote(text).Length);
		sum = Mix(sum, Unquote(comma > 0 ? span[comma..] : "\"swim\"").Length);
		var skipped = comma > 1 ? Skip(span[comma..]) : span;
		sum = Mix(sum, skipped.Length);
		var digits = text.StartsWith('@') ? text.AsSpan(1) : text.AsSpan();
		return Mix(sum, digits.IndexOfAnyExcept(Digits));
	}

	/// <summary>Calls that return spans where C# evaluates them only when the operator or the branch before them says.</summary>
	public int Guarded(string text, bool first)
	{
		var sum = Bit(text.Length > 0 && Skip(text).Length == text.Length);
		sum = Mix(sum, Bit(first || Counted(text).IsEmpty));
		sum = Mix(sum, first ? Counted(text).Length : -1);
		sum = Mix(sum, first ? Skip(text).ToString().Length : 0);
		var chosen = first ? Counted(text) : Skip(text);
		sum = Mix(sum, chosen.Length);
		if (!first && !Counted(text).Trim().IsEmpty)
			sum = Mix(sum, 3);
		sum = Mix(sum, Sum(text.AsSpan(), Counted(text)));
		sum = Mix(sum, new SpanChoices("x") { Name = text, Width = Skip(text).Length }.Width);
		sum = Mix(sum, Bit(first && new SpanChoices("y") { Width = text.Length }.Width > 4));
		string? held = null;
		held ??= Skip(text).ToString();
		held ??= Counted(text).ToString();
		sum = Mix(sum, held.Length);
		var (length, head) = Ends(Skip(text));
		sum = Mix(sum, length * 1000 + head);
		var at = text.Length / 2;
		sum = Mix(sum, Bit(text.Length < 2 || text.AsSpan()[..at].SequenceEqual(Skip(text.AsSpan(at)))));
		return Mix(sum, _calls);
	}

	public static int Probe()
	{
		var choices = new SpanChoices(";#");
		var sum = Searched("a1b22c", Digits);
		sum = Mix(sum, Searched("12345", Digits));
		sum = Mix(sum, Searched("", Digits));
		sum = Mix(sum, Searched("x\u2028y", LineEnds));
		sum = Mix(sum, Searched("\u00E9;#", SearchValues.Create("\u00E9;")));
		sum = Mix(sum, Searched("a<b\u0001", Escapes));
		sum = Mix(sum, choices.Lines("one;\ntwo\r\nthree#\u2029"));
		sum = Mix(sum, choices.Lines("solo"));
		sum = Mix(sum, Chosen(" ab , cd ", 4));
		sum = Mix(sum, Chosen("12px", -1));
		sum = Mix(sum, Chosen("\"q\"", 1));
		sum = Mix(sum, Chosen("@123x", 2));
		sum = Mix(sum, choices.Guarded("  lane", first: true));
		sum = Mix(sum, choices.Guarded("lane", first: false));
		return Mix(sum, choices.Guarded("", first: false));
	}
}
