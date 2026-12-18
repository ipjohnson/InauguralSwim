namespace InauguralSwim.Tests;

/// <summary>Holds the features linked_list and linked_list_node to .NET's LinkedList&lt;T&gt; and LinkedListNode&lt;T&gt;.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature linked_list gives what LinkedList&lt;T&gt; gives for runs of random AddFirst, AddLast, AddBefore,
	/// AddAfter, Remove, RemoveFirst, RemoveLast and Clear, with its Count, its values from First by Next and from Last by
	/// Previous, and the values At reads in order after each, and throws InvalidOperationException where LinkedList&lt;T&gt;
	/// does, for an empty list and for a node of no list.
	/// </summary>
	[VerifyTest]
	public void TheFeatureLinkedListGivesWhatLinkedListGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new System.Collections.Generic.LinkedList<int>();
			var actual = new InauguralSwim.Features.LinkedList<int>();
			var expectedNodes = new List<System.Collections.Generic.LinkedListNode<int>>();
			var actualNodes = new List<InauguralSwim.Features.LinkedListNode<int>>();
			for (var step = 0; step < 200 && differ.Count == 0; step++)
			{
				var value = random.Next(1000);
				var at = expectedNodes.Count == 0 ? -1 : random.Next(expectedNodes.Count);
				var (want, got) = random.Next(16) switch
				{
					< 3 => (Keep(() => expected.AddFirst(value), expectedNodes), Keep(() => actual.AddFirst(value), actualNodes)),
					< 6 => (Keep(() => expected.AddLast(value), expectedNodes), Keep(() => actual.AddLast(value), actualNodes)),
					< 8 when at >= 0 => (Keep(() => expected.AddBefore(expectedNodes[at], value), expectedNodes), Keep(() => actual.AddBefore(actualNodes[at], value), actualNodes)),
					< 10 when at >= 0 => (Keep(() => expected.AddAfter(expectedNodes[at], value), expectedNodes), Keep(() => actual.AddAfter(actualNodes[at], value), actualNodes)),
					< 12 when at >= 0 => (Run(() => { expected.Remove(expectedNodes[at]); return 0; }), Run(() => { actual.Remove(actualNodes[at]); return 0; })),
					12 => (Run(() => { expected.RemoveFirst(); return 0; }), Run(() => { actual.RemoveFirst(); return 0; })),
					13 => (Run(() => { expected.RemoveLast(); return 0; }), Run(() => { actual.RemoveLast(); return 0; })),
					14 when random.Next(4) == 0 => (Run(() => { expected.Clear(); return 0; }), Run(() => { actual.Clear(); return 0; })),
					_ => ("none", "none"),
				};
				want += $" {expected.Count}: {string.Join(',', expected)} back {string.Join(',', Back(expected.Last, node => node.Previous, node => node.Value))}";
				var read = new List<int>();
				for (var i = 0; i < actual.Count; i++)
					read.Add(actual.At(i));
				got += $" {actual.Count}: {string.Join(',', Back(actual.First, node => node.Next, node => node.Value))} back {string.Join(',', Back(actual.Last, node => node.Previous, node => node.Value))}";
				if (string.Join(',', read) != string.Join(',', expected))
					got += $" At {string.Join(',', read)}";
				for (var i = 0; i < expectedNodes.Count; i++)
				{
					if ((expectedNodes[i].List is null) != (actualNodes[i].List is null) || (expectedNodes[i].Next is null) != (actualNodes[i].Next is null))
						got += $" node {i} differs";
				}

				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and LinkedList gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature linked_list is made from a list in its order, holds null as LinkedList&lt;string?&gt; does, and sets a
	/// node's Value in place.
	/// </summary>
	[VerifyTest]
	public void TheFeatureLinkedListIsMadeFromAListAndSetsAValue()
	{
		var list = new InauguralSwim.Features.LinkedList<string?>(["a", null, "c"]);
		list.Count.Should().Be(3);
		list.First!.Next!.Value.Should().BeNull();
		list.Last!.Value = "z";
		list.Last.Previous!.Previous!.Value.Should().Be("a");
		list.At(2).Should().Be("z");
		list.First.List.Should().BeSameAs(list);
	}

	private static string Keep<TNode>(Func<TNode> add, List<TNode> nodes)
	{
		try
		{
			nodes.Add(add());
			return "added";
		}
		catch (InvalidOperationException exception)
		{
			return exception.GetType().Name;
		}
	}

	private static IEnumerable<int> Back<TNode>(TNode? start, Func<TNode, TNode?> step, Func<TNode, int> value)
		where TNode : class
	{
		for (var node = start; node is not null; node = step(node))
			yield return value(node);
	}
}
