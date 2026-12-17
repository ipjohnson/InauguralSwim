namespace InauguralSwim.Tests.Samples;

/// <summary>
/// a?[i] of arrays, lists, dictionaries, strings and indexers of the sources, of null and of values: alone, as an argument,
/// on the left of ??, and in chains with ?. and other indexes.
/// </summary>
internal static class ConditionalIndexes
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int LengthOf(string? text) => text == null ? -1 : text.Length;

	private static int KindOf(Setting? setting) => setting == null ? 0 : setting.Text.Length + 1;

	/// <summary>Elements of numbers, which a ?[] gives as the left of ??.</summary>
	public static int Numbers(int[]? values, List<int>? list, IReadOnlyList<double>? shifts)
	{
		var sum = values?[1] ?? -1;
		sum = Mix(sum, values?[^1] ?? -2);
		sum = Mix(sum, list?[0] ?? -3);
		sum = Mix(sum, list?[^2] ?? -4);
		var shift = shifts?[1] ?? 0.5;
		return Mix(sum, (int)(shift * 10));
	}

	/// <summary>Elements of strings and chars, alone, followed by ?. and by a member.</summary>
	public static int Texts(string?[]? names, List<string>? words, string? text)
	{
		var sum = LengthOf(names?[0]);
		sum = Mix(sum, LengthOf(words?[^1]));
		sum = Mix(sum, names?[1]?.Length ?? -5);
		sum = Mix(sum, words?[0].Length ?? -6);
		var first = text?[0] ?? 'z';
		sum = Mix(sum, first == 'a' ? 1 : first == 'z' ? 2 : 3);
		var last = text?[^1] ?? 'z';
		return Mix(sum, last == 'c' ? 4 : last == 'z' ? 5 : 6);
	}

	/// <summary>Values of dictionaries, and a ?[] followed by an index and by ?..</summary>
	public static int Lookups(Dictionary<string, int>? counts, IReadOnlyDictionary<string, List<int>>? rows, Dictionary<int, string>? names)
	{
		var sum = counts?["a"] ?? -7;
		sum = Mix(sum, rows?["b"][1] ?? -8);
		sum = Mix(sum, rows?["b"]?.Count ?? -9);
		sum = Mix(sum, LengthOf(names?[2]));
		var name = names?[3] ?? "none";
		return Mix(sum, name.Length);
	}

	/// <summary>An indexer of the sources that gives a reference, chained with itself and with ?., and one that gives an int.</summary>
	public static int Settings(Setting? root, Shelves? shelves, ShelfSlots? slots)
	{
		var sum = KindOf(root?["theme"]);
		sum = Mix(sum, LengthOf(root?["theme"]?.Text));
		sum = Mix(sum, LengthOf(root?["theme"]?["font"]?.Text));
		sum = Mix(sum, root?["missing"]?.Text.Length ?? -10);
		sum = Mix(sum, root?["theme"]?["font"]?.Text.Length ?? -11);
		var look = root?["look"];
		sum = Mix(sum, look == null ? 0 : 1);
		sum = Mix(sum, LengthOf(root?["look"]?.Text ?? "plain"));
		sum = Mix(sum, shelves?[2] ?? -12);
		return Mix(sum, slots?[1, 3] ?? -13);
	}

	public static int Probe()
	{
		var sum = Numbers([4, 5, 6], [7, 8, 9], [0.25, 1.5]);
		sum = Mix(sum, Numbers(null, null, null));
		sum = Mix(sum, Texts(["ab", null], ["xyz", "q"], "abc"));
		sum = Mix(sum, Texts(null, null, null));
		sum = Mix(sum, Texts(["", "four"], ["", "", "seven"], "b"));

		var counts = new Dictionary<string, int>(StringComparer.Ordinal) { ["a"] = 3 };
		var rows = new Dictionary<string, List<int>>(StringComparer.Ordinal) { ["b"] = [10, 20, 30] };
		var names = new Dictionary<int, string> { [2] = "two", [3] = "three" };
		sum = Mix(sum, Lookups(counts, rows, names));
		sum = Mix(sum, Lookups(null, null, null));

		var font = new Setting("serif");
		var theme = new Setting(new Dictionary<string, Setting>(StringComparer.Ordinal) { ["font"] = font });
		var root = new Setting(new Dictionary<string, Setting>(StringComparer.Ordinal) { ["theme"] = theme });
		sum = Mix(sum, Settings(root, new Shelves(4), new ShelfSlots(5)));
		sum = Mix(sum, Settings(theme, new Shelves(0), null));
		return Mix(sum, Settings(null, null, new ShelfSlots(2)));
	}
}

/// <summary>A value that is a text or a mapping, whose indexer gives the value of a key or null, as a config value does.</summary>
internal sealed class Setting
{
	private readonly Dictionary<string, Setting>? _entries;

	public Setting(string text) => Text = text;

	public Setting(Dictionary<string, Setting> entries)
	{
		_entries = entries;
		Text = "";
	}

	public string Text { get; }

	public Setting? this[string key] => _entries != null && _entries.ContainsKey(key) ? _entries[key] : null;
}

/// <summary>Shelves whose indexer gives the count of a shelf.</summary>
internal sealed class Shelves(int width)
{
	public int this[int shelf] => shelf * width;
}

/// <summary>Slots of shelves, whose indexer of two indexes gives the count of a slot of a shelf.</summary>
internal sealed class ShelfSlots(int width)
{
	public int this[int shelf, int slot] => shelf * 100 + slot * width;
}
