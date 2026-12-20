using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>A static method named as a member of object, which Dart's Object has as an instance member.</summary>
internal static class Spelled
{
	public static string ToString(int value) => "n" + value;
}

/// <summary>A list that a property makes on its first read, with C#'s <c>field</c>.</summary>
internal sealed class LazySizes
{
	public int Made { get; private set; }

	public List<int> Sizes => field ??= Make();

	public string Label
	{
		get => field;
		set => field = value.Trim();
	} = "none";

	private List<int> Make()
	{
		Made++;
		return [1, 2, 3];
	}
}

/// <summary>Lines that may not be kept, whose Add is a void member of one <c>?.</c> call.</summary>
internal sealed class KeptLines
{
	private readonly List<string>? _lines;

	public KeptLines(bool keeps) => _lines = keeps ? [] : null;

	public void Add(string line) => _lines?.Add(line);

	public int Count => _lines?.Count ?? -1;
}

/// <summary>A point whose void member deconstructs a tuple into its properties.</summary>
internal sealed class FormPoint
{
	public int X { get; set; }

	public int Y { get; set; }

	public void Swap(int x, int y) => (X, Y) = (y, x);
}

/// <summary>Slots with an indexer of a getter and a setter.</summary>
internal sealed class FormSlots
{
	private readonly int[] _values = new int[4];

	public int this[int at]
	{
		get => _values[at];
		set => _values[at] = value * 2;
	}
}

/// <summary>A shape and the square, which as tests for.</summary>
internal class FormShape
{
	public virtual int Sides => 0;
}

internal sealed class FormSquare : FormShape
{
	public override int Sides => 4;
}

/// <summary>
/// default of tuples, &gt;&gt;&gt;, C#'s field, a void ?. member, StringBuilder and ArgumentException made with a value,
/// and the objects of ?. and as, an indexer's assignment whose value is read and named arguments out of order, each of
/// which the output reads into locals before its statement in C#'s order, which the log of the steps shows.
/// </summary>
internal static class ExpressionForms
{
	private static (int Top, int Right) Margin => (3, 4);

	private static bool Wide(int width) => width > 10;

	public static int ProbeDefaults()
	{
		var (top, right) = Wide(5) ? Margin : default;
		(double X, double Y) translate = default;
		var still = translate == default ? 1 : 0;
		translate = (1.5, 0);
		var moved = translate != default ? 1 : 0;
		var (wideTop, _) = Wide(20) ? Margin : default;
		return top * 10000 + right * 1000 + still * 100 + moved * 10 + wideTop;
	}

	public static int ProbeUnsignedShifts()
	{
		var low = -10;
		var high = 4;
		var middle = (low + high) >>> 1;
		var negative = -8;
		var bits = 7u;
		return (middle == int.MaxValue - 2 ? 1000 : 0) + (negative >>> 28) * 10 + (int)(bits >>> 1) + (negative >>> 0 == -8 ? 100 : 0);
	}

	public static int ProbeFieldKeyword()
	{
		var sizes = new LazySizes();
		var first = sizes.Sizes.Count;
		sizes.Sizes.Add(4);
		var second = sizes.Sizes.Count;
		var label = sizes.Label.Length;
		sizes.Label = "  wide ";
		return first * 1000 + second * 100 + sizes.Made * 10 + label + sizes.Label.Length * 10000;
	}

	public static int ProbeKeywordNames()
	{
		var @new = Tagged("wide", "x");
		Func<string, int> measure = @default => @default.Length;
		var @int = 0;
		foreach (var @class in new[] { "a", "bc" })
			@int += measure(@class);
		return @new.Length * 100 + @int;
	}

	private static string Tagged(string @class, string @in) => @class + "-" + @in;

	public static int ProbeStaticObjectNames()
	{
		Func<int, string> spell = Spelled.ToString;
		return Spelled.ToString(7).Length * 100 + spell(12).Length * 10;
	}

	public static int ProbeVoidConditional()
	{
		var kept = new KeptLines(true);
		kept.Add("a");
		kept.Add("b");
		var dropped = new KeptLines(false);
		dropped.Add("c");
		var point = new FormPoint();
		point.Swap(3, 4);
		return kept.Count * 10 + dropped.Count + point.X * 1000 + point.Y * 100;
	}

	public static int ProbeMade()
	{
		var text = new StringBuilder("ab");
		text.Append('c');
		string? none = null;
		var empty = new StringBuilder(none);
		var sized = new StringBuilder("xy", 16);
		var failed = 0;
		try
		{
			ArgumentException thrown = new("bad", nameof(text));
			throw thrown;
		}
		catch (ArgumentException)
		{
			failed = 1;
		}

		try
		{
			throw new ArgumentException("worse", "sized");
		}
		catch (ArgumentException)
		{
			failed += 10;
		}

		return text.Length * 1000 + empty.Length * 100 + sized.Length * 10000 + failed;
	}

	private static List<int>? Found(StepLog log, int step, bool found) => log.Log(step, 0) == 0 && found ? [1, 2] : null;

	private static FormShape Shape(StepLog log, int step, bool square) => log.Log(step, 0) == 0 && square ? new FormSquare() : new FormShape();

	private static int Sum(int first, int second, int third) => first * 100 + second * 10 + third;

	public static int ProbeOrder()
	{
		var log = new StepLog();
		var total = log.Log(1, 1);
		total += Found(log, 2, true)?.Count ?? 0;
		total += Found(log, 3, false)?.Count ?? 7;
		var square = Shape(log, 4, true) as FormSquare;
		var other = Shape(log, 5, false) as FormSquare;
		var named = Sum(third: log.Log(6, 3), first: log.Log(7, 1), second: log.Log(8, 2));
		var slots = new FormSlots();
		var held = slots[log.Log(9, 1)] = 5;
		return log.Steps % 100000000 * 10 + total + (square?.Sides ?? 0) * 0 + (other is null ? 0 : 1000) + named * 0 + held * 0 + slots[1] * 0;
	}

	public static int ProbeOrderValues()
	{
		var log = new StepLog();
		var square = Shape(log, 1, true) as FormSquare;
		var named = Sum(third: log.Log(2, 3), first: log.Log(3, 1), second: log.Log(4, 2));
		var slots = new FormSlots();
		var held = slots[log.Log(5, 1)] = log.Log(6, 5);
		return (square?.Sides ?? 0) * 100000 + named * 100 + held * 10 + slots[1] / 10 + log.Steps * 0;
	}
}
