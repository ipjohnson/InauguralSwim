namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The elements of a double[][] passed where a double[] is expected in the right side of a deconstruction, as STM's
/// BrandesKopf.AlignCoordinates passes them: to a call in a conditional, to a call alone and in a tuple of them.
/// </summary>
internal static class JaggedElements
{
	public static int Probe()
	{
		var xss = new double[4][];
		for (var a = 0; a < xss.Length; a++)
		{
			var xs = new double[3];
			for (var v = 0; v < xs.Length; v++)
				xs[v] = ((a + 1) * (v + 2) % 7) - 2.5;
			xss[a] = xs;
		}

		Align(xss, 2);
		var sum = 0;
		foreach (var xs in xss)
		{
			foreach (var x in xs)
				sum = Mix(sum, (int)Math.Round(x * 4));
		}

		var (first, last) = (xss[0], xss[^1]);
		sum = Mix(sum, first.Length);
		sum = Mix(sum, (int)Math.Round(last[1] * 4));
		var (min, max) = xss.Length > 9 ? Extremes(xss[9]) : (double.NaN, double.NaN);
		sum = Mix(sum, double.IsNaN(min) && double.IsNaN(max) ? 1 : 0);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static void Align(double[][] xss, int alignTo)
	{
		var (alignToMin, alignToMax) = alignTo >= 0 ? Extremes(xss[alignTo]) : (double.NaN, double.NaN);
		for (var a = 0; a < xss.Length; a++)
		{
			if (a == alignTo)
				continue;

			var (min, max) = Extremes(xss[a]);
			var delta = a % 2 == 0 ? alignToMin - min : alignToMax - max;
			var xs = xss[a];
			for (var v = 0; v < xs.Length; v++)
				xs[v] += delta;
		}
	}

	private static (double Min, double Max) Extremes(double[] xs)
	{
		var min = double.PositiveInfinity;
		var max = double.NegativeInfinity;
		foreach (var x in xs)
		{
			min = Math.Min(min, x);
			max = Math.Max(max, x);
		}

		return (min, max);
	}
}
