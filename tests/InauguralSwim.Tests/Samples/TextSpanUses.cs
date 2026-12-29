using System.Buffers;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans over strings in each place that takes a span: an out and a ref parameter, a local passed as one, a returned
/// tuple, a switch expression, a pattern, <c>??</c>, the parts of Split, a static property, a string field, a memory, a
/// delegate, a handler's hole, and the members of .NET that read a span. Each reads the string and copies none. A sample the transpiler's tests run in every target.
/// </summary>
internal static class TextSpanUses
{
	private static ReadOnlySpan<char> Marks => ";:";

	private static readonly SearchValues<char> Stops = SearchValues.Create(Marks);

	private delegate int Reading(ReadOnlySpan<char> text);

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Hash(ReadOnlySpan<char> text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>The name and, as an out span, the value of <c>name:value</c>. An out span over strings alone.</summary>
	private static bool Entry(ReadOnlySpan<char> line, out ReadOnlySpan<char> name, out ReadOnlySpan<char> value)
	{
		var colon = line.IndexOf(':');
		if (colon < 0)
		{
			name = line;
			value = default;
			return false;
		}

		name = line[..colon].Trim();
		value = line[(colon + 1)..].Trim();
		return value.Length > 0;
	}

	/// <summary>The next word of a ref span over strings alone, which it takes off the front.</summary>
	private static int Word(ref ReadOnlySpan<char> rest)
	{
		rest = rest.TrimStart();
		var space = rest.IndexOf(' ');
		var word = space < 0 ? rest : rest[..space];
		rest = space < 0 ? "" : rest[(space + 1)..];
		return Hash(word);
	}

	/// <summary>A parameter by value that the method passes on by ref.</summary>
	private static int Words(ReadOnlySpan<char> text)
	{
		var sum = 0;
		while (text.Length > 0)
			sum = Mix(sum, Word(ref text));
		return sum;
	}

	private static int Outs()
	{
		var line = " width : 40px ";
		var sum = Entry(line, out var name, out var value) ? Mix(Hash(name), Hash(value)) : 0;
		sum = Mix(sum, Entry("plain", out name, out _) ? 1 : Hash(name));
		ReadOnlySpan<char> held = line.AsSpan(3);
		sum = Mix(sum, Entry("a:b", out _, out held) ? Hash(held) : 0);
		held = line;
		sum = Mix(sum, Word(ref held));
		sum = Mix(sum, new string(held).Length);
		return Mix(sum, Words(" one two  three"));
	}

	/// <summary>An out span and a ref span that hold a string from one caller and an array from another.</summary>
	private static bool Either(ReadOnlySpan<char> text, bool first, out ReadOnlySpan<char> half)
	{
		half = first ? text[..(text.Length / 2)] : text[(text.Length / 2)..];
		return half.Length > 0;
	}

	private static int Skip(ref ReadOnlySpan<char> text, char c)
	{
		var count = 0;
		while (text.Length > 0 && text[0] == c)
		{
			text = text[1..];
			count++;
		}

		return count;
	}

	private static int Eithers(string text)
	{
		var chars = text.ToCharArray();
		var sum = Either(text, true, out var half) ? Hash(half) : 0;
		sum = Mix(sum, Either(chars, false, out half) ? Hash(half) : 0);
		sum = Mix(sum, half.StartsWith("--") ? 1 : 0);
		sum = Mix(sum, half.SequenceEqual(text.AsSpan(text.Length / 2)) ? 1 : 0);
		ReadOnlySpan<char> rest = text;
		sum = Mix(sum, Skip(ref rest, '-'));
		sum = Mix(sum, Hash(rest));
		rest = chars;
		sum = Mix(sum, Skip(ref rest, '-'));
		return Mix(sum, new string(rest).Length + half.ToString().Length);
	}

	/// <summary>A span of one of two parameters, which the method returns with its string.</summary>
	private static ReadOnlySpan<char> Longer(ReadOnlySpan<char> left, ReadOnlySpan<char> right) => left.Length >= right.Length ? left : right;

	private static ReadOnlySpan<char> Unit(ReadOnlySpan<char> text, string missing)
	{
		for (var i = 0; i < text.Length; i++)
		{
			if (!char.IsAsciiDigit(text[i]))
				return text[i..];
		}

		return missing;
	}

	/// <summary>A member of a family, each of which returns a span with what it views.</summary>
	private class Label(string text, string other)
	{
		protected string Text { get; } = text;

		protected string Other { get; } = other;

		public virtual ReadOnlySpan<char> Shown(bool first) => first ? Text : Other.AsSpan(1);
	}

	private sealed class LoudLabel(string text, string other) : Label(text, other)
	{
		public override ReadOnlySpan<char> Shown(bool first) => first ? Other : Text.AsSpan(1);
	}

	private static int Returned()
	{
		var sum = Hash(Longer("abc", "de"));
		var longer = Longer("abc", "defg");
		sum = Mix(sum, longer[^1]);
		sum = Mix(sum, Hash(Unit("12px", "none")));
		sum = Mix(sum, Unit("12", "none").SequenceEqual("none") ? 1 : 0);
		sum = Mix(sum, new string(Unit("7em", "")).Length);
		Label[] labels = [new Label("ab", "cde"), new LoudLabel("ab", "cde")];
		foreach (var label in labels)
			sum = Mix(Mix(sum, Hash(label.Shown(true))), Hash(label.Shown(false)));
		return sum;
	}

	private static int Kind(ReadOnlySpan<char> text) => text switch
	{
		"one" => 1,
		"two" or "deux" => 2,
		['-', .., '>'] => 3,
		{ Length: 0 } => 4,
		_ => 5,
	};

	private static int Chosen(string text, string? missing, int kind)
	{
		var span = kind switch
		{
			0 => text,
			1 => text.AsSpan(1),
			2 => text.AsSpan().Trim('o'),
			_ => default,
		};
		var sum = Hash(span);
		sum = Mix(sum, Kind(span));
		sum = Mix(sum, Hash(missing ?? text.AsSpan(1)));
		sum = Mix(sum, text.AsSpan(1) is "ne" or ['w', _] ? 1 : 0);
		return Mix(sum, Hash(text.Length > kind ? text.AsSpan(kind) : "none"));
	}

	private static int Choices()
	{
		var sum = Kind("-->");
		sum = Mix(sum, Kind("two".ToCharArray()));
		for (var i = 0; i < 4; i++)
			sum = Mix(Mix(sum, Chosen("one", null, i)), Chosen("two", "x", i));
		return sum;
	}

	private static int Parts()
	{
		var text = "a=1; b = 22;c";
		var sum = 0;
		foreach (var range in text.AsSpan().Split(';'))
		{
			var part = text.AsSpan(range).Trim();
			sum = Mix(sum, Hash(part));
			foreach (var piece in part.SplitAny(" ="))
				sum = Mix(sum, Hash(part[piece]));
		}

		Span<Range> ranges = stackalloc Range[4];
		var span = text.AsSpan();
		var count = span.Split(ranges, ';', StringSplitOptions.TrimEntries);
		for (var i = 0; i < count; i++)
			sum = Mix(sum, Hash(span[ranges[i]]));
		return sum;
	}

	private static int Numbers()
	{
		var text = "x=-42;1.5;0A;true";
		var sum = int.Parse(text.AsSpan(2, 3), CultureInfo.InvariantCulture);
		sum = Mix(sum, int.TryParse(text.AsSpan(3, 2), NumberStyles.None, CultureInfo.InvariantCulture, out var whole) ? whole : 0);
		sum = Mix(sum, int.TryParse(text.AsSpan(10, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) ? hex : 0);
		sum = Mix(sum, (int)(double.Parse(text.AsSpan(6, 3), CultureInfo.InvariantCulture) * 4));
		sum = Mix(sum, double.TryParse(text.AsSpan(0, 3), NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? 1 : 0);
		sum = Mix(sum, (int)(decimal.Parse(text.AsSpan(6, 3), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) * 4));
		sum = Mix(sum, Number(text.AsSpan(3, 2)));
		var chars = text.ToCharArray();
		return Mix(sum, Number(chars.AsSpan(3, 2)));
	}

	/// <summary>A span of a method that takes either kind in one body, because a constructor or a virtual method does.</summary>
	private static int Number(ReadOnlySpan<char> text) => new Reader(text, text).Value();

	private readonly ref struct Reader
	{
		private readonly int _sum;

		public Reader(ReadOnlySpan<char> text, ReadOnlySpan<char> same)
		{
			_sum = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : -1;
			_sum += double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var real) ? (int)(real * 2) : 0;
			_sum += Ascii.IsValid(text) ? 1000 : 2000;
			_sum += Ascii.EqualsIgnoreCase(text, same) ? 3 : 5;
			_sum += Encoding.UTF8.GetByteCount(text);
			_sum += text switch { "42" => 7, _ => 9 };
			_sum += text is ['4', ..] ? 11 : 13;
			_sum += text.BinarySearch('4');
			var room = new char[4];
			text.CopyTo(room);
			_sum += room[1];
			_sum += text.TryCopyTo(room.AsSpan(3)) ? 1 : 0;
			_sum += text.ToUpperInvariant(room);
			_sum += text.ToArray().Length;
			_sum += "4242!".Trim(text).Length;
			_sum += SearchValues.Create(text).Contains('2') ? 17 : 19;
			foreach (var range in text.Split('2'))
				_sum += text[range].Length;
			List<char> list = [.. text];
			list.AddRange(text);
			_sum += list.Count + list[^1];
		}

		public int Value() => _sum;
	}

	private static int Copies()
	{
		var text = "Straße;x:Y";
		var room = new char[12];
		text.AsSpan(1, 4).CopyTo(room.AsSpan(2));
		var sum = Hash(room);
		sum = Mix(sum, text.AsSpan().TryCopyTo(room.AsSpan(4)) ? 1 : 0);
		sum = Mix(sum, text.AsSpan(8).TryCopyTo(room) ? room[1] : 0);
		sum = Mix(sum, text.AsSpan(7).ToUpperInvariant(room));
		sum = Mix(sum, text.AsSpan(7).ToLowerInvariant(room.AsSpan(4)));
		sum = Mix(sum, Hash(room));
		sum = Mix(sum, Hash(text.AsSpan(2, 3).ToArray()));
		List<char> list = [.. text.AsSpan(0, 2), 'z'];
		list.AddRange(text.AsSpan(7));
		foreach (var c in list)
			sum = Mix(sum, c);
		return Mix(sum, "abcdef".AsSpan().BinarySearch('d'));
	}

	private static int Members()
	{
		var text = "Straße;x:Y";
		var sum = Ascii.IsValid(text.AsSpan()) ? 1 : 0;
		sum = Mix(sum, Ascii.IsValid(text.AsSpan(6)) ? 1 : 0);
		sum = Mix(sum, Ascii.EqualsIgnoreCase(text.AsSpan(7), "X:y") ? 1 : 0);
		sum = Mix(sum, text.AsSpan().IndexOfAny(Stops));
		sum = Mix(sum, SearchValues.Create(text.AsSpan(6, 1)).Contains(';') ? 1 : 0);
		var trimmed = ";:a;b:".Trim(Marks);
		sum = Mix(sum, Hash(trimmed));
		var started = "--a-b--".TrimStart("-");
		sum = Mix(sum, Hash(started));
		var ended = " a ".TrimEnd("");
		sum = Mix(sum, Hash(ended));
		var bytes = new byte[16];
		sum = Mix(sum, Encoding.UTF8.GetByteCount(text.AsSpan(4)));
		sum = Mix(sum, Encoding.UTF8.GetBytes(text.AsSpan(4), bytes));
		var strict = new UTF8Encoding(false, true);
		sum = Mix(sum, strict.GetByteCount(text.AsSpan(3)));
		sum = Mix(sum, strict.GetBytes(text.AsSpan(3), bytes));
		return Mix(sum, bytes[2]);
	}

	private static int Apply(Reading reading, string text)
	{
		var chars = text.ToCharArray();
		return Mix(Mix(reading(text), reading(text.AsSpan(1))), reading(chars));
	}

	private static int Delegates()
	{
		var sum = Apply(Hash, "abc");
		sum = Mix(sum, Apply(text => text.Length > 0 ? text[0] : 0, "de"));
		return Mix(sum, Hash("abc"));
	}

	/// <summary>A span over a string overlaps no array's span, and one of either kind overlaps where it is the array's.</summary>
	private static int Overlap(ReadOnlySpan<char> text, Span<char> room) => text.Overlaps(room, out var offset) ? 100 + offset : room.Overlaps(text) ? 2 : offset;

	private static int Overlapped()
	{
		var chars = "abcdef".ToCharArray();
		var sum = Overlap("abcdef", chars);
		sum = Mix(sum, Overlap(chars.AsSpan(1), chars.AsSpan(3)));
		return Mix(sum, "abc".AsSpan().Overlaps(chars) ? 1 : 0);
	}

	/// <summary>Spans that a class returns of its string fields, one of which may be null, and of a memory that it holds.</summary>
	private static int Held()
	{
		var cursor = new TextSpanUsesCursor("ab cde", null);
		var sum = 0;
		while (cursor.Rest.Length > 0)
		{
			sum = Mix(sum, Hash(cursor.Rest));
			cursor.Skip(2);
		}

		sum = Mix(sum, Hash(cursor.Note));
		var noted = new TextSpanUsesCursor("x", "note");
		sum = Mix(sum, noted.Note.IndexOf('t'));
		sum = Mix(sum, Hash(noted.Note.Trim('n')));
		List<ReadOnlyMemory<char>> kept = ["memory".AsMemory(1, 3), "memory".AsMemory(4), default, cursor.Kept];
		foreach (var memory in kept)
			sum = Mix(Mix(sum, Hash(memory.Span)), memory.ToString().Length);
		return Mix(sum, kept[0].Span.SequenceEqual("emo") ? 1 : 0);
	}

	/// <summary>A hole of an interpolated string handler of a span over a string and of one over an array.</summary>
	private static int Holes()
	{
		var text = "handled";
		var chars = text.ToCharArray();
		return Note($"a{text.AsSpan(1, 3)}b{chars.AsSpan(2)}c");
	}

	private static int Note(TextSpanUsesHandler handler) => handler.Sum;

	/// <summary>
	/// Slices of a string field that the member, what it calls, an argument of the slice or a finally clause then assigns,
	/// and of receivers that are made for the call or replaced in it.
	/// </summary>
	private static int Replaced()
	{
		var lexer = new TextSpanUsesLexer("abcdef");
		var first = lexer.Take(2);
		var second = lexer.Take(2);
		var sum = Mix(Hash(first), Hash(second));
		sum = Mix(sum, Hash(new TextSpanUsesLexer("abcdef").TakeThrough(2)));
		sum = Mix(sum, Hash(new TextSpanUsesLexer("abcdef").TakeInArgument(2)));
		sum = Mix(sum, Hash(new TextSpanUsesLexer("abcdef").TakeInFinally(2)));
		sum = Mix(sum, Hash(new TextSpanUsesLexer("abcdef").TakeInLoop(2)));
		sum = Mix(sum, Hash(new TextSpanUsesLexer("abcdef").SkipFirst(2)));
		var changed = new TextSpanUsesLexer("abcdef");
		sum = Mix(sum, Hash(changed.TakeAround(() => changed.Drop(1))));
		var holder = new TextSpanUsesLexer("holder") { Inner = new TextSpanUsesLexer("inner") };
		sum = Mix(sum, Hash(holder.Inner.TakeFrom(holder)));
		sum = Mix(sum, Hash(holder.Inner.Whole));
		return Mix(sum, ReplacedInBase());
	}

	/// <summary>Slices of a string field and an array field of a base class that the derived class or the base then assigns.</summary>
	private static int ReplacedInBase()
	{
		var reader = new TextSpanUsesReader("abcdefghij");
		var first = reader.Take(2);
		var second = reader.TakeThrough(2);
		var third = reader.TakeWhole(1);
		var rest = reader.Rest;
		var sum = Mix(Mix(Hash(first), Hash(second)), Mix(Hash(third), Hash(rest)));
		var kept = reader.TakeMarks();
		var left = reader.TakeMarks();
		return Mix(Mix(sum, kept.Length), Mix(kept[2], left[0]));
	}

	/// <summary>
	/// Slices of an array field of a type parameter, own and of a base class, that the member, what it calls or a delegate
	/// then assigns, and one of two arrays, each read where the type argument is a string or an object.
	/// </summary>
	private static int ReplacedInGeneric()
	{
		var pool = new TextSpanUsesPool<string>(["ab", "cd"]);
		var seen = 0;
		var first = pool.TakeAround(count =>
		{
			seen += count;
			pool.Swap(["ef", "gh"]);
		});
		var second = pool.Take(["ij", "kl"]);
		var sum = Mix(Mix(seen, first.Length), Mix(Hash(first[0]), Hash(second[0])));
		var chosen = pool.Choose(["mn"], false);
		var own = pool.FirstOf(["op"], true);
		sum = Mix(Mix(sum, Hash(chosen[0])), Hash(own));

		var heir = new TextSpanUsesHeir<string>(["qr", "st"]);
		var third = heir.TakeAll(["uv", "wx"]);
		var fourth = heir.TakeThrough(["yz"]);
		var last = heir.TakeAround(count => heir.Swap([]));
		sum = Mix(Mix(sum, Hash(third[1])), Mix(Hash(fourth[0]), Hash(last[0])));

		var lists = new TextSpanUsesPool<List<int>>([[3], [4]]);
		var list = lists.Take([[5]]);
		var lexers = new TextSpanUsesHeir<TextSpanUsesLexer>([new TextSpanUsesLexer("in")]);
		var lexer = lexers.TakeAll([new TextSpanUsesLexer("out")]);
		return Mix(sum, Mix(list[0][0], Hash(lexer[0].Whole)));
	}

	/// <summary>Slices of an array field and of span fields of both kinds that are assigned before the member returns.</summary>
	private static int ReplacedSpans()
	{
		var lexer = new TextSpanUsesLexer("x");
		var kept = lexer.TakeMarks();
		var sum = Mix(kept.Length, kept[2]);
		sum = Mix(sum, lexer.TakeMarks().Length);
		var chars = "p,q".ToCharArray();
		return Mix(Mix(sum, Parts("one,two,,three")), Parts(chars));
	}

	private static int Parts(ReadOnlySpan<char> text)
	{
		var parts = new TextSpanUsesParts(text);
		var sum = parts.Second();
		while (parts.Rest.Length > 0)
			sum = Mix(sum, Hash(parts.Next()));
		return Mix(sum, parts.Next().Length);
	}

	public static int ProbeOutSpans() => Mix(Outs(), Mix(Eithers("--abc--"), Eithers("")));

	public static int ProbeReturnedSpans() => Returned();

	public static int ProbeChosenSpans() => Choices();

	public static int ProbeSplitParts() => Parts();

	public static int ProbeParsedSpans() => Numbers();

	public static int ProbeCopiedSpans() => Copies();

	public static int ProbeSpanMembers() => Members();

	public static int ProbeSpanDelegates() => Delegates();

	public static int ProbeOverlaps() => Overlapped();

	public static int ProbeHeldStrings() => Held();

	public static int ProbeHandlerHoles() => Holes();

	public static int ProbeReplacedStrings() => Replaced();

	public static int ProbeReplacedSpans() => ReplacedSpans();

	public static int ProbeReplacedGenericArrays() => ReplacedInGeneric();
}

/// <summary>A class whose members return slices of its string fields, and a memory of one.</summary>
internal sealed class TextSpanUsesCursor(string text, string? note)
{
	private readonly string _text = text;
	private readonly string? _note = note;
	private int _at;

	public ReadOnlySpan<char> Rest => _text.AsSpan(_at);

	public ReadOnlySpan<char> Note => _note;

	public ReadOnlyMemory<char> Kept { get; } = text.AsMemory(1);

	public void Skip(int count) => _at = Math.Min(_at + count, _text.Length);
}

/// <summary>A class whose members return slices of fields that they, or what they call, assign.</summary>
internal sealed class TextSpanUsesLexer(string text)
{
	private string _text = text;
	private int[] _marks = [1, 2, 3];

	public TextSpanUsesLexer? Inner { get; set; }

	public ReadOnlySpan<char> Whole => _text;

	public ReadOnlySpan<char> Take(int count)
	{
		var head = _text.AsSpan(0, count);
		_text = _text.Substring(count);
		return head;
	}

	public ReadOnlySpan<char> TakeThrough(int count)
	{
		var head = _text.AsSpan(0, count);
		Cut(count);
		return head;
	}

	public ReadOnlySpan<char> TakeInArgument(int count) => _text.AsSpan(0, Cut(count));

	public ReadOnlySpan<char> TakeInFinally(int count)
	{
		try
		{
			return _text.AsSpan(0, count);
		}
		finally
		{
			Cut(count);
		}
	}

	public ReadOnlySpan<char> TakeInLoop(int count)
	{
		ReadOnlySpan<char> head = default;
		for (var i = 0; i < count; i++)
		{
			if (i == 0)
				head = _text.AsSpan(0, 3);
			else
				Cut(1);
		}

		return head;
	}

	public ReadOnlySpan<char> TakeAround(Action change)
	{
		var head = _text.AsSpan(0, 2);
		change();
		return head;
	}

	public ReadOnlySpan<char> TakeFrom(TextSpanUsesLexer holder)
	{
		var whole = _text.AsSpan();
		holder.Inner = new TextSpanUsesLexer("other");
		return whole;
	}

	/// <summary>Assigns the field first, so the slice is of the new string.</summary>
	public ReadOnlySpan<char> SkipFirst(int count)
	{
		Cut(count);
		return _text.AsSpan(1);
	}

	public ReadOnlySpan<int> TakeMarks()
	{
		var marks = _marks.AsSpan();
		_marks = [9];
		return marks;
	}

	public void Drop(int count) => Cut(count);

	private int Cut(int count)
	{
		_text = _text.Substring(count);
		return count;
	}
}

/// <summary>A base class whose fields a derived class slices and assigns.</summary>
internal class TextSpanUsesStore(string text)
{
	protected string Text = text;
	protected int[] Marks = [4, 5, 6];

	public ReadOnlySpan<char> Whole => Text;

	protected void Cut(int count) => Text = Text.Substring(count);
}

/// <summary>A class whose members return slices of fields that its base class declares.</summary>
internal sealed class TextSpanUsesReader(string text) : TextSpanUsesStore(text)
{
	public ReadOnlySpan<char> Rest => Text.AsSpan(1);

	public ReadOnlySpan<char> Take(int count)
	{
		var head = Text.AsSpan(0, count);
		Text = Text.Substring(count);
		return head;
	}

	public ReadOnlySpan<char> TakeThrough(int count)
	{
		var head = Text.AsSpan(0, count);
		Cut(count);
		return head;
	}

	public ReadOnlySpan<char> TakeWhole(int count)
	{
		var whole = Whole;
		Cut(count);
		return whole;
	}

	public ReadOnlySpan<int> TakeMarks()
	{
		var marks = Marks.AsSpan();
		Marks = [9];
		return marks;
	}
}

/// <summary>A generic class whose members return slices of an array field of its type parameter that is then assigned.</summary>
internal class TextSpanUsesPool<T>(T[] items)
{
	protected T[] Items = items;

	public ReadOnlySpan<T> All => Items;

	public void Swap(T[] items) => Items = items;

	public ReadOnlySpan<T> Take(T[] next)
	{
		var head = Items.AsSpan(0, 1);
		Items = next;
		return head;
	}

	public ReadOnlySpan<T> TakeAround(Action<int> seen)
	{
		var head = Items.AsSpan(0, 1);
		seen(head.Length);
		return head;
	}

	public ReadOnlySpan<T> Choose(T[] other, bool own) => own ? Items.AsSpan() : other.AsSpan();

	public T FirstOf(T[] other, bool own)
	{
		var chosen = Choose(other, own);
		return chosen[0];
	}
}

/// <summary>A generic class whose members return slices of its base's array field of the type parameter.</summary>
internal sealed class TextSpanUsesHeir<T>(T[] items) : TextSpanUsesPool<T>(items)
{
	public ReadOnlySpan<T> TakeAll(T[] next)
	{
		var all = Items.AsSpan();
		Items = next;
		return all;
	}

	public ReadOnlySpan<T> TakeThrough(T[] next)
	{
		var all = Items.AsSpan();
		Swap(next);
		return all;
	}
}

/// <summary>A splitter whose span is empty once its last part is taken.</summary>
internal ref struct TextSpanUsesParts(ReadOnlySpan<char> text)
{
	public ReadOnlySpan<char> Rest { get; private set; } = text;

	public ReadOnlySpan<char> Next()
	{
		var comma = Rest.IndexOf(',');
		var part = comma < 0 ? Rest : Rest[..comma];
		Rest = comma < 0 ? default : Rest[(comma + 1)..];
		return part;
	}

	/// <summary>The second char, of a slice whose start moves the span.</summary>
	public int Second()
	{
		var rest = Rest[Skip()..];
		return rest[0];
	}

	private int Skip()
	{
		Rest = Rest[1..];
		return 1;
	}
}

/// <summary>A handler that sums the chars of its literals and of its holes of a span.</summary>
[InterpolatedStringHandler]
internal struct TextSpanUsesHandler(int literalLength, int formattedCount)
{
	public int Sum { get; private set; } = literalLength + formattedCount;

	public void AppendLiteral(string value) => AppendFormatted(value.AsSpan());

	public void AppendFormatted(ReadOnlySpan<char> value)
	{
		foreach (var c in value)
			Sum = unchecked((Sum * 31) + c);
	}
}
