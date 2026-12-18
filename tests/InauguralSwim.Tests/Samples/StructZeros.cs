namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A count that changes, a struct with constructors and a field initializer. Its zero, which default, a local, a field
/// and a new array hold, runs neither, so its step is 0 where a constructor's is 5.
/// </summary>
internal struct Lap
{
	public int Step = 5;
	public int Count;
	public string? Label;
	public Spot At;

	public Lap(int count) => Count = count;

	public Lap(string label)
		: this()
	{
		Label = label;
	}

	public Lap(int count, int step)
		: this(count)
	{
		Step = step;
	}

	public void Add(int by)
	{
		Count += by * Step;
		At.Move(1, 0);
	}

	public readonly int Weight => Count * 100 + Step * 10 + At.X + (Label is null ? 0 : Label.Length * 1000);
}

/// <summary>A readonly struct with constructors whose readonly fields hold 0 in its zero.</summary>
internal readonly struct Margin
{
	public readonly int Width;
	public readonly int Height;

	public Margin(int width, int height)
	{
		Width = width;
		Height = height;
	}

	public int Area => Width * Height;
}

/// <summary>A readonly record struct, whose primary constructor gives it constructors.</summary>
internal readonly record struct ZeroCaret(int Line, int Column)
{
	public int Sum => Line + Column;
}

/// <summary>A struct whose primary constructor's parameter its initializers read, which its zero does not run.</summary>
internal struct Slice(int start)
{
	public int Start = start;
	public int End = start + 2;

	public readonly int Length => End - Start;
}

/// <summary>A struct with a constructor that holds a struct with constructors, whose zero holds the other's zero.</summary>
internal struct LapSet
{
	public Lap Inner;
	public int Total;

	public LapSet(int total) => Total = total;
}

/// <summary>A class whose field and array of a struct with constructors hold its zero until they are written.</summary>
internal sealed class LapBoard
{
	private readonly Lap[] _row = new Lap[2];
	private Lap _held;

	public int Read()
	{
		_row[1].Add(2);
		_held.Add(3);
		return _held.Weight * 3 + _row[0].Weight * 7 + _row[1].Weight;
	}
}

internal static class StructZeros
{
	/// <summary>
	/// Reads default, new() and a local of structs with constructors, fills a new array of one, changes an element and a
	/// copy of it, and reads a class's field and array of one.
	/// </summary>
	public static int ProbeStructZeros()
	{
		var zero = default(Lap);
		var made = new Lap();
		var counted = new Lap(3);
		var labeled = new Lap("ab");
		var stepped = new Lap(2, 7);
		var laps = new Lap[3];
		laps[1].Add(4);
		var copy = laps[1];
		copy.Add(1);
		Lap later;
		later = new Lap(6);
		ZeroCaret caret = default;
		var margin = default(Margin);
		var sized = new Margin(2, 3);
		var slice = new Slice(3);
		var empty = default(Slice);
		var outer = default(LapSet);
		outer.Inner.Add(1);
		var board = new LapBoard();
		return zero.Weight + made.Weight * 2 + counted.Weight + labeled.Weight * 3 + stepped.Weight * 5 + laps[0].Weight * 7 + laps[1].Weight * 11
			+ copy.Weight * 13 + later.Weight * 17 + (caret == new ZeroCaret() ? 19 : 0) + caret.Sum + margin.Area * 23 + sized.Area * 29 + slice.Length * 31
			+ slice.Start * 37 + empty.End * 41 + outer.Inner.Weight * 43 + outer.Total + new LapSet(4).Total * 47 + board.Read() * 53;
	}
}
