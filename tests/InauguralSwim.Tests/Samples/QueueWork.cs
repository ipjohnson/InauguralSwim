namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Queue&lt;T&gt;, the class of the feature queue in every target, and OrderedDictionary&lt;TKey, TValue&gt;, each target's
/// own map, with the dictionaries and sets of strings that the ordinal comparer makes.
/// </summary>
internal static class QueueWork
{
	/// <summary>A breadth-first walk of links, with Enqueue, Dequeue and Count, and a set made with the ordinal comparer.</summary>
	public static int Walk(int[][] links, int start)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var queue = new Queue<int>();
		queue.Enqueue(start);
		seen.Add("n" + start);
		var sum = 0;
		while (queue.Count > 0)
		{
			var at = queue.Dequeue();
			sum = Mix(sum, at);
			foreach (var next in links[at])
			{
				if (seen.Add("n" + next))
					queue.Enqueue(next);
			}
		}

		return Mix(sum, seen.Count);
	}

	/// <summary>
	/// A ring that grows with its head in the middle, Peek, foreach from the head, TryDequeue of a queue that holds elements
	/// and of an empty one, Clear, and Dequeue of an empty queue, which throws InvalidOperationException.
	/// </summary>
	public static int Ring()
	{
		var queue = new Queue<int>();
		var sum = 0;
		for (var i = 0; i < 3; i++)
			queue.Enqueue(i);
		sum = Mix(sum, queue.Dequeue());
		for (var i = 3; i < 12; i++)
			queue.Enqueue(i * i);
		sum = Mix(sum, queue.Peek() * 100 + queue.Count);
		foreach (var value in queue)
			sum = Mix(sum, value);
		sum = Mix(sum, queue.Dequeue());
		queue.Enqueue(-1);
		while (queue.TryDequeue(out var taken))
			sum = Mix(sum, taken);
		sum = Mix(sum, queue.TryDequeue(out var none) ? 1 : 2);
		sum = Mix(sum, none);
		queue.Enqueue(7);
		queue.Clear();
		sum = Mix(sum, queue.Count);
		try
		{
			sum = Mix(sum, queue.Dequeue());
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 99);
		}

		return sum;
	}

	/// <summary>A queue of strings that holds null, and TryDequeue of an empty one, which writes null.</summary>
	public static string Names()
	{
		var queue = new Queue<string?>();
		queue.Enqueue("a");
		queue.Enqueue(null);
		queue.Enqueue("c");
		var text = queue.Peek() ?? "-";
		while (queue.TryDequeue(out var name))
			text += (name ?? "-") + ";";
		queue.TryDequeue(out var none);
		return text + (none is null ? "null" : "x");
	}

	/// <summary>
	/// OrderedDictionary made with the ordinal comparer: the indexer, ++, ContainsKey, TryGetValue of an int and of a list,
	/// Remove and an add after it, which goes last, Keys, Values, pairs and Count, and a dictionary of the ordinal comparer.
	/// </summary>
	public static string Ordered(string[] words)
	{
		var counts = new OrderedDictionary<string, int>(StringComparer.Ordinal);
		foreach (var word in words)
		{
			if (counts.ContainsKey(word))
				counts[word]++;
			else
				counts[word] = 1;
		}

		var groups = new OrderedDictionary<string, List<int>>(StringComparer.Ordinal);
		for (var i = 0; i < words.Length; i++)
		{
			if (!groups.TryGetValue(words[i], out var group))
			{
				group = [];
				groups[words[i]] = group;
			}

			group.Add(i);
		}

		counts.Remove(words[0]);
		counts[words[0]] = 100;
		var lengths = new Dictionary<string, int>(StringComparer.Ordinal);
		var text = "";
		foreach (var key in counts.Keys)
		{
			text += key + ";";
			lengths[key] = key.Length;
		}

		foreach (var value in counts.Values)
			text += value + ";";
		foreach (var (word, at) in groups)
		{
			text += word + "=";
			foreach (var i in at)
				text += i + ",";
			text += ";";
		}

		text += counts.TryGetValue("zz", out var missing) ? "has" : "none" + missing;
		return text + counts.Count + lengths.Count + counts[words[1]];
	}

	/// <summary>
	/// A queue of tuples, as STM's architecture walks its grid: Enqueue, Peek, Dequeue, Count and foreach, and the
	/// elements in a set. Java writes the tuple as a class of the unit that calls Dequeue, not of the feature queue.
	/// </summary>
	public static int ProbeTupleQueue()
	{
		var queue = new Queue<(int X, int Y)>();
		var seen = new HashSet<(int, int)>();
		queue.Enqueue((0, 0));
		var sum = 0;
		while (queue.Count > 0)
		{
			var current = queue.Dequeue();
			if (!seen.Add(current))
				continue;
			sum = Mix(sum, current.X * 10 + current.Y);
			if (current.X < 2)
				queue.Enqueue((current.X + 1, current.Y));
			if (current.Y < 2)
				queue.Enqueue((current.X, current.Y + 1));
			if (queue.Count > 0)
				sum = Mix(sum, queue.Peek().X);
		}

		queue.Enqueue((7, 8));
		queue.Enqueue((9, 10));
		foreach (var item in queue)
			sum = Mix(sum, item.X * item.Y);
		return Mix(sum, seen.Count);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
