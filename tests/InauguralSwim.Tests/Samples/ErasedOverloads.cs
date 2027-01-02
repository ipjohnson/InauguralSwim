namespace InauguralSwim.Tests.Samples;

internal enum CardTone
{
	Plain,
	Warm,
}

internal enum CardShape
{
	Round = 1,
	Square,
}

/// <summary>A base class whose derived class overloads its method with a type that is the same in Java.</summary>
internal class CardScale
{
	public virtual int Fit(int value) => value * 2;

	public int Twice(int value) => Fit(Fit(value));
}

internal sealed class ToneScale : CardScale
{
	public override int Fit(int value) => value * 3;

	public int Fit(CardTone tone) => 100 + (int)tone;
}

/// <summary>
/// Overloads that take the same types in Java, as STM's FigureSyntax.WordOf of two enums and GanttWriter.Same of two
/// lists do, beside overloads whose types are their own.
/// </summary>
internal static class ErasedOverloads
{
	private static string WordOf(CardTone tone) => tone == CardTone.Warm ? "warm" : "plain";

	private static string WordOf(CardShape shape) => shape == CardShape.Square ? "a square" : "a round";

	private static string WordOf(string word) => word + "!";

	private static bool Same(string? a, string? b) => a == b;

	private static bool Same(IReadOnlyList<CardTone> a, IReadOnlyList<CardTone> b)
	{
		if (a.Count != b.Count)
			return false;
		for (var i = 0; i < a.Count; i++)
		{
			if (a[i] != b[i])
				return false;
		}

		return true;
	}

	private static bool Same(List<string> a, List<string> b)
	{
		for (var i = 0; i < a.Count; i++)
		{
			if (i >= b.Count || !Same(a[i], b[i]))
				return false;
		}

		return a.Count == b.Count;
	}

	private static int Total(List<int> values) => values.Count + values[0];

	private static int Total(List<string> values) => values.Count + values[0].Length;

	private static int Size(int value) => value;

	private static int Size(uint value) => value > 5u ? 1000 : 2000;

	private static int Size(int[] values) => values.Length;

	private static void Size(out int value) => value = 7;

	private static int Apply(Func<CardShape, string> word) => word(CardShape.Square).Length;

	public static int ProbeEnums() => (WordOf(CardTone.Warm).Length * 100) + (WordOf(CardShape.Round).Length * 10) + WordOf("a").Length;

	public static int ProbeLists()
	{
		var tones = new List<CardTone> { CardTone.Plain, CardTone.Warm };
		var words = new List<string> { "a", "b" };
		return (Same(tones, [CardTone.Plain, CardTone.Warm]) ? 1 : 0) + (Same(words, ["a", "c"]) ? 10 : 0) + (Same(words, ["a", "b"]) ? 100 : 0) + (Same("a", "a") ? 1000 : 0);
	}

	public static int ProbeNumbers()
	{
		Size(out var seven);
		return Size(3) + Size(9u) + (Size([1, 2]) * 10) + (seven * 10000);
	}

	public static int ProbeTypeArguments() => (Total(new List<int> { 5, 6 }) * 10) + Total(new List<string> { "abc" });

	public static int ProbeMethodGroup() => Apply(WordOf);

	public static int ProbeDerived()
	{
		var tones = new ToneScale();
		CardScale scale = tones;
		return (scale.Twice(2) * 1000) + tones.Fit(CardTone.Warm) + scale.Fit(1) + new CardScale().Fit(5);
	}
}
