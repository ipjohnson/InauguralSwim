namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members of .NET that the built-in binding file binds or the transpiler lowers itself, each of which every target gives
/// .NET's results of: Math.Round, Truncate, ScaleB and FusedMultiplyAdd, CompareTo of int and double, the tests of a
/// double and of an ASCII char, string.CompareOrdinal, and Array's Sort, Resize, Clone, IndexOf and Empty,
/// ArgumentNullException.ThrowIfNull and object.ReferenceEquals.
/// </summary>
internal static class FrameworkCalls
{
	public static double Rounded(double value) => Math.Round(value);

	public static double Truncated(double value) => Math.Truncate(value);

	public static double Scaled(double value, int exponent) => Math.ScaleB(value, exponent);

	public static double Fused(double x, double y, double z) => Math.FusedMultiplyAdd(x, y, z);

	public static int Compared(int value, int other) => value.CompareTo(other);

	public static int Compared(double value, double other) => value.CompareTo(other);

	public static int Ordinal(string? first, string? second) => string.CompareOrdinal(first, second);

	public static int CharKinds(char c) => (char.IsAsciiDigit(c) ? 1 : 0) + (char.IsAsciiLetter(c) ? 2 : 0) + (char.IsAsciiLetterLower(c) ? 4 : 0);

	public static int DoubleKinds(double value) =>
		(double.IsFinite(value) ? 1 : 0) + (double.IsInfinity(value) ? 2 : 0) + (double.IsPositiveInfinity(value) ? 4 : 0) + (double.IsNegativeInfinity(value) ? 8 : 0);

	public static void Sort(int[] values) => Array.Sort(values);

	public static void Sort(double[] values) => Array.Sort(values);

	public static void SortRun(int[] values, int start, int count) => Array.Sort(values, start, count);

	public static void SortSpan(Span<double> values) => values.Sort();

	public static int[] Resized(int[] values, int size)
	{
		Array.Resize(ref values, size);
		return values;
	}

	public static int Grown(NameTable table, int size)
	{
		Array.Resize(ref table.Lengths, size);
		return table.Lengths.Length;
	}

	public static int[] Copy(int[] values) => (int[])values.Clone();

	public static double[] Copy(double[] values) => (double[])values.Clone();

	public static int Find(int[] values, int value) => Array.IndexOf(values, value);

	public static int Find(int[] values, int value, int start) => Array.IndexOf(values, value, start);

	public static int Find(double[] values, double value, int start, int count) => Array.IndexOf(values, value, start, count);

	public static int Find(string?[] values, string? value, int start) => Array.IndexOf(values, value, start);

	public static int[] NoInts() => Array.Empty<int>();

	public static string[] NoTexts() => Array.Empty<string>();

	public static bool Same(Point? first, Point? second) => ReferenceEquals(first, second);

	public static int Width(Point? point)
	{
		ArgumentNullException.ThrowIfNull(point);
		return point.X;
	}
}

/// <summary>A table of names that grows by Array.Resize, from no array at all.</summary>
internal sealed class NameTable
{
	public int[] Lengths = [1, 2, 3];
	private string?[]? _names;
	private int _count;

	public int Capacity => _names is null ? 0 : _names.Length;

	public void Add(string name)
	{
		if (_names is null || _count == _names.Length)
			Array.Resize(ref _names, _count < 2 ? 2 : _count * 2);
		_names[_count] = name;
		_count++;
	}

	public void Trim() => Array.Resize(ref _names, _count);

	public string? At(int index) => _names is null ? null : _names[index];
}
