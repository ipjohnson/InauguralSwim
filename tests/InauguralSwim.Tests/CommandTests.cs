using InauguralSwim.Cli;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the command swim and swim.json of docs/config.md: build writes the targets swim.json lists or the one
/// <c>--target</c> names, check prints the problems and writes nothing, and swim.json is refused with the name of a key or
/// a target it does not take. Each test works in a folder of its own under the temporary folder.
/// </summary>
public sealed partial class CommandTests
{
	private const string Calc = "internal static class Calc\n{\n\tpublic static int Twice(int value) => value * 2;\n}\n";

	// An empty span, which every target writes with its runtime.
	private const string None = "internal static class None\n{\n\tpublic static int Count()\n\t{\n\t\tReadOnlySpan<int> none = default;\n\t\treturn none.Length;\n\t}\n}\n";

	private const string Wide = "internal static class Wide\n{\n\tpublic static int One() => 1;\n\n\tpublic static long Twice(long value) => value * 2;\n}\n";

	private const string Sides =
		"internal enum Side\n{\n\tNorth,\n}\n\ninternal sealed class Sample\n{\n\tpublic Sample(int value)\n\t{\n\t}\n\n\tpublic Sample(Side side)\n\t{\n\t}\n}\n";

	private const string Clock =
		"using InauguralSwim.Annotations;\n\n[Native]\ninternal sealed class Clock\n{\n\tpublic int Now() => Environment.TickCount;\n}\n";

	private const string ClockUser = "internal static class User\n{\n\tpublic static int Read() => new Clock().Now();\n}\n";

	private const string NativeTargets = """
		"targets": {
		    "ts": { "out": "out/ts", "native": "native/ts" },
		    "dart": { "out": "out/dart", "native": "native/dart" },
		    "java": { "out": "out/java", "native": "native/java" }
		  }
		""";

	private const string AllTargets = """
		"targets": {
		    "ts": { "out": "out/ts" },
		    "dart": { "out": "out/dart" },
		    "java": { "out": "out/java" }
		  }
		""";

	[VerifyTest]
	public void BuildWritesOnlyTheTargetsSwimJsonLists()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts" }, "dart": { "out": "out/dart" } } }""");

		var (code, output, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Exists("out/ts/calc.ts").Should().BeTrue();
		folder.Exists("out/ts/calc/Calc.ts").Should().BeTrue();
		folder.Exists("out/ts/runtime").Should().BeFalse();
		folder.Exists("out/dart/calc.dart").Should().BeTrue();
		folder.Exists("out/dart/calc/calc.dart").Should().BeTrue();
		folder.Exists("out/dart/runtime").Should().BeFalse();
		folder.Files("*.java").Should().BeEmpty();
		folder.Exists("out/ts/package.json").Should().BeFalse();
		folder.Exists("out/ts/src").Should().BeFalse();
		folder.Exists("out/dart/pubspec.yaml").Should().BeFalse();
		folder.Exists("out/dart/lib").Should().BeFalse();
		output.Should().Contain(Path.Combine(folder.Path, "out", "ts", "calc", "Calc.ts"));
	}

	[VerifyTest]
	public void BuildWritesEachTargetAsAPackageWhenSwimJsonNamesIt()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/None.cs", None);
		folder.Write("swim.json", """
			{
			  "units": [{ "name": "calc", "folders": ["src"] }],
			  "targets": {
			    "ts": { "out": "out/ts", "name": "@acme/calc", "version": "1.2.0-beta.1" },
			    "dart": { "out": "out/dart", "name": "acme_calc", "version": "1.2.0" },
			    "java": { "out": "out/java", "package": "com.acme", "name": "Calc & Co", "version": "1.2-SNAPSHOT", "groupId": "com.acme", "artifactId": "calc" }
			  }
			}
			""");

		var (code, output, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Exists("out/ts/src/calc.ts").Should().BeTrue();
		folder.Exists("out/ts/src/calc/Calc.ts").Should().BeTrue();
		folder.Exists("out/ts/src/runtime/array_empty.ts").Should().BeTrue();
		folder.Exists("out/ts/calc.ts").Should().BeFalse();
		folder.Read("out/ts/package.json").Should().Contain("""
			  "name": "@acme/calc",
			  "version": "1.2.0-beta.1",
			  "type": "module",
			  "sideEffects": false,
			  "exports": {
			    "./calc": {
			      "types": "./dist/calc.d.ts",
			      "default": "./dist/calc.js"
			    }
			  },
			""");
		folder.Read("out/ts/tsconfig.json").Should().Contain("\"strict\": true");
		folder.Read("out/dart/lib/calc.dart").Should().Contain("import 'src/runtime/array_empty.dart';");
		folder.Read("out/dart/lib/calc.dart").Should().Contain("part 'src/calc/calc.dart';");
		folder.Read("out/dart/lib/src/calc/calc.dart").Should().Contain("part of '../../calc.dart';");
		folder.Exists("out/dart/lib/src/runtime/array_empty.dart").Should().BeTrue();
		folder.Read("out/dart/pubspec.yaml").Should().Contain("name: acme_calc\nversion: 1.2.0\n");
		folder.Exists("out/dart/analysis_options.yaml").Should().BeTrue();
		folder.Read("out/java/src/main/java/com/acme/calc/Calc.java").Should().Contain("package com.acme.calc;");
		folder.Exists("out/java/src/main/java/com/acme/runtime/ArrayEmpty.java").Should().BeTrue();
		folder.Exists("out/java/com").Should().BeFalse();
		folder.Read("out/java/pom.xml").Should().Contain("<groupId>com.acme</groupId>\n  <artifactId>calc</artifactId>\n  <version>1.2-SNAPSHOT</version>");
		folder.Read("out/java/pom.xml").Should().Contain("<name>Calc &amp; Co</name>");
		output.Should().Contain(Path.Combine(folder.Path, "out", "java", "pom.xml"));
	}

	/// <summary>Each target copies its native folder beside the folders of its units, with the files of no native type too.</summary>
	[VerifyTest]
	public void BuildCopiesTheNativeFolderOfEachTarget()
	{
		using var folder = new Scratch();
		folder.Write("src/Clock.cs", Clock);
		folder.Write("src/User.cs", ClockUser);
		folder.Write("native/ts/calc/Clock.ts", "export class Clock {}\n");
		folder.Write("native/ts/calc/ticks.ts", "export const ticks = 0;\n");
		folder.Write("native/dart/calc/clock.dart", "class Clock {}\n");
		folder.Write("native/java/calc/Clock.java", "package swim.calc;\n\npublic final class Clock {}\n");
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{NativeTargets}} }""");

		var (code, output, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Read("out/ts/calc/Clock.ts").Should().Be("export class Clock {}\n");
		folder.Read("out/ts/calc/ticks.ts").Should().Be("export const ticks = 0;\n");
		folder.Read("out/ts/calc/User.ts").Should().Contain("import { Clock } from './Clock.ts';");
		folder.Read("out/dart/calc/clock.dart").Should().Be("class Clock {}\n");
		folder.Read("out/java/swim/calc/Clock.java").Should().Contain("public final class Clock {}");
		output.Should().Contain(Path.Combine(folder.Path, "out", "dart", "calc", "clock.dart"));
	}

	/// <summary>A native type whose file one target's native folder does not hold fails the build at the type, and nothing is written.</summary>
	[VerifyTest]
	public void BuildWithoutOneTargetsFileOfANativeTypeFailsAtTheTypeAndWritesNothing()
	{
		using var folder = new Scratch();
		folder.Write("src/Clock.cs", Clock);
		folder.Write("src/User.cs", ClockUser);
		folder.Write("native/ts/calc/Clock.ts", "export class Clock {}\n");
		folder.Write("native/dart/calc/other.dart", "class Other {}\n");
		folder.Write("native/java/calc/Clock.java", "package swim.calc;\n\npublic final class Clock {}\n");
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{NativeTargets}} }""");

		var (code, output, error) = folder.Swim("build");

		code.Should().Be(1);
		output.Should().BeEmpty();
		error.Should().Be($"{Path.Combine(folder.Path, "src", "Clock.cs")}:4: native: The native folder of the target dart has no file calc/clock.dart for Clock.\n");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	public void BuildWithATargetWritesOnlyThatTarget()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{AllTargets}} }""");

		var (code, _, error) = folder.Swim("build", "--target", "dart");

		code.Should().Be(0, error);
		folder.Exists("out/dart/calc/calc.dart").Should().BeTrue();
		folder.Exists("out/ts").Should().BeFalse();
		folder.Exists("out/java").Should().BeFalse();
	}

	[VerifyTest]
	public void CheckPrintsEachProblemAndWritesNothing()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/Wide.cs", Wide);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{AllTargets}} }""");

		var (code, output, error) = folder.Swim("check");

		code.Should().Be(1);
		output.Should().BeEmpty();
		error.Should().Contain($"{Path.Combine(folder.Path, "src", "Wide.cs")}:5: type: The type long has no lowering.");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	public void CheckOfSourcesInTheSubsetPrintsNothingAndWritesNothing()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{AllTargets}} }""");

		var (code, output, error) = folder.Swim("check");

		code.Should().Be(0, error);
		output.Should().BeEmpty();
		error.Should().BeEmpty();
		folder.Exists("out").Should().BeFalse();
	}

	/// <summary>Wide.cs names long three times on line 5, and the problems print the same line, which is printed once.</summary>
	[VerifyTest]
	public void CheckPrintsAProblemOfOneLineAndRuleOnce()
	{
		using var folder = new Scratch();
		folder.Write("src/Wide.cs", Wide);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{AllTargets}} }""");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Should().Equal([$"{Path.Combine(folder.Path, "src", "Wide.cs")}:5: type: The type long has no lowering."]);
	}

	/// <summary>
	/// With --format msbuild each problem is MSBuild's canonical error at its file and line, which InauguralSwim.Build
	/// reads. A problem of a unit names no file and is at swim.json, without a line.
	/// </summary>
	[VerifyTest]
	[Row("long", "src/Wide.cs", "(5): error SWIMtype: The type long has no lowering.")]
	[Row("uses", "swim.json", ": error SWIMunit: The unit calc uses missing, which is not another unit.")]
	[Row("not json", "swim.json", "(1): error SWIMconfig: ")]
	public void CheckWithTheMSBuildFormatPrintsEachProblemAsAnMSBuildError(string problem, string file, string expected)
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/Wide.cs", problem == "long" ? Wide : Calc.Replace("Calc", "Other", StringComparison.Ordinal));
		var uses = problem == "uses" ? """, "uses": ["missing"]""" : "";
		folder.Write("swim.json", problem == "not json" ? "{ units" : $$"""{ "units": [{ "name": "calc", "folders": ["src"]{{uses}} }], {{AllTargets}} }""");

		var (code, output, error) = folder.Swim("check", "--format", "msbuild");

		code.Should().Be(1);
		output.Should().BeEmpty();
		var lines = error.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
		lines.Should().HaveCount(1);
		lines[0].Should().StartWith(Path.Combine(folder.Path, file.Replace('/', Path.DirectorySeparatorChar)) + expected);
	}

	/// <summary>Java refuses two constructors that take the same types, which TypeScript and Dart name apart.</summary>
	[VerifyTest]
	[Row("""{ "ts": { "out": "out/ts" }, "dart": { "out": "out/dart" }, "java": { "out": "out/java" } }""", 1)]
	[Row("""{ "ts": { "out": "out/ts" }, "dart": { "out": "out/dart" } }""", 0)]
	public void CheckPrintsTheProblemsOfTheTargetsSwimJsonLists(string targets, int expected)
	{
		using var folder = new Scratch();
		folder.Write("src/Sides.cs", Sides);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": {{targets}} }""");

		var (code, output, error) = folder.Swim("check");

		code.Should().Be(expected, error);
		output.Should().BeEmpty();
		if (expected == 0)
			error.Should().BeEmpty();
		else
			error.Should().Contain($"{Path.Combine(folder.Path, "src", "Sides.cs")}:12: overload: Two constructors of Sample take the same types in the output");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	public void BuildOfASourceOutsideTheSubsetWritesNothing()
	{
		using var folder = new Scratch();
		folder.Write("src/Wide.cs", Wide);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], {{AllTargets}} }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(1);
		error.Should().Contain(": type: The type long has no lowering.");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "colour": 1 }""", "swim.json has the key colour, which it does not take. Its keys are units, targets, bindings and references.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "bindings": ["math.json"] }""", "The binding file math.json of swim.json does not exist.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "references": ["lib/Vendor.dll"] }""", "The assembly lib/Vendor.dll of swim.json does not exist.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "bindings": [null] }""", "The bindings of swim.json holds null, where each is a string.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "dependencies": { "tslib": "^2.8.1" } } } }""", "The target ts has the key dependencies and no name.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": ["tslib"] } } }""", "The key dependencies of the target ts is an object of each package's name and its version.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": { "tslib": 2 } } } }""", "The version of the dependency tslib of the target ts is a string.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": { "TSLib": "^2.8.1" } } } }""", "The dependency TSLib of the target ts is not an npm package name")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": { "tslib": "2\"" } } } }""", "The version of the dependency tslib of the target ts is empty or holds a quote")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "calc", "version": "1.0.0", "dependencies": { "meta-x": "^1.15.0" } } } }""", "The dependency meta-x of the target dart is not a Dart package name")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "calc", "version": "1.0.0", "dependencies": { "meta": "" } } } }""", "The version of the dependency meta of the target dart is empty or holds a quote or a control character.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc", "dependencies": { "jspecify": "1.0.0" } } } }""", "The dependency jspecify of the target java is not groupId:artifactId")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc", "dependencies": { "org.jspecify:jspecify": "1 0" } } } }""", "The version 1 0 of the dependency org.jspecify:jspecify of the target java is not a Maven version or range")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"], "folder": "src" }] }""", "The unit calc has the key folder")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "package": "p" } } }""", "The target ts has the key package, which it does not take. Its keys are out, native, name, version, dependencies, runtime and runtimePackage.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "root": "p" } } }""", "The target java has the key root, which it does not take. Its keys are out, native, package, name, version, groupId, artifactId, dependencies, runtime and runtimePackage.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "version": "1.0.0" } } }""", "The target ts has the key version and no name.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "groupId": "com.acme" } } }""", "The target java has the key groupId and no name.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "calc" } } }""", "The target dart has a name and no version, which its package needs.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme" } } }""", "The target java has a name and no artifactId, which its package needs.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "Calc", "version": "1.0.0" } } }""", "The name Calc of the target ts is not an npm package name")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0" } } }""", "The version 1.0 of the target ts is not a semantic version")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": 7, "version": "1.0.0" } } }""", "The key name of the target ts is a string.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "acme-calc", "version": "1.0.0" } } }""", "The name acme-calc of the target dart is not a Dart package name")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "class", "version": "1.0.0" } } }""", "The name class of the target dart is not a Dart package name")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "dart": { "out": "out/dart", "name": "calc", "version": "v1" } } }""", "The version v1 of the target dart is not a semantic version")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "", "version": "1.0", "groupId": "com.acme", "artifactId": "calc" } } }""", "The name of the target java is empty")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "-1", "groupId": "com.acme", "artifactId": "calc" } } }""", "The version -1 of the target java is not a Maven version")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com acme", "artifactId": "calc" } } }""", "The groupId com acme of the target java is not a Maven id")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc/core" } } }""", "The artifactId calc/core of the target java is not a Maven id")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "kotlin": { "out": "out/kotlin" } } }""", "The target kotlin is not one InauguralSwim writes.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": {} } }""", "The target ts has no out folder.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["lib"] }] }""", "The folder lib of the unit calc does not exist.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "native": "native/ts" } } }""", "The native folder native/ts of the target ts does not exist.")]
	[Row("""{ "units": [{ "folders": ["src"] }] }""", "The unit units[0] has no name.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }, { "name": "calc", "folders": ["src"] }] }""", "The unit calc is listed 2 times.")]
	[Row("""{ "units": [] }""", "swim.json lists no units.")]
	[Row("""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "package": 7 } } }""", "The key package of the target java is a string.")]
	public void SwimJsonIsRefusedWithTheNameOfWhatItDoesNotTake(string json, string text)
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", json);

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().Contain($"{folder.Config}:0: config: {text}");
		folder.Exists("out").Should().BeFalse();
	}

	/// <summary>
	/// Build takes the binding files of swim.json, and writes the dependencies of each target in its manifest. A problem of
	/// a binding file is at its line.
	/// </summary>
	[VerifyTest]
	public void BuildTakesTheBindingFilesAndWritesTheDependenciesOfSwimJson()
	{
		using var folder = new Scratch();
		folder.Write("src/Clamp.cs", "internal static class Clamp\n{\n\tpublic static int Of(int value) => Math.Clamp(value, 0, 9);\n}\n");
		folder.Write("bindings/math.json", """
			{
			  "M:System.Math.Clamp(System.Int32,System.Int32,System.Int32)": {
			    "ts": { "template": "Math.min(Math.max({0}, {1}), {2})" },
			    "dart": { "template": "math.min(math.max({0}, {1}), {2})", "import": "dart:math as math" },
			    "java": { "template": "Math.min(Math.max({0}, {1}), {2})" }
			  }
			}
			""");
		folder.Write("swim.json", """
			{
			  "units": [{ "name": "calc", "folders": ["src"] }],
			  "bindings": ["bindings/math.json"],
			  "targets": {
			    "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": { "tslib": "^2.8.1", "@acme/b": "1.x" } },
			    "dart": { "out": "out/dart", "name": "calc", "version": "1.0.0", "dependencies": { "meta": ">=1.15.0 <2.0.0" } },
			    "java": {
			      "out": "out/java", "package": "com.acme", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc",
			      "dependencies": { "org.jspecify:jspecify": "1.0.0", "com.acme:core": "[1.0,2.0)" }
			    }
			  }
			}
			""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Read("out/ts/src/calc/Clamp.ts").Should().Contain("return Math.min(Math.max(value, 0), 9);");
		folder.Read("out/dart/lib/src/calc/clamp.dart").Should().Contain("return math.min(math.max(value, 0), 9);");
		folder.Read("out/java/src/main/java/com/acme/calc/Clamp.java").Should().Contain("return Math.min(Math.max(value, 0), 9);");
		folder.Read("out/ts/package.json").Should().Contain("  },\n  \"dependencies\": {\n    \"@acme/b\": \"1.x\",\n    \"tslib\": \"^2.8.1\"\n  },\n  \"devDependencies\": {");
		folder.Read("out/dart/pubspec.yaml").Should().EndWith("  sdk: ^3.0.0\ndependencies:\n  meta: '>=1.15.0 <2.0.0'\n");
		folder.Read("out/java/pom.xml").Should().Contain("""
			  </properties>
			  <dependencies>
			    <dependency>
			      <groupId>com.acme</groupId>
			      <artifactId>core</artifactId>
			      <version>[1.0,2.0)</version>
			    </dependency>
			    <dependency>
			      <groupId>org.jspecify</groupId>
			      <artifactId>jspecify</artifactId>
			      <version>1.0.0</version>
			    </dependency>
			  </dependencies>
			  <build>
			""");

		folder.Write("bindings/math.json", "{\n  \"M:System.Math.Nope\": {}\n}\n");
		var (refused, _, problems) = folder.Swim("check");

		refused.Should().Be(1);
		problems.Should().Contain($"{Path.Combine(folder.Path, "bindings", "math.json")}:2: binding: M:System.Math.Nope matches no symbol of the compilation.");
	}

	[VerifyTest]
	public void SwimJsonThatIsNotJsonIsRefusedAtItsLine()
	{
		using var folder = new Scratch();
		folder.Write("swim.json", "{\n  \"units\": [\n    { \"name\": \"calc\", }\n  ]\n}\n");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().StartWith($"{folder.Config}:3: config: ");
	}

	[VerifyTest]
	public void AMissingSwimJsonIsRefused()
	{
		using var folder = new Scratch();

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(1);
		error.Should().Contain($"{folder.Config}:0: config: The file does not exist.");
	}

	[VerifyTest]
	public void BuildOfASwimJsonWithoutTargetsIsRefused()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }] }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(1);
		error.Should().Contain("swim.json lists no targets.");
	}

	[VerifyTest]
	public void TheJavaPackageIsTakenFromSwimJson()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/None.cs", None);
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "package": "com.acme" } } }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Read("out/java/com/acme/calc/None.java").Should().Contain("package com.acme.calc;\n\nimport com.acme.runtime.ArrayEmpty;");
		folder.Read("out/java/com/acme/calc/Calc.java").Should().Contain("package com.acme.calc;").And.NotContain("import ");
		folder.Read("out/java/com/acme/runtime/ArrayEmpty.java").Should().Contain("package com.acme.runtime;\n\npublic final class ArrayEmpty");
		folder.Exists("out/java/swim").Should().BeFalse();
	}

	[VerifyTest]
	public void TheJavaPackageIsSwimWhenSwimJsonGivesNone()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/None.cs", None);
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java" } } }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Read("out/java/swim/calc/Calc.java").Should().Contain("package swim.calc;");
		folder.Read("out/java/swim/runtime/ArrayEmpty.java").Should().Contain("package swim.runtime;");
	}

	[VerifyTest]
	[Row("java.util")]
	[Row("Com.acme")]
	[Row("com..acme")]
	[Row("com.class")]
	[Row("com.9lives")]
	[Row("")]
	public void AJavaPackageThatIsNotARootPackageIsRefused(string package)
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "java": { "out": "out/java", "package": "{{package}}" } } }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(1);
		error.Should().Contain($"config: The package {package} of the target java is not a root package");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	public void AFolderNamedPlatformIsSkippedWhenAUnitGivesNoExclude()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/Platform/Wide.cs", Wide);
		folder.Write("src/Deep/Platform/Wide2.cs", Wide.Replace("class Wide", "class Wide2", StringComparison.Ordinal));
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts" } } }""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Exists("out/ts/calc/Calc.ts").Should().BeTrue();
		folder.Exists("out/ts/calc/Wide.ts").Should().BeFalse();
	}

	[VerifyTest]
	public void AUnitsExcludeReplacesTheDefault()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("src/Generated/Wide.cs", Wide);
		folder.Write("src/Platform/Wide2.cs", Wide.Replace("class Wide", "class Wide2", StringComparison.Ordinal));
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"], "exclude": ["src/Generated/*.cs"] }] }""");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().Contain(Path.Combine("src", "Platform", "Wide2.cs"));
		error.Should().NotContain(Path.Combine("src", "Generated", "Wide.cs"));
	}

	[VerifyTest]
	public void AUnitTakesTypesFromTheUnitsItUsesInSwimJson()
	{
		using var folder = new Scratch();
		folder.Write("below/Below.cs", "internal static class Below\n{\n\tpublic static int One() => 1;\n}\n");
		folder.Write("above/Above.cs", "internal static class Above\n{\n\tpublic static int Two() => Below.One() + 1;\n}\n");
		folder.Write("swim.json", """
			{
			  "units": [
			    { "name": "below", "folders": ["below"] },
			    { "name": "above", "uses": ["below"], "folders": ["above"] }
			  ],
			  "targets": { "ts": { "out": "out/ts" } }
			}
			""");

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Read("out/ts/above/Above.ts").Should().Contain("import { Below } from '../below/Below.ts';");
	}

	[VerifyTest]
	public void BuildWithATargetThatIsNotOneIsRefused()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts" } } }""");

		var unknown = folder.Swim("build", "--target", "kotlin");
		var unlisted = folder.Swim("build", "--target", "java");

		unknown.Code.Should().Be(2);
		unknown.Error.Should().Contain("kotlin is not a target. The targets are ts, dart and java.");
		unlisted.Code.Should().Be(2);
		unlisted.Error.Should().Contain("lists no target java.");
		folder.Exists("out").Should().BeFalse();
	}

	[VerifyTest]
	[Row("")]
	[Row("make")]
	[Row("check --target ts")]
	[Row("build --config")]
	[Row("build --out x")]
	[Row("check --format json")]
	public void WrongArgumentsPrintTheUsage(string arguments)
	{
		var output = new StringWriter();
		var error = new StringWriter();

		var code = Command.Run(arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries), output, error);

		code.Should().Be(2);
		error.ToString().Should().StartWith("usage: swim build");
	}

	/// <summary>A folder of its own under the temporary folder, which holds a test's swim.json, sources and output.</summary>
	private sealed class Scratch : IDisposable
	{
		public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "inauguralswim-tests", Guid.NewGuid().ToString("N"));

		public string Config => System.IO.Path.Combine(Path, "swim.json");

		public void Write(string path, string text)
		{
			var full = System.IO.Path.Combine(Path, path);
			Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
			File.WriteAllText(full, text);
		}

		public bool Exists(string path) => File.Exists(System.IO.Path.Combine(Path, path)) || Directory.Exists(System.IO.Path.Combine(Path, path));

		public string Read(string path) => File.ReadAllText(System.IO.Path.Combine(Path, path));

		public string[] Files(string pattern) => Directory.Exists(Path) ? Directory.GetFiles(Path, pattern, SearchOption.AllDirectories) : [];

		public (int Code, string Output, string Error) Swim(params string[] arguments)
		{
			var output = new StringWriter();
			var error = new StringWriter();
			var code = Command.Run([.. arguments, "--config", Config], output, error);
			return (code, output.ToString(), error.ToString());
		}

		public void Dispose()
		{
			if (Directory.Exists(Path))
				Directory.Delete(Path, recursive: true);
		}
	}
}
