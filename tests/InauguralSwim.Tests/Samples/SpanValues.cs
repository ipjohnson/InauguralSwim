namespace InauguralSwim.Tests.Samples;

/// <summary>A reading at a time, a readonly record struct that a span holds.</summary>
internal readonly record struct Reading(int At, long Value);

/// <summary>Spans of a readonly record struct, of long and of strings: read, sliced, returned, filled and copied.</summary>
internal static class SpanValues
{
	/// <summary>Readings every 3 units of time, whose values pass 2^32.</summary>
	public static Reading[] Make(int count)
	{
		var readings = new Reading[count];
		for (var i = 0; i < count; i++)
			readings[i] = new Reading(i * 3, (i + 1) * 1000000007L);
		return readings;
	}

	public static long Total(ReadOnlySpan<Reading> readings)
	{
		long total = 0;
		foreach (var reading in readings)
			total += reading.Value;
		return total;
	}

	/// <summary>The readings from the first at or after <paramref name="at"/>.</summary>
	public static ReadOnlySpan<Reading> From(ReadOnlySpan<Reading> readings, int at)
	{
		var i = 0;
		while (i < readings.Length && readings[i].At < at)
			i++;
		return readings.Slice(i);
	}

	public static int Find(ReadOnlySpan<Reading> readings, Reading wanted)
	{
		for (var i = 0; i < readings.Length; i++)
		{
			if (readings[i] == wanted)
				return i;
		}

		return -1;
	}

	/// <summary>i * i * 2^31 + i, so the high and the low half of each change.</summary>
	public static long[] Squares(int count)
	{
		var values = new long[count];
		for (var i = 0; i < count; i++)
			values[i] = ((long)i * i << 31) + i;
		return values;
	}

	/// <summary>Each value plus the values before it.</summary>
	public static void Sums(Span<long> values)
	{
		for (var i = 1; i < values.Length; i++)
			values[i] += values[i - 1];
	}

	public static long Largest(ReadOnlySpan<long> values)
	{
		var largest = long.MinValue;
		foreach (var value in values)
		{
			if (value > largest)
				largest = value;
		}

		return largest;
	}

	public static int Letters(ReadOnlySpan<string> words)
	{
		var letters = 0;
		for (var i = 0; i < words.Length; i++)
			letters = letters * 10 + words[i].Length;
		return letters;
	}
}
