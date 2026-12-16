namespace InauguralSwim.Tests;

/// <summary>What of System.TimeSpan the feature time_span does not replace, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// A member, an operator and a constructor of TimeSpan that the feature's struct does not declare are refused, and so is
	/// an operator of a nullable TimeSpan.
	/// </summary>
	[VerifyTest]
	[Row("public static double Days(TimeSpan time) => time.TotalDays;", "member")]
	[Row("public static TimeSpan Parse(string text) => TimeSpan.Parse(text);", "call")]
	[Row("public static TimeSpan Twice(TimeSpan time) => time * 2;", "expression")]
	[Row("public static bool Before(TimeSpan? time, TimeSpan other) => time < other;", "nullable")]
	[Row("public static TimeSpan Make(int hours) => new TimeSpan(hours, 0, 0);", "expression")]
	public void ATimeSpanMemberTheFeatureDoesNotReplaceIsRefusedAtItsLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}
}
