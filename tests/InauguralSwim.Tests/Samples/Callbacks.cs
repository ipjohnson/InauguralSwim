using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests.Samples;

/// <summary>A swatch of <see cref="Palette"/>. Its static field reads the palette's, whose value makes swatches, so each type's file imports the other's.</summary>
internal sealed class Swatch(string name, int weight)
{
	public static readonly Swatch Brightest = Palette.Ordered[2];

	public string Name { get; } = name;

	public int Weight { get; } = weight;
}

/// <summary>Static fields whose values name another type of the unit, and one that reads such a field of its own type.</summary>
internal static class Palette
{
	public static readonly ImmutableArray<Swatch> Ordered = [new Swatch("dim", 1), new Swatch("mid", 4), new Swatch("bright", 9)];

	public static readonly int Total = Ordered[0].Weight + Ordered[1].Weight + Ordered[2].Weight;

	public static readonly ReadOnlyCollection<int> Steps = new([2, 3, 5]);
}

/// <summary>An exception that declares no constructor, whose message .NET writes from its type.</summary>
internal sealed class Unnamed : Exception;

/// <summary>An exception whose primary constructor calls base(), whose message .NET writes from its type.</summary>
internal sealed class Bare() : Exception();

/// <summary>An exception that calls base(message, inner), whose inner exception nothing reads.</summary>
internal sealed class Wrapping : Exception
{
	public Wrapping(string message, Exception inner)
		: base(message, inner)
	{
	}
}

/// <summary>A constructor whose parameter changes after a lambda captures it, and one that calls it with its own parameter, which it changes too.</summary>
internal sealed class Stepper
{
	private readonly Func<int> _read;
	private Func<int>? _tripled;

	public Stepper(int start, int step)
	{
		start += step;
		_read = () => start;
	}

	public Stepper(int start)
		: this(start, start)
	{
		start *= 3;
		_tripled = () => start;
	}

	public int Read() => _read() + (_tripled is null ? 0 : _tripled() * 100);
}

/// <summary>A field made on its first read through LazyInitializer, which counts how often it is made.</summary>
internal sealed class LazyTable
{
	private int[]? _cells;

	public int Made { get; private set; }

	public int Read(int at) => LazyInitializer.EnsureInitialized(ref _cells, () => Make())[at];

	private int[] Make()
	{
		Made++;
		return [10, 20, 30];
	}
}

/// <summary>An enum whose values are not in the order of their names.</summary>
internal enum Tone
{
	Mid = 5,
	Dark = 9,
	Light = 1,
}

/// <summary>
/// Func and Action of more than two parameters, a delegate nested in a class, lambdas and local functions over parameters
/// that change, a lambda over a foreach local inside a for statement, static fields that name other types, exceptions
/// whose messages .NET writes, identity hashes, LazyInitializer and Enum.GetValues.
/// </summary>
internal static class Callbacks
{
	public delegate int Combine(int left, int right);

	public static int ProbeWideFunctions()
	{
		Func<int, int, int, int> blend = (a, b, c) => (a * 100) + (b * 10) + c;
		Func<int, int, int, int, int> four = (a, b, c, d) => a + b + c + d;
		var total = 0;
		Action<int, int, int> add = (a, b, c) => total += a * b * c;
		add(2, 3, 4);
		return Apply(blend, 1, 2, 3) + (four(1, 2, 3, 4) * 1000) + (total * 100000);
	}

	public static int ProbeNestedDelegate() => Fold([3, 4, 5], (left, right) => (left * 10) + right);

	public static int ProbeChangingParameters() => (Scaled(3, 4) * 100) + Stepped(5) + (Counted(2) * 10000) + (new Stepper(2).Read() * 100000);

	public static int ProbeForEachInFor()
	{
		var found = 0;
		int[] items = [1, 2];
		for (var i = 0; i < 2; i++)
		{
			foreach (var item in items)
			{
				Func<int, int> times = x => x * item;
				found += times(i + 1);
			}
		}

		return found;
	}

	public static int ProbeLoadOrder() => (Swatch.Brightest.Weight * 1000) + (Palette.Total * 10) + Palette.Steps[1] + Palette.Steps.Count;

	public static int ProbeBaseMessages()
	{
		var score = 0;
		try
		{
			throw new Unnamed();
		}
		catch (Unnamed e)
		{
			score += e.Message == "Exception of type 'InauguralSwim.Tests.Samples.Unnamed' was thrown." ? 1 : 0;
		}

		try
		{
			throw new Bare();
		}
		catch (Bare e)
		{
			score += e.Message == "Exception of type 'InauguralSwim.Tests.Samples.Bare' was thrown." ? 10 : 0;
		}

		try
		{
			throw new Wrapping("outer", new Unnamed());
		}
		catch (Wrapping e)
		{
			score += e.Message.Length * 100;
		}

		return score;
	}

	public static int ProbeIdentityHashes()
	{
		var first = new Swatch("a", 1);
		var same = first;
		var hash = RuntimeHelpers.GetHashCode(first);
		return (hash == RuntimeHelpers.GetHashCode(same) ? 1 : 0) + (hash == RuntimeHelpers.GetHashCode(first) ? 10 : 0);
	}

	public static int ProbeEnsureInitialized()
	{
		var table = new LazyTable();
		return table.Read(0) + table.Read(2) + (table.Made * 1000);
	}

	public static int ProbeEnumValues()
	{
		var weight = 0;
		var index = 1;
		foreach (var tone in Enum.GetValues<Tone>())
		{
			weight += (int)tone * index;
			index++;
		}

		return weight;
	}

	private static int Apply(Func<int, int, int, int> function, int a, int b, int c) => function(a, b, c);

	private static int Fold(int[] values, Combine combine)
	{
		var result = 0;
		foreach (var value in values)
			result = combine(result, value);
		return result;
	}

	private static int Scaled(int value, int factor)
	{
		value *= 2;
		Func<int, int> times = x => x * value * factor;
		value += 1;
		return times(1);
	}

	private static int Stepped(int start)
	{
		Func<int, Func<int, int>> make = k =>
		{
			k *= 2;
			return x => x + k;
		};
		return make(start)(1);
	}

	private static int Counted(int n)
	{
		var calls = 0;
		n += 1;
		Bump();
		Bump();
		return calls;

		void Bump()
		{
			calls += n;
			n--;
		}
	}
}
