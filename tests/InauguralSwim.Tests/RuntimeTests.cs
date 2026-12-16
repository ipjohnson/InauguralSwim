namespace InauguralSwim.Tests;

/// <summary>
/// Holds the runtime of docs/runtime.md: the runtime is features, a target writes the file of each feature its units use
/// and of each feature those need, and nothing else, and a binding file may list features of its own with a folder of
/// their files per target, which its bindings name.
/// </summary>
public sealed class RuntimeTests
{
	private const string Plain = "internal static class Plain\n{\n\tpublic static int One() => 1;\n}\n";

	private const string Scratch =
		"internal static class Scratch\n{\n\tpublic static int Count(int size)\n\t{\n\t\tSpan<int> scratch = stackalloc int[size];\n\t\treturn scratch.Length;\n\t}\n}\n";

	private const string Text = "internal static class Text\n{\n\tpublic static int First(string text)\n\t{\n\t\tReadOnlySpan<char> units = text;\n\t\treturn units[0];\n\t}\n}\n";

	private const string Cube = "internal static class Sample\n{\n\tpublic static double Root(double value) => Math.Cbrt(value);\n}\n";

	private const string CubeBinding = """
		{
		  "features": {
		    "cube": { "needs": ["string_chars"] }
		  },
		  "featureFolder": "features",
		  "M:System.Math.Cbrt(System.Double)": {
		    "ts": { "template": "cbrt({0})", "feature": "cube" },
		    "dart": { "template": "cbrt({0})", "feature": "cube" },
		    "java": { "template": "Cube.cbrt({0})", "feature": "cube" }
		  }
		}
		""";

	private static readonly Dictionary<string, string> CubeFiles = new()
	{
		["ts/cube.ts"] = "export function cbrt(value: number): number {\n\treturn Math.cbrt(value);\n}\n",
		["dart/cube.dart"] = "import 'dart:math' as math;\n\ndouble cbrt(double value) => math.pow(value, 1 / 3).toDouble();\n",
		["java/Cube.java"] = "package swim.runtime;\n\npublic final class Cube {\n\tpublic static double cbrt(double value) {\n\t\treturn Math.cbrt(value);\n\t}\n}\n",
	};

	/// <summary>
	/// Each file of src/InauguralSwim/Runtime is the file of a feature of the manifest in one target or a C# source of a
	/// feature of C#, and each feature has one or the other.
	/// </summary>
	[VerifyTest]
	public void EachFileOfTheRuntimeIsAFeaturesFileOfTheManifest()
	{
		var resources = typeof(Target).Assembly.GetManifestResourceNames()
			.Where(name => name.StartsWith("runtime/", StringComparison.Ordinal) && name != "runtime/features.json")
			.Order(StringComparer.Ordinal);
		var files = Feature.BuiltIn.Values
			.SelectMany(feature => feature.Files.Keys.Select(target => "runtime/" + Target.ByName[target].FeatureFile(feature.Name))
				.Concat(feature.Sources.Select(source => "runtime/" + Path.GetFileName(source.Path))))
			.Order(StringComparer.Ordinal);

		resources.Should().Equal(files);
		Feature.BuiltIn.Keys.Should().Equal(
			[
				"array_empty",
				"array_copy",
				"string_chars",
				"stack_arena",
				"math_clamp",
				"string_builder",
				"string_from_chars",
				"exceptions",
				"string_trim",
				"string_split",
				"string_join",
				"int_parse",
				"double_parse",
				"math_round",
				"math_truncate",
				"math_scale_b",
				"math_fused_multiply_add",
				"number_compare",
				"string_compare_ordinal",
				"char_is_ascii",
				"array_sort",
				"array_index_of",
				"char_is_white_space",
				"span_index_of",
				"span_try_copy_to",
				"list_add_range",
				"list_reverse",
				"list_members",
				"dictionary_get",
				"dictionary_try_get_value",
				"dictionary_get_value_or_default",
				"dictionary_add",
				"dictionary_remove",
				"hash_set_add",
				"bit_converter",
				"generic_array",
				"list_spread",
				"throw_expression",
				"queue",
				"stack",
				"hash_code_combine",
				"value_keys",
				"invariant_case",
			]);
		foreach (var feature in Feature.BuiltIn.Values)
			(feature.Files.Count > 0 != feature.IsCSharp).Should().BeTrue(feature.Name);
	}

	/// <summary>
	/// A build whose C# uses no stackalloc writes no arena in any target, and one whose C# uses no feature writes no
	/// runtime. A build that uses stackalloc writes the arena in the targets that lower it to one, and Java writes a new array.
	/// </summary>
	[VerifyTest]
	public void TheArenaIsWrittenOnlyForABuildThatUsesStackalloc()
	{
		var plain = Transpile([Plain]);
		var text = Transpile([Text]);
		var scratch = Transpile([Scratch]);

		foreach (var result in new[] { plain, text, scratch })
			result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var target in Target.All)
		{
			Runtime(plain, target.Name).Should().BeEmpty(target.Name);
			Runtime(text, target.Name).Where(path => path.Contains("stack_arena", StringComparison.Ordinal)).Should().BeEmpty(target.Name);
		}

		Runtime(text, "ts").Should().Equal(["runtime/string_chars.ts"]);
		Runtime(text, "dart").Should().Equal(["runtime/string_chars.dart"]);
		Runtime(text, "java").Should().BeEmpty();
		Runtime(scratch, "ts").Should().Equal(["runtime/stack_arena.ts"]);
		Runtime(scratch, "dart").Should().Equal(["runtime/stack_arena.dart"]);
		Runtime(scratch, "java").Should().BeEmpty();
		scratch.Files["ts"]["runtime/stack_arena.ts"].Should().Contain("export const stackArena = /* @__PURE__ */ new StackArena();");
		scratch.Files["java"]["swim/code/Scratch.java"].Should().Contain("int[] scratch_a = new int[scratch_n];");
	}

	/// <summary>
	/// A feature of a binding file is written in each target that its folder has a file for, with the features it needs,
	/// in the runtime's folder, and a file that calls its binding imports it. Java writes it in the runtime's package under
	/// the root package.
	/// </summary>
	[VerifyTest]
	public void AFeatureOfABindingFileIsWrittenWithTheFeaturesItNeeds()
	{
		var result = Transpiler.Run(
			[new Unit("code", [], [new SourceFile("Sample.cs", Cube)])],
			[new TypeScriptTarget(), new DartTarget(), new JavaTarget("com.acme")],
			[new BindingFile("bindings.json", CubeBinding, CubeFiles)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Runtime(result, "ts").Should().Equal(["runtime/cube.ts", "runtime/string_chars.ts"]);
		Runtime(result, "dart").Should().Equal(["runtime/cube.dart", "runtime/string_chars.dart"]);
		Runtime(result, "java").Should().Equal(["com/acme/runtime/Cube.java"]);
		result.Files["ts"]["runtime/cube.ts"].Should().Be(CubeFiles["ts/cube.ts"]);
		result.Files["java"]["com/acme/runtime/Cube.java"].Should().Be(CubeFiles["java/Cube.java"].Replace("package swim.runtime;", "package com.acme.runtime;", StringComparison.Ordinal));
		Imports(result.Files["ts"]["code/Sample.ts"]).Should().Equal(["import { cbrt } from '../runtime/cube.ts';"]);
		result.Files["ts"]["code/Sample.ts"].Should().Contain("return cbrt(value);");
		Imports(result.Files["dart"]["code.dart"]).Should().Equal(["import 'runtime/cube.dart';"]);
		Imports(result.Files["java"]["com/acme/code/Sample.java"]).Should().Equal(["import com.acme.runtime.Cube;"]);
		result.Files["java"]["com/acme/code/Sample.java"].Should().Contain("return Cube.cbrt(value);");
	}

	/// <summary>
	/// A TypeScript file imports the names of a feature that the template of a binding or the type of a bound type writes,
	/// and a name the feature exports as a type is imported as one. A target whose binding names no feature writes none.
	/// </summary>
	[VerifyTest]
	public void TypeScriptImportsTheNamesOfAFeatureThatABindingWrites()
	{
		var binding = """
			{
			  "features": { "builder": {} },
			  "featureFolder": "features",
			  "T:System.Text.StringBuilder": {
			    "ts": { "type": "Builder", "feature": "builder" },
			    "dart": { "type": "StringBuffer" },
			    "java": { "type": "StringBuilder" }
			  },
			  "M:System.Text.StringBuilder.#ctor": {
			    "ts": { "template": "newBuilder()", "feature": "builder" },
			    "dart": { "template": "StringBuffer()" },
			    "java": { "template": "new StringBuilder()" }
			  }
			}
			""";
		var files = new Dictionary<string, string>
		{
			["ts/builder.ts"] = "export type Builder = string[];\n\nexport function newBuilder(): Builder {\n\treturn [];\n}\n\nexport const unused = 1;\n",
		};
		var made = "internal static class Maker\n{\n\tpublic static System.Text.StringBuilder Make() => new System.Text.StringBuilder();\n}\n";
		var held = "internal static class Holder\n{\n\tpublic static int Use(System.Text.StringBuilder text) => 1;\n}\n";

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Maker.cs", made), new SourceFile("Holder.cs", held)])], Target.All, [new BindingFile("b.json", binding, files)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Imports(result.Files["ts"]["code/Maker.ts"]).Should().Equal(["import { newBuilder, type Builder } from '../runtime/builder.ts';"]);
		Imports(result.Files["ts"]["code/Holder.ts"]).Should().Equal(["import { type Builder } from '../runtime/builder.ts';"]);
		Runtime(result, "ts").Should().Equal(["runtime/builder.ts"]);
		Runtime(result, "dart").Should().BeEmpty();
		Runtime(result, "java").Should().BeEmpty();
	}

	/// <summary>Each problem of a feature has the rule binding, at the line of the feature, of the folder or of the binding's target.</summary>
	[VerifyTest]
	[RowSource(nameof(BrokenFeatures))]
	public void AProblemOfAFeatureIsRefusedAtItsLineWithTheRuleBinding(string json, int line, string text)
	{
		var files = new Dictionary<string, string>(CubeFiles);

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", Cube)])], Target.All, [new BindingFile("bindings.json", json + "\n", files)]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Contain(new Problem("bindings.json", line, "binding", text), $"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Json, int Line, string Text)[] BrokenFeatures =
	[
		("""
			{
			  "features": { "cube": {} }
			}
			""", 2, "The binding file lists features and has no featureFolder, which holds their files."),
		("""
			{
			  "featureFolder": "features"
			}
			""", 2, "The binding file has a featureFolder and lists no features."),
		("""
			{
			  "features": { "cube": {} },
			  "featureFolder": 1
			}
			""", 3, "The featureFolder of the binding file is a string, the path of a folder relative to the file."),
		("""
			{
			  "features": [],
			  "featureFolder": "features"
			}
			""", 2, "The features are an object with an entry for each feature, which has the key needs."),
		("""
			{
			  "features": {
			    "Cube": {}
			  },
			  "featureFolder": "features"
			}
			""", 3, "The feature Cube is not a feature's name: lower case letters, digits and _, starting with a letter."),
		("""
			{
			  "features": {
			    "cube": { "needs": "string_chars" }
			  },
			  "featureFolder": "features"
			}
			""", 3, "The needs of the feature cube are an array of the names of features."),
		("""
			{
			  "features": {
			    "cube": { "uses": [] }
			  },
			  "featureFolder": "features"
			}
			""", 3, "The feature cube has the key uses, which it does not take. Its key is needs."),
		("""
			{
			  "features": {
			    "cube": {},
			    "square": {}
			  },
			  "featureFolder": "features"
			}
			""", 4, "The feature square has no file in the featureFolder features: ts/square.ts, dart/square.dart, java/Square.java."),
		("""
			{
			  "features": {
			    "cube": { "needs": ["square"] }
			  },
			  "featureFolder": "features"
			}
			""", 3, "The feature cube needs square, which is not a feature of the runtime or of a binding file."),
		("""
			{
			  "features": {
			    "cube": {},
			    "stack_arena": {}
			  },
			  "featureFolder": "features"
			}
			""", 4, "The feature stack_arena is a feature of InauguralSwim's runtime."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "cbrt({0})", "feature": "square" },
			    "dart": { "template": "cbrt({0})" },
			    "java": { "template": "Math.cbrt({0})" }
			  }
			}
			""", 3,
			"The binding of M:System.Math.Cbrt(System.Double) for ts needs the feature square, which is not a feature of the runtime or of a binding file."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "Math.cbrt({0})" },
			    "dart": { "template": "cbrt({0})" },
			    "java": { "template": "Math.cbrt({0})", "feature": "string_chars" }
			  }
			}
			""", 5, "The binding of M:System.Math.Cbrt(System.Double) for java needs the feature string_chars, which has no file for java."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "Math.cbrt({0})", "feature": 1 }
			  }
			}
			""", 3, "The key feature of the binding of M:System.Math.Cbrt(System.Double) for ts is a string."),
	];

	/// <summary>A file of the feature folder that is no feature's, and a Java file that does not declare swim.runtime, are refused.</summary>
	[VerifyTest]
	public void TheFeatureFolderHoldsOnlyTheFilesOfItsFeatures()
	{
		var files = new Dictionary<string, string>(CubeFiles)
		{
			["ts/Cube.ts"] = "export const typo = 1;\n",
			["java/Cube.java"] = "package com.acme.runtime;\n\npublic final class Cube {\n}\n",
		};

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", Cube)])], Target.All, [new BindingFile("bindings.json", CubeBinding, files)]);

		result.Problems.Should().Equal([
			new Problem("bindings.json", 3, "binding", "The file Cube.java of the feature cube for java does not declare package swim.runtime;"),
			new Problem("bindings.json", 5, "binding", "The file ts/Cube.ts of the featureFolder features is not the file of a feature the binding file lists, as ts/name.ts, dart/name.dart and java/Name.java are of the feature name."),
		]);
	}

	/// <summary>A feature that two binding files list is refused at the second.</summary>
	[VerifyTest]
	public void AFeatureThatTwoBindingFilesListIsRefusedAtTheSecond()
	{
		var other = "{\n  \"features\": {\n    \"cube\": {}\n  },\n  \"featureFolder\": \"features\"\n}\n";

		var result = Transpiler.Run(
			[new Unit("code", [], [new SourceFile("Sample.cs", Cube)])],
			Target.All,
			[new BindingFile("a.json", CubeBinding, CubeFiles), new BindingFile("b.json", other, CubeFiles)]);

		result.Problems.Should().Equal([new Problem("b.json", 3, "binding", "The feature cube is listed in a.json at line 3 too.")]);
	}

	/// <summary>The feature folder is read from the disk, relative to the binding file, when the files are not given.</summary>
	[VerifyTest]
	public void TheFeatureFolderIsReadRelativeToTheBindingFile()
	{
		var folder = Path.Combine(Path.GetTempPath(), "inauguralswim-tests", Guid.NewGuid().ToString("N"));
		try
		{
			foreach (var (path, text) in CubeFiles)
			{
				var full = Path.Combine(folder, "bindings", "features", path);
				Directory.CreateDirectory(Path.GetDirectoryName(full)!);
				File.WriteAllText(full, text);
			}

			var file = Path.Combine(folder, "bindings", "cube.json");
			var missing = Path.Combine(folder, "missing.json");
			File.WriteAllText(file, CubeBinding);
			var unit = new Unit("code", [], [new SourceFile("Sample.cs", Cube)]);

			var read = Transpiler.Run([unit], Target.All, [new BindingFile(file, CubeBinding)]);
			var absent = Transpiler.Run([unit], Target.All, [new BindingFile(missing, CubeBinding)]);

			read.Problems.Should().BeEmpty($"{string.Join('\n', read.Problems)}");
			read.Files["ts"]["runtime/cube.ts"].Should().Be(CubeFiles["ts/cube.ts"]);
			absent.Problems.Should().Contain(new Problem(missing, 5, "binding", "The featureFolder features of the binding file does not exist."));
		}
		finally
		{
			if (Directory.Exists(folder))
				Directory.Delete(folder, recursive: true);
		}
	}

	private static TranspileResult Transpile(IReadOnlyList<string> sources) =>
		Transpiler.Run([new Unit("code", [], [.. sources.Select((source, index) => new SourceFile($"Source{index}.cs", source))])], Target.All);

	/// <summary>The paths of a target's files in a runtime folder, in order.</summary>
	private static string[] Runtime(TranspileResult result, string target) =>
		[.. result.Files[target].Keys.Where(path => path.Contains("runtime/", StringComparison.Ordinal)).Order(StringComparer.Ordinal)];

	private static string[] Imports(string file) => [.. file.Split('\n').Where(line => line.StartsWith("import ", StringComparison.Ordinal))];
}
