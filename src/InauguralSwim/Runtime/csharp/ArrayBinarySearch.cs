namespace InauguralSwim.Features;

/// <summary>
/// <c>Array.BinarySearch</c> of a sorted array of <c>int</c>, <c>uint</c> or <c>char</c> by their order, and so of <c>short</c> and
/// <c>ushort</c>, whose arrays are of <c>int</c> in the output, or of strings by <c>StringComparer.Ordinal</c>, as .NET
/// has it: the index of an element equal to the value, or the bitwise complement of the index of the first element
/// greater than it. It halves the range in .NET's steps, so of equal elements it finds the one .NET finds. A start or a
/// length below 0 throws <c>ArgumentOutOfRangeException</c>, and a range past the end <c>ArgumentException</c>. A span of
/// <c>int</c> or <c>char</c> is searched as <c>MemoryExtensions.BinarySearch</c> searches it, in the same steps.
/// </summary>
internal static class ArrayBinarySearch
{
	public static int BinarySearch(int[] array, int value) => BinarySearch(array, 0, array.Length, value);

	public static int BinarySearch(int[] array, int index, int length, int value)
	{
		CheckRange(array.Length, index, length);
		var low = index;
		var high = index + length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = array[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	public static int BinarySearchUInt(uint[] array, uint value) => BinarySearchUInt(array, 0, array.Length, value);

	public static int BinarySearchUInt(uint[] array, int index, int length, uint value)
	{
		CheckRange(array.Length, index, length);
		var low = index;
		var high = index + length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = array[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	public static int BinarySearch(char[] array, char value) => BinarySearch(array, 0, array.Length, value);

	public static int BinarySearch(char[] array, int index, int length, char value)
	{
		CheckRange(array.Length, index, length);
		var low = index;
		var high = index + length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = array[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	/// <summary><c>MemoryExtensions.BinarySearch</c> of a span, whose index is in the span.</summary>
	public static int SearchSpan(ReadOnlySpan<int> span, int value)
	{
		var low = 0;
		var high = span.Length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = span[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	/// <summary>
	/// <c>MemoryExtensions.BinarySearch</c> of a span of bytes, which is a target's own array of bytes where its profile has
	/// one, so it is named apart from the method of ints.
	/// </summary>
	public static int SearchByteSpan(ReadOnlySpan<byte> span, byte value)
	{
		var low = 0;
		var high = span.Length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = span[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	public static int SearchSpan(ReadOnlySpan<char> span, char value)
	{
		var low = 0;
		var high = span.Length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var element = span[middle];
			if (element == value)
				return middle;
			if (element < value)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	/// <summary>Of strings compared by <c>StringComparer.Ordinal</c>, which orders null before every string.</summary>
	public static int BinarySearch(string?[] array, string? value) => BinarySearch(array, 0, array.Length, value);

	public static int BinarySearch(string?[] array, int index, int length, string? value)
	{
		CheckRange(array.Length, index, length);
		var low = index;
		var high = index + length - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var order = string.CompareOrdinal(array[middle], value);
			if (order == 0)
				return middle;
			if (order < 0)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}

	private static void CheckRange(int count, int index, int length)
	{
		if (index < 0)
			throw new ArgumentOutOfRangeException(nameof(index));
		if (length < 0)
			throw new ArgumentOutOfRangeException(nameof(length));
		if (count - index < length)
			throw new ArgumentException("The index and the length give no range of the array.");
	}
}
