namespace InauguralSwim.Tests.Samples;

/// <summary>A point compared by value, moved with a with expression.</summary>
internal sealed record Point(int X, int Y)
{
	public int Manhattan => Math.Abs(X) + Math.Abs(Y);

	public Point Moved(int dx, int dy) => this with { X = X + dx, Y = Y + dy };
}

/// <summary>An amount in cents and its currency, a readonly record struct.</summary>
internal readonly record struct Money(long Cents, string Currency)
{
	public Money Plus(Money other) => this with { Cents = Cents + other.Cents };
}

/// <summary>A closed interval of doubles, a readonly struct, which Equals compares by its fields.</summary>
internal readonly struct Interval
{
	public Interval(double low, double high)
	{
		Low = low;
		High = high;
	}

	public double Low { get; }

	public double High { get; }

	public double Width => High - Low;

	public Interval Widened(double by) => new(Low - by, High + by);
}

/// <summary>A named point with a weight and a rank, compared field by field: the point by value and NaN equal to NaN.</summary>
internal sealed record Marker(string Name, Point At, double Weight, int? Rank);

/// <summary>A record without parameters, made with an object initializer.</summary>
internal sealed record Settings
{
	public int Depth { get; init; } = 3;

	public string Mode { get; init; } = "fast";

	public double Scale { get; init; } = 1.0;
}
