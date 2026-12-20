using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests.Samples;

/// <summary>A struct that is not readonly, an element of a list that gives a ref.</summary>
internal struct HitTally
{
	public int Hits;
	public int Misses;

	public readonly int Code => Hits * 10 + Misses;
}

/// <summary>Ints whose indexer gives a ref to an element and throws for an index past their count, as a pooled list does.</summary>
internal sealed class RefInts
{
	private readonly int[] _items = new int[4];
	private int _count;

	public int Count => _count;

	public ref int this[int index]
	{
		get
		{
			if ((uint)index >= (uint)_count)
				throw new ArgumentException("index");
			return ref _items[index];
		}
	}

	public void Add(int item) => _items[_count++] = item;
}

/// <summary>Tallies whose indexer gives a ref to an element, which a change of a member changes in place.</summary>
internal sealed class RefTallies
{
	private readonly HitTally[] _items = new HitTally[4];

	public int Length { get; private set; }

	public ref HitTally this[int index] => ref _items[index];

	public void Add(HitTally item) => _items[Length++] = item;
}

/// <summary>A log of the steps of an expression, a digit each, in the order they run.</summary>
internal sealed class StepLog
{
	public int Steps;

	public int Log(int step, int value)
	{
		Steps = Steps * 10 + step;
		return value;
	}

	public RefInts Ints(int step, RefInts value)
	{
		Steps = Steps * 10 + step;
		return value;
	}
}

/// <summary>Eight ints in a struct, as an inline array holds them.</summary>
[InlineArray(8)]
internal struct EightInts
{
	private int _element;
}

/// <summary>A reader whose inline array of matches is a field, read and written by index.</summary>
internal sealed class Matches
{
	private EightInts _ends;

	public void Mark(int at, int end) => _ends[at] = end;

	public int Sum()
	{
		var sum = 0;
		for (var i = 0; i < 8; i++)
			sum += _ends[i];
		return sum;
	}
}

/// <summary>
/// Indexers that give a ref, assigned, stepped and read from the end, ref locals of their elements and of an array's,
/// inline arrays and arrays of two dimensions. Each probe logs the order C# evaluates the parts of an assignment in.
/// </summary>
internal static class RefElements
{
	public static int ProbeAssigned()
	{
		var log = new StepLog();
		var numbers = new RefInts();
		numbers.Add(5);
		numbers.Add(6);
		numbers[0] = 40;
		numbers[1] += 2;
		numbers[^1]++;
		log.Ints(1, numbers)[log.Log(2, 0)] = log.Log(3, 7);
		var failed = 0;
		try
		{
			numbers[2] = 1;
		}
		catch (ArgumentException)
		{
			failed = 1;
		}

		return numbers[0] * 1000 + numbers[^1] * 10 + failed + log.Steps * 100000;
	}

	public static int ProbeStructElements()
	{
		var tallies = new RefTallies();
		tallies.Add(new HitTally { Hits = 1 });
		tallies.Add(default);
		tallies[0].Hits += 2;
		tallies[^1].Misses = 4;
		var copy = tallies[0];
		copy.Hits = 9;
		tallies[1] = copy;
		copy.Misses = 7;
		return tallies[0].Code * 1000 + tallies[1].Code;
	}

	public static int ProbeRefLocals()
	{
		var tallies = new RefTallies();
		tallies.Add(default);
		ref var tally = ref tallies[0];
		tally.Hits = 3;
		tally.Misses++;
		var counts = new[] { 1, 2, 3 };
		var at = 1;
		ref var count = ref counts[at];
		at = 2;
		count = Math.Max(count, 5);
		count++;
		return tallies[0].Code * 1000 + counts[1] * 10 + counts[2];
	}

	public static int ProbeInlineArray()
	{
		var matches = new Matches();
		matches.Mark(0, 3);
		matches.Mark(7, 40);
		matches.Mark(0, 5);
		return matches.Sum();
	}

	public static int ProbeTwoDimensions()
	{
		var n = 3;
		var grid = new double[n, n];
		for (var i = 0; i < n; i++)
		{
			for (var j = 0; j < n; j++)
				grid[i, j] = i * 10 + j;
		}

		grid[1, 2] += 100;
		var counts = new int[2, 3];
		counts[1, 2]++;
		return (int)Sum(grid, n) * 10 + counts[1, 2] + counts[0, 0];
	}

	private static double Sum(double[,] grid, int n)
	{
		var sum = 0.0;
		for (var i = 0; i < n; i++)
			sum += grid[i, n - 1];
		return sum;
	}
}
