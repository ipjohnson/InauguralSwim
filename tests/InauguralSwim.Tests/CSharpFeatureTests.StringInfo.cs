using System.Globalization;
using System.Text;
using FeatureStringInfo = InauguralSwim.Features.StringInfo;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features string_info and text_element_enumerator, the text elements of .NET 10's StringInfo by the table of
/// tools/GenerateGraphemeBreaks.cs, to .NET's.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// A code point of each grapheme-break property: Other, CR, LF, Control, Extend, ZWJ, Regional_Indicator, Prepend,
	/// SpacingMark, L, V, T, LV, LVT and Extended_Pictographic.
	/// </summary>
	private static readonly string[] BreakProperties =
	[
		"a", "\r", "\n", "\u0001", "́", "‍", "\U0001F1E6", "؀", "ः", "ᄀ", "ᅡ", "ᆨ", "가", "각", "\U0001F600",
	];

	/// <summary>
	/// The feature string_info breaks each code point, and each surrogate alone, as .NET's StringInfo does after and before
	/// a code point of each property, and between a pictograph and a ZWJ, where Extended_Pictographic, Extend and ZWJ
	/// differ from Other and SpacingMark. So its table gives each code point .NET's property.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringInfoBreaksEachCodePointAsDotNet()
	{
		var differ = new List<string>();
		var text = new StringBuilder();
		for (var codePoint = 0; codePoint <= 0x10FFFF && differ.Count < 20; codePoint++)
		{
			var x = codePoint is >= 0xD800 and <= 0xDFFF ? ((char)codePoint).ToString() : char.ConvertFromUtf32(codePoint);
			text.Clear();
			foreach (var other in BreakProperties)
				text.Append(other).Append(x).Append('\n').Append(x).Append(other).Append('\n');
			text.Append("\U0001F600").Append(x).Append("‍\U0001F600\n");
			text.Append("\U0001F600‍").Append(x).Append("́\n");
			text.Append("\U0001F600").Append(x).Append("\U0001F600\n");
			text.Append("\U0001F1E6").Append(x).Append("\U0001F1E6\n");
			var walked = text.ToString();
			var given = Elements(walked);
			var expected = DotNetElements(walked);
			if (given != expected)
				differ.Add($"U+{codePoint:X4} is broken {given}, and .NET breaks it {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The features string_info and text_element_enumerator give .NET's text elements, their indexes and the length of the
	/// next one from each index of random strings of combining marks, emoji, skin tones, ZWJ, variation selectors, regional
	/// indicators, Hangul jamo and syllables, Prepend, spacing marks, controls and surrogates that are not in a pair.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringInfoGivesTheTextElementsOfRandomStrings()
	{
		int[][] ranges =
		[
			[0x61, 0x7A], [0x300, 0x36F], [0x200D, 0x200D], [0xFE0F, 0xFE0F], [0x1F600, 0x1F64F], [0x1F468, 0x1F469], [0x2764, 0x2764],
			[0x1F3FB, 0x1F3FF], [0x1F1E6, 0x1F1FF], [0x1100, 0x1112], [0x1161, 0x1175], [0x11A8, 0x11C2], [0xAC00, 0xD7A3],
			[0x600, 0x605], [0x110BD, 0x110BD], [0x903, 0x903], [0x915, 0x94D], [0x0D, 0x0D], [0x0A, 0x0A], [0x00, 0x1F],
			[0xD800, 0xDFFF], [0x20E3, 0x20E3], [0x0E01, 0x0E33],
		];
		var differ = new List<string>();
		var random = new Random(29);
		var text = new StringBuilder();
		for (var round = 0; round < 50_000 && differ.Count < 20; round++)
		{
			text.Clear();
			var count = random.Next(1, 13);
			for (var i = 0; i < count; i++)
			{
				var range = ranges[random.Next(ranges.Length)];
				var codePoint = random.Next(range[0], range[1] + 1);
				text.Append(codePoint is >= 0xD800 and <= 0xDFFF ? ((char)codePoint).ToString() : char.ConvertFromUtf32(codePoint));
			}

			var walked = text.ToString();
			var given = Elements(walked);
			var expected = DotNetElements(walked);
			if (given != expected)
				differ.Add($"{Show(walked)} is broken {given}, and .NET breaks it {expected}.");
			for (var i = 0; i <= walked.Length; i++)
			{
				if (FeatureStringInfo.GetNextTextElementLength(walked[i..]) != StringInfo.GetNextTextElementLength(walked[i..]))
					differ.Add($"GetNextTextElementLength of {Show(walked[i..])} is {FeatureStringInfo.GetNextTextElementLength(walked[i..])}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The feature text_element_enumerator throws .NET's InvalidOperationException from ElementIndex and GetTextElement
	/// before the first MoveNext and after the last, and its MoveNext stays false after the end, as .NET's does.
	/// </summary>
	[VerifyTest]
	[Row("")]
	[Row("a")]
	[Row("é\U0001F1EF\U0001F1F5")]
	public void TheFeatureTextElementEnumeratorThrowsOutsideItsElementsAsDotNet(string text)
	{
		var given = FeatureStringInfo.GetTextElementEnumerator(text);
		var expected = StringInfo.GetTextElementEnumerator(text);
		var steps = new List<string>();
		var dotNet = new List<string>();
		for (var step = 0; step < 6; step++)
		{
			steps.Add($"{MessageOf(() => given.ElementIndex.ToString(CultureInfo.InvariantCulture))} {MessageOf(given.GetTextElement)}");
			dotNet.Add($"{MessageOf(() => expected.ElementIndex.ToString(CultureInfo.InvariantCulture))} {MessageOf(expected.GetTextElement)}");
			steps.Add(given.MoveNext().ToString());
			dotNet.Add(expected.MoveNext().ToString());
		}

		steps.Should().Equal(dotNet);
	}

	/// <summary>Each text element of a text, as the feature's enumerator gives its index and its text.</summary>
	private static string Elements(string text)
	{
		var walked = new StringBuilder();
		var enumerator = FeatureStringInfo.GetTextElementEnumerator(text);
		while (enumerator.MoveNext())
			walked.Append(enumerator.ElementIndex).Append(':').Append(enumerator.GetTextElement().Length).Append(' ');
		return walked.ToString();
	}

	/// <summary>Each text element of a text, as .NET's enumerator gives its index and its text.</summary>
	private static string DotNetElements(string text)
	{
		var walked = new StringBuilder();
		var enumerator = StringInfo.GetTextElementEnumerator(text);
		while (enumerator.MoveNext())
			walked.Append(enumerator.ElementIndex).Append(':').Append(enumerator.GetTextElement().Length).Append(' ');
		return walked.ToString();
	}

	/// <summary>The result of a call, or the name and the message of its InvalidOperationException.</summary>
	private static string MessageOf(Func<string> call)
	{
		try
		{
			return call();
		}
		catch (InvalidOperationException exception)
		{
			return $"{exception.GetType().Name}: {exception.Message}";
		}
	}
}
