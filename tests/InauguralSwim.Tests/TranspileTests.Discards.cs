namespace InauguralSwim.Tests;

/// <summary>Holds the discard assignment, <c>_ = value;</c>, as docs/subset.md gives it: what each target writes, and what is refused.</summary>
public sealed partial class TranspileTests
{
	private const string DiscardsSource = """
		using System;
		using System.Collections.Generic;

		internal sealed class Box
		{
			public int Field;

			public int Auto { get; set; }

			public int Computed => Field + 1;
		}

		internal static class Sample
		{
			public static int Pick(List<int> items, Box box, bool flag, char c)
			{
				_ = items.Remove(3);
				_ = box.Field;
				_ = box.Computed;
				_ = flag ? items.Remove(1) : items.Remove(2);
				_ = items.Count > 2 ? 1 : items[0];
				_ = c switch
				{
					'a' => items.Remove(4),
					'b' => items.Remove(5),
					_ => false,
				};
				_ = box;
				Action peek = () => _ = box.Auto;
				peek();
				return items.Count;
			}
		}

		""";

	[VerifyTest]
	public void ReadsAreMadeLocalsByAPassThatOnlyATargetWithoutValueStatementsSelects()
	{
		var pass = Pass.All.OfType<ReadsAsLocals>().Single();

		foreach (var target in Target.All)
			pass.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
	}

	/// <summary>
	/// Each target evaluates a discarded value for its effects: a call as a statement, a conditional and a switch
	/// expression as an if, and a local as nothing. TypeScript and Dart write a read as a statement, and Java declares a
	/// local that holds it.
	/// </summary>
	[VerifyTest]
	public void EachTargetEvaluatesADiscardedValueForItsEffects()
	{
		var result = Transpile([new SourceFile("Sample.cs", DiscardsSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain(DiscardedText(
			"ListMembers.remove<number>(items, 3);\n\t\tbox.Field;\n\t\tbox.computed;\n",
			"ListMembers.remove<number>(items, 1);",
			"ListMembers.remove<number>(items, 2);",
			"if (!(items.length > 2)) {\n\t\t\titems[0];\n\t\t}\n",
			"if (c === 97) {\n\t\t\tListMembers.remove<number>(items, 4);\n\t\t} else if (c === 98) {\n\t\t\tListMembers.remove<number>(items, 5);\n\t\t}\n"));
		ts.Should().Contain("let peek: () => void = (): void => {\n\t\t\tbox.auto;\n\t\t};\n");
		dart.Should().Contain(DiscardedText(
			"items.remove(3);\n\t\tbox.Field;\n\t\tbox.computed;\n",
			"items.remove(1);",
			"items.remove(2);",
			"if (!(items.length > 2)) {\n\t\t\titems[0];\n\t\t}\n",
			"if (c == 97) {\n\t\t\titems.remove(4);\n\t\t} else if (c == 98) {\n\t\t\titems.remove(5);\n\t\t}\n"));
		dart.Should().Contain("void Function() peek = () => box.auto;\n");
		java.Should().Contain(DiscardedText(
			"ListMembers.<Integer>remove(items, 3);\n\t\tint t1_discard = box.Field;\n\t\tbox.computed();\n",
			"ListMembers.<Integer>remove(items, 1);",
			"ListMembers.<Integer>remove(items, 2);",
			"if (!(items.size() > 2)) {\n\t\t\tint t2_discard = items.get(0);\n\t\t}\n",
			"if (c == (char) 97) {\n\t\t\tListMembers.<Integer>remove(items, 4);\n\t\t} else if (c == (char) 98) {\n\t\t\tListMembers.<Integer>remove(items, 5);\n\t\t}\n"));
		java.Should().Contain("Runnable peek = () -> {\n\t\t\tint t3_discard = box.auto;\n\t\t};\n");
		foreach (var text in new[] { ts, dart, java })
			text.Should().NotContain("box;");
	}

	/// <summary>A discarded value outside the subset is refused once with its own rule, and the discard adds no problem.</summary>
	[VerifyTest]
	public void ADiscardedValueOutsideTheSubsetIsRefusedOnceWithItsOwnRule()
	{
		var source = new SourceFile("Sample.cs", """
			using System.Collections.Generic;
			using System.Linq;

			internal static class Sample
			{
				public static void Use(List<int> items)
				{
					_ = items.First();
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Select(problem => (problem.Line, problem.Rule)).Should().Equal([(8, "linq")]);
	}

	/// <summary>The statements of Sample.Pick from its first discard to the switch expression's, each indented twice.</summary>
	private static string DiscardedText(string reads, string removeOne, string removeTwo, string conditional, string switching) =>
		$"\t\t{reads}\t\tif (flag) {{\n\t\t\t{removeOne}\n\t\t}} else {{\n\t\t\t{removeTwo}\n\t\t}}\n\t\t{conditional}\t\t{switching}";
}
