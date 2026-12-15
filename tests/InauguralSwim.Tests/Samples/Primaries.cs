namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A class with a primary constructor: a parameter that initializers read, one that methods read and write, which C#
/// keeps in a field, and one that a property of its name in the output hides, whose field is _text.
/// </summary>
internal sealed class Meter(string text, int seed, int step = 2)
{
	private readonly int _first = seed * 10;
	private readonly List<int> _seen = [seed];
	private int _at = seed;

	public int Total { get; private set; } = seed * 2;

	public string Text => text + ":" + _first;

	public int Next()
	{
		_at += step;
		_seen.Add(_at);
		Total += _at;
		return _at;
	}

	public void Widen() => step *= 2;

	public int Seen => _seen.Count;
}

/// <summary>A base class that a primary constructor calls with its arguments.</summary>
internal class Gauge2(int scale)
{
	public int Scale => scale;

	public int Times(int value) => value * scale;
}

/// <summary>A derived class whose primary constructor calls the base's, and keeps a parameter of its own.</summary>
internal sealed class Dial(int scale, int offset) : Gauge2(scale + 1)
{
	public int Read(int value) => Times(value) + offset;
}

/// <summary>An exception whose primary constructor gives the base its message.</summary>
internal sealed class MeterException(string message) : Exception(message);

/// <summary>A struct with a primary constructor, which a copy keeps apart.</summary>
internal struct Walker(int at, int stride)
{
	private int _moves;

	public readonly int At => at;

	public void Move()
	{
		at += stride;
		_moves++;
	}

	public readonly int Moves => _moves;
}

/// <summary>A record whose initializer reads a positional parameter.</summary>
internal sealed record Span2(int From, int To)
{
	public int Width { get; } = To - From;
}

/// <summary>Primary constructors of classes, of a derived class, of an exception and of a struct, and a record's initializer.</summary>
internal static class Primaries
{
	public static int Meters()
	{
		var meter = new Meter("m", 3);
		var sum = meter.Total;
		sum = Mix(sum, meter.Next());
		meter.Widen();
		sum = Mix(sum, meter.Next());
		sum = Mix(sum, meter.Total);
		sum = Mix(sum, meter.Seen);
		sum = Mix(sum, meter.Text.Length);
		var other = new Meter("other", -4, 5);
		sum = Mix(sum, other.Next());
		return Mix(sum, other.Total);
	}

	public static int Dials()
	{
		var dial = new Dial(2, 7);
		var sum = dial.Read(5);
		sum = Mix(sum, dial.Scale);
		try
		{
			throw new MeterException("over");
		}
		catch (MeterException failure)
		{
			sum = Mix(sum, failure.Message.Length);
		}

		return sum;
	}

	public static int Walkers()
	{
		var walker = new Walker(1, 4);
		walker.Move();
		var kept = walker;
		walker.Move();
		walker.Move();
		var sum = walker.At * 100 + walker.Moves;
		sum = Mix(sum, kept.At * 100 + kept.Moves);
		var span = new Span2(3, 11);
		var wider = span with { To = 20 };
		sum = Mix(sum, span.Width);
		return Mix(sum, wider.Width);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
