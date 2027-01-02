namespace InauguralSwim.Tests.Samples;

/// <summary>A run of a text, as STM's MockupSegment.</summary>
internal sealed record TextRun(int Start, int Length);

/// <summary>A row of fields by name, as STM's C4DbItem: an indexer of the sources whose value may be null.</summary>
internal sealed class FieldRow
{
	private readonly Dictionary<string, string?> _values = new();

	public int Reads { get; private set; }

	public string? this[string key]
	{
		get
		{
			Reads++;
			return _values.GetValueOrDefault(key);
		}
		set => _values[key] = value;
	}
}

/// <summary>
/// Writes of elements that STM's app makes: a compound assignment of an element of a list at an out local and at a local
/// a lambda changes, and at the last element, a with expression of a tuple and of a record assigned to an element from the end, ??= of an indexer
/// of the sources, and a static readonly array made with a spread.
/// </summary>
internal static class ElementWrites
{
	private static readonly string[] Kinds = BuildKinds();

	private static string[] BuildKinds() => ["node", "path"];

	private static readonly string[] Keys = [.. Kinds, "as"];

	private static readonly int[] Small = [1, 2, 3];

	private static readonly int[] Wide = [0, .. Small, 4];

	public static int ProbeHeldIndexes()
	{
		var slots = new Dictionary<string, int>();
		var painted = new List<bool>();
		var debt = new List<double>();
		foreach (var id in new[] { "a", "bcd", "a", "ef", "bcd" })
		{
			if (!slots.TryGetValue(id, out var slot))
			{
				slot = painted.Count;
				slots.Add(id, slot);
				painted.Add(false);
				debt.Add(0);
			}

			painted[slot] |= id.Length > 2;
			painted[slot] &= id.Length != 2;
			debt[slot] += id.Length;
			debt[slot]++;
		}

		var depth = 0;
		Action deeper = () => depth++;
		deeper();
		debt[depth] += 4.5;
		deeper();
		debt[depth] *= 3;
		var total = 0;
		for (var i = 0; i < painted.Count; i++)
			total = (total * 10) + (painted[i] ? 1 : 0) + (int)(debt[i] * 2);
		return total;
	}

	public static int ProbeFromEnd()
	{
		var lines = new List<int>();
		for (var i = 0; i < 7; i++)
		{
			if (i % 3 == 0)
				lines.Add(0);
			lines[^1]++;
		}

		var at = 0;
		lines[at + 1] += 20;
		lines[lines.Count - 1] *= 5;
		lines[^1] += Grow(lines);
		return (lines[0] * 1000) + (lines[1] * 10) + lines[2] + lines[3];
	}

	private static int Grow(List<int> lines)
	{
		lines.Add(100);
		return lines.Count;
	}

	public static int ProbeWith()
	{
		var runs = new List<TextRun> { new(0, 2), new(2, 3) };
		var text = "abcdefgh";
		if (runs[^1] is { } last && last.Start > 0)
			runs[^1] = last with { Length = text.Length - last.Start };
		var first = runs[0];
		runs[^2] = first with { Start = first.Start + 1 };

		var spans = new List<(string Name, int Depth, double Left, double Right)> { ("a", 1, 4, 6), ("b", 2, 1, 9) };
		for (var i = 0; i < spans.Count; i++)
			spans[i] = spans[i] with { Right = Math.Max(spans[i].Right, 7), Left = Math.Min(spans[i].Left, 3) };
		var pair = (Low: 1, High: 2);
		var wider = pair with { High = pair.Low + 9 };
		return (runs[1].Length * 1000) + (runs[0].Start * 100) + (int)(spans[0].Left + spans[0].Right + spans[1].Left + spans[1].Right) + wider.High + spans[1].Depth + spans[0].Name.Length;
	}

	public static int ProbeIndexerCoalesce()
	{
		var row = new FieldRow();
		var made = new List<string>();
		row["text"] ??= Make("x", made);
		row["text"] ??= Make("yy", made);
		row["note"] ??= "n";
		return (row["text"]!.Length * 100) + (made.Count * 10) + row["note"]!.Length + (row.Reads * 1000);
	}

	private static string Make(string text, List<string> made)
	{
		made.Add(text);
		return text;
	}

	public static int ProbeSpreadFields() => (Keys.Length * 100) + Keys[2].Length + (Wide.Length * 10) + Wide[3] + Kinds.Length;
}
