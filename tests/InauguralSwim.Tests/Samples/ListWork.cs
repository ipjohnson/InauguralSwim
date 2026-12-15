namespace InauguralSwim.Tests.Samples;

/// <summary>An object of the sources that a list holds, ordered by its lap and then by its number.</summary>
internal sealed class Racer
{
	public Racer(string name, int number, int lap)
	{
		Name = name;
		Number = number;
		Lap = lap;
	}

	public string Name { get; }

	public int Number { get; }

	public int Lap { get; set; }
}

/// <summary>A record with a list, which its equality compares by the list's reference, as C# does.</summary>
internal sealed record Laps(string Name, List<int> Times);

/// <summary>A class that holds a list in a field and gives it as an IReadOnlyList.</summary>
internal sealed class Standings
{
	private readonly List<Racer> _racers = [];

	public IReadOnlyList<Racer> Racers => _racers;

	public void Enter(Racer racer)
	{
		_racers.Add(racer);
		_racers.Sort(ListWork.ByLap);
	}

	public Racer? Leader => _racers.Count == 0 ? null : _racers[0];
}

/// <summary>
/// Lists of ints and of a class of the sources, filled, sorted with a comparison, searched and enumerated through
/// List, IList, IReadOnlyList and IEnumerable, and arrays of arrays.
/// </summary>
internal static class ListWork
{
	public static List<int> Squares(int count)
	{
		var squares = new List<int>(count);
		for (var i = 0; i < count; i++)
			squares.Add(i * i);
		return squares;
	}

	public static int Sum(IEnumerable<int> values)
	{
		var sum = 0;
		foreach (var value in values)
			sum += value;
		return sum;
	}

	public static int Weighted(IReadOnlyList<int> values)
	{
		var sum = 0;
		for (var i = 0; i < values.Count; i++)
			sum = unchecked(sum * 31 + values[i]);
		return sum;
	}

	/// <summary>Moves the first element to the end, through IList.</summary>
	public static void Rotate(IList<int> values)
	{
		if (values.Count == 0)
			return;
		var first = values[0];
		values.RemoveAt(0);
		values.Insert(values.Count, first);
		values[0] += values.Contains(first) ? 1 : 0;
	}

	/// <summary>The counts of each value from 0 to 9, which steps and adds to elements of a list.</summary>
	public static List<int> Counts(List<int> values)
	{
		List<int> counts = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
		foreach (var value in values)
		{
			var digit = (value % 10 + 10) % 10;
			counts[digit]++;
			counts[digit] += 2;
		}

		return counts;
	}

	public static int CompareDescending(int a, int b) => b - a;

	public static int ByLap(Racer a, Racer b) => a.Lap != b.Lap ? a.Lap - b.Lap : a.Number - b.Number;

	public static Racer? Find(List<Racer> racers, string name)
	{
		foreach (var racer in racers)
		{
			if (racer.Name == name)
				return racer;
		}

		return null;
	}

	public static T Last<T>(List<T> items) => items[items.Count - 1];

	/// <summary>Pascal's triangle as an array of arrays.</summary>
	public static int[][] Triangle(int rows)
	{
		var triangle = new int[rows][];
		for (var i = 0; i < rows; i++)
		{
			triangle[i] = new int[i + 1];
			triangle[i][0] = 1;
			triangle[i][i] = 1;
			for (var j = 1; j < i; j++)
				triangle[i][j] = triangle[i - 1][j - 1] + triangle[i - 1][j];
		}

		return triangle;
	}
}
