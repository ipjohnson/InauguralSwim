namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans over strings and over arrays passed to one method, to a method of two span parameters, to a ref struct's
/// constructor and through a public method, each of which takes a body per kind behind an entry, and to a virtual method
/// and a method of three span parameters, which take either kind in one body, as a sample the transpiler's tests run in
/// every target.
/// </summary>
internal static class TextAndArraySpans
{
	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Score(ReadOnlySpan<char> text)
	{
		var sum = 0;
		var rest = text;
		while (rest.Length > 0 && rest[0] == ' ')
			rest = rest[1..];
		foreach (var c in rest)
			sum = Mix(sum, c);
		if (rest.StartsWith("--"))
			sum = Mix(sum, 1);
		sum = Mix(sum, Words(rest));
		sum = Mix(sum, Hashed(rest));
		var head = rest.Length > 2 ? rest[..2] : rest;
		sum = Mix(sum, head.Length > 0 ? head[^1] : 0);
		return Mix(sum, new string(rest[..Math.Min(3, rest.Length)]).Length);

		static int Hashed(ReadOnlySpan<char> part) => part.Length == 0 ? 0 : Mix(part[^1], Hashed(part[1..]));
	}

	private static int Words(ReadOnlySpan<char> text)
	{
		var count = 0;
		while (text.Length > 0)
		{
			var at = text.IndexOf(' ');
			if (at != 0)
				count++;
			if (at < 0)
				break;
			text = text[(at + 1)..];
		}

		return count;
	}

	private static int Common(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
	{
		var count = 0;
		while (count < left.Length && count < right.Length && left[count] == right[count])
			count++;
		return Mix(count, left.EndsWith(right) ? 1 : 0);
	}

	private static int Three(ReadOnlySpan<char> first, ReadOnlySpan<char> second, ReadOnlySpan<char> third)
	{
		var trimmed = third.TrimEnd('c');
		return Mix(Mix(first.IndexOf(second), trimmed.Length), first.Length > 0 ? first[0] : 0) + second.ToString().Length;
	}

	private abstract class Measure
	{
		public abstract int Of(ReadOnlySpan<char> text);
	}

	private sealed class Starts : Measure
	{
		public override int Of(ReadOnlySpan<char> text) => Mix(text.StartsWith("ab") ? 1 : 0, text.Length > 1 ? text[1] : 0) + text[1..].ToString().Length;
	}

	private ref struct Lexer
	{
		private readonly ReadOnlySpan<char> _text;
		private int _at;

		public Lexer(ReadOnlySpan<char> text) => _text = text;

		public bool Next(out int start, out int length)
		{
			while (_at < _text.Length && _text[_at] == ' ')
				_at++;
			start = _at;
			while (_at < _text.Length && _text[_at] != ' ')
				_at++;
			length = _at - start;
			return length > 0;
		}

		public readonly string Word(int start, int length) => _text.Slice(start, length).ToString();

		public readonly bool IsKeyword(int start, int length) => _text.Slice(start, length).SequenceEqual("let");

		public readonly ReadOnlySpan<char> Token(int start, int length) => _text.Slice(start, length);

		public readonly ReadOnlySpan<char> Source => _text;
	}

	private ref struct Reader
	{
		private readonly Lexer _lexer;

		public Reader(Lexer lexer) => _lexer = lexer;

		public readonly ReadOnlySpan<char> Tail(int start) => _lexer.Source[start..].TrimEnd(" \t");
	}

	private static int Lex(ReadOnlySpan<char> source)
	{
		var lexer = new Lexer(source);
		var sum = 0;
		while (lexer.Next(out var start, out var length))
		{
			sum = Mix(Mix(sum, lexer.Word(start, length).Length), lexer.IsKeyword(start, length) ? 7 : start);
			var token = lexer.Token(start, length);
			sum = Mix(Mix(sum, token[0]), token.IndexOf('t') + new string(token).Length);
		}

		var tail = new Reader(lexer).Tail(source.Length / 2);
		return Mix(sum, tail.Length + (tail.Length > 0 ? tail[0] : 0));
	}

	/// <summary>Spans over strings and over arrays into one method, which forwards them to another and to a local function.</summary>
	public static int ProbeOneMethodOfBothKinds()
	{
		char[] chars = ['-', '-', 'a', ' ', 'b', 'c'];
		var sum = Score("  --x yz");
		sum = Mix(sum, Score(chars));
		sum = Mix(sum, Score(chars.AsSpan(2)));
		return Mix(sum, Score("plain".AsSpan(1, 3)));
	}

	/// <summary>Each pair of kinds into a method of two span parameters, and both kinds into a method of three and a virtual method.</summary>
	public static int ProbeTwoSpanParameters()
	{
		char[] chars = ['a', 'b', 'c', 'a', 'b'];
		var text = "abcab";
		var sum = Common(text, chars);
		sum = Mix(sum, Common(chars, "ab"));
		sum = Mix(sum, Common(text.AsSpan(1), text));
		sum = Mix(sum, Common(chars.AsSpan(3), chars));
		sum = Mix(sum, Three(text, chars.AsSpan(1, 2), "x"));
		sum = Mix(sum, Three(chars, "ca", chars));
		Measure measure = new Starts();
		sum = Mix(sum, measure.Of(text));
		return Mix(sum, measure.Of(chars));
	}

	/// <summary>A ref struct whose span field receives spans over strings and over arrays, which its methods read.</summary>
	public static int ProbeRefStructOfBothKinds()
	{
		char[] chars = ['l', 'e', 't', ' ', 'x', ' ', ' ', 'y', 'z'];
		var sum = Lex("let a  = bc");
		sum = Mix(sum, Lex(chars));
		return Mix(sum, Lex(chars.AsSpan(4)));
	}

	/// <summary>A public method, whose entry a caller outside the run may call with either kind, called with both.</summary>
	public static int ProbePublicSpanMethod()
	{
		char[] chars = ['x', 'y', ',', 'z'];
		var sum = PublicSpans.Fields("a,bc,,d");
		sum = Mix(sum, PublicSpans.Fields(chars));
		return Mix(sum, PublicSpans.Fields(chars.AsSpan(1)));
	}
}

/// <summary>A public type whose public method takes a span of chars, which keeps its name as the entry.</summary>
public static class PublicSpans
{
	public static int Fields(ReadOnlySpan<char> text)
	{
		var sum = 1;
		foreach (var range in text.Split(','))
			sum = unchecked((sum * 31) + text[range].Length);
		return sum;
	}
}
