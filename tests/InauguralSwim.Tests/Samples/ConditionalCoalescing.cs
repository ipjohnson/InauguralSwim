namespace InauguralSwim.Tests.Samples;

/// <summary>A box of a layout whose padding, width and rank may be unset.</summary>
internal sealed class PaddedBox
{
	public int? Rank;

	public PaddedBox? Inner;

	public PaddedBox? Parent { get; set; }

	public double? PaddingLeft { get; set; }

	public double? Width { get; set; }
}

/// <summary>A layout of boxes whose margin is the padding of the first box's parent, or a default.</summary>
internal sealed class PaddedLayout(List<PaddedBox> nodes)
{
	private const double DefaultMargin = 15;

	public List<PaddedBox> Nodes { get; } = nodes;

	public double Margin() => Nodes[0].Parent?.PaddingLeft ?? DefaultMargin;
}

/// <summary>The calls of the object and the right of a ??, counted.</summary>
internal sealed class CallCounts
{
	public int Finds;

	public int Fallbacks;

	public PaddedBox? Find(PaddedBox? node)
	{
		Finds++;
		return node;
	}

	public double Fallback()
	{
		Fallbacks++;
		return 7.5;
	}
}

/// <summary>
/// a?.B ?? c where B may be null, which gives c when a is null and when B is null: a property and a field of a nullable
/// value, a chain of ?., and an object and a right that count their calls, so a is evaluated once and c only when needed.
/// </summary>
internal static class ConditionalCoalescing
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Tenths(double value) => (int)(value * 10);

	public static double WidthOf(PaddedBox? node) => node?.Width ?? 0;

	public static int RankOf(PaddedBox? node) => node?.Rank ?? -1;

	public static double InnerPadding(PaddedBox? node) => node?.Inner?.PaddingLeft ?? 2.5;

	public static int Counted(CallCounts counts, PaddedBox? node)
	{
		var padding = counts.Find(node)?.PaddingLeft ?? counts.Fallback();
		return Tenths(padding);
	}

	public static int Probe()
	{
		var parent = new PaddedBox();
		var layout = new PaddedLayout([new PaddedBox()]);
		var sum = Tenths(layout.Margin());
		layout.Nodes[0].Parent = parent;
		sum = Mix(sum, Tenths(layout.Margin()));
		parent.PaddingLeft = 4.5;
		sum = Mix(sum, Tenths(layout.Margin()));

		var sized = new PaddedBox { Width = 3.5, Rank = 2 };
		sum = Mix(sum, Tenths(WidthOf(null)));
		sum = Mix(sum, Tenths(WidthOf(parent)));
		sum = Mix(sum, Tenths(WidthOf(sized)));
		sum = Mix(sum, RankOf(null));
		sum = Mix(sum, RankOf(parent));
		sum = Mix(sum, RankOf(sized));

		var outer = new PaddedBox();
		sum = Mix(sum, Tenths(InnerPadding(null)));
		sum = Mix(sum, Tenths(InnerPadding(outer)));
		outer.Inner = new PaddedBox();
		sum = Mix(sum, Tenths(InnerPadding(outer)));
		outer.Inner.PaddingLeft = 1.5;
		sum = Mix(sum, Tenths(InnerPadding(outer)));

		var counts = new CallCounts();
		sum = Mix(sum, Counted(counts, null));
		sum = Mix(sum, Counted(counts, sized));
		sum = Mix(sum, Counted(counts, parent));
		return Mix(sum, counts.Finds * 10 + counts.Fallbacks);
	}
}
