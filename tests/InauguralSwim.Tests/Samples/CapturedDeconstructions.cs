namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Locals that a deconstruction declares and that local functions and lambdas capture: lists that do not change, a list
/// and an int that change, a type parameter that changes, and the locals of a foreach that deconstructs its elements. A
/// local function that another calls takes the captures of both.
/// </summary>
internal static class CapturedDeconstructions
{
	public static int ProbeCapturedDeconstructedLocals()
	{
		var (low, high) = Split([3, 8, 1, 9, 4]);
		var (seen, count) = (new List<int>(), 0);
		bool Hits(int value) => low.Contains(value) || high.Contains(value);
		bool Fresh(int value) => Hits(value) && !seen.Contains(value);
		void Mark(int value)
		{
			if (Fresh(value))
			{
				seen.Add(value);
				count++;
			}
		}

		void Restart(int first) => seen = [first];
		foreach (var value in new[] { 8, 2, 8, 1 })
		{
			Mark(value);
		}

		var before = seen.Count;
		Restart(4);
		Mark(4);
		Mark(9);
		Mark(3);
		return before + (seen.Count * 10) + (count * 100) + (seen[2] * 1000) + (low.Count * 10000) + (high.Count * 100000);
	}

	public static int ProbeCapturedDeconstructedLoops()
	{
		var total = 0;
		var adds = new List<Action>();
		List<(int Key, int Weight)> pairs = [(1, 2), (3, 4)];
		foreach (var (key, weight) in pairs)
		{
			adds.Add(() => total += key * weight);
		}

		foreach (var add in adds)
		{
			add();
		}

		return total + (Last(["a", "b"], "z") == "b" ? 100 : 0) + (Last<string>([], "z") == "z" ? 1000 : 0) + (Last([5, 7], 0) * 10000);
	}

	private static (List<int> Low, List<int> High) Split(List<int> values)
	{
		var low = new List<int>();
		var high = new List<int>();
		foreach (var value in values)
		{
			if (value < 5)
			{
				low.Add(value);
			}
			else
			{
				high.Add(value);
			}
		}

		return (low, high);
	}

	private static T Last<T>(List<T> items, T fallback)
	{
		var (last, taken) = (fallback, 0);
		void Take(T item)
		{
			last = item;
			taken++;
		}

		foreach (var item in items)
		{
			Take(item);
		}

		return taken == items.Count ? last : fallback;
	}
}
