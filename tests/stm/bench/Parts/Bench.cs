namespace SplashTheMusical.Bench;

/// <summary>Times a part: a warm-up, then <see cref="Repeats"/> timed runs, whose median it gives.</summary>
internal static class Bench
{
	private const int WarmUpRuns = 20;

	private const int Repeats = 21;

	/// <summary>The part's name, the median of its runs in milliseconds and its hash, with a tab between them.</summary>
	/// <param name="part">The part to time.</param>
	/// <param name="warmUpMilliseconds">How long the warm-up lasts at least, which the main of each target gives.</param>
	/// <exception cref="InvalidOperationException">Two runs of the part gave different numbers.</exception>
	public static string Line(BenchPart part, double warmUpMilliseconds)
	{
		var clock = TimeProvider.System;
		var expected = part.Run();
		var start = clock.GetTimestamp();
		var runs = 0;
		while (runs < WarmUpRuns || clock.GetElapsedTime(start).TotalMilliseconds < warmUpMilliseconds)
		{
			RunOnce(part, expected);
			runs++;
		}

		var times = new List<double>(Repeats);
		for (var i = 0; i < Repeats; i++)
		{
			var from = clock.GetTimestamp();
			RunOnce(part, expected);
			times.Add(clock.GetElapsedTime(from).TotalMilliseconds);
		}

		times.Sort((a, b) => a.CompareTo(b));
		return $"{part.Name}\t{JsNumber.ToString(times[Repeats / 2])}\t{part.Hash()}";
	}

	private static void RunOnce(BenchPart part, int expected)
	{
		if (part.Run() != expected)
		{
			throw new InvalidOperationException($"{part.Name} gave another result on a later run.");
		}
	}
}
