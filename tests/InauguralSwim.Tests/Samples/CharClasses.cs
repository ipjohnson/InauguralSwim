using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Chars classified and code points converted as STM's mockup type does, the features char_category, char_surrogate and
/// char_is_ascii in every target: letters, digits, marks, controls, punctuation, symbols and surrogates of several
/// scripts, their Unicode categories by char and by code point, and code points read from surrogate pairs and written
/// back as strings.
/// </summary>
internal static class CharClasses
{
	private static string[] Texts() =>
	[
		"Ab9_ z~", "Σίσυφος ǅ", "Ёлка№", "٣ عربى ۴", "देवनागरी ०९", "漢字かなカナ한글", "ภาษาไทย๓",
		"\0\u001F\u007F\u0085\u009F ", "é⃝‍﻿­", "¡¿«»©±€¦$+<^`|", "\U0001F600\U00010400x\U0001D7D8",
		"a\uD800b\uDC00\uDBFF", "ªº²¼Ⅻ", "￿͸",
	];

	public static int ProbeCharTests()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			foreach (var c in text)
			{
				sum = Mix(sum, Bits(char.IsLetter(c), char.IsLetterOrDigit(c), char.IsLower(c), char.IsControl(c)));
				sum = Mix(sum, Bits(char.IsPunctuation(c), char.IsSymbol(c), char.IsSurrogate(c), char.IsHighSurrogate(c)));
				sum = Mix(sum, Bits(char.IsLowSurrogate(c), char.IsAscii(c), char.IsAsciiLetterOrDigit(c), char.IsAsciiLetterUpper(c)));
				sum = Mix(sum, Bits(char.IsAsciiHexDigit(c), IsNameStart(c), IsNamePart(c), false));
				sum = Mix(sum, (int)char.GetUnicodeCategory(c));
				sum = Mix(sum, (int)CharUnicodeInfo.GetUnicodeCategory(c));
			}
		}

		return sum;
	}

	public static int ProbeCodePoints()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			for (var i = 0; i < text.Length; i++)
			{
				var c = text[i];
				int codePoint = c;
				if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
				{
					codePoint = char.ConvertToUtf32(c, text[i + 1]);
					i++;
				}

				sum = Mix(sum, codePoint);
				sum = Mix(sum, (int)CharUnicodeInfo.GetUnicodeCategory(codePoint));
				sum = Mix(sum, ZeroWidth(codePoint) ? 1 : 2);
				if (!char.IsSurrogate(c))
					sum = Mix(sum, Text(char.ConvertFromUtf32(codePoint)));
			}
		}

		int[] codePoints = [0, 0x41, 0xD7FF, 0xD800, 0xDFFF, 0xE000, 0xFFFF, 0x10000, 0x10FFFF, 0x110000, -1];
		foreach (var codePoint in codePoints)
		{
			sum = Mix(sum, FromUtf32(codePoint));
			sum = Mix(sum, Category(codePoint));
		}

		char[] units = ['a', '\uD800', '\uDBFF', '\uDC00', '\uDFFF'];
		foreach (var high in units)
		{
			foreach (var low in units)
				sum = Mix(sum, ToUtf32(high, low));
		}

		return sum;
	}

	/// <summary>Whether a code point takes no width, as a font's measure of text skips a mark, a format char or a control.</summary>
	private static bool ZeroWidth(int codePoint)
	{
		switch (CharUnicodeInfo.GetUnicodeCategory(codePoint))
		{
			case UnicodeCategory.NonSpacingMark:
			case UnicodeCategory.EnclosingMark:
			case UnicodeCategory.Format:
			case UnicodeCategory.Control:
				return true;
			default:
				return false;
		}
	}

	private static bool IsNameStart(char c) => char.GetUnicodeCategory(c) is UnicodeCategory.UppercaseLetter
		or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
		or UnicodeCategory.OtherLetter;

	private static bool IsNamePart(char c) => IsNameStart(c) || char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber;

	private static int FromUtf32(int codePoint)
	{
		try
		{
			return Text(char.ConvertFromUtf32(codePoint));
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static int Category(int codePoint)
	{
		try
		{
			return (int)CharUnicodeInfo.GetUnicodeCategory(codePoint);
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static int ToUtf32(char high, char low)
	{
		try
		{
			return char.ConvertToUtf32(high, low);
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static int Bits(bool a, bool b, bool c, bool d) => (a ? 1 : 0) | (b ? 2 : 0) | (c ? 4 : 0) | (d ? 8 : 0);

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);
}
