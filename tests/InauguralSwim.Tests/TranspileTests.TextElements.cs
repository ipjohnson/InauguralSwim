namespace InauguralSwim.Tests;

/// <summary>What of StringInfo and TextElementEnumerator the features string_info and text_element_enumerator do not replace, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// A member of StringInfo or TextElementEnumerator that the features do not declare is refused: an overload from an
	/// index, GetNextTextElement, ParseCombiningCharacters, a StringInfo of a string, and Current and Reset of an enumerator.
	/// </summary>
	[VerifyTest]
	[Row("public static int Length(string text) => System.Globalization.StringInfo.GetNextTextElementLength(text, 1);", "call")]
	[Row("public static bool Walk(string text) => System.Globalization.StringInfo.GetTextElementEnumerator(text, 1).MoveNext();", "call")]
	[Row("public static string First(string text) => System.Globalization.StringInfo.GetNextTextElement(text);", "call")]
	[Row("public static int[] Starts(string text) => System.Globalization.StringInfo.ParseCombiningCharacters(text);", "call")]
	[Row("public static bool Made(string text) => new System.Globalization.StringInfo(text) != null;", "expression")]
	[Row("public static int Count(System.Globalization.StringInfo info) => info.LengthInTextElements;", "member")]
	[Row("public static object Now(string text) => System.Globalization.StringInfo.GetTextElementEnumerator(text).Current;", "member")]
	[Row("public static void Again(System.Globalization.TextElementEnumerator elements) => elements.Reset();", "call")]
	public void AStringInfoMemberTheFeaturesDoNotReplaceIsRefusedAtItsLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}
}
