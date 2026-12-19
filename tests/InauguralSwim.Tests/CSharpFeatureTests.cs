using System.Globalization;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features of C# of docs/runtime.md: a feature whose source is C# of the subset is lowered with the build's
/// units, taken through each target's passes and written as the feature's file, only in a build that uses it. A binding
/// calls its member per target, and it may use other features through their bindings. Each is held to the member of
/// .NET it replaces, and a source outside the subset is refused with its file, line and rule.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	private const string Clamped = "internal static class Sample\n{\n\tpublic static int Of(int value) => Math.Clamp(value, 0, 9);\n}\n";

	private const string ClampedDouble = "internal static class Between\n{\n\tpublic static double Of(double value, double min, double max) => Math.Clamp(value, min, max);\n}\n";

	private const string Plain = "internal static class Plain\n{\n\tpublic static int One() => Math.Max(1, 2);\n}\n";

	private const string CubeRoot = """
		namespace Test;

		internal static class CubeRoot
		{
			public static double Cbrt(double value)
			{
				Span<double> scratch = stackalloc double[1];
				scratch[0] = Math.Clamp(value, -8.0, 8.0);
				return scratch[0];
			}
		}
		""";

	private const string CubeRootBinding = """
		{
		  "M:System.Math.Cbrt(System.Double)": {
		    "ts": { "feature": "cube_root" },
		    "dart": { "feature": "cube_root" },
		    "java": { "feature": "cube_root" }
		  }
		}
		""";

	private const string Cube = "internal static class Sample\n{\n\tpublic static double Root(double value) => Math.Cbrt(value);\n}\n";

	private static readonly int[] Ints = [int.MinValue, -7, -1, 0, 1, 3, 9, int.MaxValue];

	private static readonly double[] Doubles =
	[
		double.NegativeInfinity, -1e300, -2.5, -0.0, 0.0, double.Epsilon, 0.5, 3.0, 1e300, double.PositiveInfinity, double.NaN,
		BitConverter.Int64BitsToDouble(0x7FF8000000000001),
	];

	/// <summary>The feature math_clamp gives Math.Clamp's result of int, or throws its exception, for each value and pair of bounds.</summary>
	[VerifyTest]
	public void TheFeatureMathClampOfIntGivesTheResultsOfMathClamp()
	{
		var differ = new List<string>();
		foreach (var value in Ints)
		{
			foreach (var min in Ints)
			{
				foreach (var max in Ints)
				{
					var expected = Outcome(() => Math.Clamp(value, min, max));
					var actual = Outcome(() => MathClamp.Clamp(value, min, max));
					if (actual != expected)
						differ.Add($"Clamp({value}, {min}, {max}) is {actual}, and Math.Clamp gives {expected}.");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The feature math_clamp gives the bits of Math.Clamp's result of double, or throws its exception, for each value and
	/// pair of bounds: NaN, NaN with another payload, -0.0 and the infinities included.
	/// </summary>
	[VerifyTest]
	public void TheFeatureMathClampOfDoubleGivesTheBitsOfMathClamp()
	{
		var differ = new List<string>();
		foreach (var value in Doubles)
		{
			foreach (var min in Doubles)
			{
				foreach (var max in Doubles)
				{
					var expected = Outcome(() => Math.Clamp(value, min, max));
					var actual = Outcome(() => MathClamp.Clamp(value, min, max));
					if (actual != expected)
						differ.Add($"Clamp({value:R}, {min:R}, {max:R}) is {actual}, and Math.Clamp gives {expected}.");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The feature int_parse gives int.TryParse's result and value, and int.Parse's value or the name of its exception, for
	/// each text of up to four chars of signs, digits, white space and others, and for the bounds of an int.
	/// </summary>
	[VerifyTest]
	public void TheFeatureIntParseGivesTheResultsOfIntParse()
	{
		char[] alphabet = [' ', '\t', '\u000B', '-', '+', '0', '1', '9', '\0', '\u00A0', 'a', '\u0663', '\uFF11'];
		var texts = new List<string?> { null, "2147483647", "2147483648", "-2147483648", "-2147483649", "99999999999", "99999999999x", " 0042 \0", "1\0 " };
		for (var length = 0; length <= 4; length++)
			texts.AddRange(Words(alphabet, length));
		var differ = new List<string>();
		foreach (var text in texts)
		{
			var expected = (int.TryParse(text, CultureInfo.InvariantCulture, out var expectedValue), expectedValue);
			var actual = (IntParse.TryParse(text, out var actualValue), actualValue);
			if (actual != expected)
				differ.Add($"TryParse({Show(text)}) is {actual}, and int.TryParse gives {expected}.");
			var parsed = Thrown(() => IntParse.Parse(text!));
			var parsedByNet = Thrown(() => int.Parse(text!, CultureInfo.InvariantCulture));
			if (parsed != parsedByNet)
				differ.Add($"Parse({Show(text)}) is {parsed}, and int.Parse gives {parsedByNet}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature string_trim takes from each end what string.Trim takes, for each UTF-16 unit.</summary>
	[VerifyTest]
	public void TheFeatureStringTrimGivesTheResultsOfTrim()
	{
		var differ = new List<string>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			var c = (char)unit;
			var text = $"{c}{c}a{c}b{c}";
			if (StringTrim.Trim(text) != text.Trim())
				differ.Add($"Trim of U+{unit:X4} differs from string.Trim.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
		StringTrim.Trim("").Should().Be("");
	}

	/// <summary>The feature string_split gives string.Split's parts of a char, for each text of up to six chars.</summary>
	[VerifyTest]
	public void TheFeatureStringSplitGivesThePartsOfSplit()
	{
		var differ = new List<string>();
		for (var length = 0; length <= 6; length++)
		{
			foreach (var text in Words([',', 'a', ';'], length))
			{
				if (!StringSplit.Split(text, ',').SequenceEqual(text.Split(',')))
					differ.Add($"Split({Show(text)}, ',') differs from string.Split.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature string_join gives string.Join's text, of a separator that is a string or a char, and of nulls.</summary>
	[VerifyTest]
	public void TheFeatureStringJoinGivesTheTextOfJoin()
	{
		string?[][] arrays = [[], [null], ["a"], ["a", null, "c"], [null, null], ["", "b", ""]];
		string?[] separators = [null, "", "-", ", "];
		var differ = new List<string>();
		foreach (var value in arrays)
		{
			foreach (var separator in separators)
			{
				if (StringJoin.Join(separator, value) != string.Join(separator, value))
					differ.Add($"Join({Show(separator)}, [{string.Join(' ', value.Select(Show))}]) differs from string.Join.");
			}

			if (StringJoin.Join('+', value) != string.Join('+', value))
				differ.Add($"Join('+', [{string.Join(' ', value.Select(Show))}]) differs from string.Join.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>Each text of the length over the alphabet.</summary>
	private static IEnumerable<string> Words(char[] alphabet, int length)
	{
		if (length == 0)
		{
			yield return "";
			yield break;
		}

		foreach (var shorter in Words(alphabet, length - 1))
		{
			foreach (var c in alphabet)
				yield return shorter + c;
		}
	}

	private static string Show(string? text) => text is null ? "null" : "\"" + string.Concat(text.Select(c => c is < ' ' or > '~' ? $"\\u{(int)c:X4}" : c.ToString())) + "\"";

	/// <summary>What a call gives, or the name of the exception it throws.</summary>
	private static string Thrown(Func<int> call)
	{
		try
		{
			return call().ToString(CultureInfo.InvariantCulture);
		}
		catch (Exception exception) when (exception is ArgumentException or FormatException or OverflowException)
		{
			return exception.GetType().Name;
		}
	}

	/// <summary>
	/// A build that calls Math.Clamp of int writes the transpiled feature math_clamp in TypeScript and Java and Dart's own
	/// clamp. Of double, Dart writes the feature too, because its clamp gives the bound for NaN and 0.0 for -0.0. The
	/// feature throws ArgumentException as each target has it, which TypeScript takes from the feature exceptions.
	/// </summary>
	[VerifyTest]
	public void ABuildThatCallsMathClampWritesTheFeatureInTypeScriptAndJavaAndDartsOwnClamp()
	{
		var targets = new Target[] { new TypeScriptTarget(), new DartTarget(), new JavaTarget("com.acme") };

		var ints = Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", Clamped)])], targets);
		var doubles = Transpiler.Run([new Unit("code", [], [new SourceFile("Between.cs", ClampedDouble)])], targets);

		ints.Problems.Should().BeEmpty($"{string.Join('\n', ints.Problems)}");
		doubles.Problems.Should().BeEmpty($"{string.Join('\n', doubles.Problems)}");
		Runtime(ints, "ts").Should().Equal(["runtime/exceptions.ts", "runtime/math_clamp.ts"]);
		Runtime(ints, "dart").Should().BeEmpty();
		Runtime(ints, "java").Should().Equal(["com/acme/runtime/MathClamp.java"]);
		Imports(ints.Files["ts"]["code/Sample.ts"]).Should().Equal(["import { MathClamp } from '../runtime/math_clamp.ts';"]);
		ints.Files["ts"]["code/Sample.ts"].Should().Contain("return MathClamp.clampIntIntInt(value, 0, 9);");
		ints.Files["ts"]["runtime/math_clamp.ts"].Should().StartWith("// Written by InauguralSwim from C#. Do not edit.\nimport { ArgumentException } from './exceptions.ts';\n\nexport class MathClamp {\n");
		ints.Files["ts"]["runtime/math_clamp.ts"].Should().Contain("static clampDoubleDoubleDouble(value: number, min: number, max: number): number {");
		ints.Files["ts"]["runtime/math_clamp.ts"].Should().Contain("throw new ArgumentException(\"min is greater than max.\");");
		ints.Files["java"]["com/acme/runtime/MathClamp.java"].Should().Contain("throw new IllegalArgumentException(\"min is greater than max.\");");
		doubles.Files["dart"]["runtime/math_clamp.dart"].Should().Contain("throw ArgumentError(\"min is greater than max.\");");
		ints.Files["dart"]["code/sample.dart"].Should().Contain("return value.clamp(0, 9);");
		Imports(ints.Files["dart"]["code.dart"]).Should().BeEmpty();
		Imports(ints.Files["java"]["com/acme/code/Sample.java"]).Should().Equal(["import com.acme.runtime.MathClamp;"]);
		ints.Files["java"]["com/acme/code/Sample.java"].Should().Contain("return MathClamp.clamp(value, 0, 9);");
		ints.Files["java"]["com/acme/runtime/MathClamp.java"].Should().StartWith("// Written by InauguralSwim from C#. Do not edit.\npackage com.acme.runtime;\n\npublic final class MathClamp {\n");
		Runtime(doubles, "dart").Should().Equal(["runtime/math_clamp.dart"]);
		Imports(doubles.Files["dart"]["code.dart"]).Should().Equal(["import 'runtime/math_clamp.dart';"]);
		doubles.Files["dart"]["code/between.dart"].Should().Contain("return MathClamp.clampDoubleDoubleDouble(value, min, max);");
		doubles.Files["dart"]["runtime/math_clamp.dart"].Should().Contain("abstract final class MathClamp {\n");
		doubles.Files["dart"]["runtime/math_clamp.dart"].Should().NotContain("part of");
	}

	/// <summary>A build that does not call Math.Clamp writes none of the feature in any target.</summary>
	[VerifyTest]
	public void ABuildThatDoesNotCallMathClampWritesNoneOfIt()
	{
		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Plain.cs", Plain)])], Target.All);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var target in Target.All)
		{
			Runtime(result, target.Name).Should().BeEmpty(target.Name);
			result.Files[target.Name].Where(file => file.Value.Contains("MathClamp", StringComparison.Ordinal)).Select(file => file.Key).Should().BeEmpty(target.Name);
		}
	}

	/// <summary>
	/// Each feature of C# of the runtime lowers without a problem in every target, and the runtime package that swim runtime
	/// writes holds its file. A source of the runtime outside the subset fails here with its file, line and rule.
	/// </summary>
	[VerifyTest]
	public void EachFeatureOfCSharpOfTheRuntimeTranspilesOnEveryTarget()
	{
		var csharp = Feature.BuiltIn.Values.Where(feature => feature.IsCSharp).ToList();

		csharp.Select(feature => feature.Name).Should().Equal(RuntimeTests.Manifest().Where(feature => feature.IsCSharp).Select(feature => feature.Name));
		csharp.Should().Contain(Feature.BuiltIn[Feature.MathClamp]);
		foreach (var target in Target.All)
		{
			var result = Transpiler.Runtime(target);

			result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
			foreach (var feature in csharp)
				result.Files[target.Name].Keys.Should().Contain(path => path.EndsWith("/" + target.FeatureFile(feature.Name), StringComparison.Ordinal), target.Name);
		}

		Transpiler.Runtime(new JavaTarget()).Files["java"]["src/main/java/swim/runtime/MathClamp.java"].Should().Contain("package swim.runtime;\n");
	}

	/// <summary>
	/// The runtime package that swim runtime writes does not depend on the order of features.json: the features in reverse
	/// order give the same files, temporaries and all.
	/// </summary>
	[VerifyTest]
	public void TheRuntimePackageDoesNotDependOnTheOrderOfTheManifest()
	{
		var reversed = new Dictionary<string, Feature>(Feature.BuiltIn.Reverse(), StringComparer.Ordinal);

		foreach (var target in Target.All)
		{
			var files = Transpiler.Runtime(target).Files[target.Name];
			var fromReversed = Transpiler.Runtime(target, null, null, null, reversed).Files[target.Name];

			fromReversed.OrderBy(file => file.Key, StringComparer.Ordinal).Should().Equal(files.OrderBy(file => file.Key, StringComparer.Ordinal), target.Name);
		}
	}

	/// <summary>
	/// A source of a feature of C# with a construct outside the subset is refused with its file, its line and the rule, as
	/// an author's source is, and so is one that does not declare the one class of its feature's name.
	/// </summary>
	[VerifyTest]
	[Row("""
		namespace Test;

		internal static class Wide
		{
			public static int Count(PriorityQueue<int, int> values) => values.Count;
		}
		""", 5, "type")]
	[Row("namespace Test;\n\ninternal static class Wide\n{\n\tpublic static int Count(int[] values) => values.Sum();\n}\n", 5, "linq")]
	[Row("namespace Test;\n\ninternal static class Narrow\n{\n\tpublic static int One() => 1;\n}\n", 1, "feature")]
	[Row("namespace Test;\n\ninternal static class Wide\n{\n}\n\ninternal static class Other\n{\n}\n", 1, "feature")]
	public void ASourceOfAFeatureOfCSharpOutsideTheSubsetIsRefusedWithItsFileLineAndRule(string source, int line, string rule)
	{
		var builtIn = With(new Feature("wide", [], new Dictionary<string, string>(), new Place("features.json", 0)) { Sources = [new SourceFile("Features/Wide.cs", source)] });

		foreach (var target in Target.All)
		{
			var result = Transpiler.Runtime(target, null, null, null, builtIn);

			result.Files.Should().BeEmpty(target.Name);
			result.Problems.Where(problem => problem.File == "Features/Wide.cs" && problem.Line == line && problem.Rule == rule)
				.Should().NotBeEmpty($"{target.Name}\n{string.Join('\n', result.Problems)}");
		}
	}

	/// <summary>
	/// A feature of C# uses other features through their bindings: the feature math_clamp of C# and the arena written by
	/// hand. Its file imports them from the files beside it, and each target writes them with it.
	/// </summary>
	[VerifyTest]
	public void AFeatureOfCSharpUsesOtherFeaturesThroughTheirBindings()
	{
		var builtIn = With(new Feature("cube_root", [], new Dictionary<string, string>(), new Place("features.json", 0)) { Sources = [new SourceFile("Features/CubeRoot.cs", CubeRoot)] });
		var targets = new Target[] { new TypeScriptTarget(), new DartTarget(), new JavaTarget("com.acme") };

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", Cube)])], targets, [new BindingFile("bindings.json", CubeRootBinding)], null, builtIn);
		var package = Transpiler.Runtime(new TypeScriptTarget(), null, null, null, builtIn);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Runtime(result, "ts").Should().Equal(["runtime/cube_root.ts", "runtime/exceptions.ts", "runtime/math_clamp.ts", "runtime/stack_arena.ts"]);
		Runtime(result, "dart").Should().Equal(["runtime/cube_root.dart", "runtime/math_clamp.dart", "runtime/stack_arena.dart"]);
		Runtime(result, "java").Should().Equal(["com/acme/runtime/CubeRoot.java", "com/acme/runtime/MathClamp.java"]);
		Imports(result.Files["ts"]["code/Sample.ts"]).Should().Equal(["import { CubeRoot } from '../runtime/cube_root.ts';"]);
		Imports(result.Files["ts"]["runtime/cube_root.ts"]).Should().Equal(["import { MathClamp } from './math_clamp.ts';", "import { stackArena } from './stack_arena.ts';"]);
		result.Files["ts"]["runtime/cube_root.ts"].Should().Contain("MathClamp.clampDoubleDoubleDouble(value, -8.0, 8.0)");
		result.Files["dart"]["runtime/cube_root.dart"].Should().Contain("MathClamp.clampDoubleDoubleDouble(value, -8.0, 8.0)");
		Imports(result.Files["dart"]["runtime/cube_root.dart"]).Should().Equal(["import 'dart:typed_data';", "import 'math_clamp.dart';", "import 'stack_arena.dart';"]);
		Imports(result.Files["java"]["com/acme/runtime/CubeRoot.java"]).Should().BeEmpty();
		result.Files["java"]["com/acme/runtime/CubeRoot.java"].Should().Contain("MathClamp.clamp(value, -8.0, 8.0)");
		package.Problems.Should().BeEmpty($"{string.Join('\n', package.Problems)}");
		Imports(package.Files["ts"]["src/cube_root.ts"]).Should().Equal(["import { MathClamp } from './math_clamp.ts';", "import { stackArena } from './stack_arena.ts';"]);
	}

	/// <summary>
	/// A binding that calls a member of a feature of C# names the feature and no template or import, of a static method that
	/// the feature's class has with the same parameters and return. A feature written by hand needs a template, and a
	/// bound type a feature written by hand. Each is refused at the target's line with the rule binding.
	/// </summary>
	[VerifyTest]
	[Row("\"ts\": { \"template\": \"MathClamp.clamp({0}, {1}, {2})\", \"feature\": \"math_clamp\" }", "M:System.Math.Clamp(System.Int32,System.Int32,System.Int32)",
		"The binding of M:System.Math.Clamp(System.Int32,System.Int32,System.Int32) for ts calls a member of the feature math_clamp, which is C#, so it has no template and no import.")]
	[Row("\"ts\": { \"feature\": \"math_clamp\", \"import\": \"{ x } from 'y'\" }", "M:System.Math.Clamp(System.Int32,System.Int32,System.Int32)",
		"The binding of M:System.Math.Clamp(System.Int32,System.Int32,System.Int32) for ts calls a member of the feature math_clamp, which is C#, so it has no template and no import.")]
	[Row("\"ts\": { \"feature\": \"string_chars\" }", "M:System.Math.Clamp(System.Int32,System.Int32,System.Int32)",
		"The binding of M:System.Math.Clamp(System.Int32,System.Int32,System.Int32) for ts has no template, which the feature string_chars needs, because it is written by hand.")]
	[Row("\"ts\": { \"import\": \"{ x } from 'y'\" }", "M:System.Math.Clamp(System.Int32,System.Int32,System.Int32)",
		"The binding of M:System.Math.Clamp(System.Int32,System.Int32,System.Int32) for ts has no template, or a feature of C# whose member it calls.")]
	[Row("\"ts\": { \"feature\": \"math_clamp\" }", "M:System.Math.Cbrt(System.Double)",
		"The binding of M:System.Math.Cbrt(System.Double) for ts calls MathClamp.Cbrt of the feature math_clamp, which has no static method of that name with the parameters and the return of M:System.Math.Cbrt(System.Double).")]
	[Row("\"ts\": { \"feature\": \"math_clamp\" }", "M:System.Text.StringBuilder.ToString",
		"The binding of M:System.Text.StringBuilder.ToString for ts calls MathClamp.ToString of the feature math_clamp, which has no static method of that name with the parameters, its receiver first, and the return of M:System.Text.StringBuilder.ToString.")]
	[Row("\"ts\": { \"feature\": \"math_clamp\" }", "P:System.Text.StringBuilder.Length",
		"The binding of P:System.Text.StringBuilder.Length for ts calls a member of the feature math_clamp, which replaces a method and not P:System.Text.StringBuilder.Length.")]
	[Row("\"ts\": { \"type\": \"string[]\", \"feature\": \"math_clamp\" }", "T:System.Text.StringBuilder",
		"The binding of T:System.Text.StringBuilder for ts needs the feature math_clamp, which is C#. A bound type takes a feature written by hand.")]
	public void ABindingOfAFeatureOfCSharpIsRefusedAtItsTargetsLine(string ts, string id, string text)
	{
		var json = $$"""
			{
			  "{{id}}": {
			    {{ts}},
			    "dart": { "template": "x" },
			    "java": { "template": "x" }
			  }
			}
			""";
		var dart = id.StartsWith("T:", StringComparison.Ordinal) ? json.Replace("\"template\": \"x\"", "\"type\": \"x\"", StringComparison.Ordinal) : json;

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", Clamped)])], [new TypeScriptTarget()], [new BindingFile("b.json", dart)]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Contain(new Problem("b.json", 3, "binding", text), $"{string.Join('\n', result.Problems)}");
	}

	/// <summary>The built-in features and one more.</summary>
	private static Dictionary<string, Feature> With(Feature feature) => new(Feature.BuiltIn, StringComparer.Ordinal) { [feature.Name] = feature };

	/// <summary>What a call gives: an int, the bits of a double, or the name of the exception it throws.</summary>
	private static string Outcome<T>(Func<T> call)
	{
		try
		{
			var result = call();
			return result is double value ? BitConverter.DoubleToInt64Bits(value).ToString(CultureInfo.InvariantCulture) : System.Convert.ToString(result, CultureInfo.InvariantCulture)!;
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}

	/// <summary>The paths of a target's files in a runtime folder, in order.</summary>
	private static string[] Runtime(TranspileResult result, string target) =>
		[.. result.Files[target].Keys.Where(path => path.Contains("runtime/", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

	private static string[] Imports(string file) => [.. file.Split('\n').Where(line => line.StartsWith("import ", StringComparison.Ordinal))];
}
