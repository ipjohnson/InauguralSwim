namespace InauguralSwim.Tests;

/// <summary>What of System.Text.Json the features of docs/subset/json.md do not replace, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// A member of the reader or of an element that the features do not declare, a reader of a state, double.Parse of the
	/// reader's bytes, LINQ over an enumerator and the Message of a JsonException are refused.
	/// </summary>
	[VerifyTest]
	[Row("public static long Consumed(byte[] b) { var r = new System.Text.Json.Utf8JsonReader(b); return r.BytesConsumed; }", "member")]
	[Row("public static int Length(System.Text.Json.JsonElement e) => e.GetArrayLength();", "call")]
	[Row("public static System.Text.Json.JsonElement Get(System.Text.Json.JsonElement e) => e.GetProperty(\"a\");", "call")]
	[Row("public static double Number(byte[] b) { var r = new System.Text.Json.Utf8JsonReader(b); r.Read(); return double.Parse(r.ValueSpan, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture); }", "call")]
	[Row("public static int Count(System.Text.Json.JsonElement e) => e.EnumerateArray().Count();", "linq")]
	[Row("public static string Text(System.Text.Json.JsonException e) => e.Message;", "member")]
	[Row("public static System.Text.Json.JsonTokenType Peek(byte[] b) { var r = new System.Text.Json.Utf8JsonReader(b, true, default); return r.TokenType; }", "expression")]
	public void AJsonMemberTheFeaturesDoNotReplaceIsRefusedAtItsLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}
}
