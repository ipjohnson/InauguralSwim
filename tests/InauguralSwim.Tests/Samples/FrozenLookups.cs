using System.Collections.Frozen;
using System.Collections.Immutable;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// FrozenSet and FrozenDictionary of strings and ints: made with FrozenSet.Create of elements, of a collection expression
/// with spreads and of a comparer, and with ToFrozenDictionary of a dictionary, held in static and instance fields, read
/// with Contains, ContainsKey, Count, the indexer, TryGetValue and GetValueOrDefault, and walked by foreach. .NET does not
/// give the order a frozen collection enumerates in, so each walk sums what it reads.
/// </summary>
internal sealed class FrozenLookups
{
	private static readonly ImmutableArray<string> Extra = ["path", "text"];

	private static readonly FrozenSet<string> Shapes = FrozenSet.Create(StringComparer.Ordinal, "rect", "circle", "line");

	private static readonly FrozenSet<string> Drawn = FrozenSet.Create(StringComparer.Ordinal, [.. Extra, "g", .. Shapes]);

	private static readonly FrozenSet<int> Primes = FrozenSet.Create(2, 3, 5, 7, 11);

	private static readonly FrozenSet<string> Empty = FrozenSet.Create<string>();

	private static readonly FrozenDictionary<string, int> Widths = MakeWidths();

	private static readonly FrozenDictionary<string, string> Colors = Build();

	private readonly FrozenDictionary<string, List<int>> _rows;

	public FrozenLookups(string[] names)
	{
		var rows = new Dictionary<string, List<int>>(StringComparer.Ordinal);
		for (var i = 0; i < names.Length; i++)
		{
			if (!rows.TryGetValue(names[i], out var row))
			{
				row = [];
				rows[names[i]] = row;
			}

			row.Add(i);
		}

		_rows = rows.ToFrozenDictionary();
	}

	public static FrozenSet<string> AllDrawn => Drawn;

	public static int ProbeFrozenLookups()
	{
		var sum = Sets();
		sum = Mix(sum, Dictionaries());
		sum = Mix(sum, Rows());
		return Mix(sum, Missing());
	}

	private static int Sets()
	{
		var sum = Shapes.Count * 100 + Drawn.Count * 10 + Empty.Count;
		sum = Mix(sum, Shapes.Contains("rect") ? 1 : 0);
		sum = Mix(sum, Shapes.Contains("Rect") ? 1 : 0);
		sum = Mix(sum, AllDrawn.Contains("g") ? 1 : 0);
		sum = Mix(sum, Allowed(Drawn, "path") + Allowed(Drawn, "image") * 2);
		sum = Mix(sum, Primes.Contains(7) ? Primes.Count : -1);
		sum = Mix(sum, Walk(Drawn));
		var primes = 0;
		foreach (var prime in Primes)
			primes += prime * prime;
		var local = FrozenSet.Create(["b", "a", "b"]);
		return Mix(Mix(sum, primes), local.Count * 10 + Walk(local));
	}

	private static int Dictionaries()
	{
		var sum = Widths["thick"] * 10 + Widths.Count;
		sum = Mix(sum, Widths.ContainsKey("thin") ? 1 : 0);
		sum = Mix(sum, Widths.TryGetValue("normal", out var normal) ? normal : -1);
		sum = Mix(sum, Widths.TryGetValue("bold", out var bold) ? bold : -1 - bold);
		sum = Mix(sum, Widths.GetValueOrDefault("bold", 7) + Widths.GetValueOrDefault("missing"));
		sum = Mix(sum, Colors["red"].Length + Colors.Count);
		var pairs = 0;
		foreach (var (name, width) in Widths)
			pairs += name.Length * width;
		foreach (var pair in Colors)
			pairs += pair.Key.Length + pair.Value[1];
		var keys = 0;
		foreach (var key in Widths.Keys)
			keys += key[0];
		var values = 0;
		foreach (var value in Colors.Values)
			values += value.Length;
		return Mix(Mix(Mix(sum, pairs), keys), values);
	}

	private static int Rows()
	{
		var lookups = new FrozenLookups(["a", "b", "a", "c", "a"]);
		var sum = lookups._rows.Count * 100 + lookups._rows["a"].Count * 10 + lookups._rows["c"][0];
		var counts = 0;
		foreach (var (_, row) in lookups._rows)
			counts += row.Count * row[^1];
		return Mix(sum, counts);
	}

	private static int Missing()
	{
		try
		{
			return Widths["bold"];
		}
		catch (KeyNotFoundException)
		{
			return -9;
		}
	}

	private static int Allowed(FrozenSet<string> allowed, string name) => allowed.Contains(name) ? 1 : 0;

	private static int Walk(FrozenSet<string> names)
	{
		var sum = 0;
		foreach (var name in names)
			sum += name.Length * 7 + name[0];
		return sum;
	}

	private static FrozenDictionary<string, int> MakeWidths()
	{
		var widths = new Dictionary<string, int>(StringComparer.Ordinal)
		{
			["thin"] = 1,
			["normal"] = 2,
			["thick"] = 4,
		};
		return widths.ToFrozenDictionary(StringComparer.Ordinal);
	}

	private static FrozenDictionary<string, string> Build()
	{
		var colors = new Dictionary<string, string>(StringComparer.Ordinal);
		colors["red"] = "#f00";
		colors["green"] = "#0f0";
		colors["blue"] = "#00f";
		colors["red"] = "#ff0000";
		return colors.ToFrozenDictionary(StringComparer.Ordinal);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
