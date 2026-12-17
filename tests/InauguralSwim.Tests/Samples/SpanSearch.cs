namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Strings as spans and the members of MemoryExtensions that SplashTheMusical's lexers call on them, as a sample the
/// transpiler's tests run in every target.
/// </summary>
internal sealed class SpanSearch
{
	private readonly string _source;

	public SpanSearch(string source) => _source = source;

	public static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static int Bit(bool value) => value ? 1 : 0;

	public static string Upper(string text) => text.ToUpperInvariant();

	private static ReadOnlySpan<char> Stops => " sw";

	public static string? Maybe(int pick) => pick > 0 ? "maybe" : null;

	/// <summary>A lexer's rule: a keyword of either case at the start of the rest, followed by a char that is not a letter.</summary>
	public static bool Keyword(ReadOnlySpan<char> rest, string keyword) =>
		rest.StartsWith(keyword, StringComparison.OrdinalIgnoreCase) && (rest.Length == keyword.Length || !char.IsAsciiLetter(rest[keyword.Length]));

	public static int Length(ReadOnlySpan<char> text) => text.Length;

	public static int Words(ReadOnlySpan<char> text)
	{
		var count = 0;
		var rest = text.Trim();
		while (!rest.IsEmpty)
		{
			var space = rest.IndexOfAny(' ', '\t');
			if (space < 0)
				return count + 1;
			count++;
			rest = rest[space..].TrimStart();
		}

		return count;
	}

	/// <summary>A string that is a name, a field, a constant, a call and a slice of a string, each as a span argument.</summary>
	public int Passed(string text)
	{
		var sum = Length(text);
		sum = Mix(sum, Length(_source));
		sum = Mix(sum, Length("constant"));
		sum = Mix(sum, Length(Upper(text)));
		sum = Mix(sum, Length(text.AsSpan()));
		sum = Mix(sum, Length(text.AsSpan(2)));
		sum = Mix(sum, Length(text.AsSpan(1, 3)));
		sum = Mix(sum, Length(_source.AsSpan()[1..^1]));
		sum = Mix(sum, Length(Maybe(0)));
		sum = Mix(sum, Length(Maybe(1)));
		sum = Mix(sum, Bit(Keyword(text, "SWIM")) + 2 * Bit(Keyword(_source, "swim")));
		return Mix(sum, Words(_source));
	}

	public static int Compared(string text, string value)
	{
		var span = text.AsSpan();
		var sum = Bit(span.StartsWith(value));
		sum = Mix(sum, Bit(span.StartsWith(value, StringComparison.Ordinal)));
		sum = Mix(sum, Bit(span.StartsWith(value, StringComparison.OrdinalIgnoreCase)));
		sum = Mix(sum, Bit(span.StartsWith('s')));
		sum = Mix(sum, Bit(span.EndsWith(value)));
		sum = Mix(sum, Bit(span.EndsWith(value, StringComparison.OrdinalIgnoreCase)));
		sum = Mix(sum, Bit(span.EndsWith('m')));
		sum = Mix(sum, Bit(span.SequenceEqual(value)));
		sum = Mix(sum, Bit(span.Equals(value, StringComparison.Ordinal)));
		sum = Mix(sum, Bit(span.Equals(value, StringComparison.OrdinalIgnoreCase)));
		sum = Mix(sum, span.IndexOf(value));
		sum = Mix(sum, span.IndexOf(value, StringComparison.OrdinalIgnoreCase));
		sum = Mix(sum, span.LastIndexOf('m'));
		sum = Mix(sum, span.LastIndexOf(value));
		sum = Mix(sum, span.LastIndexOf(value, StringComparison.OrdinalIgnoreCase));
		sum = Mix(sum, Bit(span.Contains('w')));
		sum = Mix(sum, Bit(span.Contains(value, StringComparison.Ordinal)));
		sum = Mix(sum, Bit(span.Contains(value, StringComparison.OrdinalIgnoreCase)));
		return Mix(sum, span.Count(value) * 10 + span.Count('m'));
	}

	public static int Found(string text)
	{
		ReadOnlySpan<char> span = text;
		var sum = span.IndexOfAny('m', 'w');
		sum = Mix(sum, span.IndexOfAny('x', 'i', 'm'));
		sum = Mix(sum, span.IndexOfAny("mi"));
		sum = Mix(sum, span.IndexOfAnyExcept(' '));
		sum = Mix(sum, span.IndexOfAnyExcept(' ', 's'));
		sum = Mix(sum, span.IndexOfAnyExcept(' ', 's', 'w'));
		sum = Mix(sum, span.IndexOfAnyExcept(" sw"));
		sum = Mix(sum, span.IndexOfAnyExcept(Stops) * 10 + Stops.Length);
		sum = Mix(sum, Bit(span.ContainsAny('x', 'y')));
		sum = Mix(sum, Bit(span.ContainsAny('x', 'y', 'm')));
		sum = Mix(sum, Bit(span.ContainsAny("qi")));
		sum = Mix(sum, Bit(span.ContainsAnyExcept(' ')));
		sum = Mix(sum, Bit(span.ContainsAnyExcept(' ', 's')));
		sum = Mix(sum, Bit(span.ContainsAnyExcept(' ', 's', 'w')));
		return Mix(sum, Bit(span.ContainsAnyExcept("swim ")));
	}

	public static int Trimmed(string text)
	{
		var whole = text.AsSpan().Trim();
		var sum = whole.Length;
		sum = Mix(sum, text.AsSpan().TrimStart().Length);
		sum = Mix(sum, text.AsSpan().TrimEnd().Length);
		var dashes = whole.Trim('-');
		sum = Mix(sum, dashes.Length);
		sum = Mix(sum, whole.TrimStart('-').Length);
		sum = Mix(sum, whole.TrimEnd('-').Length);
		sum = Mix(sum, whole.Trim("-+").Length);
		sum = Mix(sum, whole.TrimStart("-+").Length);
		sum = Mix(sum, whole.TrimEnd("-+").Length);
		if (dashes.Trim().SequenceEqual("swim"))
			sum = Mix(sum, 7);
		return Mix(sum, text.AsSpan(1).TrimEnd().Length);
	}

	public static int Probe()
	{
		var search = new SpanSearch("Swim lanes ");
		var sum = search.Passed("swimming");
		sum = Mix(sum, Compared("swimswim", "swim"));
		sum = Mix(sum, Compared("Swimswim", "SWIM"));
		sum = Mix(sum, Compared("swim", ""));
		sum = Mix(sum, Compared("Straſe", "STRASE"));
		sum = Mix(sum, Found("  swim"));
		sum = Mix(sum, Found("swim"));
		sum = Mix(sum, Trimmed(" \t--swim-+ "));
		sum = Mix(sum, Trimmed("+-"));
		return Mix(sum, new SpanSearch("xyz").Passed("abcd"));
	}
}
