namespace InauguralSwim.Features;

/// <summary>
/// <c>Array.IndexOf</c> of an array of <c>int</c>, <c>double</c>, <c>char</c> or <c>string</c> as .NET has it: each element
/// compared by the type's <c>Equals</c>, so NaN finds NaN and -0.0 finds 0.0, and strings compare ordinally. A start or
/// a count outside the array throws <c>ArgumentOutOfRangeException</c>. <c>FindIndex</c> is the search of an array of
/// objects, as <c>Array.FindIndex</c> has it, which the lowerer calls with the test of each element for <c>IndexOf</c>.
/// </summary>
internal static class ArrayIndexOf
{
	public static int IndexOf(int[] array, int value) => IndexOf(array, value, 0, array.Length);

	public static int IndexOf(int[] array, int value, int startIndex)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return IndexOf(array, value, startIndex, array.Length - startIndex);
	}

	public static int IndexOf(int[] array, int value, int startIndex, int count)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || count > array.Length - startIndex)
			throw new ArgumentOutOfRangeException(nameof(count));
		for (var i = startIndex; i < startIndex + count; i++)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int IndexOf(double[] array, double value) => IndexOf(array, value, 0, array.Length);

	public static int IndexOf(double[] array, double value, int startIndex)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return IndexOf(array, value, startIndex, array.Length - startIndex);
	}

	public static int IndexOf(double[] array, double value, int startIndex, int count)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || count > array.Length - startIndex)
			throw new ArgumentOutOfRangeException(nameof(count));
		for (var i = startIndex; i < startIndex + count; i++)
		{
			var a = array[i];
			if (a == value || (double.IsNaN(a) && double.IsNaN(value)))
				return i;
		}

		return -1;
	}

	public static int IndexOf(char[] array, char value) => IndexOf(array, value, 0, array.Length);

	public static int IndexOf(char[] array, char value, int startIndex)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return IndexOf(array, value, startIndex, array.Length - startIndex);
	}

	public static int IndexOf(char[] array, char value, int startIndex, int count)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || count > array.Length - startIndex)
			throw new ArgumentOutOfRangeException(nameof(count));
		for (var i = startIndex; i < startIndex + count; i++)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int IndexOf(string?[] array, string? value) => IndexOf(array, value, 0, array.Length);

	public static int IndexOf(string?[] array, string? value, int startIndex)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return IndexOf(array, value, startIndex, array.Length - startIndex);
	}

	public static int IndexOf(string?[] array, string? value, int startIndex, int count)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || count > array.Length - startIndex)
			throw new ArgumentOutOfRangeException(nameof(count));
		for (var i = startIndex; i < startIndex + count; i++)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int FindIndex<T>(T?[] array, Predicate<T?> match)
		where T : class => FindIndex(array, 0, array.Length, match);

	public static int FindIndex<T>(T?[] array, int startIndex, Predicate<T?> match)
		where T : class
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return FindIndex(array, startIndex, array.Length - startIndex, match);
	}

	public static int FindIndex<T>(T?[] array, int startIndex, int count, Predicate<T?> match)
		where T : class
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || count > array.Length - startIndex)
			throw new ArgumentOutOfRangeException(nameof(count));
		for (var i = startIndex; i < startIndex + count; i++)
		{
			if (match(array[i]))
				return i;
		}

		return -1;
	}
}
