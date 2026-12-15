using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature invariant_case, the table of Unicode 17.0.0 that replaces ToUpperInvariant and ToLowerInvariant, to .NET's.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The code points of the case pairs that Unicode 16.0 and 17.0 added, which Unicode 14.0 to 15.1 do not map. Unicode
	/// 16.0 added U+019B, U+0264, U+1C89, U+1C8A, U+A7CB to U+A7CD, U+A7DA to U+A7DC and Garay's letters. Unicode 17.0 added
	/// U+A7CE to U+A7D5 and Beria Erfe's letters.
	/// </summary>
	private static readonly (int First, int Last)[] AddedSinceUnicode15 =
	[
		(0x019B, 0x019B), (0x0264, 0x0264), (0x1C89, 0x1C8A), (0xA7CB, 0xA7CF), (0xA7D2, 0xA7D5), (0xA7DA, 0xA7DC),
		(0x10D50, 0x10D65), (0x10D70, 0x10D85), (0x16EA0, 0x16EB8), (0x16EBB, 0x16ED3),
	];

	/// <summary>
	/// The feature invariant_case gives .NET's ToUpperInvariant and ToLowerInvariant of each UTF-16 unit, as a char and as a
	/// string of one, and of each supplementary code point as a string. .NET takes its mappings from the machine's ICU and
	/// the feature from Unicode 17.0.0. Where that ICU follows Unicode 14.0 to 16.0, as ICU 74 of Ubuntu 24.04 follows 15.1,
	/// .NET leaves unchanged the letters of the case pairs that Unicode 16.0 and 17.0 added, and the test takes that for
	/// those letters only. The ICU of macOS 27 follows Unicode 17.0, and .NET there gives the table's mapping of every code
	/// point.
	/// </summary>
	[VerifyTest]
	public void TheFeatureInvariantCaseGivesTheInvariantCaseOfEachCodePoint()
	{
		var differ = new List<string>();
		for (var codePoint = 0; codePoint <= 0x10FFFF; codePoint++)
		{
			var text = codePoint <= 0xFFFF ? ((char)codePoint).ToString() : char.ConvertFromUtf32(codePoint);
			Compare(differ, codePoint, "ToUpperInvariant", text, InvariantCase.ToUpperInvariant(text), text.ToUpperInvariant());
			Compare(differ, codePoint, "ToLowerInvariant", text, InvariantCase.ToLowerInvariant(text), text.ToLowerInvariant());
			if (codePoint > 0xFFFF)
				continue;
			var unit = (char)codePoint;
			Compare(differ, codePoint, "char.ToUpperInvariant", text, InvariantCase.ToUpperInvariant(unit).ToString(), char.ToUpperInvariant(unit).ToString());
			Compare(differ, codePoint, "char.ToLowerInvariant", text, InvariantCase.ToLowerInvariant(unit).ToString(), char.ToLowerInvariant(unit).ToString());
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature invariant_case gives .NET's mapping of strings of letters, surrogate pairs, lone surrogates and pairs in the
	/// wrong order, which map each unit as it is.
	/// </summary>
	[VerifyTest]
	public void TheFeatureInvariantCaseMapsStringsAsDotNet()
	{
		char[] units = ['a', 'Z', '1', ' ', 'ß', 'ÿ', 'µ', 'İ', 'ı', 'ǅ', 'Σ', 'ς', 'ѐ', 'ა', 'ẞ', 'ⱥ', 'ａ', '\uD801', '\uDC00', '\uDC28', '\uD83D', '\uDE00'];
		var random = new Random(17);
		var differ = new List<string>();
		for (var i = 0; i < 5000; i++)
		{
			var chars = new char[random.Next(0, 12)];
			for (var j = 0; j < chars.Length; j++)
				chars[j] = units[random.Next(units.Length)];
			var text = new string(chars);
			if (InvariantCase.ToUpperInvariant(text) != text.ToUpperInvariant())
				differ.Add($"ToUpperInvariant of {Units(text)} is {Units(InvariantCase.ToUpperInvariant(text))}, and .NET gives {Units(text.ToUpperInvariant())}.");
			if (InvariantCase.ToLowerInvariant(text) != text.ToLowerInvariant())
				differ.Add($"ToLowerInvariant of {Units(text)} is {Units(InvariantCase.ToLowerInvariant(text))}, and .NET gives {Units(text.ToLowerInvariant())}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature invariant_case gives Unicode 17.0.0's simple mappings on every machine: U+00DF stays itself, U+0130 and
	/// U+0131 stay themselves as in .NET, and the letters that Unicode 16.0 and 17.0 added map as that version gives.
	/// </summary>
	[VerifyTest]
	[Row("Straße", "STRAßE", "straße")]
	[Row("İiıI", "İIıI", "İiıi")]
	[Row("ǅµÿ", "ǄΜŸ", "ǆµÿ")]
	[Row("Σίσυφος", "ΣΊΣΥΦΟΣ", "σίσυφος")]
	[Row("\U00010428\U00010400", "\U00010400\U00010400", "\U00010428\U00010428")]
	[Row("\U00010D70\U00010D50", "\U00010D50\U00010D50", "\U00010D70\U00010D70")]
	[Row("\U00016EBB\U00016EA0", "\U00016EA0\U00016EA0", "\U00016EBB\U00016EBB")]
	[Row("ƛꟜ꟏꟎", "ꟜꟜ꟎꟎", "ƛƛ꟏꟏")]
	[Row("a\uD801", "A\uD801", "a\uD801")]
	[Row("\uDC28\uD801b\uDC00", "\uDC28\uD801B\uDC00", "\uDC28\uD801b\uDC00")]
	public void TheFeatureInvariantCaseFollowsUnicode17(string text, string upper, string lower)
	{
		Units(InvariantCase.ToUpperInvariant(text)).Should().Be(Units(upper));
		Units(InvariantCase.ToLowerInvariant(text)).Should().Be(Units(lower));
	}

	private static void Compare(List<string> differ, int codePoint, string member, string text, string actual, string expected)
	{
		if (actual == expected)
			return;
		var older = expected == text && AddedSinceUnicode15.Any(range => codePoint >= range.First && codePoint <= range.Last);
		if (!older)
			differ.Add($"{member} of U+{codePoint:X4} is {Units(actual)}, and .NET gives {Units(expected)}.");
	}

	private static string Units(string text) => string.Join(' ', text.Select(unit => $"{(int)unit:X4}"));
}
