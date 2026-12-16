namespace InauguralSwim.Tests.Samples;

/// <summary>A tree's values in slices of one array, which its getters return as spans.</summary>
internal sealed class SlicedTree
{
	private readonly int[] _values;
	private readonly int _size;
	private int[] _nodes = [];

	public SlicedTree(int size)
	{
		_size = size;
		_values = new int[3 * size];
	}

	public Span<int> Low => _values.AsSpan(0, _size);

	public Span<int> Lim => _values.AsSpan(_size, _size);

	public Span<int> Parent => _values.AsSpan(2 * _size, _size);

	/// <summary>The nodes from the last down, in an array of the tree that a longer call makes again.</summary>
	public ReadOnlySpan<int> Nodes(int count)
	{
		if (_nodes.Length < count)
			_nodes = new int[Math.Max(count, _nodes.Length * 2)];
		var nodes = _nodes.AsSpan(0, count);
		for (var i = 0; i < count; i++)
			nodes[i] = count - i;
		return nodes;
	}
}

/// <summary>
/// Spans that getters return as slices of an array field, read in a loop's condition and step, static tables of
/// constants as spans, and local functions named as a local is, and made delegates.
/// </summary>
internal static class SpanTables
{
	private static ReadOnlySpan<double> Coefficients => [0.5, -0.25, 0.125, 6];

	private static ReadOnlySpan<int> Masks =>
	[
		0x3FF921FB, 0x400921FB,
		7,
	];

	/// <summary>The slices of a tree, read in the conditions and steps of loops, where the output cannot read them into locals first.</summary>
	public static int Slices()
	{
		var tree = new SlicedTree(5);
		for (var i = 0; i < 5; i++)
		{
			tree.Low[i] = i;
			tree.Lim[i] = i + 2;
			tree.Parent[i] = i - 1;
		}

		var sum = 0;
		for (var lim = tree.Low[1]; lim <= tree.Lim[1]; lim++)
			sum = Mix(sum, lim);
		var at = 4;
		while (tree.Parent[at] >= 0 && !Within(2, tree.Low[at], tree.Lim[at]))
			at = tree.Parent[at];
		sum = Mix(sum, at);
		for (var v = 4; v > 0; v = tree.Parent[v])
			sum = Mix(sum, v * 10);
		var nodes = tree.Nodes(3);
		foreach (var node in nodes)
			sum = Mix(sum, node);
		var more = tree.Nodes(6);
		return Mix(sum, more[0] * 100 + more.Length);
	}

	/// <summary>Static tables of doubles and ints as spans, read in nested calls, in a conditional, by Length and by foreach.</summary>
	public static int Tables(double x)
	{
		var folded = Fold(x, Fold(x, Coefficients[3], Coefficients[2]), Coefficients[1]);
		var sum = (int)(folded * 1000);
		sum = Mix(sum, x > 1 ? Masks[0] + Masks[2] : -Masks[1] - Masks[2]);
		sum = Mix(sum, Coefficients.Length);
		foreach (var mask in Masks)
			sum = Mix(sum, mask);
		return sum;
	}

	/// <summary>
	/// A local function whose name in camel case is a local's, a static one passed to Sort as a Comparison, one that
	/// captures a local passed as a Func, and string.CompareOrdinal, which has a binding, passed to Sort.
	/// </summary>
	public static int Locals(string[] ids)
	{
		var positions = new Dictionary<string, double>(StringComparer.Ordinal);
		for (var i = 0; i < ids.Length; i++)
			positions[ids[i]] = i * 1.5;

		double Position(string id) => positions.GetValueOrDefault(id, -1);

		var sum = 0;
		var sorted = new List<string>();
		foreach (var id in ids)
		{
			var position = Position(id);
			sum = Mix(sum, (int)(position * 2));
			sorted.Add(id);
		}

		sum = Mix(sum, (int)Position("missing"));

		static int ByLength(string a, string b) => a.Length - b.Length;

		sorted.Sort(ByLength);
		foreach (var id in sorted)
			sum = Mix(sum, id.Length);
		var limit = 2;

		bool Short(string id) => id.Length <= limit;

		sum = Mix(sum, Count(sorted, Short));
		sorted.Sort(string.CompareOrdinal);
		foreach (var id in sorted)
			sum = Mix(sum, id[0]);
		return sum;
	}

	private static bool Within(int value, int low, int lim) => value >= low && value <= lim;

	private static double Fold(double x, double a, double b) => a * x + b;

	private static int Count(List<string> items, Func<string, bool> test)
	{
		var count = 0;
		foreach (var item in items)
		{
			if (test(item))
				count++;
		}

		return count;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
