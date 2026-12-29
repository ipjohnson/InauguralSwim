using SplashTheMusical.Layout.Cose;

namespace SplashTheMusical.Bench;

/// <summary>The cose-bilkent layout on a tree of 30 nodes with 5 more edges between its branches.</summary>
internal sealed class CosePart : BenchPart
{
	private const int Nodes = 30;

	private readonly List<CoseLayoutNode> _nodes = [];
	private readonly List<CoseLayoutEdge> _edges = [];

	public CosePart()
	{
		for (var i = 0; i < Nodes; i++)
		{
			_nodes.Add(new CoseLayoutNode("n" + i, 50 + (i % 5 * 10), 30));
			if (i > 0)
			{
				_edges.Add(new CoseLayoutEdge("e" + i, "n" + ((i - 1) / 3), "n" + i));
			}
		}

		for (var i = 0; i < 5; i++)
		{
			_edges.Add(new CoseLayoutEdge("c" + i, "n" + (12 + i), "n" + (22 + i)));
		}
	}

	public override string Name => "cose layout";

	public override int Run()
	{
		var (nodes, edges) = CoseBilkentLayout.Execute(_nodes, _edges, new CoseRandom());
		return (int)nodes[^1].X + (int)edges[^1].MidY;
	}

	public override int Hash()
	{
		var (nodes, edges) = CoseBilkentLayout.Execute(_nodes, _edges, new CoseRandom());
		var hash = 17;
		foreach (var node in nodes)
		{
			hash = TextHash.Add(TextHash.Add(hash, node.X), node.Y);
		}

		foreach (var edge in edges)
		{
			hash = TextHash.Add(TextHash.Add(hash, edge.StartX), edge.StartY);
			hash = TextHash.Add(TextHash.Add(hash, edge.EndX), edge.EndY);
		}

		return hash;
	}
}
