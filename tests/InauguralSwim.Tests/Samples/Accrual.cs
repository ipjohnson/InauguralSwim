namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A type of the name of a type of the unit helpers, which it extends. Each unit is a module of its own, so each output
/// writes the type of the other unit qualified.
/// </summary>
public sealed class Accrual : Helpers.Accrual
{
	public int Count { get; private set; }

	public override void Add(int value)
	{
		base.Add(Weights.Of(value));
		Count++;
	}
}

/// <summary>An internal type of the name of an internal type of the unit helpers, which it calls.</summary>
internal static class Weights
{
	public static int Of(int value) => Helpers.Weights.Of(value) + 1;
}

/// <summary>Calls the types of one name of both units, overloads that take each, and a tuple of the other unit's.</summary>
internal static class SameNames
{
	public static int Probe()
	{
		var own = new Accrual();
		var used = new Helpers.Accrual();
		int[] values = [1, 2, 3, 40];
		foreach (var value in values)
		{
			own.Add(value);
			used.Add(Helpers.Weights.Of(value));
		}

		var (held, count) = Pair(used, own.Count);
		return Score(own) * 100000 + Score(held) * 10 + count;
	}

	public static int Score(Accrual accrual) => accrual.Total + accrual.Count;

	public static int Score(Helpers.Accrual accrual) => accrual.Total;

	private static (Helpers.Accrual Accrual, int Count) Pair(Helpers.Accrual accrual, int count) => (accrual, count);
}
