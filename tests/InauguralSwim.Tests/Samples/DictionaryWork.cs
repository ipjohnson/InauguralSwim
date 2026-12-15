namespace InauguralSwim.Tests.Samples;

/// <summary>The suits of a card, an enum that keys a dictionary.</summary>
internal enum Suit
{
	Clubs,
	Diamonds,
	Hearts,
	Spades,
}

/// <summary>A record with a dictionary, which its equality compares by the dictionary's reference, as C# does.</summary>
internal sealed record WordTally(string Name, Dictionary<string, int> Counts);

/// <summary>A class that holds a dictionary and a set in fields and gives the dictionary as an IReadOnlyDictionary.</summary>
internal sealed class Roster
{
	private readonly Dictionary<int, Racer> _byNumber = [];
	private readonly HashSet<string> _names = new();

	public IReadOnlyDictionary<int, Racer> ByNumber => _byNumber;

	public int Count => _byNumber.Count;

	/// <summary>Enters a racer whose name is new, which HashSet's Add gives.</summary>
	public bool Enter(Racer racer)
	{
		if (!_names.Add(racer.Name))
			return false;
		_byNumber.Add(racer.Number, racer);
		return true;
	}

	public Racer? Find(int number) => _byNumber.TryGetValue(number, out var racer) ? racer : null;
}

/// <summary>
/// Dictionaries and sets of strings, ints, chars, an enum and a class of the sources: filled, read, written, enumerated in
/// the order of insertion through their keys, values and pairs, and a missing key, which throws.
/// </summary>
internal static class DictionaryWork
{
	/// <summary>Counts each word, with ContainsKey, ++ of an entry and an assignment of one.</summary>
	public static Dictionary<string, int> Count(string[] words)
	{
		var counts = new Dictionary<string, int>();
		foreach (var word in words)
		{
			if (counts.ContainsKey(word))
				counts[word]++;
			else
				counts[word] = 1;
		}

		return counts;
	}

	/// <summary>A hash of the pairs in the order the dictionary enumerates them.</summary>
	public static int Weighted(IReadOnlyDictionary<string, int> counts)
	{
		var sum = 0;
		foreach (var pair in counts)
			sum = unchecked(sum * 31 + pair.Key.Length * 1000 + pair.Value);
		return sum;
	}

	/// <summary>The keys, the values and the pairs in the order of insertion, through Keys, Values and a deconstruction.</summary>
	public static string Listed(Dictionary<string, int> counts)
	{
		var text = "";
		foreach (var key in counts.Keys)
			text += key + ";";
		foreach (var value in counts.Values)
			text += value + ";";
		foreach (var (word, count) in counts)
			text += word + "=" + count + ";";
		return text;
	}

	public static int ReadOnly(IReadOnlyDictionary<string, int> counts) => counts.Count * 100 + counts["a"] + (counts.ContainsKey("zz") ? 1000 : 0);

	/// <summary>Reads a key, which throws KeyNotFoundException in .NET and in every target when the dictionary does not hold it.</summary>
	public static int Missing(Dictionary<string, int> counts, string key)
	{
		try
		{
			return counts[key];
		}
		catch (KeyNotFoundException)
		{
			return -1;
		}
	}

	/// <summary>Adds a key twice, which Add refuses with ArgumentException, and removes it twice, which throws KeyNotFoundException itself.</summary>
	public static int Twice(Dictionary<string, int> counts, string key)
	{
		var sum = 0;
		try
		{
			counts.Add(key, 1);
			sum += 1;
			counts.Add(key, 2);
			sum += 10;
		}
		catch (ArgumentException)
		{
			sum += 100;
		}

		try
		{
			if (!counts.Remove(key))
				throw new KeyNotFoundException("not there");
			sum += 1000;
			if (!counts.Remove(key))
				throw new KeyNotFoundException("removed");
			sum += 10000;
		}
		catch (KeyNotFoundException)
		{
			sum += 100000;
		}

		return sum;
	}

	/// <summary>Compound assignments of entries: += and -- of ints, *= of longs and += of strings, by chars.</summary>
	public static int Compound(string text)
	{
		var letters = new Dictionary<char, int>();
		var powers = new Dictionary<char, long>();
		var runs = new Dictionary<char, string>();
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (!letters.ContainsKey(c))
			{
				letters[c] = 0;
				powers[c] = 1L;
				runs[c] = "";
			}

			letters[c] += i;
			powers[c] *= 3;
			runs[c] += c;
			letters[c]--;
		}

		var sum = 0;
		foreach (var (letter, total) in letters)
			sum = unchecked(sum * 31 + letter * 100 + total);
		foreach (var pair in powers)
			sum = unchecked(sum * 31 + (int)(pair.Value % 1000));
		foreach (var run in runs.Values)
			sum = unchecked(sum * 31 + run.Length);
		return sum;
	}

	/// <summary>A set: a collection expression, Add's result, Remove, Contains, Count, a copy of a list, foreach and Clear.</summary>
	public static int Sets(List<int> values, int repeated)
	{
		HashSet<int> seen = [3, 1, repeated, 2];
		var sum = seen.Count;
		foreach (var value in values)
			sum = Mix(sum, seen.Add(value) ? 1 : 0);
		sum = Mix(sum, seen.Remove(1) ? 1 : 0);
		sum = Mix(sum, seen.Remove(1) ? 1 : 0);
		sum = Mix(sum, (seen.Contains(2) ? 10 : 0) + (seen.Contains(1) ? 1 : 0));
		foreach (var value in seen)
			sum = Mix(sum, value);
		var copied = new HashSet<int>(values);
		sum = Mix(sum, copied.Count);
		foreach (var value in copied)
			sum = Mix(sum, value);
		copied.Clear();
		return Mix(sum, copied.Count);
	}

	/// <summary>A dictionary and a set of objects of a class of the sources, which every target compares by their references.</summary>
	public static int ByReference()
	{
		var ada = new Racer("ada", 7, 61);
		var twin = new Racer("ada", 7, 61);
		var laps = new Dictionary<Racer, int>();
		laps[ada] = 1;
		laps[twin] = 2;
		laps[ada] += 10;
		HashSet<Racer> entered = [ada];
		return laps.Count * 100000 + laps[ada] * 100 + laps[twin] + (entered.Contains(twin) ? 1000 : 0) + (entered.Contains(ada) ? 10000 : 0);
	}

	/// <summary>A dictionary by an enum, counted with TryGetValue, which writes 0 when the key is missing.</summary>
	public static int Suits(Suit[] hand)
	{
		var bySuit = new Dictionary<Suit, int>();
		foreach (var suit in hand)
		{
			bySuit.TryGetValue(suit, out var held);
			bySuit[suit] = held + 1;
		}

		var sum = 0;
		foreach (var (kind, count) in bySuit)
			sum = Mix(sum, (int)kind * 100 + count);
		return sum;
	}

	/// <summary>A dictionary of lists, and a dictionary whose values may be null.</summary>
	public static int Nested()
	{
		var groups = new Dictionary<string, List<int>>();
		string[] keys = ["b", "a", "b", "c", "a"];
		for (var i = 0; i < keys.Length; i++)
		{
			if (!groups.ContainsKey(keys[i]))
				groups[keys[i]] = [];
			groups[keys[i]].Add(i);
		}

		var sum = 0;
		foreach (var (key, group) in groups)
		{
			sum = Mix(sum, key[0]);
			foreach (var at in group)
				sum = Mix(sum, at);
		}

		var seats = new Dictionary<string, Racer?>();
		seats["front"] = null;
		seats["back"] = new Racer("bo", 2, 64);
		foreach (var racer in seats.Values)
			sum = Mix(sum, racer is null ? 1 : racer.Lap);
		return sum;
	}

	public static int Records()
	{
		var counts = Count(["a", "b", "a"]);
		var tally = new WordTally("x", counts);
		var same = new WordTally("x", counts);
		var copied = new WordTally("x", Count(["a", "b", "a"]));
		return (tally == same ? 10 : 0) + (tally == copied ? 1 : 0);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
