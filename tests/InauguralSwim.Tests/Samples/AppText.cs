using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The members of string, StringBuilder and Encoding.ASCII, the parts of interpolated strings, and the local functions,
/// delegates and constraints that SplashTheMusical's app uses: ToCharArray, Split of chars, PadLeft and PadRight,
/// CompareOrdinal of runs, StringBuilder.Insert, a StringBuilder and objects with a ToString of their own as parts,
/// Encoding.ASCII and GetString of a run, generic local functions, two local functions of one name, a captured tuple, a
/// Substring in a local function, bound and source methods as delegates, the names of ThrowIf methods, and type
/// parameters constrained to a class of the sources.
/// </summary>
internal static class AppText
{
	private const string Break = "<br>";

	public static int ProbeAppStringMembers()
	{
		var sum = 0;
		foreach (var text in new[] { "", "~a~", "a,b;;c", " x\ty ", "12", "<br>tail", "a<br>" })
		{
			var chars = text.ToCharArray();
			sum = Mix(sum, chars.Length);
			sum = Mix(sum, Array.IndexOf(chars, '~'));
			sum = MixText(sum, string.Join("|", text.Split(',', ';')));
			sum = MixText(sum, string.Join("|", text.Split()));
			sum = MixText(sum, text.PadLeft(4, '0'));
			sum = MixText(sum, text.PadRight(5));
			sum = MixText(sum, text.PadLeft(1));
			sum = MixText(sum, Decimals(text, 1));
			for (var i = 0; i <= text.Length; i++)
				sum = Mix(sum, string.CompareOrdinal(text, i, Break, 0, Break.Length));
			var builder = new StringBuilder(text);
			builder.Insert(0, '[');
			builder.Insert(builder.Length, "]");
			builder.Insert(1, "");
			sum = MixText(sum, builder.ToString());
		}

		return sum;
	}

	public static int ProbeAppTextParts()
	{
		var words = new StringBuilder("a b");
		var tag = new AppTag("rect");
		var none = Tag("");
		var problem = new AppProblem(3, "late");
		var square = new AppSquare(4);
		var text = $"<{tag}> {words} \"{problem}\" [{none}] {square}" + words;
		return MixText(text.Length, text);
	}

	private static AppTag? Tag(string text) => text.Length == 0 ? null : new AppTag(text);

	public static int ProbeAsciiEncoding()
	{
		var bytes = Encoding.ASCII.GetBytes("svgé\U0001F600z");
		var sum = 0;
		foreach (var b in bytes)
			sum = Mix(sum, b);
		sum = MixText(sum, Encoding.ASCII.GetString(bytes));
		byte[] raw = [0x3C, 0x67, 0xC3, 0xA9, 0x3E];
		ReadOnlySpan<byte> span = raw;
		sum = MixText(sum, Encoding.ASCII.GetString(span[1..4]));
		sum = MixText(sum, Encoding.UTF8.GetString(raw, 1, 3));
		return Mix(sum, Encoding.ASCII.GetByteCount("abé"));
	}

	public static int ProbeGenericLocalFunctions()
	{
		List<int> numbers = [1, 2, 3];
		List<string> names = ["a", "b"];
		Pop(numbers);
		Pop(names);
		Pop(names);
		Pop(names);
		var sum = (numbers.Count * 100) + (names.Count * 10) + Total(numbers, names);
		return Mix(Mix(sum, First(numbers, -1)), First(names, "none").Length);

		static void Pop<T>(List<T> list)
		{
			if (list.Count > 0)
				list.RemoveAt(list.Count - 1);
		}

		static int Total<TFirst, TSecond>(List<TFirst> first, List<TSecond> second)
			where TFirst : notnull
			=> first.Count + second.Count;

		static T First<T>(List<T> list, T otherwise) => list.Count > 0 ? list[0] : otherwise;
	}

	public static int ProbeRepeatedLocalNames()
	{
		var sum = 0;
		foreach (var label in new[] { "a", "abcd", "abcdefgh", "abc" })
		{
			if (label.Length % 2 == 0)
			{
				var wide = 10;
				while (!Fits(label, wide) && wide > 0)
					wide--;
				sum = Mix(sum, wide);

				static bool Fits(string text, int by) => text.Length * by <= 24;
			}
			else
			{
				var narrow = 10;
				while (!Fits(label, narrow) && narrow > 0)
					narrow--;
				sum = Mix(sum, narrow);

				static bool Fits(string text, int by) => text.Length + by <= 8;
			}
		}

		return sum;
	}

	public static int ProbeCapturedTuple()
	{
		var arrived = Last(3);
		Func<int, int> later = by => arrived.At * by;
		return (Ending(2) * 100) + later(5);

		int Ending(int shown) => arrived.At + shown + arrived.Along.Length;
	}

	public static int ProbeLocalSubstrings()
	{
		var text = "alpha=beta";
		List<AppToken> tokens = [new AppToken(0, 5), new AppToken(6, 4), new AppToken(5, 1)];
		var sum = 0;
		foreach (var token in tokens)
			sum = MixText(sum, Text(token));
		return sum;

		string Text(AppToken token) => text.Substring(token.Start, token.Length);
	}

	public static int ProbeAppDelegates()
	{
		var problems = new List<int>();
		Report(3, problems.Add);
		var first = Draw(new AppCounter(10).Next, 3);
		var second = Draw(new AppCounter(20).Next, 2);
		return Mix(Mix((problems.Count * 100) + problems[2], first), second);
	}

	public static int ProbeThrownNames()
	{
		var sum = 0;
		foreach (var value in new[] { "xy", null, " " })
			sum = Mix(sum, Checked(value, "value"));
		return sum;
	}

	public static int ProbeClassConstraints()
	{
		var square = Copied(new AppShape(3), new AppSquare(0));
		var holder = new AppHolder<AppSquare>(square);
		return (holder.Item.Size * 100) + holder.Area();
	}

	/// <summary>A count with a point before its last digits, as SplashTheMusical's D3Format writes one.</summary>
	private static string Decimals(string digits, int places)
	{
		var padded = digits.PadLeft(places + 1, '0');
		return padded[..^places] + "." + padded[^places..];
	}

	private static (int At, string Along) Last(int at) => (at * 2, "xy");

	private static void Report(int count, Action<int> add)
	{
		for (var i = 0; i < count; i++)
			add(i * 7);
	}

	private static int Draw(Func<int> next, int times)
	{
		var sum = 0;
		for (var i = 0; i < times; i++)
			sum = Mix(sum, next());
		return sum;
	}

	private static int Checked(string? value, string parameter)
	{
		try
		{
			ArgumentNullException.ThrowIfNull(value, parameter);
			ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
			return value.Length;
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static T Copied<T>(AppShape from, T target)
		where T : AppShape
	{
		target.Size = from.Size;
		return target;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int MixText(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}
}

/// <summary>A name whose text is its ToString.</summary>
internal sealed class AppTag
{
	public AppTag(string text) => Text = text;

	public string Text { get; }

	public override string ToString() => Text;
}

/// <summary>A record struct with a ToString of its own.</summary>
internal readonly record struct AppProblem(int Line, string Message)
{
	public override string ToString() => $"{Line}: {Message}";
}

/// <summary>A run of a text.</summary>
internal readonly record struct AppToken(int Start, int Length);

/// <summary>A counter whose Next gives its count and steps it.</summary>
internal sealed class AppCounter
{
	private int _at;

	public AppCounter(int start) => _at = start;

	public int Next() => _at++;
}

/// <summary>A class that other classes extend and type parameters are constrained to, with a ToString they inherit.</summary>
internal class AppShape
{
	public AppShape(int size) => Size = size;

	public int Size { get; set; }

	public virtual int Area() => Size * Size;

	public override string ToString() => "shape " + Size;
}

internal sealed class AppSquare : AppShape
{
	public AppSquare(int size)
		: base(size)
	{
	}

	public override int Area() => (Size * Size) + 1;
}

/// <summary>A generic class whose type parameter is constrained to a class of the sources.</summary>
internal sealed class AppHolder<TShape>
	where TShape : AppShape
{
	public AppHolder(TShape item) => Item = item;

	public TShape Item { get; }

	public int Area() => Item.Area();
}
