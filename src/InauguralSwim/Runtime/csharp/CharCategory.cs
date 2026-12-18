using System.Globalization;

namespace InauguralSwim.Features;

/// <summary>
/// <c>char.IsLetter</c>, <c>IsLetterOrDigit</c>, <c>IsLower</c>, <c>IsControl</c>, <c>IsPunctuation</c>, <c>IsSymbol</c>
/// and <c>GetUnicodeCategory</c>, and <c>CharUnicodeInfo.GetUnicodeCategory</c> of a char and of a code point, as .NET
/// gives them: by the category of the code point in the table of CharCategory.Table.cs, which
/// tools/GenerateCharCategories.cs writes from .NET's <c>CharUnicodeInfo</c>. No target's own tests follow .NET's
/// version of Unicode.
/// </summary>
internal static partial class CharCategory
{
	/// <summary>The runs of the table, each its first code point shifted left by 5 and its category in the low 5 bits, in order.</summary>
	private static readonly int[] Runs = Decode();

	/// <summary>The category of each code point of Latin-1.</summary>
	private static readonly int[] Latin1 = Latin1Categories();

	public static bool IsLetter(char c) => Find(c) <= (int)UnicodeCategory.OtherLetter;

	public static bool IsLetterOrDigit(char c)
	{
		var category = Find(c);
		return category <= (int)UnicodeCategory.OtherLetter || category == (int)UnicodeCategory.DecimalDigitNumber;
	}

	public static bool IsLower(char c) => Find(c) == (int)UnicodeCategory.LowercaseLetter;

	public static bool IsControl(char c) => Find(c) == (int)UnicodeCategory.Control;

	public static bool IsPunctuation(char c)
	{
		var category = Find(c);
		return category >= (int)UnicodeCategory.ConnectorPunctuation && category <= (int)UnicodeCategory.OtherPunctuation;
	}

	public static bool IsSymbol(char c)
	{
		var category = Find(c);
		return category >= (int)UnicodeCategory.MathSymbol && category <= (int)UnicodeCategory.OtherSymbol;
	}

	public static UnicodeCategory GetUnicodeCategory(char c) => (UnicodeCategory)Find(c);

	public static UnicodeCategory GetUnicodeCategory(int codePoint)
	{
		if (codePoint < 0 || codePoint > 0x10FFFF)
			throw new ArgumentOutOfRangeException(nameof(codePoint));
		return (UnicodeCategory)Find(codePoint);
	}

	/// <summary>The category of a code point: a read of Latin-1's, or a binary search of the runs.</summary>
	private static int Find(int codePoint)
	{
		if (codePoint < 0x100)
			return Latin1[codePoint];
		return Search(codePoint);
	}

	private static int Search(int codePoint)
	{
		var low = 0;
		var high = Runs.Length - 1;
		while (low < high)
		{
			var middle = (low + high + 1) / 2;
			if (Runs[middle] >> 5 <= codePoint)
				low = middle;
			else
				high = middle - 1;
		}

		return Runs[low] & 31;
	}

	private static int[] Decode()
	{
		var table = Table;
		var runs = new int[table.Length];
		var start = 0;
		for (var i = 0; i < table.Length; i++)
		{
			int unit = table[i];
			runs[i] = (start << 5) | (unit & 31);
			start += (unit >> 5) + 1;
		}

		return runs;
	}

	private static int[] Latin1Categories()
	{
		var categories = new int[0x100];
		for (var i = 0; i < categories.Length; i++)
			categories[i] = Search(i);
		return categories;
	}
}
