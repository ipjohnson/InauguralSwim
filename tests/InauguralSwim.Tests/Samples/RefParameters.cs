namespace InauguralSwim.Tests.Samples;

/// <summary>A count of a class, which a ref parameter replaces and an in parameter reads.</summary>
internal sealed class Holding
{
	public int Count;

	public Holding(int count)
	{
		Count = count;
	}
}

/// <summary>A readonly struct with a constructor, which a ref parameter replaces whole.</summary>
internal readonly struct Caret
{
	public readonly int Line;
	public readonly int Column;

	public Caret(int line, int column)
	{
		Line = line;
		Column = column;
	}

	public int Code => Line * 100 + Column;
}

/// <summary>A struct that is not readonly, which a ref parameter changes in place and an in parameter reads.</summary>
internal struct Nib
{
	public int X;
	public int Y;

	public void Step()
	{
		X++;
	}

	public readonly int Sum => X * 10 + Y;
}

/// <summary>
/// Ints, strings, objects of a class and structs passed by ref, by in and by ref readonly. The callee writes each ref
/// parameter, and the caller reads its local after the call.
/// </summary>
internal static class RefParameters
{
	/// <summary>A ref int that the callee reads, steps and assigns.</summary>
	public static bool Next(string text, ref int at)
	{
		while (at < text.Length && text[at] == ' ')
			at++;
		if (at == text.Length)
			return false;
		while (at < text.Length && text[at] != ' ')
			at += 1;
		return true;
	}

	public static void Swap(ref int a, ref int b)
	{
		var held = a;
		a = b;
		b = held;
	}

	/// <summary>A ref parameter passed on by ref, by value and as out.</summary>
	public static int Twice(ref int value)
	{
		Double(ref value);
		Double(ref value);
		var seen = value;
		Clear(out value);
		return seen;
	}

	private static void Double(ref int value) => value *= 2;

	private static void Clear(out int value) => value = 0;

	/// <summary>A ref string that may be null, and a ref object of a class, which the callee replaces.</summary>
	public static void Keep(ref string? text, string given)
	{
		if (text is null)
			text = given;
		else
			text += given;
	}

	public static void Grow(ref Holding tally, int by)
	{
		tally = new Holding(tally.Count + by);
	}

	/// <summary>A readonly struct by ref, which the callee replaces whole, and one that is not, which it changes in place.</summary>
	public static void Down(ref Caret mark) => mark = new Caret(mark.Line + 1, 0);

	public static void Push(ref Nib pen)
	{
		pen.Step();
		pen.Y += 2;
	}

	/// <summary>An in struct that is not readonly, whose member that is not readonly C# calls on a copy.</summary>
	public static int Measure(in Nib pen)
	{
		var copy = pen;
		copy.Step();
		pen.Step();
		return pen.Sum * 100 + copy.Sum;
	}

	public static int Read(in int value, in Caret mark, in Holding tally) => value + mark.Code + tally.Count;

	public static int Peek(ref readonly Nib pen) => pen.Sum;

	/// <summary>A ref of a type parameter.</summary>
	public static void Exchange<T>(ref T a, ref T b)
	{
		var held = a;
		a = b;
		b = held;
	}

	/// <summary>Two overloads that differ by ref, which TypeScript and Dart name bumpInt and bumpRefInt.</summary>
	public static int Bump(int value) => value + 1;

	public static int Bump(ref int value) => value += 10;

	/// <summary>
	/// Ints by ref: a for statement's local, two locals swapped, a local a lambda reads, a ref parameter passed on, and an
	/// overload of ref.
	/// </summary>
	public static int ProbeInts()
	{
		var text = "ab  cde f";
		var words = 0;
		for (var at = 0; Next(text, ref at);)
			words++;

		var a = 3;
		var b = 7;
		Swap(ref a, ref b);

		var count = 5;
		Func<int> read = () => count;
		var seen = Twice(ref count);

		var left = 1;
		var right = 2;
		Exchange(ref left, ref right);

		var bumped = 1;
		var given = Bump(bumped) + Bump(ref bumped);
		return words * 100000 + a * 10000 + b * 1000 + seen * 10 + read() + left * 3 + right * 5 + given * 7 + bumped;
	}

	/// <summary>A string and objects of a class by ref, and a class by in.</summary>
	public static int ProbeObjects()
	{
		string? text = null;
		Keep(ref text, "ab");
		Keep(ref text, "c");

		var tally = new Holding(4);
		var before = tally;
		Grow(ref tally, 3);

		var first = "x";
		var second = "yz";
		Exchange(ref first, ref second);
		return text!.Length * 10000 + tally.Count * 1000 + before.Count * 100 + first.Length * 10 + second.Length;
	}

	/// <summary>Structs by ref, by in and by ref readonly.</summary>
	public static int ProbeStructs()
	{
		var mark = new Caret(2, 5);
		var kept = mark;
		Down(ref mark);

		var pen = new Nib { X = 1, Y = 1 };
		Push(ref pen);
		var measured = Measure(in pen);
		var peeked = Peek(in pen);
		var read = Read(4, mark, new Holding(6)) + Read(in measured, in kept, new Holding(0));
		return mark.Code * 1000000 + kept.Code * 1000 + pen.Sum * 10 + peeked + read + measured;
	}
}
