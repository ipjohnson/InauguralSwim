namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans over strings passed to methods, a constructor, overrides and a local function of the sources, through locals,
/// slices, Trim and a returned span, which take the string, its offset and its length, and a method that receives spans
/// over strings and over arrays, which keeps the array, as a sample the transpiler's tests run in every target.
/// </summary>
internal static class TextSpanParameters
{
	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Digits(ReadOnlySpan<char> text)
	{
		var value = 0;
		foreach (var c in text)
		{
			if (char.IsAsciiDigit(c))
				value = (value * 10) + (c - '0');
		}

		return value;
	}

	private static ReadOnlySpan<char> Word(ReadOnlySpan<char> text)
	{
		var end = text.IndexOf(' ');
		if (end < 0)
			return text;
		return text[..end];
	}

	private static ReadOnlySpan<char> Unquoted(ReadOnlySpan<char> text) => text.Trim('"');

	private static int Count(ReadOnlySpan<char> text, char c)
	{
		var at = text.IndexOf(c);
		return at < 0 ? 0 : 1 + Count(text[(at + 1)..], c);
	}

	private static string Rest(ReadOnlySpan<char> text)
	{
		while (text.Length > 0 && text[0] == '-')
			text = text[1..];
		return text.ToString();
	}

	private static string Joined(ReadOnlySpan<char> first, ReadOnlySpan<char> second = default) => new string(first) + "|" + second.ToString();

	private abstract class Reader
	{
		public abstract int Read(ReadOnlySpan<char> text);
	}

	private sealed class Counter : Reader
	{
		public override int Read(ReadOnlySpan<char> text) => text.Length;
	}

	private sealed class Summer : Reader
	{
		public override int Read(ReadOnlySpan<char> text)
		{
			var sum = 0;
			for (var i = 0; i < text.Length; i++)
				sum += text[i];
			return sum;
		}
	}

	private sealed class Token
	{
		public Token(ReadOnlySpan<char> text, int skip)
		{
			var part = text[skip..].Trim();
			Text = part.ToString();
		}

		public string Text { get; }
	}

	/// <summary>Spans over strings through locals, slices, Trim, returned spans, overrides, a constructor and a local function.</summary>
	public static int ProbeTextSpanParameters()
	{
		var line = "  item 42 -- \"done\"  ";
		ReadOnlySpan<char> span = line;
		var trimmed = span.Trim();
		var word = Word(trimmed);
		var sum = Digits(trimmed[5..]);
		sum = Mix(sum, word.Length);
		sum = Mix(sum, Count(line, ' '));
		sum = Mix(sum, Rest(trimmed[8..]).Length);
		sum = Mix(sum, Joined(word, "x".AsSpan()).Length);
		sum = Mix(sum, Joined(trimmed.Slice(5, 2))[0]);
		sum = Mix(sum, Unquoted(trimmed[11..]).Length);
		sum = Mix(sum, Word(Unquoted(" \"a b\" ".AsSpan().Trim()))[0]);
		Reader[] readers = [new Counter(), new Summer()];
		foreach (var reader in readers)
			sum = Mix(sum, reader.Read(word));
		sum = Mix(sum, new Token(line.AsSpan(1, 12), 2).Text.Length);
		ReadOnlySpan<char> later;
		later = span[2..6];
		sum = Mix(sum, Dashes(later) + Dashes(line.AsSpan(9)));
		return Mix(sum, Rest(later).Length);

		static int Dashes(ReadOnlySpan<char> text) => text.IndexOf("--");
	}

	private static int Vowels(ReadOnlySpan<char> text)
	{
		var count = 0;
		foreach (var c in text)
		{
			if (c is 'a' or 'e' or 'i' or 'o' or 'u')
				count++;
		}

		return Mix(count, text.Length);
	}

	/// <summary>A method that receives spans over strings and over arrays, which keeps the array and copies each string.</summary>
	public static int ProbeTextAndArraySpanParameter()
	{
		char[] chars = ['q', 'u', 'i', 'e', 't'];
		var sum = Vowels("one two");
		sum = Mix(sum, Vowels(chars));
		return Mix(sum, Vowels(chars.AsSpan(1, 3)));
	}
}
