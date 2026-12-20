namespace InauguralSwim.Features;

/// <summary>
/// <c>string.CompareOrdinal</c> of two strings, and of a run of each, as .NET has it. Two strings give more than a sign:
/// null is less than every string, and otherwise the difference of the first UTF-16 units that differ, or of the lengths.
/// .NET reads the units in pairs, so it reads the unit after the shorter string's end as 0 when that string's length is
/// odd or under 2, and two strings that differ only in length can give the difference of a unit: "" against "\0a" gives
/// -97.
/// </summary>
internal static class StringCompareOrdinal
{
	public static int CompareOrdinal(string? strA, string? strB)
	{
		if (strA is null)
			return strB is null ? 0 : -1;
		if (strB is null)
			return 1;
		var first = At(strA, 0) - At(strB, 0);
		if (first != 0)
			return first;
		var second = At(strA, 1) - At(strB, 1);
		if (second != 0)
			return second;
		var length = Math.Min(strA.Length, strB.Length);
		for (var i = 2; i < length; i += 2)
		{
			var a = At(strA, i) - At(strB, i);
			if (a != 0)
				return a;
			var b = At(strA, i + 1) - At(strB, i + 1);
			if (b != 0)
				return b;
		}

		return strA.Length - strB.Length;
	}

	/// <summary>
	/// <c>string.CompareOrdinal</c> of a run of each string, of at most <paramref name="length"/> units from each index:
	/// null is less than every string, and otherwise the difference of the first units that differ, or of the runs'
	/// lengths. A negative length or index, or an index past the end of its string, throws, as .NET does.
	/// </summary>
	public static int CompareOrdinal(string? strA, int indexA, string? strB, int indexB, int length)
	{
		if (strA is null || strB is null)
			return strA is null ? (strB is null ? 0 : -1) : 1;
		if (length < 0)
			throw new ArgumentOutOfRangeException(nameof(length));
		if (indexA < 0 || indexB < 0)
			throw new ArgumentOutOfRangeException(indexA < 0 ? nameof(indexA) : nameof(indexB));
		var lengthA = Math.Min(length, strA.Length - indexA);
		var lengthB = Math.Min(length, strB.Length - indexB);
		if (lengthA < 0 || lengthB < 0)
			throw new ArgumentOutOfRangeException(lengthA < 0 ? nameof(indexA) : nameof(indexB));
		var shorter = Math.Min(lengthA, lengthB);
		for (var i = 0; i < shorter; i++)
		{
			var difference = strA[indexA + i] - strB[indexB + i];
			if (difference != 0)
				return difference;
		}

		return lengthA - lengthB;
	}

	/// <summary>The unit at an index, which is 0 past the end, as .NET reads its terminator and the padding after it.</summary>
	private static int At(string text, int index) => index < text.Length ? text[index] : 0;
}
