namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Static methods and getters that only the sources call, which TypeScript writes as functions beside their class: called
/// from their own class and from another one, by recursion, with a type parameter, as delegates, and reading private
/// fields of their class and of its objects.
/// </summary>
internal static class StaticCalls
{
	private static readonly int[] Weights = [3, 1, 4];

	private static int Heaviest => Math.Max(Weights[0], Weights[2]);

	private static int Weigh(int at) => at < 0 ? 0 : Weights[at] + Weigh(at - 1);

	private static int Weigh(string text) => Weigh(text.Length - 1);

	private static T Pick<T>(bool first, T one, T other) => first ? one : other;

	private static int Twice(int value) => value * 2;

	private static int Applied(Func<int, int> step, int value) => step(value) + step(1);

	public static int Probe()
	{
		var sum = Heaviest;
		sum = sum * 10 + Weigh(2);
		sum = sum * 10 + Weigh("ab");
		sum = sum * 10 + Pick(false, 1, 5) + Pick(true, "abc", "d").Length;
		sum = sum * 10 + Applied(Twice, 2);
		sum = sum * 10 + Applied(StaticStep.Next, 2);
		sum += StaticPair.Sum(new StaticPair(2, 9));
		return sum + StaticStep.Total(StaticStep.Default, new StaticStep(7)) + StaticTable.At(3) + StaticTable.Cubes;
	}
}

/// <summary>A class whose static method reads the private fields of an object of it.</summary>
internal sealed class StaticPair(int one, int other)
{
	private readonly int _one = one;
	private readonly int _other = other;

	internal static int Sum(StaticPair pair) => pair._one + pair._other;
}

/// <summary>A class whose static field makes an object of it, whose constructor calls a static method of it.</summary>
internal sealed class StaticStep
{
	public static readonly StaticStep Default = new(20);

	private readonly int _size;

	public StaticStep(int size) => _size = Even(size);

	public static int Next(int value) => value + 1;

	public static int Total(StaticStep one, StaticStep other) => Size(one) + Size(other);

	private static int Size(StaticStep step) => step._size;

	private static int Even(int size) => size - size % Divisor;

	private static int Divisor => 2;
}

/// <summary>A class whose static fields' values call static methods of it, one of which reads another static field of it.</summary>
internal static class StaticTable
{
	private static readonly int[] Steps = [1, 2];

	private static readonly int[] Squares = MakeSquares(4);

	public static readonly int Cubes = Cube(Steps[1]);

	public static int At(int index) => Squares[index];

	private static int[] MakeSquares(int count)
	{
		var squares = new int[count];
		for (var i = 0; i < count; i++)
			squares[i] = Product(i, i) + Steps[0];
		return squares;
	}

	private static int Cube(int value) => Product(Product(value, value), value);

	private static int Product(int one, int other) => one * other;
}
