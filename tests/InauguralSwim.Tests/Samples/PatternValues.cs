namespace InauguralSwim.Tests.Samples;

/// <summary>A box whose place may be unset, as a layout's nodes are before they are placed.</summary>
internal sealed class Plot
{
	public double? X { get; set; }

	public double? Y { get; set; }

	public int Width { get; set; }

	public double Weight { get; set; } = double.NaN;
}

/// <summary>A source of numbers that counts its calls, so a test can tell how often the output evaluates a call.</summary>
internal sealed class CallCount
{
	public int Calls;

	public int Next(int step)
	{
		Calls++;
		return Calls * step;
	}

	public int Reading => Next(3);

	public Piece NextPiece()
	{
		Calls++;
		return new Bar(Calls);
	}

	public double? Half(int value)
	{
		Calls++;
		return value % 2 == 0 ? value / 2.0 : null;
	}
}

internal enum Stage
{
	First,
	Middle,
	Last,
}

internal readonly struct PatternField(CallCount counter)
{
	private readonly bool _small = counter.Reading is > 0 and < 4;

	public bool Small => _small;
}

internal abstract class Piece
{
}

internal sealed class Bar(int length) : Piece
{
	public int Length { get; } = length;

	public override bool Equals(object? obj) => obj is Bar other && other.Length == Length;

	public override int GetHashCode() => Length;
}

internal sealed class Pebble : Piece
{
}

/// <summary>
/// Patterns whose value is a property, a call or a local that changes, and whose locals are that value, which the output
/// holds in a local so each part of the test reads it once and the locals keep it, as C# does. Patterns of NaN, a constant
/// that C# parses as a type, a type test of the object of Equals and a pattern's local in a lambda's expression.
/// </summary>
internal static class PatternValues
{
	/// <summary>A pattern's local of a property keeps the value the test read after the property changes.</summary>
	public static int Moved(Plot plot)
	{
		if (plot.X is { } x)
		{
			plot.X = x + 100;
			if (plot.X is { } moved && plot.Y is not { } y)
				return (int)(x * 1000 + moved);
		}

		return -1;
	}

	/// <summary>Two patterns of properties in one condition, each with its local.</summary>
	public static int Both(Plot plot) => plot.X is { } x && plot.Y is { } y ? (int)(x * 10 + y) : -1;

	public static int ProbePropertyValues()
	{
		var plot = new Plot { X = 7 };
		var placed = new Plot { X = 3, Y = 4 };
		return Moved(plot) * 10 + (int)(plot.X ?? 0) + Both(placed) * 100000 + Both(plot) + 1;
	}

	/// <summary>Each call runs once: a var pattern, a relational pattern with a local, and a pattern on the right of &amp;&amp;.</summary>
	public static int Counted(CallCount counter)
	{
		var sum = 0;
		if (counter.Next(3) is var n && n > 0)
			sum += n;
		if (counter.Next(2) is > 3 and < 10 and var m)
			sum += m * 10;
		if (sum > 0 && counter.Next(1) is var k && k > 2)
			sum += k * 100;
		if (sum < 0 && counter.Next(5) is var never && never > 0)
			sum = never;
		return sum;
	}

	/// <summary>A pattern of a call in a loop's condition, which the output assigns in the condition each time.</summary>
	public static int Halves(CallCount counter)
	{
		var total = 0;
		while (counter.Half(total + 4) is { } half && half < 6)
			total += (int)half;
		return total;
	}

	public static int ProbeCountedCalls()
	{
		var counter = new CallCount();
		var counted = Counted(counter);
		var calls = counter.Calls;
		var halves = Halves(counter);
		return counted * 1000 + calls * 100 + halves * 10 + counter.Calls - calls;
	}

	/// <summary>A pattern's local of a local that changes after the test keeps the value the test read.</summary>
	public static int Changing()
	{
		var value = 4;
		var seen = 0;
		while (value < 40)
		{
			if (value is > 2 and var before)
			{
				value *= 3;
				seen = seen * 100 + before;
			}
		}

		return seen + value;
	}

	/// <summary>A lambda captures a pattern's local of a property.</summary>
	public static int Captured(Plot plot)
	{
		if (plot.Width is > 0 and var width)
		{
			Func<int, int> scale = k => k * width;
			plot.Width = 100;
			return scale(3);
		}

		return 0;
	}

	public static int ProbeChangingLocal()
	{
		var plot = new Plot { Width = 5 };
		return Changing() + Captured(plot) * 1000000 + plot.Width * 10000000;
	}

	/// <summary>A switch expression over a property, whose arms' locals are its value.</summary>
	public static int Graded(Plot plot) => plot.Width switch
	{
		> 10 and var wide => wide * 2,
		var narrow when narrow > 0 => narrow,
		_ => -1,
	};

	/// <summary>A switch expression over a call, which runs once.</summary>
	public static int Sorted(CallCount counter, int step) => counter.Next(step) switch
	{
		< 5 => 1,
		< 10 => 2,
		_ => 3,
	};

	public static int ProbeSwitchValues()
	{
		var counter = new CallCount();
		var sorted = Sorted(counter, 3) * 100 + Sorted(counter, 3) * 10 + Sorted(counter, 3);
		Func<int, int> picked = step => counter.Next(step) switch
		{
			var v when v > 12 => v,
			_ => 0,
		};
		var lambda = picked(1) * 100 + picked(4);
		var wide = new Plot { Width = 12 };
		var narrow = new Plot { Width = 7 };
		var graded = Graded(wide) * 100 + Graded(narrow) * 10 - Graded(new Plot());
		return sorted * 100000 + lambda * 10 + counter.Calls + graded * 100000;
	}

	public static int Weighed(Plot plot) => plot.Weight is double.NaN or 0 ? 1 : plot.Weight is not double.NaN and > 5 ? 2 : 3;

	public static int Staged(Stage stage) => stage is Stage.Last ? 2 : stage is Stage.First ? 1 : 0;

	public static int ProbeNaNAndConstants()
	{
		var none = Weighed(new Plot());
		var zero = Weighed(new Plot { Weight = 0 });
		var heavy = Weighed(new Plot { Weight = 9 });
		var light = Weighed(new Plot { Weight = 2 });
		return none * 1000 + zero * 100 + heavy * 10 + light + Staged(Stage.First) * 100000 + Staged(Stage.Middle) * 10000 + Staged(Stage.Last) * 1000000;
	}

	public static int ProbeTypeTests()
	{
		var bar = new Bar(4);
		Func<Piece, int> length = piece => piece is Bar found && found.Length > 1 ? found.Length : 0;
		var equal = bar.Equals(new Bar(4)) ? 1 : 0;
		var unequal = bar.Equals(new Bar(5)) ? 1 : 0;
		Bar? none = null;
		var other = bar.Equals(none) ? 1 : 0;
		return length(bar) * 1000 + length(new Pebble()) * 100 + length(new Bar(1)) * 10 + equal * 4 + unequal * 2 + other;
	}

	public static int ProbeEvaluationOrder()
	{
		var counter = new CallCount();
		var getter = counter.Reading is > 0 and < 4 ? 1 : 0;
		var member = counter is { Reading: > 5 and < 7 } ? 1 : 0;
		var cast = counter.NextPiece() is Bar bar ? bar.Length : 0;
		var reads = counter.Calls;
		while (counter.Next(1) is var next && next < 5)
			reads += next;

		var value = 1;
		var selected = value switch
		{
			1 when (value = counter.Calls) == 0 => 10,
			1 => 20,
			_ => 30,
		};
		string? word = reads == 7 ? "yes" : null;
		var knownType = word is string ? 1 : 0;
		var fieldCounter = new CallCount();
		var field = new PatternField(fieldCounter);
		var fieldResult = field.Small ? fieldCounter.Calls : 0;
		return getter * 100000 + member * 10000 + cast * 1000 + reads * 100 + selected + knownType + counter.Calls * 10 + fieldResult;
	}

	/// <summary>Property patterns inside property patterns, as STM's <c>node.Parent is { Element: { } owner } parent</c>: each member is read once.</summary>
	public static int ProbeNestedProperties()
	{
		var root = new PatternLink { Label = "root", Rank = 3 };
		var middle = new PatternLink { Parent = root, Rank = 5 };
		var leaf = new PatternLink { Parent = middle, Label = "leaf", Rank = 1 };
		var total = 0;
		if (leaf.Rank >= 0 && leaf.Parent is { Parent: { Label: { } label } top } parent)
			total += label.Length + (top.Rank * 10) + (parent.Rank * 100);
		total += leaf is { Counted: { Rank: > 2, Parent: { Label: { Length: 4 } } } } ? 1000 : 0;
		total += middle is { Counted: { Label: null } } ? 2000 : 0;
		total += root is { Counted: { Rank: > 0 } } ? 4000 : 0;
		PatternLink? none = null;
		total += none is { Parent: { Rank: 1 } } ? 8000 : 0;
		return total + (leaf.Reads * 10000) + (middle.Reads * 20000) + (root.Reads * 40000);
	}
}

/// <summary>A link of a chain, as STM's MockupNode: its parent may be null, and so may its label.</summary>
internal sealed class PatternLink
{
	public PatternLink? Parent { get; set; }

	public string? Label { get; set; }

	public int Rank { get; set; }

	public int Reads { get; private set; }

	public PatternLink? Counted
	{
		get
		{
			Reads++;
			return Parent;
		}
	}
}
