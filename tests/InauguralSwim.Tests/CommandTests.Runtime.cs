using InauguralSwim.Cli;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the runtime flag of docs/config.md and docs/runtime.md: a target's runtime is vendored or published, swim runtime
/// writes a target's runtime package, and swim check warns of a public member whose signature names a type of the
/// vendored runtime.
/// </summary>
public sealed partial class CommandTests
{
	// The targets of a build, with <build>, <ts>, <dart> and <java> in place of its folder and of each target's runtime keys.
	private const string Packages = """
		"ts": { "out": "out/<build>/ts", "name": "@acme/calc", "version": "1.0.0", "dependencies": { "tslib": "^2.8.1" }<ts> },
		    "dart": { "out": "out/<build>/dart", "name": "acme_calc", "version": "1.0.0"<dart> },
		    "java": { "out": "out/<build>/java", "package": "com.acme", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc"<java> }
		""";

	private const string PublishedTs = """, "runtime": "published", "runtimePackage": { "name": "@acme/runtime", "version": "^2.0.0" }""";

	private const string PublishedDart = """, "runtime": "published", "runtimePackage": { "name": "acme_runtime", "version": "^2.0.0" }""";

	private const string PublishedJava = """, "runtime": "published", "runtimePackage": { "groupId": "com.acme", "artifactId": "runtime", "version": "2.0" }""";

	// A binding of StringBuilder whose type in TypeScript is Builder of the feature builder.
	private const string BuilderBinding = """
		{
		  "features": { "builder": {} },
		  "featureFolder": "features",
		  "T:System.Text.StringBuilder": {
		    "ts": { "type": "Builder", "feature": "builder" },
		    "dart": { "type": "StringBuffer" },
		    "java": { "type": "StringBuilder" }
		  }
		}
		""";

	private const string Holder = """
		using System.Text;

		internal sealed class Holder
		{
			private readonly StringBuilder? _kept;

			public Holder(StringBuilder text)
			{
				_kept = text;
			}

			public StringBuilder? Text { get; set; }

			public static int Use(StringBuilder text) => 1;

			private static int Hidden(StringBuilder text) => Hidden(text);
		}

		""";

	/// <summary>
	/// With the runtime published, a target writes no runtime file, its files import the features from the runtime package,
	/// and its manifest depends on the runtime package with the dependencies of swim.json.
	/// </summary>
	[VerifyTest]
	public void BuildWithTheRuntimePublishedWritesNoRuntimeAndDependsOnTheRuntimePackage()
	{
		using var folder = new Scratch();
		folder.Write("src/None.cs", None);
		folder.Write("swim.json", Swim("published", PublishedTs, PublishedDart, PublishedJava));

		var (code, _, error) = folder.Swim("build");

		code.Should().Be(0, error);
		folder.Files("*").Where(path => path.Contains($"{Path.DirectorySeparatorChar}runtime{Path.DirectorySeparatorChar}", StringComparison.Ordinal)).Should().BeEmpty();
		folder.Read("out/published/ts/src/calc/None.ts").Should().Contain("import { emptyI32 } from '@acme/runtime/array_empty';");
		folder.Read("out/published/ts/package.json").Should().Contain("  \"dependencies\": {\n    \"@acme/runtime\": \"^2.0.0\",\n    \"tslib\": \"^2.8.1\"\n  },");
		folder.Read("out/published/dart/lib/calc.dart").Should().Contain("import 'package:acme_runtime/array_empty.dart';");
		folder.Read("out/published/dart/pubspec.yaml").Should().EndWith("dependencies:\n  acme_runtime: '^2.0.0'\n");
		folder.Read("out/published/java/src/main/java/com/acme/calc/None.java").Should().Contain("import swim.runtime.ArrayEmpty;");
		folder.Read("out/published/java/pom.xml").Should().Contain("""
			  <dependencies>
			    <dependency>
			      <groupId>com.acme</groupId>
			      <artifactId>runtime</artifactId>
			      <version>2.0</version>
			    </dependency>
			  </dependencies>
			""");
	}

	/// <summary>
	/// Switching each target from vendored to published and back changes only the imports, the manifests and the runtime's
	/// files, and the second vendored build is the first.
	/// </summary>
	[VerifyTest]
	public void SwitchingTheRuntimeToPublishedAndBackChangesOnlyImportsManifestsAndRuntimeFiles()
	{
		using var folder = new Scratch();
		folder.Write("src/None.cs", None);
		folder.Write("src/Calc.cs", Calc);

		folder.Write("swim.json", Swim("first", "", "", ""));
		folder.Swim("build").Code.Should().Be(0);
		folder.Write("swim.json", Swim("published", PublishedTs, PublishedDart, PublishedJava));
		folder.Swim("build").Code.Should().Be(0);
		folder.Write("swim.json", Swim("second", """, "runtime": "vendored" """, "", ""));
		folder.Swim("build").Code.Should().Be(0);

		foreach (var (target, runtime) in new[] { ("ts", "@acme/runtime"), ("dart", "acme_runtime"), ("java", "<artifactId>runtime</artifactId>") })
		{
			var first = Output(folder, "first", target);
			RuntimeModes.ShouldDifferOnlyInTheRuntime(first, Output(folder, "published", target), runtime);
			Output(folder, "second", target).Should().Equal(first, target);
		}
	}

	[VerifyTest]
	[RowSource(nameof(RefusedRuntimeKeys))]
	public void ARuntimeOfSwimJsonIsRefusedWithWhatItDoesNotTake(string keys, string text)
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "dependencies": { "tslib": "^2.8.1" }, {{keys}} } } }""");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().Contain($"{folder.Config}:0: config: {text}");
	}

	public static readonly (string Keys, string Text)[] RefusedRuntimeKeys =
	[
		(""" "runtime": "shared" """, "The runtime shared of the target ts is not vendored or published."),
		(""" "runtime": 1 """, "The key runtime of the target ts is a string."),
		(""" "runtimePackage": { "name": "acme", "version": "1.0.0" } """,
			"The target ts has a runtimePackage and its runtime is vendored. A runtimePackage goes with the runtime published."),
		(""" "runtime": "published" """,
			"The target ts has the runtime published and no runtimePackage, which gives the runtime package that its files import."),
		(Published(""" "acme" """), "The key runtimePackage of the target ts is an object with the keys name and version."),
		(Published("""{ "name": "acme" }"""), "The runtimePackage of the target ts has no version."),
		(Published("""{ "name": "acme", "version": 2 }"""), "The key version of the runtimePackage of the target ts is a string."),
		(Published("""{ "name": "acme", "version": "1.0.0", "groupId": "a" }"""),
			"The runtimePackage of the target ts has the key groupId, which it does not take. Its keys are name and version."),
		(Published("""{ "name": "Acme", "version": "1.0.0" }"""), "The runtime package Acme of the target ts is not an npm package name"),
		(Published("""{ "name": "acme", "version": "" }"""), "The version of the runtime package acme of the target ts is empty"),
		(Published("""{ "name": "tslib", "version": "1.0.0" }"""), "The runtime package tslib of the target ts is one of its dependencies too."),
	];

	/// <summary>The keys of a target whose runtime is published in <paramref name="runtimePackage"/>.</summary>
	private static string Published(string runtimePackage) => $$""" "runtime": "published", "runtimePackage": {{runtimePackage}} """;

	[VerifyTest]
	[Row("""{ "ts": { "out": "out/ts", "runtime": "published", "runtimePackage": { "name": "acme", "version": "1.0.0" } } }""", "The target ts has the runtime published and no name.")]
	[Row("""{ "dart": { "out": "out/dart", "name": "calc", "version": "1.0.0", "runtime": "published", "runtimePackage": { "name": "acme-runtime", "version": "^1.0.0" } } }""", "The runtime package acme-runtime of the target dart is not a Dart package name")]
	[Row("""{ "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc", "runtime": "published", "runtimePackage": { "name": "runtime", "version": "1.0" } } }""", "The runtimePackage of the target java has the key name, which it does not take. Its keys are groupId, artifactId and version.")]
	[Row("""{ "java": { "out": "out/java", "name": "Calc", "version": "1.0", "groupId": "com.acme", "artifactId": "calc", "runtime": "published", "runtimePackage": { "groupId": "com.acme", "artifactId": "runtime", "version": "1 0" } } }""", "The version 1 0 of the runtime package com.acme:runtime of the target java is not a Maven version or range")]
	public void ARuntimeOfATargetIsRefusedWithWhatItDoesNotTake(string targets, string text)
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("swim.json", $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": {{targets}} }""");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().Contain($"{folder.Config}:0: config: {text}");
	}

	/// <summary>
	/// swim runtime writes every feature of a target, a file each, with the manifest of the runtime package, whose name and
	/// version are InauguralSwim's when it is given none. TypeScript exports each feature as a subpath and has no side
	/// effects, and Java keeps the package swim.runtime.
	/// </summary>
	[VerifyTest]
	public void RuntimeWritesEveryFeatureOfATargetWithItsManifest()
	{
		using var folder = new Scratch();
		var output = new StringWriter();
		var error = new StringWriter();

		foreach (var target in Target.All)
			Command.Run(["runtime", "--target", target.Name, "--out", Path.Combine(folder.Path, target.Name)], output, error).Should().Be(0, error.ToString());

		var version = Transpiler.Version;
		folder.Files("*.ts").Select(path => Path.GetRelativePath(folder.Path, path).Replace('\\', '/')).Order(StringComparer.Ordinal).Should().Equal(
			[
				"ts/src/array_copy.ts",
				"ts/src/array_empty.ts",
				"ts/src/array_index_of.ts",
				"ts/src/array_sort.ts",
				"ts/src/bit_converter.ts",
				"ts/src/char_is_ascii.ts",
				"ts/src/char_is_white_space.ts",
				"ts/src/dictionary_add.ts",
				"ts/src/dictionary_get.ts",
				"ts/src/dictionary_get_value_or_default.ts",
				"ts/src/dictionary_try_get_value.ts",
				"ts/src/double_parse.ts",
				"ts/src/exceptions.ts",
				"ts/src/hash_code_combine.ts",
				"ts/src/hash_set_add.ts",
				"ts/src/int_parse.ts",
				"ts/src/invariant_case.ts",
				"ts/src/list_add_range.ts",
				"ts/src/list_members.ts",
				"ts/src/math_clamp.ts",
				"ts/src/math_fused_multiply_add.ts",
				"ts/src/math_round.ts",
				"ts/src/math_scale_b.ts",
				"ts/src/math_truncate.ts",
				"ts/src/number_compare.ts",
				"ts/src/queue.ts",
				"ts/src/span_index_of.ts",
				"ts/src/span_try_copy_to.ts",
				"ts/src/stack.ts",
				"ts/src/stack_arena.ts",
				"ts/src/string_builder.ts",
				"ts/src/string_chars.ts",
				"ts/src/string_compare_ordinal.ts",
				"ts/src/string_from_chars.ts",
				"ts/src/string_join.ts",
				"ts/src/string_split.ts",
				"ts/src/string_trim.ts",
				"ts/src/value_keys.ts",
			]);
		folder.Read("ts/package.json").Should().StartWith($$"""
			{
			  "name": "inauguralswim-runtime",
			  "version": "{{version}}",
			  "type": "module",
			  "sideEffects": false,
			  "exports": {
			    "./array_copy": {
			      "types": "./dist/array_copy.d.ts",
			      "default": "./dist/array_copy.js"
			    },
			    "./array_empty": {
			""");
		folder.Read("ts/package.json").Should().Contain("\"./string_chars\": {");
		folder.Read("ts/package.json").Should().NotContain("\"dependencies\"");
		folder.Read("ts/tsconfig.json").Should().Contain("\"rootDir\": \"src\"");
		folder.Read("ts/src/array_empty.ts").Should().Be(Feature.BuiltIn["array_empty"].Files["ts"]);
		folder.Files("*.dart").Select(path => Path.GetRelativePath(folder.Path, path).Replace('\\', '/')).Order(StringComparer.Ordinal).Should().Equal(
			[
				"dart/lib/array_empty.dart",
				"dart/lib/array_index_of.dart",
				"dart/lib/array_sort.dart",
				"dart/lib/bit_converter.dart",
				"dart/lib/char_is_ascii.dart",
				"dart/lib/char_is_white_space.dart",
				"dart/lib/dictionary_add.dart",
				"dart/lib/dictionary_get.dart",
				"dart/lib/dictionary_get_value_or_default.dart",
				"dart/lib/dictionary_remove.dart",
				"dart/lib/dictionary_try_get_value.dart",
				"dart/lib/double_parse.dart",
				"dart/lib/exceptions.dart",
				"dart/lib/hash_code_combine.dart",
				"dart/lib/int_parse.dart",
				"dart/lib/invariant_case.dart",
				"dart/lib/list_add_range.dart",
				"dart/lib/list_members.dart",
				"dart/lib/list_reverse.dart",
				"dart/lib/math_clamp.dart",
				"dart/lib/math_fused_multiply_add.dart",
				"dart/lib/math_round.dart",
				"dart/lib/math_scale_b.dart",
				"dart/lib/math_truncate.dart",
				"dart/lib/number_compare.dart",
				"dart/lib/queue.dart",
				"dart/lib/span_index_of.dart",
				"dart/lib/span_try_copy_to.dart",
				"dart/lib/stack.dart",
				"dart/lib/stack_arena.dart",
				"dart/lib/string_chars.dart",
				"dart/lib/string_compare_ordinal.dart",
				"dart/lib/string_join.dart",
				"dart/lib/string_split.dart",
				"dart/lib/string_trim.dart",
			]);
		folder.Read("dart/pubspec.yaml").Should().Contain($"name: inauguralswim_runtime\nversion: {version}\n");
		folder.Files("*.java").Select(path => Path.GetRelativePath(folder.Path, path).Replace('\\', '/')).Order(StringComparer.Ordinal).Should().Equal(
			[
				"java/src/main/java/swim/runtime/ArrayEmpty.java",
				"java/src/main/java/swim/runtime/ArrayIndexOf.java",
				"java/src/main/java/swim/runtime/ArraySort.java",
				"java/src/main/java/swim/runtime/CharIsAscii.java",
				"java/src/main/java/swim/runtime/CharIsWhiteSpace.java",
				"java/src/main/java/swim/runtime/DictionaryAdd.java",
				"java/src/main/java/swim/runtime/DictionaryGet.java",
				"java/src/main/java/swim/runtime/DictionaryTryGetValue.java",
				"java/src/main/java/swim/runtime/DoubleParse.java",
				"java/src/main/java/swim/runtime/GenericArray.java",
				"java/src/main/java/swim/runtime/HashCodeCombine.java",
				"java/src/main/java/swim/runtime/IntParse.java",
				"java/src/main/java/swim/runtime/InvariantCase.java",
				"java/src/main/java/swim/runtime/ListMembers.java",
				"java/src/main/java/swim/runtime/ListSpread.java",
				"java/src/main/java/swim/runtime/MathClamp.java",
				"java/src/main/java/swim/runtime/MathFusedMultiplyAdd.java",
				"java/src/main/java/swim/runtime/MathRound.java",
				"java/src/main/java/swim/runtime/MathScaleB.java",
				"java/src/main/java/swim/runtime/MathTruncate.java",
				"java/src/main/java/swim/runtime/NumberCompare.java",
				"java/src/main/java/swim/runtime/Queue.java",
				"java/src/main/java/swim/runtime/SpanIndexOf.java",
				"java/src/main/java/swim/runtime/SpanTryCopyTo.java",
				"java/src/main/java/swim/runtime/Stack.java",
				"java/src/main/java/swim/runtime/StringCompareOrdinal.java",
				"java/src/main/java/swim/runtime/StringJoin.java",
				"java/src/main/java/swim/runtime/StringSplit.java",
				"java/src/main/java/swim/runtime/StringTrim.java",
				"java/src/main/java/swim/runtime/ThrowExpression.java",
			]);
		folder.Read("java/src/main/java/swim/runtime/MathClamp.java").Should().Contain("package swim.runtime;\n");
		folder.Read("ts/package.json").Should().Contain("\"./math_clamp\": {");
		folder.Read("java/src/main/java/swim/runtime/ArrayEmpty.java").Should().Contain("package swim.runtime;");
		folder.Read("java/pom.xml").Should().Contain($"<groupId>inauguralswim</groupId>\n  <artifactId>inauguralswim-runtime</artifactId>\n  <version>{version}</version>");
		output.ToString().Should().Contain(Path.Combine(folder.Path, "java", "pom.xml"));
	}

	/// <summary>swim runtime takes the name and the version of the package, and with --config the features of its binding files.</summary>
	[VerifyTest]
	public void RuntimeTakesTheNameTheVersionAndTheFeaturesOfTheBindingFiles()
	{
		using var folder = new Scratch();
		folder.Write("src/Calc.cs", Calc);
		folder.Write("bindings/builder.json", BuilderBinding);
		folder.Write("bindings/features/ts/builder.ts", "export type Builder = string[];\n");
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "bindings": ["bindings/builder.json"] }""");

		var (code, _, error) = folder.Swim("runtime", "--target", "ts", "--out", Path.Combine(folder.Path, "ts"), "--name", "@acme/runtime", "--version", "2.1.0");
		var (javaCode, _, javaError) = folder.Swim("runtime", "--target", "java", "--out", Path.Combine(folder.Path, "java"), "--name", "com.acme:runtime", "--version", "2.1");

		code.Should().Be(0, error);
		folder.Read("ts/src/builder.ts").Should().Be("export type Builder = string[];\n");
		folder.Read("ts/package.json").Should().StartWith("{\n  \"name\": \"@acme/runtime\",\n  \"version\": \"2.1.0\",");
		folder.Read("ts/package.json").Should().Contain("\"./builder\": {");
		javaCode.Should().Be(0, javaError);
		folder.Read("java/pom.xml").Should().Contain("<groupId>com.acme</groupId>\n  <artifactId>runtime</artifactId>\n  <version>2.1</version>");
		folder.Exists("java/src/main/java/swim/runtime/Builder.java").Should().BeFalse();
	}

	[VerifyTest]
	[Row("runtime --out x", "usage: swim build")]
	[Row("runtime --target ts", "usage: swim build")]
	[Row("runtime --target ts --out x --out y", "usage: swim build")]
	[Row("runtime --target ts --out x --format msbuild", "usage: swim build")]
	[Row("runtime --target kotlin --out x", "kotlin is not a target. The targets are ts, dart and java.")]
	[Row("runtime --target ts --out x --name Runtime", "The name Runtime of the runtime package for ts is not an npm package name")]
	[Row("runtime --target dart --out x --version 1.0", "The version 1.0 of the runtime package for dart is not a semantic version, such as 1.2.0.")]
	[Row("runtime --target java --out x --name runtime", "The name runtime of the runtime package for java is not groupId:artifactId")]
	public void RuntimeWithWrongArgumentsWritesNothing(string arguments, string text)
	{
		using var folder = new Scratch();
		var output = new StringWriter();
		var error = new StringWriter();
		var split = arguments.Split(' ').Select(argument => argument is "x" or "y" ? Path.Combine(folder.Path, argument) : argument).ToArray();

		var code = Command.Run(split, output, error);

		code.Should().Be(2);
		error.ToString().Should().StartWith(text);
		folder.Exists("").Should().BeFalse();
	}

	/// <summary>
	/// Under the runtime vendored, swim check warns of each public member whose signature names a type of a feature of the
	/// runtime, at its line, and exits with 0. A private member, and a target whose runtime is published, are not warned of.
	/// </summary>
	[VerifyTest]
	public void CheckWarnsOfAPublicMemberThatNamesATypeOfTheVendoredRuntime()
	{
		using var folder = new Scratch();
		folder.Write("src/Holder.cs", Holder);
		folder.Write("bindings/builder.json", BuilderBinding);
		folder.Write("bindings/features/ts/builder.ts", "export type Builder = string[];\n");
		folder.Write("swim.json", """
			{
			  "units": [{ "name": "calc", "folders": ["src"] }],
			  "bindings": ["bindings/builder.json"],
			  "targets": { "ts": { "out": "out/ts" }, "dart": { "out": "out/dart" }, "java": { "out": "out/java" } }
			}
			""");
		var file = Path.Combine(folder.Path, "src", "Holder.cs");
		var text = "is public and its signature names Builder, a type of the feature builder of the runtime of ts. A library built separately holds a different copy of that type, which it does not take. With the runtime published, the libraries share the runtime package and its types.";

		var (code, output, error) = folder.Swim("check");
		var msbuild = folder.Swim("check", "--format", "msbuild");
		var build = folder.Swim("build");

		code.Should().Be(0, error);
		output.Should().BeEmpty();
		error.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Should().Equal([
			$"{file}:7: warning: runtime: The constructor of Holder {text}",
			$"{file}:12: warning: runtime: Holder.text {text}",
			$"{file}:14: warning: runtime: Holder.Use {text}",
		]);
		msbuild.Code.Should().Be(0);
		msbuild.Error.Should().StartWith($"{file}(7): warning SWIMruntime: The constructor of Holder {text}");
		build.Code.Should().Be(0);
		build.Error.Should().Contain($"{file}:14: warning: runtime: Holder.Use");
		folder.Exists("out/ts/runtime/builder.ts").Should().BeTrue();

		folder.Write("swim.json", """
			{
			  "units": [{ "name": "calc", "folders": ["src"] }],
			  "bindings": ["bindings/builder.json"],
			  "targets": { "ts": { "out": "out/ts", "name": "calc", "version": "1.0.0", "runtime": "published", "runtimePackage": { "name": "acme-runtime", "version": "1.0.0" } } }
			}
			""");
		var published = folder.Swim("check");

		published.Code.Should().Be(0);
		published.Error.Should().BeEmpty();
	}

	/// <summary>A run with a problem prints the problem and no warning.</summary>
	[VerifyTest]
	public void CheckWithAProblemPrintsNoWarning()
	{
		using var folder = new Scratch();
		folder.Write("src/Holder.cs", Holder);
		folder.Write("src/Wide.cs", Wide);
		folder.Write("bindings/builder.json", BuilderBinding);
		folder.Write("bindings/features/ts/builder.ts", "export type Builder = string[];\n");
		folder.Write("swim.json", """{ "units": [{ "name": "calc", "folders": ["src"] }], "bindings": ["bindings/builder.json"], "targets": { "ts": { "out": "out/ts" } } }""");

		var (code, _, error) = folder.Swim("check");

		code.Should().Be(1);
		error.Should().Contain("type: The type ulong has no lowering.");
		error.Should().NotContain("warning");
	}

	/// <summary>The swim.json of the units calc in src, which writes each target as a package in out/<paramref name="build"/> with its runtime's keys.</summary>
	private static string Swim(string build, string ts, string dart, string java)
	{
		var targets = Packages.Replace("<build>", build, StringComparison.Ordinal).Replace("<ts>", ts, StringComparison.Ordinal)
			.Replace("<dart>", dart, StringComparison.Ordinal).Replace("<java>", java, StringComparison.Ordinal);
		return $$"""{ "units": [{ "name": "calc", "folders": ["src"] }], "targets": { {{targets}} } }""";
	}

	/// <summary>The files a build wrote of a target, by the path under its out folder, written with /.</summary>
	private static Dictionary<string, string> Output(Scratch folder, string build, string target)
	{
		var root = Path.Combine(folder.Path, "out", build, target);
		return Directory.GetFiles(root, "*", SearchOption.AllDirectories)
			.ToDictionary(path => Path.GetRelativePath(root, path).Replace('\\', '/'), File.ReadAllText, StringComparer.Ordinal);
	}
}
