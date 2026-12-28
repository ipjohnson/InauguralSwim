namespace InauguralSwim.Tests.Samples;

/// <summary>The kind of a <see cref="Scalar"/>.</summary>
internal enum ScalarKind : byte
{
	Text,
	Number,
	Flag,
	Table,
}

/// <summary>How a table of <see cref="Scalar"/> was made.</summary>
internal enum ScalarOrigin
{
	Root,
	Header,
	Inline,
}

/// <summary>
/// A value of private constructors, as STM's TomlValue is, called from static factory methods. The constructors of
/// <c>(ScalarKind, int, int)</c> and <c>(ScalarOrigin, int, int)</c> take the same types in Java, where an enum is an int, and so
/// would the second with one marker and <c>(ScalarKind, int, int, bool)</c>. Each chains with <c>this(...)</c>, and
/// <c>(ScalarOrigin, int)</c> chains into the second.
/// </summary>
internal sealed class Scalar
{
	private readonly string? _text;
	private readonly long _number;
	private readonly bool _flag;

	private Scalar(ScalarKind kind, int line, int column)
	{
		Kind = kind;
		Line = line;
		Column = column;
	}

	private Scalar(ScalarKind kind, int line, int column, string text)
		: this(kind, line, column) => _text = text;

	private Scalar(long value, int line, int column)
		: this(ScalarKind.Number, line, column) => _number = value;

	private Scalar(bool value, int line, int column)
		: this(ScalarKind.Flag, line, column) => _flag = value;

	private Scalar(ScalarKind kind, int line, int column, bool flag)
		: this(kind, line, column) => _flag = !flag;

	private Scalar(ScalarOrigin origin, int line, int column)
		: this(ScalarKind.Table, line, column)
	{
		Origin = origin;
		Count = 1;
	}

	private Scalar(ScalarOrigin origin, int line)
		: this(origin, line, line * 2) => Count += 10;

	public ScalarKind Kind { get; }

	public int Line { get; }

	public int Column { get; }

	public ScalarOrigin Origin { get; private set; }

	public int Count { get; private set; }

	public static Scalar FromText(string text, int line, int column) => new(ScalarKind.Text, line, column, text);

	public static Scalar FromNumber(long value, int line, int column) => new(value, line, column);

	public static Scalar FromFlag(bool value, int line, int column) => new(value, line, column);

	public static Scalar Flipped(ScalarKind kind, int line, bool flag) => new(kind, line, 0, flag);

	public static Scalar Table(ScalarOrigin origin, int line, int column) => new(origin, line, column);

	public static Scalar Header(int line) => new(ScalarOrigin.Header, line);

	public int Hash()
	{
		var text = _text is null ? -1 : _text.Length;
		return unchecked((((((int)Kind * 31 + Line) * 31 + Column) * 31 + (int)Origin) * 31 + Count) * 31 + text * 7 + (int)_number * 3 + (_flag ? 5 : 0));
	}

	public static int Probe()
	{
		Scalar[] values = [FromText("abc", 1, 2), FromNumber(42, 3, 4), FromFlag(true, 5, 6), Flipped(ScalarKind.Flag, 7, false), Table(ScalarOrigin.Inline, 8, 9), Header(10)];
		var sum = 0;
		foreach (var value in values)
			sum = unchecked(sum * 17 + value.Hash());
		return sum;
	}
}

/// <summary>A base whose two constructors take the same types in Java, which a derived class calls with <c>base(...)</c>.</summary>
internal class ScalarBase
{
	protected ScalarBase(ScalarKind kind, int weight) => Weight = (int)kind * 100 + weight;

	protected ScalarBase(ScalarOrigin origin, int weight) => Weight = (int)origin * 1000 + weight;

	public int Weight { get; }
}

/// <summary>A class whose constructors call each of its base's.</summary>
internal sealed class ScalarLeaf : ScalarBase
{
	public ScalarLeaf(ScalarOrigin origin, int weight)
		: base(origin, weight + 1)
	{
	}

	public ScalarLeaf(ScalarKind kind)
		: base(kind, 3)
	{
	}

	public static int Probe() => new ScalarLeaf(ScalarOrigin.Header, 2).Weight * 10000 + new ScalarLeaf(ScalarKind.Table).Weight;
}
