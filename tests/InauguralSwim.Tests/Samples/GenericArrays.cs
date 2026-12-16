namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Arrays of lists, of nullable lists, of dictionaries, of a type parameter, of a generic class and of tuples: made with a
/// count, with their elements, empty, by <c>ToArray</c> and by <c>Array.Resize</c>, and read, written, cleared and
/// deconstructed.
/// </summary>
internal static class GenericArrays
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>The nodes of each rank in a list of their own.</summary>
	public static List<int>[] ByRank(int[] ranks, int maxRank)
	{
		var result = new List<int>[maxRank + 1];
		for (var r = 0; r <= maxRank; r++)
			result[r] = [];
		for (var v = 0; v < ranks.Length; v++)
			result[ranks[v]].Add(v);
		return result;
	}

	/// <summary>Cells made only when a node falls in them, so a cell that none falls in stays null.</summary>
	public static int Cells(int[] columns, int count)
	{
		var cells = new List<int>?[count];
		for (var i = 0; i < columns.Length; i++)
		{
			var cell = cells[columns[i]] ??= [];
			cell.Add(i);
		}

		var sum = 0;
		for (var c = 0; c < cells.Length; c++)
		{
			var cell = cells[c];
			sum = Mix(sum, cell == null ? -1 : cell.Count);
		}

		return sum;
	}

	public static int Counts(string[] words)
	{
		var byLength = new Dictionary<int, int>[2];
		for (var i = 0; i < byLength.Length; i++)
			byLength[i] = new Dictionary<int, int>();
		foreach (var word in words)
		{
			var counts = byLength[word.Length % 2];
			counts[word.Length] = counts.GetValueOrDefault(word.Length) + 1;
		}

		var sum = 0;
		foreach (var counts in byLength)
		{
			foreach (var (length, count) in counts)
				sum = Mix(sum, length * 10 + count);
		}

		return sum;
	}

	public static (double X, double Y)[] Centers(int count)
	{
		var centers = new (double X, double Y)[count];
		for (var i = 0; i < count; i++)
			centers[i] = (i * 1.5, i - 2.0);
		return centers;
	}

	public static int Spans((int Source, int Target)[] ends, (double X, double Y)[] centers)
	{
		var sum = 0;
		for (var i = 0; i < ends.Length; i++)
		{
			var (sx, sy) = centers[ends[i].Source];
			var (tx, ty) = centers[ends[i].Target];
			sum = Mix(sum, (int)((tx - sx) * 10 + (ty - sy)));
		}

		return sum;
	}

	public static int Probe()
	{
		var sum = 0;
		foreach (var rank in ByRank([2, 0, 1, 2, 0], 2))
		{
			sum = Mix(sum, rank.Count);
			foreach (var v in rank)
				sum = Mix(sum, v);
		}

		sum = Mix(sum, Cells([3, 1, 3, 0], 5));
		sum = Mix(sum, Counts(["a", "bb", "cc", "ddd", "e", "ffff"]));

		(int Source, int Target)[] ends = [(0, 3), (2, 1), (3, 3)];
		sum = Mix(sum, Spans(ends, Centers(4)));
		var pairs = new[] { (1, 2), (3, 4) };
		sum = Mix(sum, pairs[1].Item1 * 10 + pairs[0].Item2);

		List<List<int>> rows = [[1, 2], [3]];
		var copied = rows.ToArray();
		rows[0].Add(9);
		sum = Mix(sum, copied.Length * 100 + copied[0].Count * 10 + copied[1][0]);
		var none = Array.Empty<List<string>>();
		List<int>[] given = [[4], [5, 6]];
		sum = Mix(sum, none.Length * 10 + given[1].Count);

		var slots = new Bins<string>(1);
		slots.Add("one");
		slots.Add("three");
		slots.Add("seven");
		sum = Mix(sum, slots.Total(text => text.Length));
		sum = Mix(sum, slots.GetOrDefault(3) == null ? 1 : 0);
		var shelves = new Bins<string>[] { slots, new Bins<string>(2) };
		sum = Mix(sum, shelves[0].Count * 10 + shelves[1].Count);
		slots.Clear();
		return Mix(sum, slots.Count * 10 + shelves[0].Count);
	}
}

/// <summary>An array of a type parameter that grows by <c>Array.Resize</c>.</summary>
internal sealed class Bins<T>
	where T : class
{
	private T?[] _items;
	private int _count;

	public Bins(int capacity)
	{
		_items = new T?[capacity];
	}

	public int Count => _count;

	public void Add(T item)
	{
		if (_count == _items.Length)
			Array.Resize(ref _items, _items.Length * 2);
		_items[_count] = item;
		_count++;
	}

	public T? GetOrDefault(int index) => index < _count ? _items[index] : null;

	public int Total(Func<T, int> measure)
	{
		var copy = new T[_count];
		for (var i = 0; i < _count; i++)
			copy[i] = _items[i]!;
		var sum = 0;
		foreach (var item in copy)
			sum += measure(item);
		return sum;
	}

	public void Clear()
	{
		Array.Clear(_items, 0, _count);
		_count = 0;
	}
}
