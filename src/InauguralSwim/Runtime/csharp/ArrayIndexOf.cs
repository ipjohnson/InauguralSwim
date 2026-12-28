namespace InauguralSwim.Features;

/// <summary>
/// <c>Array.IndexOf</c> and <c>Array.LastIndexOf</c> of an array of <c>int</c>, <c>double</c>, <c>char</c>, <c>string</c>
/// or <c>bool</c> as .NET has them: each element compared by the type's <c>Equals</c>, so NaN finds NaN and -0.0 finds
/// 0.0, and strings compare ordinally. A start or a count outside the array throws <c>ArgumentOutOfRangeException</c>.
/// <c>LastIndexOf</c> searches back from its start, and of an empty array takes the start -1 or 0 and the count 0.
/// <c>FindIndex</c> is the search of an array of objects, as <c>Array.FindIndex</c> has it, which the lowerer calls with
/// the test of each element for <c>IndexOf</c>.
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

	/// <summary>
	/// <c>MemoryExtensions.IndexOf</c> of a whole array of bytes, which is a target's own array of bytes where its profile has
	/// one, so it is named apart from the method of ints.
	/// </summary>
	public static int IndexOfByte(byte[] array, byte value)
	{
		for (var i = 0; i < array.Length; i++)
		{
			if (array[i] == value)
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

	public static int IndexOf(bool[] array, bool value) => IndexOf(array, value, 0, array.Length);

	public static int IndexOf(bool[] array, bool value, int startIndex)
	{
		if (startIndex < 0 || startIndex > array.Length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		return IndexOf(array, value, startIndex, array.Length - startIndex);
	}

	public static int IndexOf(bool[] array, bool value, int startIndex, int count)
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

	public static int LastIndexOf(int[] array, int value) => LastIndexOf(array, value, array.Length - 1, array.Length);

	public static int LastIndexOf(int[] array, int value, int startIndex) => LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);

	public static int LastIndexOf(int[] array, int value, int startIndex, int count)
	{
		if (!CheckLast(array.Length, startIndex, count))
			return -1;
		for (var i = startIndex; i > startIndex - count; i--)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(double[] array, double value) => LastIndexOf(array, value, array.Length - 1, array.Length);

	public static int LastIndexOf(double[] array, double value, int startIndex) => LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);

	public static int LastIndexOf(double[] array, double value, int startIndex, int count)
	{
		if (!CheckLast(array.Length, startIndex, count))
			return -1;
		for (var i = startIndex; i > startIndex - count; i--)
		{
			var a = array[i];
			if (a == value || (double.IsNaN(a) && double.IsNaN(value)))
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(char[] array, char value) => LastIndexOf(array, value, array.Length - 1, array.Length);

	public static int LastIndexOf(char[] array, char value, int startIndex) => LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);

	public static int LastIndexOf(char[] array, char value, int startIndex, int count)
	{
		if (!CheckLast(array.Length, startIndex, count))
			return -1;
		for (var i = startIndex; i > startIndex - count; i--)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(string?[] array, string? value) => LastIndexOf(array, value, array.Length - 1, array.Length);

	public static int LastIndexOf(string?[] array, string? value, int startIndex) => LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);

	public static int LastIndexOf(string?[] array, string? value, int startIndex, int count)
	{
		if (!CheckLast(array.Length, startIndex, count))
			return -1;
		for (var i = startIndex; i > startIndex - count; i--)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	public static int LastIndexOf(bool[] array, bool value) => LastIndexOf(array, value, array.Length - 1, array.Length);

	public static int LastIndexOf(bool[] array, bool value, int startIndex) => LastIndexOf(array, value, startIndex, array.Length == 0 ? 0 : startIndex + 1);

	public static int LastIndexOf(bool[] array, bool value, int startIndex, int count)
	{
		if (!CheckLast(array.Length, startIndex, count))
			return -1;
		for (var i = startIndex; i > startIndex - count; i--)
		{
			var a = array[i];
			if (a == value)
				return i;
		}

		return -1;
	}

	/// <summary>
	/// Throws where .NET's <c>LastIndexOf</c> throws for a start and a count, and gives whether there is a run to search:
	/// an empty array has none, and takes the start -1 or 0 and the count 0.
	/// </summary>
	private static bool CheckLast(int length, int startIndex, int count)
	{
		if (length == 0)
		{
			if (startIndex != -1 && startIndex != 0)
				throw new ArgumentOutOfRangeException(nameof(startIndex));
			if (count != 0)
				throw new ArgumentOutOfRangeException(nameof(count));
			return false;
		}

		if (startIndex < 0 || startIndex >= length)
			throw new ArgumentOutOfRangeException(nameof(startIndex));
		if (count < 0 || startIndex - count + 1 < 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		return true;
	}
}
