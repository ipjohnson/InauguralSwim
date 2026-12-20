namespace InauguralSwim.Tests.Samples;

/// <summary>A station that a dictionary holds by its name.</summary>
internal sealed class Station(string name, int width, int height)
{
	public string Name { get; } = name;

	public int Width { get; } = width;

	public int Height { get; } = height;
}

/// <summary>
/// Out locals of TryGetValue passed to parameters that are not null in the right side of a deconstruction, after a
/// TryGetValue that found the key, and an out local that may be null there joined to a string.
/// </summary>
internal sealed class DeconstructedOuts
{
	private readonly Dictionary<string, Station> _byName = new(StringComparer.Ordinal);

	public static int Probe()
	{
		var outs = new DeconstructedOuts();
		outs.Add(new Station("a", 3, 4));
		outs.Add(new Station("b", 5, 7));
		var sum = outs.Span("a", "b");
		sum = (sum * 31) + outs.Span("a", "z");
		sum = (sum * 31) + outs.Sizes(["b", "y", "a"]);
		sum = (sum * 31) + outs.Label("b").Length;
		sum = (sum * 31) + outs.Label("x").Length;
		return (sum * 31) + outs.Swapped("a", "b");
	}

	public void Add(Station station) => _byName[station.Name] = station;

	private static (int W, int H) Size(Station station, int fallback) => (station.Width + fallback, station.Height);

	private static (int Near, int Far) Ends(int index, Station from, Station to) => (index + from.Width, to.Height);

	/// <summary>Two out locals of one condition, each not null after it.</summary>
	public int Span(string from, string to)
	{
		if (!_byName.TryGetValue(from, out var start) || !_byName.TryGetValue(to, out var end))
			return -1;
		var (near, far) = Ends(2, start, end);
		return (near * 10) + far;
	}

	/// <summary>An out local in a loop, not null after the continue of a key that is not found.</summary>
	public int Sizes(List<string> names)
	{
		var sum = 0;
		foreach (var name in names)
		{
			if (!_byName.TryGetValue(name, out var station))
				continue;
			var (w, h) = Size(station, 10);
			sum = (sum * 7) + w + h + station.Width;
		}

		return sum;
	}

	/// <summary>An out local that may be null, which a string joins as an empty string.</summary>
	public string Label(string name)
	{
		_byName.TryGetValue(name, out var station);
		var (text, width) = ("s" + station?.Name, station?.Width ?? 0);
		return text + width;
	}

	/// <summary>A deconstruction into locals declared before, which reads both out locals before it writes either.</summary>
	public int Swapped(string first, string second)
	{
		var w = 0;
		var h = 0;
		if (_byName.TryGetValue(first, out var one) && _byName.TryGetValue(second, out var two))
			(w, h) = (Size(two, 1).W, Size(one, 2).H);
		return (w * 100) + h;
	}
}
