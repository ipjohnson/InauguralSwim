using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Text broken at its text elements as STM's flowchart labels break a word, the features string_info and
/// text_element_enumerator in every target: combining marks, emoji ZWJ sequences and skin tones, flags of regional
/// indicators, Hangul syllables and jamo, CR LF, Prepend, Indic conjuncts, keycaps and surrogates that are not in a pair.
/// </summary>
internal static class TextElements
{
	private static string[] Texts() =>
	[
		"", "abc", "é̂x", "ä̲b̀", "\U0001F468‍\U0001F469‍\U0001F467‍\U0001F466!",
		"\U0001F44D\U0001F3FD\U0001F44B", "\U0001F1EF\U0001F1F5\U0001F1FA\U0001F1F8\U0001F1EB", "한국어 각ᄀ기",
		"a\r\nb\n\ŕ", "؀١؀\r", "क्षि नमस्ते", "a\uD800́b\uDC00\uDBFF", "กำเ",
		"1️⃣#", "a‍\U0001F600❤️‍\U0001F525", "́‍", "ᅠᆨ각각ᅡ",
	];

	public static int ProbeTextElements()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			var enumerator = StringInfo.GetTextElementEnumerator(text);
			while (enumerator.MoveNext())
			{
				var element = enumerator.GetTextElement();
				sum = Mix(sum, enumerator.ElementIndex);
				sum = Mix(sum, Text(element));
				sum = Mix(sum, Text(text[..(enumerator.ElementIndex + element.Length)]));
			}

			sum = Mix(sum, enumerator.MoveNext() ? 1 : 2);
		}

		return sum;
	}

	public static int ProbeNextTextElementLength()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			for (var i = 0; i <= text.Length; i++)
				sum = Mix(sum, StringInfo.GetNextTextElementLength(text[i..]));
		}

		return sum;
	}

	/// <summary>A label's word cut after the text elements that fit in a count of chars, and at least its first, as STM cuts it.</summary>
	public static int ProbeCutWords()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			for (var width = 0; width < 6; width++)
			{
				var used = 0;
				var enumerator = StringInfo.GetTextElementEnumerator(text);
				while (enumerator.MoveNext())
				{
					var end = enumerator.ElementIndex + enumerator.GetTextElement().Length;
					if (end > width)
						break;
					used = end;
				}

				if (used == 0)
					used = StringInfo.GetNextTextElementLength(text);
				sum = Mix(sum, Text(text[..used]));
				sum = Mix(sum, Text(text[used..]));
			}
		}

		return sum;
	}

	/// <summary>ElementIndex and GetTextElement before the first MoveNext and after the last throw, and MoveNext stays false.</summary>
	public static int ProbeEnumeratorBounds()
	{
		var sum = 0;
		foreach (var text in Texts())
		{
			var enumerator = StringInfo.GetTextElementEnumerator(text);
			sum = Mix(sum, Index(enumerator));
			sum = Mix(sum, Element(enumerator));
			while (enumerator.MoveNext())
				sum = Mix(sum, Index(enumerator));
			sum = Mix(sum, Index(enumerator));
			sum = Mix(sum, Element(enumerator));
			sum = Mix(sum, enumerator.MoveNext() ? 1 : 2);
		}

		return sum;
	}

	private static int Index(TextElementEnumerator enumerator)
	{
		try
		{
			return enumerator.ElementIndex;
		}
		catch (InvalidOperationException)
		{
			return -1;
		}
	}

	private static int Element(TextElementEnumerator enumerator)
	{
		try
		{
			return Text(enumerator.GetTextElement());
		}
		catch (InvalidOperationException)
		{
			return -1;
		}
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);
}
