using System.Globalization;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the feature char_category, the table of .NET's Unicode categories that replaces char's tests of a category and
/// GetUnicodeCategory, and the feature char_surrogate, which replaces char's tests of a surrogate, ConvertToUtf32 and
/// ConvertFromUtf32, to .NET's.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature char_category gives IsLetter, IsLetterOrDigit, IsLower, IsControl, IsPunctuation, IsSymbol and the
	/// category of char and of CharUnicodeInfo for each UTF-16 unit.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharCategoryGivesTheTestsOfEachChar()
	{
		var differ = new List<string>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			var c = (char)unit;
			if (CharCategory.IsLetter(c) != char.IsLetter(c))
				differ.Add($"IsLetter of U+{unit:X4} is {CharCategory.IsLetter(c)}.");
			if (CharCategory.IsLetterOrDigit(c) != char.IsLetterOrDigit(c))
				differ.Add($"IsLetterOrDigit of U+{unit:X4} is {CharCategory.IsLetterOrDigit(c)}.");
			if (CharCategory.IsLower(c) != char.IsLower(c))
				differ.Add($"IsLower of U+{unit:X4} is {CharCategory.IsLower(c)}.");
			if (CharCategory.IsControl(c) != char.IsControl(c))
				differ.Add($"IsControl of U+{unit:X4} is {CharCategory.IsControl(c)}.");
			if (CharCategory.IsPunctuation(c) != char.IsPunctuation(c))
				differ.Add($"IsPunctuation of U+{unit:X4} is {CharCategory.IsPunctuation(c)}.");
			if (CharCategory.IsSymbol(c) != char.IsSymbol(c))
				differ.Add($"IsSymbol of U+{unit:X4} is {CharCategory.IsSymbol(c)}.");
			if (CharCategory.GetUnicodeCategory(c) != char.GetUnicodeCategory(c) || CharCategory.GetUnicodeCategory(c) != CharUnicodeInfo.GetUnicodeCategory(c))
				differ.Add($"GetUnicodeCategory of U+{unit:X4} is {CharCategory.GetUnicodeCategory(c)}, and .NET gives {char.GetUnicodeCategory(c)}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature char_category gives CharUnicodeInfo.GetUnicodeCategory of each code point, and its exception and the name
	/// of its parameter for an int that is not one.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharCategoryGivesTheCategoryOfEachCodePoint()
	{
		var differ = new List<string>();
		for (var codePoint = 0; codePoint <= 0x10FFFF; codePoint++)
		{
			if (CharCategory.GetUnicodeCategory(codePoint) != CharUnicodeInfo.GetUnicodeCategory(codePoint))
				differ.Add($"GetUnicodeCategory of U+{codePoint:X4} is {CharCategory.GetUnicodeCategory(codePoint)}, and .NET gives {CharUnicodeInfo.GetUnicodeCategory(codePoint)}.");
		}

		foreach (var value in new[] { int.MinValue, -1, 0x110000, int.MaxValue })
		{
			var given = Raised(() => CharCategory.GetUnicodeCategory(value));
			var expected = Raised(() => CharUnicodeInfo.GetUnicodeCategory(value));
			if (given != expected)
				differ.Add($"GetUnicodeCategory({value}) is {given}, and .NET gives {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature char_surrogate gives IsSurrogate, IsHighSurrogate and IsLowSurrogate for each UTF-16 unit.</summary>
	[VerifyTest]
	public void TheFeatureCharSurrogateGivesTheTestsOfEachChar()
	{
		var differ = new List<string>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			var c = (char)unit;
			if (CharSurrogate.IsSurrogate(c) != char.IsSurrogate(c) || CharSurrogate.IsHighSurrogate(c) != char.IsHighSurrogate(c) || CharSurrogate.IsLowSurrogate(c) != char.IsLowSurrogate(c))
				differ.Add($"U+{unit:X4} differs from char's tests of a surrogate.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature char_surrogate gives ConvertToUtf32 of each pair of a high and a low surrogate, and .NET's exception and
	/// the name of its parameter for each pair of a unit that is not a high surrogate or not a low one.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSurrogateConvertsEachPairAsDotNet()
	{
		var differ = new List<string>();
		for (var high = 0xD800; high <= 0xDBFF; high++)
		{
			for (var low = 0xDC00; low <= 0xDFFF; low++)
			{
				if (CharSurrogate.ConvertToUtf32((char)high, (char)low) != char.ConvertToUtf32((char)high, (char)low))
					differ.Add($"ConvertToUtf32(U+{high:X4}, U+{low:X4}) is {CharSurrogate.ConvertToUtf32((char)high, (char)low):X}.");
			}
		}

		char[] units = ['\0', 'a', '퟿', '\uD800', '\uDBFF', '\uDC00', '\uDFFF', '', '￿'];
		foreach (var high in units)
		{
			foreach (var low in units)
			{
				var given = Raised(() => CharSurrogate.ConvertToUtf32(high, low));
				var expected = Raised(() => char.ConvertToUtf32(high, low));
				if (given != expected)
					differ.Add($"ConvertToUtf32(U+{(int)high:X4}, U+{(int)low:X4}) is {given}, and .NET gives {expected}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature char_surrogate gives ConvertFromUtf32 of each code point, and .NET's exception and the name of its
	/// parameter for a surrogate and an int that is not a code point.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSurrogateConvertsEachCodePointAsDotNet()
	{
		var differ = new List<string>();
		int[] outside = [int.MinValue, -1, 0x110000, int.MaxValue];
		foreach (var value in Enumerable.Range(0, 0x110000).Concat(outside))
		{
			var given = Raised(() => Units(CharSurrogate.ConvertFromUtf32(value)));
			var expected = Raised(() => Units(char.ConvertFromUtf32(value)));
			if (given != expected)
				differ.Add($"ConvertFromUtf32({value:X}) is {given}, and .NET gives {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The result of a call, or the name of its exception and of the parameter it names.</summary>
	private static string Raised<T>(Func<T> call)
	{
		try
		{
			return System.Convert.ToString(call(), CultureInfo.InvariantCulture)!;
		}
		catch (ArgumentException exception)
		{
			return $"{exception.GetType().Name} of {exception.ParamName}";
		}
	}
}
