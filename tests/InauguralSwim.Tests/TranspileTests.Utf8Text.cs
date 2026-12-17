namespace InauguralSwim.Tests;

/// <summary>What of Encoding, Ascii and Rune the features utf8_encoding, ascii and rune do not replace, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// A member of Encoding, UTF8Encoding, Ascii or Rune that the features do not declare is refused, and so are a static
	/// field of an encoding, a conversion to a Rune and a Rune in a string.
	/// </summary>
	[VerifyTest]
	[Row("public static byte[] Bytes(string text) => System.Text.Encoding.ASCII.GetBytes(text);", "member")]
	[Row("public static string Part(byte[] bytes) => System.Text.Encoding.UTF8.GetString(bytes, 1, 2);", "call")]
	[Row("public static char[] Chars(byte[] bytes) => System.Text.Encoding.UTF8.GetChars(bytes);", "call")]
	[Row("private static readonly System.Text.Encoding Strict = new System.Text.UTF8Encoding(false, true);", "static-state")]
	[Row("public static bool Same(System.ReadOnlySpan<byte> a, System.ReadOnlySpan<char> b) => System.Text.Ascii.Equals(a, b);", "call")]
	[Row("public static int Code(char c) => ((System.Text.Rune)c).Value;", "expression")]
	[Row("public static string Text(System.Text.Rune rune) => $\"{rune}\";", "expression")]
	[Row("public static int Count(string text) => text.EnumerateRunes().GetEnumerator().Current.Value;", "type")]
	public void AnEncodingAsciiOrRuneMemberTheFeaturesDoNotReplaceIsRefusedAtItsLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}
}
