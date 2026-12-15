namespace InauguralSwim.Tests.Samples;

/// <summary>A position that changes, a struct that is not readonly, which C# copies where it assigns, passes and returns it.</summary>
internal struct Spot
{
	public int X;
	public int Y;

	public void Move(int dx, int dy)
	{
		X += dx;
		Y += dy;
	}

	public readonly int Weight => X * 10 + Y;
}

/// <summary>What steps, which a struct implements and a generic method constrained to struct calls.</summary>
internal interface IStepper
{
	void Advance(int by);

	int Total { get; }
}

/// <summary>A struct that holds a struct, which a copy of it copies too, and implements an interface.</summary>
internal struct Walk : IStepper
{
	public Spot At;
	public int Moves;

	public void Advance(int by)
	{
		At.Move(by, 1);
		Moves++;
	}

	public readonly int Total => At.Weight + Moves;
}

/// <summary>A class that holds structs in fields and in an array, each of which holds a zero struct until it is written.</summary>
internal sealed class Trail
{
	private readonly Spot _start;
	private readonly Spot[] _spots = new Spot[3];
	private Spot _last;

	public Spot Last => _last;

	public void Record(Spot spot)
	{
		_last = spot;
		_spots[0] = spot;
	}

	public Spot At(int index) => _spots[index];

	public void Nudge(int index) => _spots[index].Move(1, 1);

	/// <summary>A readonly field's struct is moved on a copy, as C# calls a member that is not readonly on it, so it stays at zero.</summary>
	public int Start()
	{
		_start.Move(5, 5);
		return _start.Weight;
	}
}

/// <summary>Struct copies at a call: a parameter passed by value, a ref parameter, a foreach's local, a tuple local and a generic method.</summary>
internal static class Structs
{
	public static int Run<T>(T stepper, int times)
		where T : struct, IStepper
	{
		for (var i = 0; i < times; i++)
			stepper.Advance(i);
		return stepper.Total;
	}

	public static Spot Moved(Spot spot)
	{
		spot.Move(1, 2);
		return spot;
	}

	public static void Shift(ref Spot spot) => spot.Move(100, 0);

	/// <summary>A deconstruction of a tuple local and a tuple local made from another copy the struct each element holds.</summary>
	public static int Unpacked(Spot spot)
	{
		var pair = (spot, 1);
		var (taken, _) = pair;
		taken.Move(3, 0);
		var again = pair;
		again.Item1.Move(0, 4);
		return pair.Item1.Weight * 10000 + taken.Weight * 100 + again.Item1.Weight + again.Item2;
	}

	/// <summary>A list holds a copy of each struct it is given, and a call on its element changes a copy, as C# makes one.</summary>
	public static int Listed(Spot spot)
	{
		List<Spot> spots = [spot];
		spots.Add(spot);
		spot.Move(1, 1);
		spots[0].Move(5, 5);
		var taken = spots[1];
		taken.Move(2, 2);
		return spots[0].Weight * 10000 + spots[1].Weight * 100 + taken.Weight;
	}

	public static int Sum(Spot[] spots)
	{
		var sum = 0;
		foreach (var spot in spots)
			sum = sum * 7 + spot.Weight;
		return sum;
	}
}
