namespace InauguralSwim.Tests.Samples;

internal enum CaptionPlace
{
	Start,
	Center,
	End,
}

/// <summary>A caption of an edge, which a list pattern tests by its members and a deconstruction moves.</summary>
internal sealed class Caption(CaptionPlace place, double width)
{
	public CaptionPlace Place { get; } = place;

	public double Width { get; } = width;

	public double X { get; set; }

	public double Y { get; set; }
}

internal sealed class Lane(string id, string? source)
{
	public string Id { get; } = id;

	public string? Source { get; } = source;
}

internal enum HopKind
{
	Show,
	Because,
}

internal sealed class HopGroup(List<Lane> lanes)
{
	public List<Lane> Lanes { get; } = lanes;
}

internal sealed class Hop(HopKind kind, List<HopGroup> groups, List<Lane>? lit)
{
	public HopKind Kind { get; } = kind;

	public List<HopGroup> Groups { get; } = groups;

	public List<Lane>? Lit { get; } = lit;
}

/// <summary>A source of lanes and words that counts its calls, so a test can tell that the output calls each once.</summary>
internal sealed class LaneSource(List<Lane> lanes)
{
	public int Calls;

	public List<Lane> Picked(char first)
	{
		Calls++;
		var picked = new List<Lane>();
		foreach (var lane in lanes)
		{
			if (lane.Id[0] == first)
				picked.Add(lane);
		}

		return picked;
	}

	public string? Word(string? text)
	{
		Calls++;
		return text?.Trim();
	}

	public Hop Next(Hop hop)
	{
		Calls++;
		return hop;
	}
}

/// <summary>
/// List patterns of lists, arrays, strings and spans, with and without a slice, whose elements are tested by constants,
/// relational patterns, property patterns and var. Var patterns of objects, of tuples and of nullable tuples, and a
/// method whose expression body deconstructs into properties.
/// </summary>
internal static class ListPatterns
{
	/// <summary>A list pattern of a call's list with one element, which the call gives once.</summary>
	public static int Only(LaneSource source, char first) => source.Picked(first) is [var only] ? only.Id.Length : -1;

	/// <summary>An element that a property pattern tests and a local names.</summary>
	public static string? Shared(string[] labels) => labels is [{ Length: > 0 } shared] ? shared : null;

	/// <summary>A list pattern inside a property pattern inside a list pattern inside a property pattern.</summary>
	public static string Cause(Hop hop) => hop is { Kind: HopKind.Because, Groups: [{ Lanes: [var cause, var effect] }] } ? cause.Id + effect.Id : "";

	public static string Target(List<Lane> links) => links is [var link] && (link.Source ?? link.Id) is { } id ? id : "none";

	public static bool Uncentered(List<Caption> captions) => captions.Count > 1 || captions is [{ Place: not CaptionPlace.Center }];

	public static bool Centered(List<Caption> captions) => captions is [{ Place: CaptionPlace.Center, Width: > 0 }];

	public static int FirstOfGroup(HopGroup group) => group is { Lanes: [var first, ..] } ? first.Id.Length : 0;

	public static int ProbeListsOfObjects()
	{
		var source = new LaneSource([new Lane("ab", null), new Lane("bcd", "x"), new Lane("ae", null)]);
		var only = Only(source, 'b') * 100 + Only(source, 'a') + 10 * source.Calls;
		var wide = Shared(["wide"]);
		var shared = (wide?.Length ?? -1) * 10 + (Shared([""]) is null ? 1 : 0) + (Shared(["a", "b"]) is null ? 2 : 0);
		var because = new Hop(HopKind.Because, [new HopGroup([new Lane("p", null), new Lane("q", null)])], null);
		var shown = new Hop(HopKind.Show, [new HopGroup([new Lane("p", null), new Lane("q", null)])], null);
		var three = new Hop(HopKind.Because, [new HopGroup([new Lane("p", null), new Lane("q", null), new Lane("r", null)])], null);
		var cause = Cause(because).Length * 100 + Cause(shown).Length * 10 + Cause(three).Length;
		var target = Target([new Lane("id", "source")]).Length * 100 + Target([new Lane("lane", null)]).Length * 10 + Target([]).Length;
		var start = new Caption(CaptionPlace.Start, 2);
		var center = new Caption(CaptionPlace.Center, 3);
		var empty = new Caption(CaptionPlace.Center, 0);
		var captions = (Uncentered([start]) ? 1000 : 0) + (Uncentered([center]) ? 100 : 0) + (Centered([center]) ? 10 : 0) + (Centered([empty]) ? 1 : 0);
		var first = FirstOfGroup(new HopGroup([new Lane("abc", null)])) * 10 + FirstOfGroup(new HopGroup([]));
		return only * 1000000 + shared * 10000 + cause + target * 1000 + captions * 10 + first;
	}

	public static double Single(double[]? lengths) => lengths is [var single] ? single : 0;

	public static int Ends(List<int> values) => values switch
	{
		[] => 0,
		[var one] => one,
		[var first, _, .., var last] => first * 10 + last,
		_ => -1,
	};

	public static int Second(IReadOnlyList<int> values) => values is [_, > 2 and < 9 and var second, ..] ? second : -1;

	public static int Spanned(ReadOnlySpan<int> values) => values is [1, .., var last] ? last : 0;

	public static int Bracketed(string text) => text is ['(', .., ')'] ? 1 : 0;

	public static int Paired(int[] values) => values is [_, _] pair ? pair.Length + pair[1] : 0;

	/// <summary>A pattern's local of an element keeps the value the test read after the list changes, and a lambda captures it.</summary>
	public static int Kept(List<int> items)
	{
		if (items is [var first, ..])
		{
			Func<int, int> scale = k => k * first;
			items[0] = 9;
			return first * 10 + scale(2);
		}

		return -1;
	}

	public static int ProbeListsOfValues()
	{
		var single = (int)Single([2.5]) * 100 + (int)Single([1, 2]) * 10 + (int)Single(null);
		var ends = Ends([]) * 1000 + Ends([7]) * 100 + Ends([1, 2, 3]) + Ends([1, 2]);
		var second = Second([1, 5, 2]) * 10 - Second([1, 9]) + Second([4]) * 100;
		int[] spanned = [1, 5, 7];
		int[] other = [2, 5];
		var spans = Spanned(spanned) * 10 + Spanned(other);
		var brackets = Bracketed("(a)") * 100 + Bracketed("()") * 10 + Bracketed("(") + Bracketed("a)") * 1000;
		var paired = Paired([3, 4]) * 10 + Paired([1]);
		var kept = Kept([5, 6]) * 10 + Kept([]);
		return single * 1000000 + ends * 10000 + second * 100 + spans + brackets * 1000 + paired * 100000 + kept;
	}

	/// <summary>A switch statement over a call whose last case names the value with var, as a reader reports a value it does not know.</summary>
	public static int Spoken(LaneSource source, string? word)
	{
		var result = 0;
		switch (source.Word(word))
		{
			case "slow":
				result = 1;
				break;
			case "fast":
				result = 2;
				break;
			case var written:
				result = written is null ? -1 : written.Length * 10;
				break;
		}

		return result;
	}

	/// <summary>A property pattern whose member is named with var, of a call's value in a switch statement.</summary>
	public static int Lit(LaneSource source, Hop hop)
	{
		var count = 0;
		switch (source.Next(hop))
		{
			case { Kind: HopKind.Because, Lit: var lit }:
				count = lit is null ? -1 : lit.Count;
				break;
			default:
				count = 100;
				break;
		}

		return count;
	}

	/// <summary>A var pattern of a call's string, which a lambda captures.</summary>
	public static string Described(LaneSource source, string text)
	{
		if (source.Word(text) is var trimmed && trimmed is { Length: > 3 })
		{
			Func<string> picked = () => trimmed;
			return picked();
		}

		return "short";
	}

	public static string Inner(string label) => label.Length > 2 && label[0] == '<' && label[^1] == '>' && label[1..^1] is var inner && inner != "create" ? inner : "";

	public static string Edge(List<Lane> edges, int at) => at < edges.Count && edges[at] is var first ? first.Id : "";

	public static int ProbeVarOfObjects()
	{
		var source = new LaneSource([]);
		var spoken = Spoken(source, " slow ") * 1000 + Spoken(source, "fast") * 100 + Spoken(source, "middle") + Spoken(source, null);
		var because = new Hop(HopKind.Because, [], [new Lane("a", null), new Lane("b", null)]);
		var unlit = new Hop(HopKind.Because, [], null);
		var lit = Lit(source, because) * 10 + Lit(source, unlit) + Lit(source, new Hop(HopKind.Show, [], null)) * 1000;
		var described = Described(source, "  spoken ").Length * 10 + Described(source, "ab ").Length;
		var inner = Inner("<made>").Length * 100 + Inner("<create>").Length * 10 + Inner("<>").Length;
		var edges = new List<Lane> { new("edge", null) };
		var edge = Edge(edges, 0).Length * 10 + Edge(edges, 3).Length;
		return ((((spoken * 7 + lit) * 7 + described) * 7 + inner) * 7 + edge) * 7 + source.Calls;
	}

	private static (string First, string Last)? Range(string target)
	{
		var dash = target.IndexOf('-');
		return dash < 0 ? null : (target[..dash], target[(dash + 1)..]);
	}

	private static (string Digits, int Exponent)? DecimalParts(double x) => x > 0 ? ($"{(int)x}", (int)x % 7) : null;

	private static (double X, double Y, double Width, double Height)? Box(string text) => text.Length == 0 ? null : (1, 2, text.Length, text.Length - 1);

	private static (int Low, int High) Bounds(int[] values) => (values[0], values[^1]);

	public static int Spread(string target)
	{
		if (Range(target) is var (from, to))
			return from.Length * 10 + to.Length;
		return -1;
	}

	public static int Boxed((string Paint, int Size)? box) => box is var (paint, size) ? paint.Length + size : 0;

	public static int Parts(double x)
	{
		if (DecimalParts(x) is not var (digits, exponent))
			return -1;
		return digits.Length * 100 + exponent;
	}

	public static int Area(string text)
	{
		if (Box(text) is not var (left, top, width, height) || width <= 0 || height <= 0)
			return 0;
		return (int)(left + top + width * height);
	}

	public static int Bounded(int[] values) => Bounds(values) is var (low, high) && low < high ? low * 10 + high : 0;

	public static int Local(int a)
	{
		var pair = (a, a + 1);
		return pair is var (first, second) && first > 0 ? first * 10 + second : 0;
	}

	public static int ProbeTupleVars()
	{
		var spread = Spread("ab-cde") * 10 + Spread("none");
		var boxed = Boxed(("red", 4)) * 10 + Boxed(null);
		var parts = Parts(123) * 10 + Parts(-1);
		var area = Area("abcd") * 10 + Area("a") + Area("");
		return spread * 1000000 + boxed * 10000 + parts * 10 + area + Bounded([3, 4, 5]) * 10000000 + Bounded([5, 1]) + Local(2) * 1000 + Local(-1);
	}

	private static void Move(Caption caption, double x, double y) => (caption.X, caption.Y) = (x, y);

	private static void Swap(Caption caption) => (caption.X, caption.Y) = (caption.Y, caption.X);

	public static int ProbeDeconstructionBodies()
	{
		var caption = new Caption(CaptionPlace.End, 1);
		Move(caption, 3, 8);
		var moved = (int)(caption.X * 10 + caption.Y);
		Swap(caption);
		return moved * 100 + (int)(caption.X * 10 + caption.Y);
	}
}
