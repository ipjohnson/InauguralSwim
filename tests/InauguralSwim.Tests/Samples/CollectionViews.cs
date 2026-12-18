using System.Collections.ObjectModel;

namespace InauguralSwim.Tests.Samples;

/// <summary>A remark that a collection of remarks gathers, a record that lists hold by reference.</summary>
internal sealed record Remark(string Text, int Weight);

/// <summary>
/// Lists passed as ICollection&lt;T&gt; and IReadOnlyCollection&lt;T&gt;, sets as IReadOnlySet&lt;T&gt;, Array.AsReadOnly,
/// AddRange of a span, HashSet&lt;T&gt;.UnionWith, and LinkedList&lt;T&gt;, the class of the feature linked_list in every
/// target.
/// </summary>
internal static class CollectionViews
{
	private static readonly int[] Kinds = [3, 5];

	private static readonly ReadOnlyCollection<int> KindList = Array.AsReadOnly(Kinds);

	public static int Probe()
	{
		var sum = 0;
		sum = Mix(sum, Collections());
		sum = Mix(sum, Sets());
		sum = Mix(sum, Ranges());
		sum = Mix(sum, Views());
		sum = Mix(sum, Linked());
		return sum;
	}

	/// <summary>A list as ICollection, which Add, Count, Contains, Clear and foreach reach, and as IReadOnlyCollection.</summary>
	private static int Collections()
	{
		var sum = 0;
		var remarks = new List<Remark>();
		sum = Mix(sum, Gather(remarks, "alpha"));
		sum = Mix(sum, Gather(remarks, "be"));
		sum = Mix(sum, Gather(null, "none"));
		sum = Mix(sum, remarks[1].Weight);
		ICollection<string> names = new List<string> { "a", "b" };
		names.Add("c");
		sum = Mix(sum, names.Contains("b") ? 1 : 2);
		sum = Mix(sum, names.Count);
		foreach (var name in names)
			sum = Mix(sum, name[0]);
		IReadOnlyCollection<string> allowed = ["x", "yy"];
		sum = Mix(sum, Allows(allowed, "yy") ? 1 : 2);
		sum = Mix(sum, Allows(allowed, "z") ? 1 : 2);
		sum = Mix(sum, allowed.Count);
		IEnumerable<int> none = new List<int>();
		IEnumerable<int> some = [4];
		sum = Mix(sum, none is IReadOnlyCollection<int> { Count: 0 } ? 3 : 4);
		sum = Mix(sum, some is IReadOnlyCollection<int> { Count: 0 } ? 3 : 4);
		names.Clear();
		sum = Mix(sum, names.Count);
		return sum;
	}

	private static int Gather(ICollection<Remark>? into, string text)
	{
		into?.Add(new Remark(text, text.Length));
		return into?.Count ?? -1;
	}

	private static bool Allows(IReadOnlyCollection<string> allowed, string name)
	{
		if (allowed is ICollection<string> collection)
			return collection.Contains(name);
		foreach (var item in allowed)
		{
			if (item == name)
				return true;
		}

		return false;
	}

	/// <summary>A HashSet as IReadOnlySet, which Count, Contains and foreach reach, and UnionWith of lists.</summary>
	private static int Sets()
	{
		var sum = 0;
		var held = new HashSet<string>(StringComparer.Ordinal);
		held.Add("a");
		held.UnionWith(new List<string> { "b", "a", "c" });
		held.UnionWith(Parts());
		IReadOnlySet<string> view = held;
		sum = Mix(sum, view.Count);
		sum = Mix(sum, Marked(view, "c"));
		sum = Mix(sum, Marked(view, "z"));
		sum = Mix(sum, Marked(null, "c"));
		foreach (var item in view)
			sum = Mix(sum, item[0]);
		var cells = new HashSet<(int, int)>();
		cells.UnionWith([(1, 2), (1, 2), (3, 4)]);
		sum = Mix(sum, cells.Count);
		sum = Mix(sum, cells.Contains((3, 4)) ? 1 : 2);
		return sum;
	}

	private static List<string> Parts() => ["d", "b"];

	private static int Marked(IReadOnlySet<string>? marked, string id) => marked is not null && marked.Contains(id) ? 1 : 0;

	/// <summary>
	/// AddRange of spans of strings, ints and records, of a slice, of a local and of a call that returns a span, and after
	/// ?. of a list that is null and of one that is not.
	/// </summary>
	private static int Ranges()
	{
		var sum = 0;
		var list = new List<string> { "s" };
		string[] words = ["one", "two", "three", "four"];
		list.AddRange(words.AsSpan(1, 2));
		ReadOnlySpan<string> span = words;
		list.AddRange(span[2..]);
		foreach (var word in list)
			sum = Mix(sum, word.Length * 31 + word[0]);
		var ints = new List<int> { 1 };
		int[] numbers = [5, 6, 7];
		ints.AddRange(numbers.AsSpan());
		ints.AddRange(Tail(numbers));
		var none = Pick(ints, false);
		none?.AddRange(numbers.AsSpan());
		var some = Pick(ints, true);
		some?.AddRange(numbers.AsSpan(2));
		none?.AddRange(Tail(numbers));
		some?.AddRange(Tail(numbers));
		foreach (var number in ints)
			sum = Mix(sum, number);
		var remarks = new List<Remark>();
		Remark[] given = [new("p", 1), new("q", 2)];
		remarks.AddRange(given.AsSpan());
		remarks.AddRange(ReadOnlySpan<Remark>.Empty);
		sum = Mix(sum, remarks.Count);
		sum = Mix(sum, ReferenceEquals(remarks[1], given[1]) ? 1 : 2);
		return sum;
	}

	private static List<int>? Pick(List<int> list, bool given) => given ? list : null;

	private static ReadOnlySpan<int> Tail(ReadOnlySpan<int> values) => values[1..];

	/// <summary>Array.AsReadOnly, a view that sees the array's later writes, in a local and in a static field.</summary>
	private static int Views()
	{
		var sum = 0;
		int[] values = [1, 2, 3];
		var view = Array.AsReadOnly(values);
		values[1] = 20;
		sum = Mix(sum, view[1]);
		sum = Mix(sum, view.Count);
		sum = Mix(sum, view.Contains(3) ? 1 : 2);
		foreach (var kind in KindList)
			sum = Mix(sum, kind);
		var names = new ReadOnlyCollection<string>(["m", "n"]);
		sum = Mix(sum, names.IndexOf("n"));
		return sum;
	}

	/// <summary>
	/// A LinkedList filled from a list, from each end and around its nodes, walked by foreach and by its nodes both ways,
	/// emptied from its first node, and the InvalidOperationException of RemoveFirst of an empty list and of a node of
	/// another list.
	/// </summary>
	private static int Linked()
	{
		var sum = 0;
		var words = new LinkedList<string>(new List<string> { "a", "bb", "ccc" });
		sum = Mix(sum, words.Count);
		var first = words.AddFirst("z");
		var last = words.AddLast("end");
		words.AddAfter(first, "y");
		words.AddBefore(last, "pre");
		sum = Mix(sum, words.Count);
		foreach (var word in words)
			sum = Mix(sum, word.Length * 31 + word[0]);
		words.RemoveFirst();
		words.RemoveLast();
		sum = Mix(sum, last.List == null ? 1 : 2);
		sum = Mix(sum, first.Next == null ? 1 : 2);
		for (var node = words.Last; node is not null; node = node.Previous)
			sum = Mix(sum, node.Value.Length);
		words.Last!.Value = "post";
		sum = Mix(sum, words.Last.Value[1]);
		var second = words.First?.Next;
		if (second is not null)
			words.Remove(second);
		while (words.First is { } node)
		{
			sum = Mix(sum, node.Value[0]);
			words.RemoveFirst();
			if (node.Value == "a")
				words.AddFirst("q");
		}

		sum = Mix(sum, words.Count);
		sum = Mix(sum, words.First == null ? 1 : 2);
		try
		{
			words.RemoveFirst();
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 77);
		}

		var other = new LinkedList<int>();
		var stray = other.AddLast(4);
		var mine = new LinkedList<int>();
		try
		{
			mine.AddAfter(stray, 5);
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 78);
		}

		other.Clear();
		sum = Mix(sum, stray.List == null ? 1 : 2);
		sum = Mix(sum, other.Count + mine.Count);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
