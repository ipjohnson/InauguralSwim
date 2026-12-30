namespace InauguralSwim.Tests.Samples;

/// <summary>
/// <c>IndexOfAny</c> of a span of chars and a constant set, over a string, an array and either: an empty set, sets of 1 to
/// 3 chars, the longest that every target compares char by char, longer ones, which a target may search with a table, and
/// sets with chars outside ASCII, as a sample the transpiler's tests run in every target.
/// </summary>
internal static class SpanSets
{
	private const string Four = "[]|{";

	private static readonly int AtLoad = "ab|c".AsSpan().IndexOfAny("|/\\-");

	private static readonly string Spaces = " \t\r\n";

	private static readonly char[] Changed = ['a', 'b', 'c', 'd'];

	private static ReadOnlySpan<char> Brackets => "[](){}|\"";

	private static ReadOnlySpan<char> Ends => ['\n', '\r', '\u2028', '\u2029'];

	private static ReadOnlySpan<char> Three => "(){";

	/// <summary>The index in each text, of the text and of an array of its chars, by each kind of set.</summary>
	public static int ProbeSets()
	{
		var sum = AtLoad;
		string[] texts =
		[
			"", "a", "plain text of a node", "text]", "[", "a\u2028b", "\u2029", "caf\u00E9 |", "x\u00FFy\u0100z", "\uD83D\uDE00{", "tab\tend", "\u007F\u0080\u0081", "0123456789", "~}", "\0", "\uFFFF",
		];
		foreach (var text in texts)
		{
			var chars = text.ToCharArray();
			sum = Mix(Mix(sum, OfText(text)), OfChars(chars));
			sum = Mix(Mix(sum, OfEither(text)), OfEither(chars));
		}

		return sum;
	}

	/// <summary>Each slice of a text ends the search, so a char of the set after it is not found.</summary>
	public static int ProbeSlices()
	{
		var text = "ab{\u00E9]c";
		var chars = text.ToCharArray();
		var sum = 17;
		for (var start = 0; start <= text.Length; start++)
		{
			for (var length = 0; length <= text.Length - start; length++)
			{
				sum = Mix(sum, text.AsSpan(start, length).IndexOfAny(Brackets));
				sum = Mix(sum, chars.AsSpan(start, length).IndexOfAny("\u00E9\u00EA]["));
			}
		}

		return sum;
	}

	/// <summary>The empty span finds nothing in any set.</summary>
	public static int ProbeEmpty()
	{
		ReadOnlySpan<char> none = [];
		var sum = Mix(none.IndexOfAny(""), none.IndexOfAny(Three));
		sum = Mix(Mix(sum, none.IndexOfAny(Brackets)), none.IndexOfAny(Ends));
		return Mix(Mix(sum, "".AsSpan().IndexOfAny(Brackets)), "abc".AsSpan(3).IndexOfAny("abcd"));
	}

	/// <summary>An array that a readonly field holds is no constant, so a search after a write of an element finds the new char.</summary>
	public static int ProbeWritten()
	{
		var before = "xyzd".AsSpan().IndexOfAny(Changed);
		Changed[3] = 'y';
		var after = "xyzd".AsSpan().IndexOfAny(Changed);
		Changed[3] = 'd';
		return Mix(before, after);
	}

	/// <summary>Sets that another class, a class and its base, a generic class, a struct, a lambda and a default body of an interface search for.</summary>
	public static int ProbeOwners()
	{
		Func<string, int> find = text => text.AsSpan().IndexOfAny("wxyz");
		var sum = Mix(find("a z"), new SpanSetDerived().Both("1;2,3"));
		sum = Mix(sum, new SpanSetHolder<int>(3).Find("..3#"));
		sum = Mix(sum, new SpanSetValue(5).Find("abc%"));
		ISpanSetFinder finder = new SpanSetFinder();
		sum = Mix(sum, finder.Find("ab+c"));
		sum = Mix(sum, "k=v".AsSpan().IndexOfAny(SpanSetDerived.Assigns));
		var named = new SpanSetNamedDerived();
		return Mix(Mix(sum, named.Find("a?b;c")), named.Set_1_1 + named.Marks_s());
	}

	/// <summary>Static fields whose values search for the sets of properties that are declared after them.</summary>
	public static int ProbeOrder() => Mix(SpanSetOrder.OfText, SpanSetOrder.OfArray);

	private static int OfText(ReadOnlySpan<char> text)
	{
		var sum = Mix(text.IndexOfAny(""), text.IndexOfAny("t"));
		sum = Mix(Mix(sum, text.IndexOfAny("te")), text.IndexOfAny(Three));
		sum = Mix(sum, text.IndexOfAny(Four));
		sum = Mix(Mix(sum, text.IndexOfAny(Brackets)), text.IndexOfAny(Ends));
		sum = Mix(Mix(sum, text.IndexOfAny(Spaces)), text.IndexOfAny("\u00E9\u0100\uDE00\uFFFF"));
		sum = Mix(Mix(sum, text.IndexOfAny(['|', '\u007F', '\u0080', '\0'])), text.IndexOfAny(['|', '\u0080', '~']));
		return Mix(sum, text.IndexOfAny("tttt"));
	}

	private static int OfChars(ReadOnlySpan<char> text)
	{
		var sum = Mix(text.IndexOfAny(""), text.IndexOfAny("t"));
		sum = Mix(Mix(sum, text.IndexOfAny("te")), text.IndexOfAny(Three));
		sum = Mix(sum, text.IndexOfAny(Four));
		sum = Mix(Mix(sum, text.IndexOfAny(Brackets)), text.IndexOfAny(Ends));
		sum = Mix(Mix(sum, text.IndexOfAny(Spaces)), text.IndexOfAny("\u00E9\u0100\uDE00\uFFFF"));
		sum = Mix(Mix(sum, text.IndexOfAny(['|', '\u007F', '\u0080', '\0'])), text.IndexOfAny(['|', '\u0080', '~']));
		return Mix(sum, text.IndexOfAny("tttt"));
	}

	private static int OfEither(ReadOnlySpan<char> text)
	{
		var rest = text;
		var sum = 17;
		while (rest.IndexOfAny(Brackets) is >= 0 and var at)
		{
			sum = Mix(sum, at);
			rest = rest[(at + 1)..];
		}

		return Mix(sum, rest.IndexOfAny(" \u2028\u00FF|"));
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);
}

/// <summary>A base class that searches for a literal set, whose field a class that derives from it may not declare again.</summary>
internal class SpanSetBase
{
	public int Separator(ReadOnlySpan<char> text) => text.IndexOfAny(",;:.");
}

internal sealed class SpanSetDerived : SpanSetBase
{
	public static ReadOnlySpan<char> Assigns => "=:<>";

	public int Both(string text) => (Separator(text) * 10) + text.AsSpan().IndexOfAny("3456");
}

/// <summary>A base class whose members have the names that a table of a class that derives from it would take.</summary>
internal class SpanSetNamed
{
	public int Set_1_1 => 7;

	public int Marks_s() => 11;
}

internal sealed class SpanSetNamedDerived : SpanSetNamed
{
	private static ReadOnlySpan<char> Marks => "?!:;";

	public int Find(string text) => (text.AsSpan().IndexOfAny(Marks) * 10) + text.AsSpan().IndexOfAny("cdef");
}

internal interface ISpanSetFinder
{
	int Find(string text) => text.AsSpan().IndexOfAny("+-*/");
}

internal sealed class SpanSetFinder : ISpanSetFinder;

internal sealed class SpanSetHolder<T>(T value)
{
	public T Value => value;

	public int Find(string text) => text.AsSpan().IndexOfAny("#!?*");
}

/// <summary>A class whose static fields read the constant chars of properties below them, which C# gives in any order.</summary>
internal static class SpanSetOrder
{
	public static readonly int OfText = "ab}".AsSpan().IndexOfAny(Closes);

	public static readonly int OfArray = "abc\u2028".AsSpan().IndexOfAny(Lines);

	private static ReadOnlySpan<char> Closes => ")]}>";

	private static ReadOnlySpan<char> Lines => ['\n', '\r', '\u2028', '\u2029'];
}

internal readonly record struct SpanSetValue(int Start)
{
	public int Find(string text) => Start + text.AsSpan().IndexOfAny("%$&@");
}
