namespace InauguralSwim.Tests.Samples;

/// <summary>A direction of travel, whose names a journey writes.</summary>
internal enum Heading
{
	North,
	East,
	South = 4,
	West,
}

/// <summary>A step of a journey, whose heading may be absent.</summary>
internal sealed class Journey(Heading? heading, Heading last)
{
	public Heading? Heading { get; } = heading;

	public Heading Last { get; } = last;
}

/// <summary>
/// Members of .NET that STM calls and that no binding writes: an enum's name through ?. of a nullable enum, the hash of a
/// string and of a span of chars, which equal text shares, and nint.Size.
/// </summary>
internal static class SmallMembers
{
	public static int Probe()
	{
		var sum = Names();
		sum = Mix(sum, Hashes());
		sum = Mix(sum, Sizes());
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>The name of a nullable enum's value, read with ?., and of a value without a name.</summary>
	private static int Names()
	{
		Journey[] journeys =
		[
			new(Heading.East, Heading.West),
			new(null, Heading.North),
			new((Heading)3, (Heading)9),
		];
		var sum = 0;
		foreach (var journey in journeys)
		{
			var heading = journey.Heading;
			sum = Mix(sum, Text(heading?.ToString().ToLowerInvariant() ?? "none"));
			sum = Mix(sum, Text(journey.Last.ToString()));
		}

		return sum;
	}

	/// <summary>The hashes of equal text are equal, whether of a string or of a span of chars.</summary>
	private static int Hashes()
	{
		var text = "pooled";
		var other = "xpooledx";
		var sum = string.GetHashCode(text) == text.GetHashCode() ? 1 : 0;
		sum = Mix(sum, string.GetHashCode(other.AsSpan(1, 6)) == text.GetHashCode() ? 1 : 0);
		sum = Mix(sum, string.GetHashCode(other) == text.GetHashCode() ? 1 : 0);
		var buckets = new int[8];
		string[] words = ["a", "b", "pooled", "a", "pooled"];
		foreach (var word in words)
			buckets[string.GetHashCode(word) & 7]++;
		var most = 0;
		foreach (var count in buckets)
			most = Math.Max(most, count);
		return Mix(sum, most >= 2 ? 1 : 0);
	}

	/// <summary>The bytes of pointers that STM counts as memory a render keeps.</summary>
	private static int Sizes()
	{
		var bytes = (long)12 * IntPtr.Size;
		return Mix((int)bytes, nint.Size);
	}
}
