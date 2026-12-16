namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Tuples held outside a local: parameters, fields, a property, elements of lists and dictionaries, and lambdas' parameters
/// and returns, with their element reads, whole assignments, deconstructions, copies and equality.
/// </summary>
internal sealed class Placed
{
	private readonly List<(int From, int To, double Weight)> _edges = [];
	private (int Low, int High) _bounds;
	private (string Name, int Rank) _named = ("none", 0);

	public List<(double X, double Y)>? Points { get; set; }

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static (double X, double Y) Shift((double X, double Y) point, double by) => (point.X + by, point.Y * 2);

	public void Connect(int from, int to, double weight)
	{
		for (var e = 0; e < _edges.Count; e++)
		{
			if (_edges[e].From == from && _edges[e].To == to)
			{
				_edges[e] = (from, to, Math.Max(weight, _edges[e].Weight));
				return;
			}
		}

		_edges.Add((from, to, weight));
		Widen(from);
		Widen(to);
	}

	private void Widen(int value)
	{
		if (_edges.Count == 1)
			_bounds = (value, value);
		else if (value < _bounds.Low)
			_bounds = (value, _bounds.High);
		else if (value > _bounds.High)
			_bounds = (_bounds.Low, value);
	}

	/// <summary>The edges by weight, the heaviest first, and by their ends, each deconstructed from the list.</summary>
	public int Ordered()
	{
		var sorted = new List<(int From, int To, double Weight)>(_edges);
		sorted.Sort((a, b) => a.Weight != b.Weight ? b.Weight.CompareTo(a.Weight) : a.From != b.From ? a.From - b.From : a.To - b.To);
		var sum = 0;
		for (var e = 0; e < sorted.Count; e++)
		{
			var (from, _, weight) = sorted[e];
			sum = Mix(sum, from * 100 + (int)weight);
		}

		return Mix(sum, _bounds.Low * 1000 + _bounds.High);
	}

	/// <summary>A tuple field is copied where it is read, so a tuple local of it is written apart from the field.</summary>
	public int Renamed(string name)
	{
		var kept = _named;
		_named = (name, _named.Rank + 1);
		kept.Rank += 10;
		var same = _named == (name, 1) ? 1 : 0;
		var differs = kept != _named ? 2 : 0;
		return kept.Rank * 100 + _named.Rank * 10 + same + differs + _named.Name.Length * 1000;
	}

	/// <summary>The points of the property, flipped and shifted in place, one element at a time.</summary>
	public int Flipped()
	{
		Points ??= [(1.5, 2.0), (-3.0, 4.5)];
		var points = Points;
		points.Add(Shift(points[0], 0.5));
		for (var i = 0; i < points.Count; i++)
			points[i] = (points[i].Y, -points[i].X);
		(points[0], points[1]) = (points[1], points[0]);
		(double X, double Y) first;
		first = points[0];
		var moved = Shift(first, 1.0);
		var sum = 0;
		foreach (var point in points)
			sum = Mix(sum, (int)(point.X * 4) + (int)(point.Y * 2));
		return Mix(sum, (int)(moved.X * 10) + (int)moved.Y);
	}

	/// <summary>A dictionary whose values are tuples, which a lambda makes and an indexer reads by element.</summary>
	public static int Ranges(int[] values)
	{
		Func<int, (int Low, int Lim)> around = v => (v - 1, v + 1);
		var ranges = new Dictionary<int, (int Low, int Lim)>();
		var lim = 0;
		foreach (var value in values)
			ranges[value] = value % 2 == 0 ? around(value) : (value, lim++);
		var sum = 0;
		foreach (var value in values)
			sum = Mix(sum, ranges[value].Low * 10 + ranges[value].Lim);
		return sum;
	}

	/// <summary>A swap of two properties of a local and of two elements of an array by deconstruction.</summary>
	public static int Swapped(PlacedBox box, int[] order)
	{
		(box.Width, box.Height) = (box.Height, box.Width);
		for (var i = 0; i + 1 < order.Length; i += 2)
			(order[i], order[i + 1]) = (order[i + 1], order[i]);
		var picked = order.Length > 2 ? (order[0], order[1]) : (order[1], order[0]);
		var (left, right) = order[0] < order[1] ? picked : (picked.Item2, picked.Item1);
		return box.Width * 100 + box.Height + left * 10000 + right * 1000;
	}

	public static int Probe()
	{
		var placed = new Placed();
		placed.Connect(3, 4, 1.5);
		placed.Connect(1, 2, 7.0);
		placed.Connect(3, 4, 9.0);
		placed.Connect(-2, 5, 1.0);
		var sum = placed.Ordered();
		sum = Mix(sum, placed.Renamed("swim"));
		sum = Mix(sum, placed.Flipped());
		sum = Mix(sum, Ranges([4, 7, 2, 9]));
		return Mix(sum, Swapped(new PlacedBox { Width = 3, Height = 8 }, [5, 1, 4, 2]));
	}
}

internal sealed class PlacedBox
{
	public int Width { get; set; }

	public int Height { get; set; }
}
