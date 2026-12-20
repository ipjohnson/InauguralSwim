namespace InauguralSwim.Tests.Samples;

/// <summary>A pair of labels, the type argument of <see cref="Ranking{TNode, TEdge}"/>.</summary>
internal sealed class LabelPair
{
	public LabelPair(int low, int high)
	{
		Low = low;
		High = high;
	}

	public int Low { get; set; }

	public int High { get; set; }
}

/// <summary>A generic graph of ranks, held by a property initialized with <c>null!</c>.</summary>
internal sealed class Ranking<TNode, TEdge>
	where TNode : class
	where TEdge : class
{
	public Ranking(TNode root, TEdge edge)
	{
		Root = root;
		Edge = edge;
	}

	public TNode Root { get; }

	public TEdge Edge { get; }
}

/// <summary>
/// Members initialized with <c>null!</c>, which a method or a constructor sets before any code reads them: an
/// auto-property of a generic type with a private setter, a private field, a readonly field, and a property whose getter
/// makes its field with <c>??=</c>.
/// </summary>
internal sealed class RankedTree
{
	private readonly string _name = null!;
	private List<int> _ranks = null!;

	public RankedTree(string name)
	{
		_name = name;
	}

	public Ranking<LabelPair, LabelPair> Graph { get; private set; } = null!;

	public List<int> Sizes { get => field ??= [_name.Length, 2]; private set; } = null!;

	public void Build(int count)
	{
		_ranks = [];
		for (var i = 0; i < count; i++)
			_ranks.Add(i * i);
		Graph = new Ranking<LabelPair, LabelPair>(new LabelPair(0, count), new LabelPair(1, _ranks[count - 1]));
	}

	public void Reset() => Sizes = [7];

	public int Sum()
	{
		var sum = Graph.Root.High * 100 + Graph.Edge.High + _name.Length * 1000;
		foreach (var rank in _ranks)
			sum += rank;
		foreach (var size in Sizes)
			sum = sum * 31 + size;
		return sum;
	}
}

/// <summary>Members initialized with <c>null!</c> are set before they are read, and then read as C# reads them.</summary>
internal static class ForgivenNulls
{
	public static int Probe()
	{
		var tree = new RankedTree("dagre");
		tree.Build(4);
		var first = tree.Sum();
		tree.Reset();
		tree.Build(3);
		return unchecked(first * 7 + tree.Sum());
	}
}
