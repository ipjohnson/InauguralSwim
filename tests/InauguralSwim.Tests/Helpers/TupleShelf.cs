namespace InauguralSwim.Tests.Helpers;

/// <summary>Members whose types hold tuples, which the unit samples reads from the unit helpers.</summary>
internal static class TupleShelf
{
	public static (int Low, int High) Range(List<int> values)
	{
		var low = values[0];
		var high = values[0];
		foreach (var value in values)
		{
			low = Math.Min(low, value);
			high = Math.Max(high, value);
		}

		return (low, high);
	}

	public static (int, int) Pair(int first) => (first, first + 1);

	public static List<(string Name, int Score)> Scores() => [("a", 3), ("b", 4)];

	public static int Total(List<(string Name, int Score)> scores)
	{
		var total = 0;
		foreach (var score in scores)
			total += score.Score * score.Name.Length;
		return total;
	}
}

/// <summary>A class of the unit helpers whose field and property hold tuples.</summary>
internal sealed class TupleRack
{
	public (int Row, int Column) Corner = (1, 2);

	public List<(int, int)> Cells { get; } = [];
}
