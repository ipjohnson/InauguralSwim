namespace InauguralSwim.Tests.Helpers;

/// <summary>A sum of the values it is given. The unit samples declares a type of its name, which extends this one.</summary>
public class Accrual
{
	public int Total { get; private set; }

	public virtual void Add(int value) => Total += value;
}

/// <summary>The weight of a value. The unit samples declares an internal type of its name too.</summary>
internal static class Weights
{
	public static int Of(int value) => value * 3;
}
