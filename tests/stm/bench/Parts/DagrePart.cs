using SplashTheMusical.Layout.Dagre;

namespace SplashTheMusical.Bench;

/// <summary>
/// The dagre layout on a graph of 100 nodes in the shape of a flowchart: each node has an edge from one of the 8 before
/// it, some have a second edge, and some edges have a label.
/// </summary>
internal sealed class DagrePart : BenchPart
{
	private const int Nodes = 100;

	private readonly DagreInput _input = Input();

	public override string Name => "dagre layout";

	public override int Run()
	{
		var graph = DagreLayout.Run(_input);
		return (int)(graph.Label.Width + graph.Label.Height);
	}

	public override int Hash()
	{
		var graph = DagreLayout.Run(_input);
		var hash = 17;
		foreach (var input in _input.Nodes)
		{
			var node = graph.Node(graph.NodeHandle(input.Id));
			hash = TextHash.Add(TextHash.Add(hash, node.X), node.Y);
		}

		foreach (var input in _input.Edges)
		{
			var points = graph.Edge(graph.FindEdge(graph.NodeHandle(input.V), graph.NodeHandle(input.W), input.Name)).Points;
			if (points is not null)
			{
				foreach (var point in points)
				{
					hash = TextHash.Add(TextHash.Add(hash, point.X), point.Y);
				}
			}
		}

		return hash;
	}

	private static DagreInput Input()
	{
		var random = new BenchRandom(2654435761);
		var nodes = new List<DagreNodeInput>(Nodes);
		var edges = new List<DagreEdgeInput>();
		for (var i = 0; i < Nodes; i++)
		{
			nodes.Add(new DagreNodeInput("n" + i, null, 60 + random.Next(80), 40));
			if (i == 0)
			{
				continue;
			}

			var first = i - 1 - random.Next(Math.Min(i, 8));
			edges.Add(Edge(first, i, random));
			var second = i - 1 - random.Next(Math.Min(i, 16));
			if (second != first && random.Next(3) == 0)
			{
				edges.Add(Edge(second, i, random));
			}
		}

		return new DagreInput(new DagreOptions("tb", 50, 10, 50, 8, 8), nodes, edges);
	}

	private static DagreEdgeInput Edge(int from, int to, BenchRandom random) =>
		random.Next(10) == 0
			? new DagreEdgeInput("n" + from, "n" + to, null, 1, 1, 40, 20)
			: new DagreEdgeInput("n" + from, "n" + to, null);
}
