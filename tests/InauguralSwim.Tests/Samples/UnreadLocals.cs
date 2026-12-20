namespace InauguralSwim.Tests.Samples;

/// <summary>An op whose kind counts its reads.</summary>
internal sealed class CountedOp(int kind)
{
	public int Reads;

	public int Kind
	{
		get
		{
			Reads++;
			return kind;
		}
	}
}

/// <summary>
/// Locals that TypeScript does not declare because nothing reads them: an element of a tuple local that its own block
/// does not read, though another block reads the element of the same name, and the local that holds a switch
/// expression's value when only its first arm reads it. A local that only an assignment of an outer local reads is
/// declared.
/// </summary>
internal static class UnreadLocals
{
	private static (double X, double Y, bool Positive) Detour(List<int> calls, int value)
	{
		calls.Add(value);
		return (value, value * 2, value > 0);
	}

	private static double Route(List<int> calls, int value, bool vertical)
	{
		double route;
		if (vertical)
		{
			var detour = Detour(calls, value);
			route = detour.Positive ? detour.X : -detour.Y;
		}
		else
		{
			var detour = Detour(calls, value);
			route = detour.X + detour.Y;
		}

		return route;
	}

	private static char Letter(CountedOp op, bool curve) => op.Kind switch
	{
		0 => 'M',
		_ when curve => 'C',
		_ => 'L',
	};

	private static int Kept(List<int> calls, int value)
	{
		int kept;
		if (value > 0)
		{
			var picked = Detour(calls, value);
			kept = (int)picked.Y;
		}
		else
		{
			kept = -1;
		}

		return kept;
	}

	public static int Probe()
	{
		var calls = new List<int>();
		var routes = Route(calls, 3, true) + Route(calls, -2, true) + Route(calls, 4, false);
		var move = new CountedOp(0);
		var curve = new CountedOp(1);
		var letters = $"{Letter(move, true)}{Letter(curve, true)}{Letter(curve, false)}";
		var kept = Kept(calls, 5) + Kept(calls, -1);
		return ((int)routes * 1000) + (letters == "MCL" ? 100 : 0) + (move.Reads * 10) + curve.Reads + (kept * 10000) + (calls.Count * 1000000);
	}
}
