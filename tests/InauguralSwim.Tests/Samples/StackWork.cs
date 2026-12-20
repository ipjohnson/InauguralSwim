using System.Collections.Immutable;

namespace InauguralSwim.Tests.Samples;

/// <summary>A glyph with its attributes, which a record compares by its arrays' references, as C# compares ImmutableArrays.</summary>
internal sealed record Glyph(string Name, ImmutableArray<string> Attributes);

/// <summary>A node of a tree with a weight, as STM's TreemapNode is.</summary>
internal sealed class Branch(int weight)
{
	public int Weight { get; } = weight;

	public List<Branch> Children { get; } = [];

	public Branch Add(int weight)
	{
		var child = new Branch(weight);
		Children.Add(child);
		return child;
	}
}

/// <summary>
/// Stack&lt;T&gt;, the class of the feature stack in every target, ImmutableArray&lt;T&gt;, each target's list, and an
/// assignment to an entry of a dictionary whose value is returned.
/// </summary>
internal sealed class StackWork
{
	/// <summary>The marker types with a margin, a static ImmutableArray of constants.</summary>
	public static ImmutableArray<string> Margins { get; } = ["cross", "point", "circle"];

	private readonly Stack<List<int>> _spare = new();
	private readonly Dictionary<int, bool> _seen = [];

	/// <summary>
	/// TryPop, TryPeek and TryDequeue of a stack and a queue of a class: a walk of a tree with a stack, as STM's Treemap
	/// sums its nodes, and of an empty stack and queue, which write null.
	/// </summary>
	public static int ProbeClassStacks()
	{
		var root = new Branch(1);
		var left = root.Add(2);
		left.Add(3);
		left.Add(4);
		root.Add(5).Add(6);
		var stack = new Stack<Branch>();
		stack.Push(root);
		var sum = 0;
		while (stack.TryPop(out var node))
		{
			sum = Mix(sum, node.Weight);
			foreach (var child in node.Children)
				stack.Push(child);
		}

		sum = Mix(sum, stack.TryPop(out var none) ? 1 : 2);
		sum = Mix(sum, none is null ? 3 : 4);
		sum = Mix(sum, stack.TryPeek(out var unseen) ? 1 : 2);
		sum = Mix(sum, unseen is null ? 3 : 4);
		stack.Push(left);
		sum = Mix(sum, stack.TryPeek(out var top) ? top.Weight : -1);
		var queue = new Queue<Branch>();
		queue.Enqueue(root);
		while (queue.TryDequeue(out var next))
		{
			sum = Mix(sum, next.Weight * 10);
			foreach (var child in next.Children)
				queue.Enqueue(child);
		}

		sum = Mix(sum, queue.TryDequeue(out var empty) ? 1 : 2);
		return Mix(sum, empty is null ? 3 : 4);
	}

	/// <summary>
	/// Push, Pop, Peek, Count, foreach from the top, TryPop and TryPeek of a stack that holds elements and of an empty one,
	/// Clear, and Pop of an empty stack, which throws InvalidOperationException.
	/// </summary>
	public static int Piles()
	{
		var stack = new Stack<int>();
		var sum = 0;
		for (var i = 0; i < 6; i++)
			stack.Push(i * i);
		sum = Mix(sum, stack.Pop());
		sum = Mix(sum, stack.Peek() * 100 + stack.Count);
		foreach (var value in stack)
			sum = Mix(sum, value);
		stack.Push(-1);
		while (stack.TryPop(out var taken))
			sum = Mix(sum, taken);
		sum = Mix(sum, stack.TryPop(out var none) ? 1 : 2);
		sum = Mix(sum, none);
		sum = Mix(sum, stack.TryPeek(out var unseen) ? 1 : 2);
		sum = Mix(sum, unseen);
		stack.Push(7);
		stack.Clear();
		sum = Mix(sum, stack.Count);
		try
		{
			sum = Mix(sum, stack.Pop());
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 99);
		}

		var names = new Stack<string?>();
		names.Push(null);
		names.Push("b");
		var text = names.Pop() ?? "-";
		sum = Mix(sum, text.Length + (names.Peek() is null ? 10 : 20));
		return sum;
	}

	/// <summary>A pre-order walk of a tree of links with a stack, and a stack of lists that are used again.</summary>
	public static int Walks(int[][] children)
	{
		var order = new List<int>();
		var stack = new Stack<int>();
		stack.Push(0);
		while (stack.TryPop(out var node))
		{
			order.Add(node);
			for (var i = children[node].Length - 1; i >= 0; i--)
				stack.Push(children[node][i]);
		}

		var sum = 0;
		foreach (var visited in order)
			sum = Mix(sum, visited);
		var work = new StackWork();
		for (var round = 0; round < 3; round++)
		{
			var cell = work._spare.Count > 0 ? work._spare.Pop() : [];
			sum = Mix(sum, cell.Count);
			cell.Add(round);
			work._spare.Push(cell);
		}

		return Mix(sum, work._spare.Peek().Count);
	}

	/// <summary>
	/// A static ImmutableArray and ones of a switch, with Length, IsEmpty, Contains, IndexOf, the indexer and foreach, and
	/// records that hold one, which are equal when they hold the same array.
	/// </summary>
	public static int Immutables(bool neo)
	{
		var sum = Margins.Length;
		sum = Mix(sum, Margins.Contains("point") ? 1 : 2);
		sum = Mix(sum, Margins.Contains("barb") ? 1 : 2);
		sum = Mix(sum, Margins.IndexOf("circle"));
		sum = Mix(sum, Margins[1].Length);
		foreach (var set in SetsFor(neo ? 1 : 0, neo))
			sum = Mix(sum, set.Length);
		ImmutableArray<int> none = [];
		sum = Mix(sum, none.IsEmpty ? 1 : 2);
		sum = Mix(sum, Total(SetsFor(2, neo).Length, [4, 5, 6]));
		var attributes = SetsFor(0, neo);
		var first = new Glyph("a", attributes);
		var same = new Glyph("a", attributes);
		var other = new Glyph("a", SetsFor(0, neo));
		sum = Mix(sum, first == same ? 1 : 2);
		sum = Mix(sum, first == other ? 1 : 2);
		return Mix(sum, first.Attributes.Length);
	}

	/// <summary>Whether a key was new, from an assignment to an entry of a dictionary whose value is returned.</summary>
	public static int Marks()
	{
		var work = new StackWork();
		var sum = 0;
		int[] keys = [3, 1, 3, 4, 1];
		foreach (var key in keys)
			sum = Mix(sum, work.Mark(key) ? 1 : 2);
		return Mix(sum, work._seen.Count);
	}

	private bool Mark(int key)
	{
		if (_seen.ContainsKey(key))
			return _seen[key] = false;
		var flag = key % 2 == 0;
		_seen[key] = flag;
		return _seen[key] = true;
	}

	private static ImmutableArray<string> SetsFor(int kind, bool neo) => kind switch
	{
		0 => ["point", "circle", "cross"],
		1 => neo ? ["barbNeo"] : ["barb"],
		_ => [],
	};

	private static int Total(int start, ImmutableArray<int> values)
	{
		var sum = start;
		for (var i = 0; i < values.Length; i++)
			sum = Mix(sum, values[i]);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
