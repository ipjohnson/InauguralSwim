namespace SplashTheMusical.RenderBench;

/// <summary>
/// Renders a diagram's source to SVG through <see cref="Mermaid.Default"/>, and times it. swim build writes this class to
/// each target, so it keeps to InauguralSwim's subset. page.mjs times it in TypeScript, with the clock it times mermaid by.
/// </summary>
internal static class WholeRender
{
	/// <summary>As in page.mjs.</summary>
	private const double SampleMilliseconds = 1;

	/// <summary>As in page.mjs.</summary>
	private const int LeastSamples = 5;

	/// <summary>The start of 2026. The time is fixed because a gantt chart draws the current one.</summary>
	private static readonly RenderOptions Options = new() { Now = DateTimeOffset.FromUnixTimeMilliseconds(1767225600000) };

	public static string Svg(string source) => Mermaid.Default.RenderSvg(source, Options);

	/// <summary>The length of <paramref name="svg"/> and a hash of its chars, which every target must share with .NET.</summary>
	public static string Hash(string svg)
	{
		var hash = 2166136261;
		foreach (var c in svg)
		{
			hash = unchecked((hash ^ c) * 16777619);
		}

		return $"{svg.Length}-{(long)hash}";
	}

	/// <summary>The case's name, the time of a render in microseconds and the hash of its SVG, with a tab between them.</summary>
	/// <exception cref="InvalidOperationException">The last render gave another SVG than the first.</exception>
	public static string Line(string name, string source, double warmUpMilliseconds, double timedMilliseconds)
	{
		var clock = TimeProvider.System;
		var hash = Hash(Svg(source));
		var start = clock.GetTimestamp();
		while (clock.GetElapsedTime(start).TotalMilliseconds < warmUpMilliseconds)
		{
			Svg(source);
		}

		var samples = new List<double>();
		start = clock.GetTimestamp();
		while (samples.Count < LeastSamples || clock.GetElapsedTime(start).TotalMilliseconds < timedMilliseconds)
		{
			samples.Add(Sample(clock, source));
		}

		if (Hash(Svg(source)) != hash)
		{
			throw new InvalidOperationException($"{name} gave another SVG on a later render.");
		}

		samples.Sort((a, b) => a.CompareTo(b));
		return $"{name}\t{JsNumber.ToString(samples[samples.Count / 2] * 1000)}\t{hash}";
	}

	/// <summary>The mean of the renders that fill <see cref="SampleMilliseconds"/>, in milliseconds.</summary>
	private static double Sample(TimeProvider clock, string source)
	{
		var renders = 0;
		var spent = 0.0;
		while (spent < SampleMilliseconds)
		{
			var from = clock.GetTimestamp();
			Svg(source);
			spent += clock.GetElapsedTime(from).TotalMilliseconds;
			renders++;
		}

		return spent / renders;
	}
}
