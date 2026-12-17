using System.Collections.Frozen;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The alternate lookups of a Dictionary, a HashSet, a FrozenSet and a FrozenDictionary of strings by a span of chars:
/// held in fields that see what the dictionary gains later, made where they are read, and read with TryGetValue,
/// TryGetValue of the actual key, Contains, ContainsKey and the indexer, by slices of strings and of a stackalloc span.
/// </summary>
internal sealed class AlternateLookups
{
	private static readonly FrozenSet<string> Functions = FrozenSet.Create(StringComparer.Ordinal, "rgb", "rgba", "hsl");

	private static readonly FrozenDictionary<string, string> Keywords = MakeKeywords();

	private readonly Dictionary<string, List<int>> _byClass = new(StringComparer.Ordinal);

	private readonly Dictionary<string, List<int>>.AlternateLookup<ReadOnlySpan<char>> _byClassSpan;

	private readonly Dictionary<string, string> _strings = [];

	public AlternateLookups()
	{
		_byClassSpan = _byClass.GetAlternateLookup<ReadOnlySpan<char>>();
	}

	public static int ProbeAlternateLookups()
	{
		var sum = Classes();
		sum = Mix(sum, Interned());
		sum = Mix(sum, Called("rgba(1,2,3)") + Called("hsl (1)") * 2 + Called("rgb") * 4 + Called("RGB(1)") * 8);
		sum = Mix(sum, Keyword("Red") + Keyword("navy") * 10 + Keyword("teal") * 100 + Keyword("averyveryverylongname") * 1000);
		sum = Mix(sum, Actual("url(#arrow)") + Actual("url(#dot)"));
		sum = Mix(sum, Entries());
		return Mix(sum, Seen());
	}

	/// <summary>A lookup in a field, made before the dictionary is filled, finds what is added after.</summary>
	private static int Classes()
	{
		var lookups = new AlternateLookups();
		lookups.Add("node", 1);
		lookups.Add("edge", 2);
		lookups.Add("node", 3);
		var sum = 0;
		string[] names = ["node", "edge", "label", "node"];
		foreach (var name in names)
			sum = Mix(sum, lookups.Count(name.AsSpan()));
		return Mix(sum, lookups.Count("a node!".AsSpan(2, 4)));
	}

	private void Add(string name, int rule)
	{
		if (!_byClass.TryGetValue(name, out var rules))
		{
			rules = [];
			_byClass[name] = rules;
		}

		rules.Add(rule);
	}

	private int Count(ReadOnlySpan<char> name) => _byClass.Count > 0 && _byClassSpan.TryGetValue(name, out var rules) ? rules.Count * 10 + rules[^1] : -1;

	/// <summary>The text as a string, the same one each time, as the cache that STM's AttributeStyles keeps does.</summary>
	private string Intern(ReadOnlySpan<char> text)
	{
		var lookup = _strings.GetAlternateLookup<ReadOnlySpan<char>>();
		if (!lookup.TryGetValue(text, out var value))
		{
			value = text.ToString();
			_strings[value] = value;
		}

		return value;
	}

	private static int Interned()
	{
		var cache = new AlternateLookups();
		var line = "fill:red;stroke:red;fill:blue";
		var sum = 0;
		var start = 0;
		while (start < line.Length)
		{
			var end = line.IndexOf(';', start);
			if (end < 0)
				end = line.Length;
			var part = line.AsSpan(start, end - start);
			var colon = part.IndexOf(':');
			sum = Mix(sum, cache.Intern(part[..colon]).Length + cache.Intern(part[(colon + 1)..]).Length * 10);
			start = end + 1;
		}

		return Mix(sum, cache._strings.Count);
	}

	/// <summary>Whether the text is a call of a function the frozen set names, as STM's CssDeclaration reads one.</summary>
	private static int Called(string value)
	{
		var open = value.IndexOf('(');
		return open > 0 && Functions.GetAlternateLookup<ReadOnlySpan<char>>().Contains(value.AsSpan()[..open]) ? 1 : 0;
	}

	/// <summary>A keyword lowered into a stackalloc span, then found in a frozen dictionary, as STM's Khroma does.</summary>
	private static int Keyword(string color)
	{
		Span<char> lower = stackalloc char[8];
		if (color.Length > lower.Length)
			return -1;
		for (var i = 0; i < color.Length; i++)
			lower[i] = char.ToLowerInvariant(color[i]);
		return Keywords.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(lower[..color.Length], out var hex) ? hex.Length + hex[1] : 0;
	}

	/// <summary>The dictionary's own key for a span, or a new string of the span, as STM's SvgWriter reads a marker's id.</summary>
	private static int Actual(string reference)
	{
		var markers = new Dictionary<string, int>(StringComparer.Ordinal) { ["arrow"] = 4 };
		var id = reference.AsSpan()[5..^1];
		var name = markers.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(id, out var actual, out _) ? actual : id.ToString();
		var found = markers.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(id, out var key, out var value);
		return name.Length * 100 + (found ? key!.Length * 10 + value : -1);
	}

	/// <summary>ContainsKey, the indexer read and written, TryAdd and Remove through a lookup, and the dictionary it reads.</summary>
	private static int Entries()
	{
		var counts = new Dictionary<string, int>(StringComparer.Ordinal);
		var lookup = counts.GetAlternateLookup<ReadOnlySpan<char>>();
		var text = "one two three";
		var one = text.AsSpan(0, 3);
		lookup[one] = 1;
		lookup[text.AsSpan(4, 3)] = 2;
		lookup[one] += 10;
		var sum = Mix(lookup[one], lookup.ContainsKey(text.AsSpan(8)) ? 1 : 0);
		sum = Mix(sum, lookup.TryAdd(text.AsSpan(8), 3) ? 1 : 0);
		sum = Mix(sum, lookup.TryAdd(text.AsSpan(4, 3), 9) ? 1 : 0);
		sum = Mix(sum, lookup.Remove(text.AsSpan(4, 3)) ? counts.Count : -1);
		sum = Mix(sum, lookup.Dictionary.Count + counts["three"]);
		try
		{
			return Mix(sum, lookup[text.AsSpan(4, 3)]);
		}
		catch (KeyNotFoundException)
		{
			return Mix(sum, -9);
		}
	}

	/// <summary>Add, Contains, Remove and TryGetValue of a set's lookup, and Contains of a frozen set's lookup by a string.</summary>
	private static int Seen()
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var lookup = seen.GetAlternateLookup<ReadOnlySpan<char>>();
		var words = "a b a c b";
		var added = 0;
		for (var i = 0; i < words.Length; i += 2)
			added = added * 2 + (lookup.Add(words.AsSpan(i, 1)) ? 1 : 0);
		var sum = Mix(added, seen.Count);
		sum = Mix(sum, lookup.Contains("c") ? 1 : 0);
		sum = Mix(sum, lookup.Remove("c".AsSpan()) ? seen.Count : -1);
		sum = Mix(sum, lookup.TryGetValue(words.AsSpan(2, 1), out var actual) ? actual.Length : -1);
		sum = Mix(sum, lookup.TryGetValue("z", out var missing) ? 1 : missing is null ? 2 : 3);
		return Mix(sum, Functions.GetAlternateLookup<ReadOnlySpan<char>>().Contains("rgb") ? 1 : 0);
	}

	private static FrozenDictionary<string, string> MakeKeywords()
	{
		var keywords = new Dictionary<string, string>(StringComparer.Ordinal)
		{
			["red"] = "#f00",
			["lime"] = "#0f0",
			["navy"] = "#008",
		};
		return keywords.ToFrozenDictionary(StringComparer.Ordinal);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
