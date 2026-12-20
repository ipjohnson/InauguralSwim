using System.Collections.Frozen;
using System.Text.Json;

namespace InauguralSwim.Tests.Samples;

/// <summary>A value of a key of an animation, as STM's AnimationValue: an abstract record without fields.</summary>
public abstract record Keytone
{
	private protected Keytone()
	{
	}
}

/// <summary>A number of a key.</summary>
public sealed record Level(double Value) : Keytone;

/// <summary>A point of a key.</summary>
public sealed record Spotlet(double X, double Y) : Keytone;

/// <summary>A dash pattern, compared by its own Equals, as STM's AnimationDash.</summary>
public sealed record Stroke(IReadOnlyList<double> Pattern, double Offset) : Keytone
{
	public bool Equals(Stroke? other) => other is not null && Offset.Equals(other.Offset) && SamePattern(Pattern, other.Pattern);

	public override int GetHashCode() => HashCode.Combine(Offset, Pattern.Count);

	private static bool SamePattern(IReadOnlyList<double> a, IReadOnlyList<double> b)
	{
		if (a.Count != b.Count)
			return false;
		for (var i = 0; i < a.Count; i++)
		{
			if (!a[i].Equals(b[i]))
				return false;
		}

		return true;
	}
}

/// <summary>The value none, one object made by its private constructor.</summary>
public sealed record Blank : Keytone
{
	private Blank()
	{
	}

	public static Blank Instance { get; } = new();
}

/// <summary>A record with a field that records extend.</summary>
public record Sigil(string Name);

/// <summary>A record that extends a record and passes it its parameter, and prints itself.</summary>
public record Tack(string Name, int Size) : Sigil(Name)
{
	public sealed override string ToString() => $"{Name}:{Size}";
}

/// <summary>A record two records deep.</summary>
public sealed record Flag(string Name, int Size, bool Up) : Tack(Name, Size);

/// <summary>A drawing's call of rough, which a with expression of a shape assigns.</summary>
public sealed record Rough
{
	public double Roughness { get; init; }

	public double StrokeWidth { get; init; } = 1;
}

/// <summary>A shape as STM's ShapeElement, copied with a with expression.</summary>
public sealed record Figure(string Name)
{
	public Rough? RoughCall { get; init; }
}

/// <summary>A node of a graph as STM's ElkGraphNode, made with an object initializer.</summary>
public sealed class GraphNode
{
	public string Id { get; set; } = "";

	public Dictionary<string, string>? Options { get; set; }

	public List<GraphNode>? Children { get; set; }
}

/// <summary>A box, a readonly record struct that a nullable holds.</summary>
public readonly record struct Bounds(double X, double Y);

/// <summary>A node compared by its reference, as STM's TreeViewNode.</summary>
public sealed class Twig(string name)
{
	public string Name { get; } = name;
}

/// <summary>A row of a tree, as STM's TreeViewRow, compared and hashed by its fields.</summary>
public sealed class Branchlet(Twig? twig, Bounds frame, Bounds? highlight)
{
	public Twig? Twig { get; } = twig;

	public Bounds Bounds { get; } = frame;

	public Bounds? Highlight { get; } = highlight;

	public override bool Equals(object? obj) =>
		obj is Branchlet other && Equals(Twig, other.Twig) && Bounds.Equals(other.Bounds) && Nullable.Equals(Highlight, other.Highlight);

	public override int GetHashCode()
	{
		var hash = default(HashCode);
		hash.Add(Twig);
		hash.Add(Bounds);
		hash.Add(Highlight);
		return hash.ToHashCode();
	}
}

/// <summary>What a layout throws for a diagram it does not draw, as STM's DiagramNotDrawnException.</summary>
public sealed class NotDrawn(string kind) : NotSupportedException($"{kind} is not drawn.")
{
	public string Kind { get; } = kind;
}

/// <summary>
/// Records that extend records, compared, hashed, copied and printed through their bases, the object initializers STM's
/// app writes, object.Equals and Nullable.Equals of its rows, HashCode of their fields, and an exception that extends
/// NotSupportedException.
/// </summary>
public static class Lineages
{
	private static readonly FrozenDictionary<string, string> Colors = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["aqua"] = "#00ffff",
		["azure"] = "#f0ffff",
	}.ToFrozenDictionary(StringComparer.Ordinal);

	public static int ProbeRecordLines()
	{
		var result = 0;
		Keytone one = new Level(1);
		Keytone same = new Level(1);
		Keytone spot = new Spotlet(1, 2);
		Keytone stroke = new Stroke([1, 2], 0.5);
		Keytone twin = new Stroke([1, 2], 0.5);
		var bit = 1;
		void Add(bool value)
		{
			if (value)
				result |= bit;
			bit <<= 1;
		}

		Add(one == same);
		Add(one != spot);
		Add(one.Equals(same));
		Add(stroke == twin);
		Add(stroke != one);
		Add(one != stroke);
		Add(Blank.Instance == Blank.Instance);
		Add(Blank.Instance != one);
		var sigil = new Sigil("a");
		var tack = new Tack("a", 1);
		var flag = new Flag("a", 1, true);
		Add(sigil != tack);
		Add(tack != sigil);
		Add(tack == new Tack("a", 1));
		Add(tack != flag);
		Add(flag == new Flag("a", 1, true));
		Add(flag != new Flag("a", 1, false));
		Sigil asSigil = flag;
		Add(asSigil == new Flag("a", 1, true));
		var renamed = asSigil with { Name = "z" };
		Add(renamed is Flag renamedFlag && renamedFlag.Name == "z" && renamedFlag.Size == 1 && renamedFlag.Up);
		Add(renamed != asSigil);
		Keytone copied = spot with { };
		Add(copied == spot && copied is Spotlet);
		Add((tack with { Size = 3 }).Size == 3);
		Add(tack.ToString() == "a:1");
		Tack flagAsTack = flag;
		Add(flagAsTack.ToString() == "a:1");
		var keytones = new HashSet<Keytone> { one, same, spot, stroke, twin, Blank.Instance };
		Add(keytones.Count == 4);
		var sigils = new Dictionary<Sigil, int> { [sigil] = 1, [tack] = 2, [flag] = 3 };
		sigils[new Tack("a", 1)] = 4;
		Add(sigils.Count == 3 && sigils[new Tack("a", 1)] == 4 && sigils[new Sigil("a")] == 1);
		return result;
	}

	private static Figure Make(List<int> order, string name)
	{
		order.Add(1);
		return new Figure(name);
	}

	private static string Named(List<int> order, string name)
	{
		order.Add(2);
		return name;
	}

	private static byte[] Bytes(List<int> order, string text)
	{
		order.Add(3);
		return System.Text.Encoding.UTF8.GetBytes(text);
	}

	private static int Group(Figure? first, Figure second, Figure third) =>
		(first is null ? 0 : 1) + (second.RoughCall is { StrokeWidth: 2.5 } ? 10 : 0) + (third.RoughCall is { Roughness: 0.1 } ? 100 : 0);

	private static int Digits(List<int> order)
	{
		var digits = 0;
		foreach (var digit in order)
			digits = (digits * 10) + digit;
		return digits;
	}

	public static int InitializerLines(bool hand)
	{
		var order = new List<int>();
		var drawn = hand
			? Group(null, Make(order, "outer") with { RoughCall = new Rough { Roughness = 0.2, StrokeWidth = 2.5 } }, Make(order, "inner") with { RoughCall = new Rough { Roughness = 0.1 } })
			: Group(null, Make(order, "outer"), Make(order, "inner"));
		var vertex = new GraphNode
		{
			Id = Named(order, "v"),
			Options = hand ? new(StringComparer.Ordinal) { ["elk.portAlignment.default"] = "CENTER" } : null,
			Children = hand ? [] : null,
		};
		var shape = Make(order, "s") with { RoughCall = new Rough { Roughness = 1 } };
		var reader = new Utf8JsonReader(Bytes(order, "[1]"), new JsonReaderOptions { MaxDepth = 64 });
		var read = reader.Read() ? 1 : 0;
		var parts = new List<int> { 1, 2 };
		var more = new List<int>(parts) { 3, parts.Count };
		parts.Add(9);
		return drawn + (Digits(order) * 1000) + (vertex.Options is { Count: 1 } ? 1_000_000 : 0) + (vertex.Children is null ? 0 : 2_000_000)
			+ (shape.RoughCall!.Roughness == 1 ? 4_000_000 : 0) + (read * 16_000_000)
			+ (more.Count == 4 && more[3] == 2 ? 32_000_000 : 0) + (Colors["azure"] == "#f0ffff" ? 64_000_000 : 0);
	}

	public static int ProbeInitializers() => (InitializerLines(true) * 3) + InitializerLines(false);

	public static int ProbeRowLines()
	{
		var twig = new Twig("t");
		var other = new Twig("t");
		var row = new Branchlet(twig, new Bounds(1, 2), new Bounds(3, 4));
		var same = new Branchlet(twig, new Bounds(1, 2), new Bounds(3, 4));
		var unlit = new Branchlet(twig, new Bounds(1, 2), null);
		var stranger = new Branchlet(other, new Bounds(1, 2), new Bounds(3, 4));
		var result = 0;
		if (row.Equals(same))
			result += 1;
		if (!row.Equals(unlit))
			result += 2;
		if (!unlit.Equals(row))
			result += 4;
		if (!row.Equals(stranger))
			result += 8;
		if (row.GetHashCode() == same.GetHashCode())
			result += 16;
		if (unlit.Equals(new Branchlet(twig, new Bounds(1, 2), null)))
			result += 32;
		var rows = new HashSet<Branchlet> { row, same, unlit, stranger };
		if (rows.Count == 3)
			result += 64;
		var none = unlit.Highlight;
		if (Nullable.Equals(none, unlit.Highlight) && !Nullable.Equals(row.Highlight, none))
			result += 128;
		if (Equals((Twig?)null, unlit.Twig) == false && Equals(twig, row.Twig))
			result += 256;
		return result;
	}

	public static int ProbeNotDrawn()
	{
		var result = 0;
		try
		{
			throw new NotDrawn("venn");
		}
		catch (NotDrawn drawn)
		{
			result += drawn.Message == "venn is not drawn." && drawn.Kind == "venn" ? 1 : 0;
		}

		try
		{
			throw new NotDrawn("zen");
		}
		catch (Exception)
		{
			result += 2;
		}

		return result;
	}
}
