namespace InauguralSwim.Tests.Samples;

/// <summary>Tuples whose shapes differ only in the type arguments of their elements, which Java names apart.</summary>
internal static class TupleShapes
{
	public static (Dictionary<string, List<string>> Preds, Dictionary<string, List<string>> Succs) Neighbours(string[] from, string[] to)
	{
		var preds = new Dictionary<string, List<string>>();
		var succs = new Dictionary<string, List<string>>();
		for (var i = 0; i < from.Length; i++)
		{
			if (!succs.ContainsKey(from[i]))
				succs[from[i]] = new List<string>();
			succs[from[i]].Add(to[i]);
			if (!preds.ContainsKey(to[i]))
				preds[to[i]] = new List<string>();
			preds[to[i]].Add(from[i]);
		}

		return (preds, succs);
	}

	public static (Dictionary<string, double> Low, Dictionary<string, double> High) Bounds(string[] keys, double[] values)
	{
		var low = new Dictionary<string, double>();
		var high = new Dictionary<string, double>();
		for (var i = 0; i < keys.Length; i++)
		{
			low[keys[i]] = low.TryGetValue(keys[i], out var least) ? Math.Min(least, values[i]) : values[i];
			high[keys[i]] = high.TryGetValue(keys[i], out var most) ? Math.Max(most, values[i]) : values[i];
		}

		return (low, high);
	}

	public static (List<int> Evens, List<int> Odds) Split(int[] values)
	{
		var evens = new List<int>();
		var odds = new List<int>();
		foreach (var value in values)
		{
			if (value % 2 == 0)
				evens.Add(value);
			else
				odds.Add(value);
		}

		return (evens, odds);
	}

	public static (List<string> Short, List<string> Long) ByLength(string[] words, int limit)
	{
		var shorter = new List<string>();
		var longer = new List<string>();
		foreach (var word in words)
		{
			if (word.Length <= limit)
				shorter.Add(word);
			else
				longer.Add(word);
		}

		return (shorter, longer);
	}

	public static int ProbeTupleShapes()
	{
		var (preds, succs) = Neighbours(["a", "a", "b", "c"], ["b", "c", "c", "d"]);
		var bounds = Bounds(["x", "y", "x", "y"], [2.5, -1, 0.5, 4]);
		var split = Split([1, 2, 3, 4, 6, 9]);
		var (shorter, longer) = ByLength(["ox", "horse", "cat", "giraffe"], 3);
		var result = preds["c"].Count * 1000 + succs["a"].Count * 100 + preds.Count * 10 + succs.Count;
		result += (int)((bounds.High["y"] - bounds.Low["x"]) * 10) * 10000;
		result += (split.Evens[2] * 10 + split.Odds.Count) * 1000000;
		result += shorter.Count * 100000 + longer[1].Length;
		return result;
	}
}
