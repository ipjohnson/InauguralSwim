namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans over strings and over arrays passed to one method, to a method of two span parameters, to a ref struct's
/// constructor and through a public method, each of which takes a body per kind behind an entry, and to a virtual method
/// and a method of three span parameters, which take either kind in one body. Ref structs hold them in an auto-property
/// that a foreach reads and in a field that a method gives another kind, or take them in a primary constructor, and their
/// default holds the empty span. A sample the transpiler's tests run in every target.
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
		public override int Of(ReadOnlySpan<char> text) => Mix(text.StartsWith("ab") ? 1 : 0, text.Length > 1 ? text[1] : 0) + text[1..].ToString().Length + TextOf(text.Length).Length;

		// The runtime's textOf writes the ToString above, which a member of its name would hide in Dart.
		private static string TextOf(int length) => length > 3 ? "long" : "";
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

	/// <summary>The parts of a text between bars. MoveNext gives Current, an auto-property, a slice of the rest each time.</summary>
	private ref struct Parts
	{
		private ReadOnlySpan<char> _rest;
		private bool _done;

		public Parts(ReadOnlySpan<char> text)
		{
			_rest = text;
			Current = default;
		}

		public ReadOnlySpan<char> Current { get; private set; }

		public readonly ReadOnlySpan<char> Head => Current[..Math.Min(2, Current.Length)];

		public readonly ReadOnlySpan<char> Rest => _rest[..];

		public readonly Parts GetEnumerator() => this;

		public bool MoveNext()
		{
			if (_done)
				return false;
			var bar = _rest.IndexOf('|');
			_done = bar < 0;
			Current = _done ? _rest : _rest[..bar];
			_rest = _rest[(bar + 1)..];
			return true;
		}
	}

	/// <summary>The parts of a text that only strings reach.</summary>
	private ref struct TextParts
	{
		private ReadOnlySpan<char> _rest;

		public TextParts(ReadOnlySpan<char> text)
		{
			_rest = text;
			Current = default;
		}

		public ReadOnlySpan<char> Current { get; private set; }

		public readonly TextParts GetEnumerator() => this;

		public bool MoveNext()
		{
			var bar = this._rest.IndexOf('|');
			if (bar < 0)
				return false;
			this.Current = this._rest.Slice(0, bar);
			this._rest = this._rest.Slice(bar + 1);
			return true;
		}
	}

	/// <summary>A struct that reads the auto-property and the getters of the struct it holds, some where no local can be read before the statement.</summary>
	private ref struct Holder
	{
		private Parts _parts;

		public Holder(ReadOnlySpan<char> text) => _parts = new Parts(text);

		public int Until(ReadOnlySpan<char> end)
		{
			var sum = 0;
			while (_parts.MoveNext() && !_parts.Rest.StartsWith(end))
				sum = Mix(sum, this._parts.Current.Length + (this._parts.Current.EndsWith("d") ? 1 : 0));
			return sum;
		}
	}

	private static int Joined(ReadOnlySpan<char> text)
	{
		var sum = 0;
		foreach (var part in new Parts(text))
		{
			sum = Mix(sum, part.IsEmpty ? -1 : part[^1]);
			sum = Mix(sum, part.TrimStart("ab").Length + part.ToString().Length);
			sum = Mix(sum, Words(part));
		}

		var parts = new Parts(text);
		while (parts.MoveNext())
			sum = Mix(Mix(sum, parts.Current.IndexOf('b')), parts.Head.Length > 0 ? parts.Head[0] : 0);
		return sum;
	}

	/// <summary>A place in a text that a method moves to another text, over a string or over an array.</summary>
	private ref struct Cursor
	{
		private ReadOnlySpan<char> _text;
		private readonly ReadOnlySpan<char> _first;
		private int _at;

		public Cursor(ReadOnlySpan<char> text)
		{
			_text = text;
			_first = text;
		}

		public bool Reset(ReadOnlySpan<char> text)
		{
			_text = text;
			_at = 0;
			return true;
		}

		public int Around(ReadOnlySpan<char> next)
		{
			var sum = Mix(_text[0], _text.IndexOf('c'));
			Reset(next);
			sum = Mix(Mix(sum, _text[0]), _text.IndexOf('c'));
			return Mix(sum, _text.ToString().Length + (_text.StartsWith("ab") ? 1 : 0));
		}

		public int InOneStatement(ReadOnlySpan<char> next) => _text.StartsWith("xb") && Reset(next) && _text.StartsWith("ab") ? 1 : 2;

		public readonly int Size() => this._first.Length;

		public readonly int Bar() => this._first.IndexOf('c');

		public int Step() => ++_at;

		public int Stepped(ReadOnlySpan<char> text)
		{
			var sum = Pair(Step(), text[_at..].Trim(' '));
			return Mix(sum, Pair(Step(), text[_at..].TrimEnd()));
		}

		private static int Pair(int first, ReadOnlySpan<char> second) => Mix(Mix(first, second.Length), second.Length > 0 ? second[0] : 0);
	}

	/// <summary>A readonly span field that receives both kinds, which each method reads in its own way.</summary>
	private ref struct Tally
	{
		private readonly ReadOnlySpan<char> _text;
		private int _at;

		public Tally(ReadOnlySpan<char> text) => _text = text;

		public readonly bool IsEmpty() => _text.Length == 0;

		public int Count(char c)
		{
			var count = 0;
			while (_at < _text.Length)
			{
				if (_text[_at] == c)
					count++;
				_at++;
			}

			return count;
		}

		public readonly int Find(char c) => _text.IndexOf(c);

		public readonly string Text() => _text.ToString();
	}

	/// <summary>A readonly span field that only arrays reach.</summary>
	private readonly ref struct ArrayTally
	{
		private readonly ReadOnlySpan<char> _chars;

		public ArrayTally(ReadOnlySpan<char> chars) => _chars = chars;

		public int Find(char c) => _chars.IndexOf(c);

		public string Text() => _chars.ToString();
	}

	/// <summary>The first char of a text, taken by a primary constructor that another's initializer calls.</summary>
	private readonly ref struct Leading(ReadOnlySpan<char> text)
	{
		private readonly ReadOnlySpan<char> _text = text;

		public int First() => _text.Length > 0 ? _text[0] : -1;
	}

	/// <summary>
	/// A primary constructor whose span parameter receives both kinds, from new and from two constructors that call it, and
	/// whose initializers trim it, slice it and pass it on.
	/// </summary>
	private ref struct Marks(ReadOnlySpan<char> text, int skipped)
	{
		private readonly ReadOnlySpan<char> _text = text.TrimStart();
		private readonly Leading _leading = new(text);
		private readonly int _bars = Bars(text);
		private int _at;

		public Marks(ReadOnlySpan<char> text)
			: this(text, 0)
		{
		}

		public Marks(string text, char first)
			: this(text.AsSpan(1), text[0] == first ? 1 : 0)
		{
		}

		public ReadOnlySpan<char> Skipped { get; } = text[..skipped];

		public int Next() => _at < _text.Length ? _text[_at++] : -1;

		public readonly int Sum() => Mix(Mix(_bars, _leading.First()), Mix(Skipped.Length, Skipped.IndexOf('|')));

		private static int Bars(ReadOnlySpan<char> text)
		{
			var count = 0;
			foreach (var c in text)
				count += c == '|' ? 1 : 0;
			return count;
		}
	}

	/// <summary>A base whose primary constructor receives an array from new and a string from a derived class's base call.</summary>
	private class Sized(ReadOnlySpan<char> text)
	{
		public int Size { get; } = text.Length + text.IndexOf('a');
	}

	private sealed class Named(string name) : Sized(name)
	{
		public string Name { get; } = name;
	}

	private static int Marked(Marks marks)
	{
		var sum = marks.Sum();
		for (var next = marks.Next(); next >= 0; next = marks.Next())
			sum = Mix(sum, next);
		return sum;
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

	/// <summary>An auto-property of a ref struct that holds spans of both kinds, which foreach and a loop over MoveNext read, and one that holds only strings.</summary>
	public static int ProbeSpanAutoProperty()
	{
		char[] chars = ['a', ' ', 'c', '|', '|', 'b', 'd'];
		var sum = Joined("ab|c d||ef");
		sum = Mix(sum, Joined(chars));
		foreach (var part in new TextParts("one|two three|four"))
			sum = Mix(Mix(sum, part.Length), part[0] + part.IndexOf('t'));
		sum = Mix(sum, new Holder("ab|c d||ef").Until("ef"));
		return Mix(sum, new Holder(chars).Until("bd"));
	}

	/// <summary>A span field that a method moves from a string to an array and back, inside a method that reads it before and after.</summary>
	public static int ProbeSpanFieldOfAnotherKind()
	{
		char[] chars = ['a', 'b', 'c'];
		var cursor = new Cursor("xbyc");
		var sum = Mix(cursor.InOneStatement(chars), cursor.Around("zc"));
		sum = Mix(sum, cursor.Around(chars));
		sum = Mix(sum, cursor.Around("abc"));
		var other = new Cursor(chars);
		sum = Mix(sum, other.Around("xb"));
		sum = Mix(sum, other.InOneStatement(chars));
		return Mix(Mix(sum, cursor.Size() + cursor.Bar()), other.Size() + other.Bar());
	}

	/// <summary>
	/// The members of a default ref struct whose span field holds both kinds, only strings or only arrays: ones that read
	/// its length, loop over it, search it, slice it and make a string of it.
	/// </summary>
	public static int ProbeDefaultRefStruct()
	{
		char[] chars = ['a', 'c'];
		Tally both = default;
		var sum = Mix(both.IsEmpty() ? 1 : 0, both.Count('a'));
		sum = Mix(Mix(sum, both.Find('a')), both.Text().Length);
		sum = Mix(Mix(sum, new Tally("banana").Count('a')), new Tally(chars).Count('a'));
		Lexer lexer = default;
		sum = Mix(sum, lexer.Next(out _, out var length) ? 1 : length);
		sum = Mix(Mix(sum, lexer.Word(0, 0).Length), lexer.Source.Length + new Reader(lexer).Tail(0).Length);
		Parts parts = default;
		sum = Mix(Mix(sum, parts.Head.Length), parts.MoveNext() ? parts.Current.Length : 5);
		Cursor cursor = default;
		sum = Mix(Mix(sum, cursor.Size()), cursor.Bar());
		sum = Mix(sum, cursor.InOneStatement(chars));
		TextParts texts = default;
		sum = Mix(sum, texts.MoveNext() ? 1 : texts.Current.ToString().Length);
		ArrayTally arrays = default;
		sum = Mix(Mix(sum, arrays.Find('c')), arrays.Text().Length);
		return Mix(sum, new ArrayTally(chars).Find('c'));
	}

	/// <summary>Primary constructors that receive both kinds, from new, from an initializer, from another constructor and from a derived class's.</summary>
	public static int ProbePrimaryConstructorOfBothKinds()
	{
		char[] chars = [' ', '|', 'a', '|', ' '];
		var sum = Marked(new Marks("  x|y"));
		sum = Mix(sum, Marked(new Marks(chars)));
		sum = Mix(sum, Marked(new Marks(chars.AsSpan(1), 2)));
		sum = Mix(sum, Marked(new Marks("|b|c", '|')));
		sum = Mix(sum, Marked(default));
		var named = new Named("ab ");
		return Mix(Mix(sum, new Sized(chars).Size), named.Size + named.Name.Length);
	}

	/// <summary>An argument with a side effect that a later argument, a trimmed slice, depends on, in each body of a method of both kinds.</summary>
	public static int ProbeSideEffectBeforeSpan()
	{
		char[] chars = ['p', 'q', ' ', 'r', ' ', 's', ' '];
		var cursor = new Cursor("-");
		var sum = cursor.Stepped("a  b c ");
		return Mix(sum, cursor.Stepped(chars));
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
