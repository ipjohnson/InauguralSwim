namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Runs of stackalloc that take memory another run wrote and gave back, of each element type of the arena. Dart zeroes
/// a run in pieces of 1024 elements, so the lengths are on both sides of one piece and of two.
/// </summary>
internal static class ArenaRuns
{
	private static readonly int[] Lengths = [0, 1, 2, 7, 8, 9, 1023, 1024, 1025, 2047, 2048, 2049, 5000, 1025, 3];

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>Counts the elements that are not zero in a new run, and leaves none of them zero.</summary>
	private static int DirtyChars(int length)
	{
		Span<char> run = stackalloc char[length];
		var dirty = 0;
		for (var i = 0; i < run.Length; i++)
		{
			if (run[i] != '\0')
				dirty++;
			run[i] = '\uffff';
		}

		return dirty;
	}

	private static int DirtyInts(int length)
	{
		Span<int> run = stackalloc int[length];
		var dirty = 0;
		for (var i = 0; i < run.Length; i++)
		{
			if (run[i] != 0)
				dirty++;
			run[i] = -1;
		}

		return dirty;
	}

	private static int DirtyBytes(int length)
	{
		Span<byte> run = stackalloc byte[length];
		var dirty = 0;
		for (var i = 0; i < run.Length; i++)
		{
			if (run[i] != 0)
				dirty++;
			run[i] = 255;
		}

		return dirty;
	}

	/// <summary>Counts a negative zero as an element that is not zero, which a comparison with 0 does not.</summary>
	private static int DirtyDoubles(int length)
	{
		Span<double> run = stackalloc double[length];
		var dirty = 0;
		for (var i = 0; i < run.Length; i++)
		{
			if (1 / run[i] != double.PositiveInfinity)
				dirty++;
			run[i] = i % 2 == 0 ? -0.0 : double.NaN;
		}

		return dirty;
	}

	/// <summary>Takes each length twice under a run that is still held, so the second take is of the memory the first wrote.</summary>
	public static int ProbeChars()
	{
		Span<char> held = stackalloc char[3];
		held.Fill('h');
		var sum = 0;
		foreach (var length in Lengths)
			sum = Mix(Mix(sum, DirtyChars(length) + DirtyChars(length)), length);
		return Mix(sum, held[0] + held[1] + held[2]);
	}

	/// <summary>Takes ints as <see cref="ProbeChars"/> takes chars.</summary>
	public static int ProbeInts()
	{
		Span<int> held = stackalloc int[3];
		held.Fill(7);
		var sum = 0;
		foreach (var length in Lengths)
			sum = Mix(Mix(sum, DirtyInts(length) + DirtyInts(length)), length);
		return Mix(sum, held[0] + held[1] + held[2]);
	}

	/// <summary>Takes bytes as <see cref="ProbeChars"/> takes chars.</summary>
	public static int ProbeBytes()
	{
		Span<byte> held = stackalloc byte[3];
		held.Fill(200);
		var sum = 0;
		foreach (var length in Lengths)
			sum = Mix(Mix(sum, DirtyBytes(length) + DirtyBytes(length)), length);
		return Mix(sum, held[0] + held[1] + held[2]);
	}

	/// <summary>Takes doubles as <see cref="ProbeChars"/> takes chars.</summary>
	public static int ProbeDoubles()
	{
		Span<double> held = stackalloc double[3];
		held.Fill(2.5);
		var sum = 0;
		foreach (var length in Lengths)
			sum = Mix(Mix(sum, DirtyDoubles(length) + DirtyDoubles(length)), length);
		return Mix(sum, (int)(held[0] + held[1] + held[2]));
	}
}
