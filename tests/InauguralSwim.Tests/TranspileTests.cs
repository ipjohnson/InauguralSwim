using System.Diagnostics;
using System.Text.RegularExpressions;
using InauguralSwim.Tests.Helpers;
using InauguralSwim.Tests.Probe;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the transpiler of docs/subset.md: the subset's sources lower without a problem, a construct outside the subset
/// is refused with its line and rule, and the TypeScript, Dart and Java it writes give .NET's results. The sources are
/// the three units of the tests' swim.json, one over the other: helpers, samples and probe. Its Java package is
/// example.swim, and it names a package in each target: swim-example, swim_example and the Maven artifact
/// example.swim:swim-example.
/// </summary>
public sealed partial class TranspileTests
{
	private const string TypeScriptMain = """
		import { Probes } from './src/probe.ts';

		for (let i = 0; i < Probes.Count; i++) {
			console.log(`${Probes.name(i)} ${Probes.run(i)}`);
		}

		""";

	// A module that imports the built package by its name, which its package.json exports.
	private const string TypeScriptPackageMain = """
		import { Probes } from 'swim-example/probe';

		for (let i = 0; i < Probes.Count; i++) {
			console.log(`${Probes.name(i)} ${Probes.run(i)}`);
		}

		""";

	/// <summary>The version of esbuild that bundles the TypeScript of a test.</summary>
	private const string EsbuildVersion = "0.28.2";

	private const string DartMain = """
		import 'package:swim_example/probe.dart';

		void main() {
		  for (var i = 0; i < Probes.Count; i++) {
		    print('${Probes.name(i)} ${Probes.run(i)}');
		  }
		}

		""";

	// The last line holds the transpiled JavaRandom to the JDK's own java.util.Random, nextLong and setSeed of a long
	// included.
	private const string JavaMain = """
		package example.swim;

		import example.swim.helpers.JavaLong;
		import example.swim.helpers.JavaRandom;
		import example.swim.probe.Probes;

		public final class Main {
			public static void main(String[] args) {
				for (int i = 0; i < Probes.Count; i++) {
					System.out.println(Probes.name(i) + " " + Probes.run(i));
				}
				System.out.println("java.util.Random " + agrees());
			}

			private static boolean agrees() {
				int[] seeds = {1, 2, 3, 4, 5, 6, 7, 8, 9, 42, -7, 2026, Integer.MAX_VALUE, Integer.MIN_VALUE};
				long[] longs = {Long.MIN_VALUE, Long.MAX_VALUE, -1L, 0L, 1L << 47, (1L << 48) | 5L, 0x123456789ABCDEF0L, -0x123456789ABCDEF0L};
				for (int seed : seeds) {
					java.util.Random expected = new java.util.Random(seed);
					JavaRandom actual = new JavaRandom(seed);
					for (int i = 0; i < 2000; i++) {
						int bound = 1 + (i * 7919) % 100000;
						if (expected.nextInt() != actual.nextInt()
							|| expected.nextInt(bound) != actual.nextIntBounded(bound)
							|| expected.nextInt(16) != actual.nextIntBounded(16)
							|| expected.nextInt(1073741825) != actual.nextIntBounded(1073741825)
							|| expected.nextBoolean() != actual.nextBoolean()
							|| expected.nextDouble() != actual.nextDouble()
							|| (double) expected.nextFloat() != actual.nextFloat()) {
							return false;
						}
					}

					for (int i = 0; i < 2000; i++) {
						long value = expected.nextLong();
						JavaLong halves = actual.nextLong();
						if ((((long) halves.High << 32) | (halves.Low & 0xFFFFFFFFL)) != value) {
							return false;
						}
						if (i % 3 == 0) {
							expected.setSeed(value);
							actual.setSeedLong(halves);
						}
						if (expected.nextInt() != actual.nextInt()) {
							return false;
						}
					}

					for (long value : longs) {
						expected.setSeed(value);
						actual.setSeedLong(new JavaLong((int) (value >> 32), (int) value));
						for (int i = 0; i < 10; i++) {
							if (expected.nextInt() != actual.nextInt()) {
								return false;
							}
						}
					}
				}
				return true;
			}
		}

		""";

	[VerifyTest]
	public void TheSubsetSourcesLowerWithoutAProblem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var unit in new[] { "helpers", "samples", "probe" })
		{
			result.Files["ts"].Keys.Should().Contain($"src/{unit}.ts");
			result.Files["ts"]["package.json"].Should().Contain($"\"./{unit}\": {{\n      \"types\": \"./dist/{unit}.d.ts\",\n      \"default\": \"./dist/{unit}.js\"\n    }}");
			result.Files["dart"].Keys.Should().Contain($"lib/{unit}.dart");
		}

		var java = "src/main/java/example/swim";
		result.Files["java"].Keys.Should().Contain($"{java}/helpers/JavaRandom.java");
		result.Files["java"].Keys.Should().Contain($"{java}/helpers/StableSort.java");
		result.Files["java"].Keys.Should().Contain($"{java}/samples/SortScratch.java");
		result.Files["java"].Keys.Should().Contain($"{java}/samples/SpanText.java");
		result.Files["java"].Keys.Should().Contain($"{java}/probe/TranspileProbe.java");
		result.Files["java"][$"{java}/probe/TranspileProbe.java"].Should().Contain("package example.swim.probe;");
		result.Files["java"][$"{java}/runtime/RoundDigits.java"].Should().Contain("package example.swim.runtime;");
		result.Files["java"][$"{java}/samples/Framework.java"].Should().Contain("import example.swim.runtime.RoundDigits;");
		ShouldWriteOnlyTheRuntimeItNames(result.Files["java"], $"{java}/runtime/");
		result.Files["java"][$"{java}/samples/Framework.java"].Should().Contain("import example.swim.runtime.MathClamp;");
		result.Files["java"]["pom.xml"].Should().Contain("<groupId>example.swim</groupId>\n  <artifactId>swim-example</artifactId>\n  <version>1.0.0</version>");
		result.Files["ts"].Keys.Should().Contain("src/samples/SortScratch.ts");
		ShouldWriteOnlyTheRuntimeItNames(result.Files["ts"], "src/runtime/");
		result.Files["ts"]["src/samples/Framework.ts"].Should().Contain("import { roundDigits } from '../runtime/round_digits.ts';");
		result.Files["ts"]["package.json"].Should().StartWith("{\n  \"name\": \"swim-example\",\n  \"version\": \"1.0.0\",\n  \"type\": \"module\",\n  \"sideEffects\": false,");
		result.Files["ts"].Keys.Should().Contain("tsconfig.json");
		result.Files["dart"].Keys.Should().Contain("lib/src/samples/sort_scratch.dart");
		result.Files["dart"]["lib/samples.dart"].Should().Contain("import 'src/runtime/round_digits.dart';\nimport 'src/runtime/rune.dart';\nimport 'src/runtime/search_values.dart';\nimport 'src/runtime/set_members.dart';\nimport 'src/runtime/sorted_dictionary.dart';\nimport 'src/runtime/sorted_set.dart';\nimport 'src/runtime/span_index_of.dart';\n");
		Regex.IsMatch(result.Files["dart"]["lib/samples.dart"], @"\nimport 'src/runtime/string_trim\.dart';\n(import 'src/runtime/[a-z0-9_]+\.dart';\n)*import 'helpers\.dart';\n").Should().BeTrue();
		result.Files["dart"]["lib/samples.dart"].Should().Contain("part 'src/samples/sort_scratch.dart';");
		result.Files["dart"]["lib/src/samples/sort_scratch.dart"].Should().Contain("part of '../../samples.dart';");
		ShouldWriteOnlyTheRuntimeItNames(result.Files["dart"], "lib/src/runtime/");
		result.Files["dart"]["lib/src/samples/framework.dart"].Should().Contain("return value.clamp(-3, 7);");
		result.Files["dart"]["pubspec.yaml"].Should().Contain("name: swim_example\nversion: 1.0.0\n");
		result.Files["dart"]["pubspec.yaml"].Should().Contain("dependencies:\n  meta: '^1.15.0'\n");
		result.Files["ts"]["package.json"].Should().Contain("\"dependencies\": {\n    \"tslib\": \"^2.8.1\"\n  },");
		result.Files["java"]["pom.xml"].Should().Contain("<groupId>org.jspecify</groupId>\n      <artifactId>jspecify</artifactId>\n      <version>1.0.0</version>");
		result.Files["dart"].Keys.Should().Contain("analysis_options.yaml");

		// FixedText is native, PriceText.ToString is textOf in Dart, and PriceText.LogLine is for .NET only.
		var native = Path.Combine(TestsFolder(), "Native");
		result.Files["ts"]["src/samples/FixedText.ts"].Should().Be(File.ReadAllText(Path.Combine(native, "ts", "samples", "FixedText.ts")));
		result.Files["dart"]["lib/src/samples/fixed_text.dart"].Should().Be(File.ReadAllText(Path.Combine(native, "dart", "samples", "fixed_text.dart")));
		result.Files["dart"]["lib/samples.dart"].Should().Contain("export 'src/samples/fixed_text.dart';");
		result.Files["java"][$"{java}/samples/FixedText.java"].Should().Be(File.ReadAllText(Path.Combine(native, "java", "samples", "FixedText.java")));
		result.Files["ts"]["src/samples/PriceText.ts"].Should().Contain("export function PriceText$toString(cents: number): string {");
		result.Files["dart"]["lib/src/samples/price_text.dart"].Should().Contain("static String textOf(int cents) {");
		result.Files["dart"]["lib/src/probe/transpile_probe.dart"].Should().Contain("PriceText.textOf(cents)");
		result.Files["java"][$"{java}/samples/PriceText.java"].Should().Contain("public static String toString(int cents) {");
		foreach (var files in result.Files.Values)
			files.Where(file => file.Value.Contains("ogLine", StringComparison.Ordinal) || file.Value.Contains("cents are", StringComparison.Ordinal)).Select(file => file.Key).Should().BeEmpty();
	}

	/// <summary>
	/// Each file of a target's runtime folder is named by another file the target writes, by its path in TypeScript and Dart
	/// and by its class in Java, so the build writes no feature that nothing uses.
	/// </summary>
	private static void ShouldWriteOnlyTheRuntimeItNames(IReadOnlyDictionary<string, string> files, string folder)
	{
		var runtime = files.Keys.Where(path => path.StartsWith(folder, StringComparison.Ordinal)).ToList();
		runtime.Should().NotBeEmpty(folder);
		foreach (var path in runtime)
		{
			var name = path[folder.Length..];
			var named = name.EndsWith(".java", StringComparison.Ordinal)
				? new Regex($@"\b{Path.GetFileNameWithoutExtension(name)}\b")
				: new Regex($"['/]{Regex.Escape(name)}'");
			files.Where(file => file.Key != path && named.IsMatch(file.Value)).Should().NotBeEmpty($"a file names {path}");
		}
	}

	[VerifyTest]
	public void EachTypeIsAFileOfItsOwnWithTheImportsItUses()
	{
		var source = new SourceFile(
			"Sample.cs",
			"internal delegate int Step(int value);\n\ninternal static class Other\n{\n\tpublic static int One() => 1;\n}\n\ninternal static class Sample\n{\n\tpublic static int Two(Step step) => step(Other.One());\n}\n");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code.ts"].Should().Contain("export type { Step } from './code/Step.ts';");
		result.Files["ts"]["code.ts"].Should().Contain("export { Sample } from './code/Sample.ts';");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("import { Other$one } from './Other.ts';");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("import { type Step } from './Step.ts';");
		result.Files["ts"]["code/Other.ts"].Should().NotContain("import { Sample }");
		result.Files["dart"]["code.dart"].Should().Contain("part 'code/sample.dart';");
		result.Files["dart"]["code/sample.dart"].Should().Contain("part of '../code.dart';");
		result.Files["java"]["swim/code/Sample.java"].Should().NotContain("import swim.code.");
	}

	/// <summary>
	/// The helpers are written in the subset in place: a file of their folder that the transpiler refuses fails here, with
	/// its path, line and rule, and nothing is written.
	/// </summary>
	[VerifyTest]
	public void AFileOfAUnitsFolderOutsideTheSubsetIsRefusedWithItsFileLineAndRule()
	{
		var path = Path.Combine(HelpersFolder(), "Wide.cs");
		var wide = new SourceFile(
			path,
			"namespace InauguralSwim.Tests.Helpers;\n\ninternal static class Wide\n{\n\tpublic static float Twice(float value) => value * 2;\n}\n");

		var result = Transpiler.Run(Units(wide), Target.All, SwimJson().ReadBindings());

		result.Files.Should().BeEmpty();
		result.Problems.Should().Contain(new Problem(path, 5, "type", "The type float has no lowering."));
		result.Problems.Where(problem => problem.File != path).Should().BeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>The TypeScript passes tsc's noUnusedLocals and noUnusedParameters, which CI checks it with.</summary>
	[VerifyTest]
	public void TypeScriptImportsTheRuntimeItUsesAndWritesNoNameItNeverReads()
	{
		var source = new SourceFile(
			"Sample.cs",
			"internal static class Sample\n{\n\tprivate const int Limit = 7;\n\tpublic const int Shown = 3;\n\n\tpublic static int First(ReadOnlySpan<char> text) => text[0] + Limit;\n\n\tpublic static int Rest(ReadOnlySpan<char> text)\n\t{\n\t\tvar ignored = First(text);\n\t\tvar rest = text.Slice(1);\n\t\treturn rest.Length;\n\t}\n\n\tpublic static int Word()\n\t{\n\t\tReadOnlySpan<char> word = \"ab\";\n\t\treturn First(word) + word.Length + Shown;\n\t}\n}\n");
		var plain = new SourceFile("Plain.cs", "internal static class Plain\n{\n\tpublic static int One() => 1;\n}\n");

		var result = Transpile([source, plain]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var sample = result.Files["ts"]["code/Sample.ts"];
		sample.Should().NotContain("import ");
		sample.Should().Contain("let word_a: string = \"ab\";");
		sample.Should().Contain("Sample.firstOnText(word_a, word_o, word_n)");
		result.Files["ts"]["code/Plain.ts"].Should().NotContain("runtime");
		sample.Should().NotContain("Limit");
		sample.Should().Contain("static readonly Shown: number = 3;");
		sample.Should().Contain("firstOnChars(text_a: Uint16Array, text_o: number, _text_n: number): number");
		sample.Should().NotContain("let ignored");
		sample.Should().Contain("\tSample.firstOnChars(text_a, text_o, text_n);\n");
		sample.Should().NotContain("rest_a");
		sample.Should().NotContain("rest_o");
		result.Files["dart"]["code/sample.dart"].Should().NotContain("Limit");
		result.Files["java"]["swim/code/Sample.java"].Should().NotContain("Limit");
	}

	/// <summary>
	/// A span parameter or a span local of the sources that holds only spans over strings is the string, its offset and its
	/// length in every target, through locals, slices, Trim, returned spans and overrides, so the sample copies a string
	/// only into the method that also receives spans over arrays, which keeps the array.
	/// </summary>
	[VerifyTest]
	public void ASpanThatHoldsOnlyStringsIsTheStringInEveryTarget()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/TextSpanParameters.ts"];
		var dart = result.Files["dart"]["lib/src/samples/text_span_parameters.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/TextSpanParameters.java"];
		ts.Should().Contain("export function TextSpanParameters$digits(text_a: string, text_o: number, text_n: number): number");
		dart.Should().Contain("static int digits(String text_a, int text_o, int text_n)");
		java.Should().Contain("static int digits(String text_a, int text_o, int text_n)");
		ts.Should().Contain("TextSpanParameters$count(line, 0, line.length, 32)");
		ts.Should().Contain("let trimmed_a: string = span_a;");
		ts.Should().Contain("return text_a.substring(text_o, text_o + text_n);");
		result.Files["ts"]["src/samples/TextSpanParametersReader.ts"].Should().Contain("abstract read(text_a: string, text_o: number, text_n: number): number;");
		result.Files["java"]["src/main/java/example/swim/samples/TextSpanParametersReader.java"].Should().Contain("public abstract int read(String text_a, int text_o, int text_n);");
		ts.Should().Contain("export function TextSpanParameters$vowelsOnText(text_a: string, text_o: number, text_n: number): number");
		ts.Should().Contain("export function TextSpanParameters$vowelsOnChars(text_a: Uint16Array, text_o: number, text_n: number): number");
		dart.Should().Contain("static int vowelsOnChars(Uint16List text_a, int text_o, int text_n)");
		java.Should().Contain("static int vowelsOnText(String text_a, int text_o, int text_n)");
		Regex.Matches(ts, @"chars\(").Count.Should().Be(0, ts);
		Regex.Matches(dart, @"chars\(").Count.Should().Be(0, dart);
		Regex.Matches(java, @"toCharArray\(\)").Count.Should().Be(0, java);
	}

	/// <summary>
	/// TypeScript and Dart compare a literal of up to 8 chars in place, with a receiver that has a side effect read once
	/// before, and call the feature char_span for a longer literal and for a span that reads a getter. Java calls it for each.
	/// </summary>
	[VerifyTest]
	public void AShortLiteralOfStartsWithIsComparedInPlaceInTypeScriptAndDart()
	{
		var source = new SourceFile(
			"Prefixes.cs",
			"""
			internal sealed class Prefixes(string text)
			{
				public string Text => text;

				public static bool Arrow(ReadOnlySpan<char> rest) => rest.StartsWith("->");

				public static bool Empty(ReadOnlySpan<char> rest) => rest.StartsWith("");

				public static bool Eight(ReadOnlySpan<char> rest) => rest[1..].StartsWith("accDescr");

				public static bool Nine(ReadOnlySpan<char> rest) => rest.StartsWith("accDescr:");

				public static bool Read(Prefixes from) => from.Text.AsSpan().StartsWith("ab");

				public static bool Made(int count) => count.ToString().AsSpan().StartsWith("12");

				public static bool All(char[] chars) => Arrow("->") && Empty("->") && Eight(chars) && Nine("a") && Read(new Prefixes("ab")) && Made(1) && chars.AsSpan(2).StartsWith("->");
			}
			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Prefixes.ts"];
		var dart = result.Files["dart"]["code/prefixes.dart"];
		var java = result.Files["java"]["swim/code/Prefixes.java"];
		ts.Should().Contain("return ((rest_n >= 2) && (rest_a.charCodeAt(rest_o) === 45)) && (rest_a.charCodeAt(rest_o + 1) === 62);");
		dart.Should().Contain("return ((rest_n >= 2) && (rest_a.codeUnitAt(rest_o) == 45)) && (rest_a.codeUnitAt(rest_o + 1) == 62);");
		ts.Should().Contain("(rest_a[(rest_o + 1) + 7] === 114);");
		dart.Should().Contain("(rest_a[(rest_o + 1) + 7] == 114);");
		foreach (var text in new[] { ts, dart })
		{
			text.Should().Contain("return rest_n >= 0;");
			text.Should().Contain("CharSpan.startsWithOnTextText(rest_a, rest_o, rest_n, \"accDescr:\", 0, 9)");
			text.Should().Contain("CharSpan.startsWithOnTextText(from.text, 0, from.text.length, \"ab\", 0, 2)");
			Regex.Matches(text, @"CharSpan\.").Count.Should().Be(2, text);
		}

		ts.Should().Contain("let t1_t: string = String(count);\n\t\treturn ((t1_t.length >= 2) && (t1_t.charCodeAt(0) === 49)) && (t1_t.charCodeAt(1) === 50);");
		java.Should().Contain("return CharSpan.startsWithOnTextText(rest_a, rest_o, rest_n, \"->\", 0, 2);");
		Regex.Matches(java, @"CharSpan\.startsWith").Count.Should().Be(7, java);
		result.Files["ts"]["runtime/char_span.ts"].Should().NotContain("startsWithOnCharsText", "no call reaches it");
		result.Files["java"]["swim/runtime/CharSpan.java"].Should().Contain("startsWithOnCharsText");
	}

	/// <summary>
	/// Every target searches for a constant set of more than 3 chars with a static SearchValues, one for each constant field
	/// and one for each literal of a class. A set of 3 and an array that may be written stay a call of char_span.
	/// </summary>
	[VerifyTest]
	public void AConstantSetOfIndexOfAnyIsAStaticSearchValuesInEveryTarget()
	{
		var source = new SourceFile(
			"Sets.cs",
			"""
			internal class Sets
			{
				private static readonly char[] Written = ['a', 'b', 'c', 'd'];

				internal const int Set_1 = 5;

				private static ReadOnlySpan<char> Stops => "[](){}";

				internal static ReadOnlySpan<char> Ends => ['\n', '\r', '\u2028', '\u2029'];

				private static ReadOnlySpan<char> Three => "abc";

				public static int Field(ReadOnlySpan<char> text) => text.IndexOfAny(Stops) + text.IndexOfAny(Stops);

				public static int Literals(ReadOnlySpan<char> text) => text.IndexOfAny("wxyz") + text.IndexOfAny(['w', 'x', 'y', 'z']) + text.IndexOfAny("<>=!");

				public static int Compared(ReadOnlySpan<char> text) => text.IndexOfAny(Three) + text.IndexOfAny("") + text.IndexOfAny(Written) + text.IndexOfAny(text);

				public static int All() => Field("a") + Literals("a") + Compared("a") + Set_1;
			}

			internal sealed class MoreSets : Sets
			{
				public static int Other(char[] text) => text.AsSpan().IndexOfAny(Ends) + text.AsSpan().IndexOfAny("wxyz");
			}

			internal class Named
			{
				public int Set_1_1 => 1;

				public int Stops_s() => 2;
			}

			internal sealed class Inherits : Named
			{
				private static ReadOnlySpan<char> Stops => "[](){}";

				public static int Find(string text) => text.AsSpan().IndexOfAny(Stops) + text.AsSpan().IndexOfAny("wxyz");
			}
			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sets.ts"];
		ts.Should().Contain("static readonly Stops_s: SearchValues = (/* @__PURE__ */ (() => SearchValues.ofOnText(Sets.Stops, 0, Sets.Stops.length))());");
		ts.Should().Contain("\tstatic readonly Ends_s: SearchValues = (/* @__PURE__ */ (() => SearchValues.of(Sets.Ends, 0, Sets.Ends.length))());");
		ts.Should().Contain("return SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s) + SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s);");
		ts.Should().Contain("static readonly Set_2: SearchValues = (/* @__PURE__ */ SearchValues.ofOnText(\"wxyz\", 0, 4));", "a constant of the class is named Set_1");
		Regex.Matches(ts, @"SearchValues\.ofOnText\(""wxyz"", 0, 4\)").Count.Should().Be(1, ts);
		Regex.Matches(ts, @"SearchValues\.of").Count.Should().Be(4, ts);
		Regex.Matches(ts, @"CharSpan\.indexOfAny").Count.Should().Be(4, ts);
		var more = result.Files["ts"]["code/MoreSets.ts"];
		more.Should().Contain("private static readonly Set_1_1: SearchValues = (/* @__PURE__ */ SearchValues.ofOnText(\"wxyz\", 0, 4));");
		more.Should().Contain("SearchValues.indexOfAny(text, 0, text.length, Sets.Ends_s)");
		var dart = result.Files["dart"]["code/sets.dart"];
		dart.Should().Contain("\tstatic final SearchValues Stops_s = SearchValues.ofOnText(Sets.Stops, 0, Sets.Stops.length);");
		dart.Should().Contain("\tstatic final SearchValues Ends_s = SearchValues.of(Sets.Ends, 0, Sets.Ends.length);");
		dart.Should().Contain("return SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s) + SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s);");
		dart.Should().Contain("static final SearchValues Set_2 = SearchValues.ofOnText(\"wxyz\", 0, 4);");
		Regex.Matches(dart, @"SearchValues\.of").Count.Should().Be(4, dart);
		Regex.Matches(dart, @"CharSpan\.indexOfAny").Count.Should().Be(4, dart);
		var moreDart = result.Files["dart"]["code/more_sets.dart"];
		moreDart.Should().Contain("static final SearchValues Set_1_1 = SearchValues.ofOnText(\"wxyz\", 0, 4);");
		moreDart.Should().Contain("SearchValues.indexOfAny(text, 0, text.length, Sets.Ends_s)");
		var inherits = result.Files["dart"]["code/inherits.dart"];
		inherits.Should().Contain("static final SearchValues Set_1_2 =", "Dart refuses a static field of the name of an inherited member");
		inherits.Should().Contain("static final SearchValues Stops_s2 =");
		var java = result.Files["java"]["swim/code/Sets.java"];
		java.Should().Contain("private static final SearchValues Stops_s = SearchValues.ofOnText(Sets.Stops, 0, Sets.Stops.length());");
		java.Should().Contain("public static final SearchValues Ends_s = SearchValues.of(Sets.Ends, 0, Sets.Ends.length);");
		java.Should().Contain("private static final SearchValues Set_2 = SearchValues.ofOnText(\"wxyz\", 0, 4);");
		java.Should().Contain("return SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s) + SearchValues.indexOfAnyOnText(text_a, text_o, text_n, Sets.Stops_s);");
		Regex.Matches(java, @"SearchValues\.of").Count.Should().Be(4, java);
		Regex.Matches(java, @"CharSpan\.indexOfAny").Count.Should().Be(4, java);
		result.Files["java"]["swim/code/MoreSets.java"].Should().Contain("private static final SearchValues Set_1_1 = SearchValues.ofOnText(\"wxyz\", 0, 4);");
		result.Files["dart"].Keys.Should().Contain("runtime/search_values.dart");
		result.Files["java"].Keys.Should().Contain("swim/runtime/SearchValues.java");
	}

	/// <summary>A run whose sources search for no constant set writes no search_values, and drops the bodies of char_span that no call reaches.</summary>
	[VerifyTest]
	public void AShortSetWritesNoSearchValues()
	{
		var source = new SourceFile("Short.cs", "internal static class Short\n{\n\tpublic static int Find(string text) => text.AsSpan().IndexOfAny(\"abc\");\n}\n");

		var files = Transpile([source]).Files;

		foreach (var target in new[] { "ts", "dart" })
		{
			files[target].Keys.Should().NotContain($"runtime/search_values.{target}");
			files[target][$"runtime/char_span.{target}"].Should().Contain("indexOfAnyOnTextText").And.NotContain("indexOfAnyOnTextChars");
		}

		files["java"].Keys.Should().NotContain("swim/runtime/SearchValues.java");
	}

	/// <summary>
	/// A method whose span receives spans over strings and over arrays has a body per kind, which a call of known kinds
	/// calls, and the entry of a public method or of a ref struct's method tests the kind once. No target copies a string.
	/// </summary>
	[VerifyTest]
	public void ASpanOfBothKindsHasABodyPerKindInEveryTarget()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/TextAndArraySpans.ts"];
		var dart = result.Files["dart"]["lib/src/samples/text_and_array_spans.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/TextAndArraySpans.java"];
		ts.Should().Contain("export function TextAndArraySpans$commonOnTextChars(left_a: string, left_o: number, left_n: number, right_a: Uint16Array, right_o: number, right_n: number): number");
		ts.Should().Contain("TextAndArraySpans$commonOnCharsText(chars_, 0, chars_.length, \"ab\", 0, 2)");
		ts.Should().NotContain("$common(", "every call of Common has kinds known where it is written, so its entry is dropped");
		ts.Should().Contain("export function TextAndArraySpans$three(first_a: string | Uint16Array, first_o: number, first_n: number,");
		ts.Should().Contain("charOf(first_a, first_o)");
		dart.Should().Contain("static int scoreOnText(String text_a, int text_o, int text_n)");
		java.Should().Contain("static int scoreOnChars(char[] text_a, int text_o, int text_n)");
		result.Files["ts"]["src/samples/PublicSpans.ts"].Should().Contain("static fields(text_a: string | Uint16Array, text_o: number, text_n: number): number {\n\t\tif (typeof text_a === \"string\") {");
		result.Files["dart"]["lib/src/samples/public_spans.dart"].Should().Contain("static int fields(Object text_a, int text_o, int text_n) {\n\t\tif (text_a is String) {\n\t\t\treturn PublicSpans.fieldsOnText(text_a, text_o, text_n);");
		result.Files["java"]["src/main/java/example/swim/samples/PublicSpans.java"].Should().Contain("return PublicSpans.fieldsOnChars((char[]) text_a, text_o, text_n);");
		result.Files["java"]["src/main/java/example/swim/samples/TextAndArraySpansLexer.java"].Should().Contain("if (this.text_a instanceof String) {");
		foreach (var (target, files) in result.Files)
		{
			foreach (var (path, text) in files.Where(file => file.Key.Contains("TextAndArraySpans", StringComparison.Ordinal) || file.Key.Contains("text_and_array_spans", StringComparison.Ordinal)))
				Regex.Matches(text, @"\bchars\(|charsOf\(|toCharArray\(\)").Count.Should().Be(0, $"{target} {path}");
		}
	}

	/// <summary>
	/// An out or ref span, a returned tuple, a string field, a memory, a static property and the members of .NET that read a
	/// span take a span over a string in every target. The sample's copies are those of its own ToCharArray and ToArray, its
	/// spread and its arrays of chars, which are copies in .NET.
	/// </summary>
	[VerifyTest]
	public void EveryPlaceTakesASpanOverAStringWithoutACopy()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/TextSpanUses.ts"];
		var dart = result.Files["dart"]["lib/src/samples/text_span_uses.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/TextSpanUses.java"];
		ts.Should().Contain("export function TextSpanUses$word(rest_a: (string | null)[], ");
		dart.Should().Contain("static int word(List<String?> rest_a, ");
		java.Should().Contain("static int word(String[] rest_a, ");
		ts.Should().Contain("export function TextSpanUses$skip(text_a: (string | Uint16Array | null)[], ");
		dart.Should().Contain("static int skip(List<Object?> text_a, ");
		java.Should().Contain("static int skip(Object[] text_a, ");
		ts.Should().Contain("right_n: number): [string, number, number] {");
		dart.Should().Contain("static (String, int, int) longer(");
		java.Should().Contain("TupleStringIntInt longer(");
		ts.Should().Contain("static readonly Marks: string = \";:\";");
		ts.Should().Contain("while ((cursor._text.length - cursor._at) > 0) {");
		ts.Should().Contain("cursor._text");
		ts.Should().Contain("Decimal.parseOnText(text, 6, 3, 32)");
		ts.Should().Contain("copyChars(text, 1, room, 2, 4);");
		Regex.Matches(ts, @"\bchars\(").Count.Should().Be(9, ts);
		Regex.Matches(dart, @"\bchars\(").Count.Should().Be(9, dart);
		Regex.Matches(java, @"toCharArray\(\)").Count.Should().Be(9, java);
		foreach (var (target, files) in result.Files)
		{
			foreach (var (path, text) in files.Where(file => file.Key.Contains("/runtime/", StringComparison.Ordinal) && !file.Key.Contains("string_chars", StringComparison.Ordinal)))
				Regex.Matches(text, @"\bchars\(").Count.Should().Be(0, $"{target} {path}");
		}
	}

	/// <summary>
	/// A member that may assign the field after it takes a slice of it returns its string or array with the slice, and one
	/// that assigns it before returns the packed number. The caller reads a receiver that it would write twice into a local.
	/// </summary>
	[VerifyTest]
	public void ASliceOfAFieldThatIsAssignedAfterItIsReturnedWithItsString()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var lexer = result.Files["ts"]["src/samples/TextSpanUsesLexer.ts"];
		foreach (var member in new[] { "take(count: number)", "takeThrough(count: number)", "takeInArgument(count: number)", "takeInFinally(count: number)", "takeInLoop(count: number)", "takeAround(change: () => void)" })
			lexer.Should().Contain($"\t{member}: [string, number, number] {{");
		lexer.Should().Contain("\ttakeFrom(holder: TextSpanUsesLexer): number {");
		lexer.Should().Contain("\tskipFirst(count: number): number {");
		lexer.Should().Contain("\tget whole(): number {");
		lexer.Should().Contain("\ttakeMarks(): [Int32Array, number, number] {");
		var reader = result.Files["ts"]["src/samples/TextSpanUsesReader.ts"];
		foreach (var member in new[] { "take", "takeThrough", "takeWhole" })
			reader.Should().Contain($"\t{member}(count: number): [string, number, number] {{");
		reader.Should().Contain("\ttakeMarks(): [Int32Array, number, number] {");
		reader.Should().Contain("\tget rest(): number {");
		result.Files["ts"]["src/samples/TextSpanUsesParts.ts"].Should().Contain("\tnext(): [string | Uint16Array, number, number] {");
		var uses = result.Files["ts"]["src/samples/TextSpanUses.ts"];
		uses.Should().NotContain("new TextSpanUsesLexer(\"abcdef\")._text");
	}

	/// <summary>
	/// In Java a returned span over an array of references is one generic class for every type of its elements, so a member
	/// of a generic type that returns a span of its type parameter with its array gives the class that its caller names.
	/// </summary>
	[VerifyTest]
	public void AReturnedSpanOfATypeParameterIsAGenericClassInJava()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		const string Samples = "src/main/java/example/swim/samples";
		var java = result.Files["java"];
		java["src/main/java/example/swim/helpers/HelpersTupleArrayIntInt.java"].Should().Contain("public final class HelpersTupleArrayIntInt<T> implements Cloneable {\n\tpublic T[] item1;");
		var pool = java[$"{Samples}/TextSpanUsesPool.java"];
		foreach (var member in new[] { "take(T[] next)", "takeAround(java.util.function.Consumer<Integer> seen)", "choose(T[] other, boolean own)" })
			pool.Should().Contain($"\tpublic HelpersTupleArrayIntInt<T> {member} {{");
		pool.Should().Contain("\tpublic long all() {");
		var heir = java[$"{Samples}/TextSpanUsesHeir.java"];
		heir.Should().Contain("\tpublic HelpersTupleArrayIntInt<T> takeThrough(T[] next) {");
		java[$"{Samples}/TextSpanUses.java"].Should().Contain("HelpersTupleArrayIntInt<String> first_r = pool.takeAround(").And.Contain("HelpersTupleArrayIntInt<java.util.List<Integer>> list_r = lists.take(");
	}

	/// <summary>
	/// A body per kind takes a number after its name where a member of its class, of a class or an interface above or below
	/// it, or a local or a local function beside it has the name, and each of those keeps its own.
	/// </summary>
	[VerifyTest]
	public void ABodyPerKindTakesANameThatNoOtherMemberHas()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var names = result.Files["ts"]["src/samples/SpanBodyNames.ts"];
		names.Should().Contain("counter.sumOnText2(\"abd\", 0, 3)");
		names.Should().Contain("counter.sumOnChars2(chars_, 0, chars_.length)");
		names.Should().Contain("adder.addOnText2(\"abd\", 0, 3)");
		names.Should().Contain("members.sumOnText3(\"abd\", 0, 3)");
		names.Should().Contain("const sumOnText2 = (value_a: string, ");
		names.Should().Contain("const innerOnText = (rest_a: string, ");
		var counter = result.Files["ts"]["src/samples/SpanBodyNamesCounter.ts"];
		counter.Should().Contain("sumOnText2(text_a: string, ");
		counter.Should().Contain("sumOnText(_text_a: string | Uint16Array, ");
		result.Files["dart"]["lib/src/samples/span_body_names_counter.dart"].Should().Contain("int sumOnText2(String text_a, ");
		result.Files["java"]["src/main/java/example/swim/samples/SpanBodyNamesCounter.java"].Should().Contain("int sumOnText2(String text_a, ");
		result.Files["ts"]["src/samples/SpanBodyNamesMembers.ts"].Should().Contain("scaleOnText2CharSpan(text_a: string, ");
	}

	/// <summary>
	/// A span keeps the array where an overload takes a string or an object in its place, because Java would call the
	/// overload with a string and has one method of the two with an object.
	/// </summary>
	[VerifyTest]
	public void ASpanWithAnOverloadInItsPlaceKeepsTheArray()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var overloads = result.Files["java"]["src/main/java/example/swim/samples/SpanBodyNamesOverloads.java"];
		overloads.Should().Contain("int read(char[] text_a, int text_o, int text_n)");
		overloads.Should().Contain("int read(String text, int start, int length)");
		overloads.Should().Contain("SpanBodyNamesOverloads(char[] text_a, int text_o, int text_n)");
	}

	/// <summary>
	/// An auto-property of a ref struct holds a span of the kind of the field it is assigned from, so MoveNext of an
	/// enumerator copies no string, and foreach reads it as that kind.
	/// </summary>
	[VerifyTest]
	public void ASpanAutoPropertyHoldsTheKindOfItsValuesInEveryTarget()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var lines = new[] { result.Files["ts"]["src/samples/CarriedLines.ts"], result.Files["dart"]["lib/src/samples/carried_lines.dart"], result.Files["java"]["src/main/java/example/swim/samples/CarriedLines.java"] };
		lines[0].Should().Contain("current_a: string = \"\";");
		lines[1].Should().Contain("String current_a = \"\";");
		lines[2].Should().Contain("String current_a");
		foreach (var text in lines)
			Regex.Matches(text, @"\bchars\(|charsOf\(|toCharArray\(\)").Count.Should().Be(0, text);
		var parts = result.Files["ts"]["src/samples/TextAndArraySpansParts.ts"];
		parts.Should().Contain("current_a: string | Uint16Array = \"\";");
		parts.Should().Contain("this.current_a = this.rest_a as string;");
		result.Files["ts"]["src/samples/TextAndArraySpans.ts"].Should().Contain("let part__a: string = ");
	}

	/// <summary>
	/// The span parameter of a primary constructor that receives both kinds holds either kind, as another constructor's
	/// does, whether new, an initializer, a constructor of its type or a derived class calls it, so no caller copies a string.
	/// </summary>
	[VerifyTest]
	public void APrimaryConstructorTakesASpanOfBothKindsInEveryTarget()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var marks = result.Files["ts"]["src/samples/TextAndArraySpansMarks.ts"];
		marks.Should().Contain("ofCharSpanInt(text_a: string | Uint16Array, text_o: number, text_n: number, skipped: number): TextAndArraySpansMarks");
		marks.Should().Contain("text_a: string | Uint16Array = \"\";");
		marks.Should().Contain("new TextAndArraySpansLeading().ofCharSpan(text_a, text_o, text_n)");
		marks.Should().Contain("this.ofCharSpanInt(text, 1, text.length - 1, ");
		result.Files["ts"]["src/samples/TextAndArraySpans.ts"].Should().Contain("new TextAndArraySpansMarks().ofCharSpan(\"  x|y\", 0, 5)");
		result.Files["ts"]["src/samples/TextAndArraySpansNamed.ts"].Should().Contain("super(name, 0, name.length);");
		result.Files["dart"]["lib/src/samples/text_and_array_spans_marks.dart"].Should().Contain("TextAndArraySpansMarks.ofCharSpanInt(Object text_a, int text_o, int text_n, int skipped)");
		result.Files["java"]["src/main/java/example/swim/samples/TextAndArraySpansMarks.java"].Should().Contain("TextAndArraySpansMarks(Object text_a, int text_o, int text_n, int skipped)");
	}

	/// <summary>
	/// A method of a ref struct has a body per kind of a field that keeps its kind, however the field is read, and reads a
	/// field that another method assigns a span of another kind as either kind.
	/// </summary>
	[VerifyTest]
	public void ASpanFieldThatAMethodReassignsIsReadAsEitherKind()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var cursor = result.Files["ts"]["src/samples/TextAndArraySpansCursor.ts"];
		cursor.Should().Contain("sizeOnText(): number");
		cursor.Should().Contain("SpanIndexOf.indexOfOnText(this.first_a as string, ");
		cursor.Should().Contain("aroundOnText(next_a: string, next_o: number, next_n: number): number");
		cursor.Should().Contain("charOf(this.text_a, this._text_o)");
		cursor.Split('\n').Where(line => line.Contains("(this.text_a as string).charCodeAt(", StringComparison.Ordinal) && !line.Contains("(typeof this.text_a === \"string\") ? ", StringComparison.Ordinal))
			.Should().BeEmpty("only a branch of a test of the field reads it as a string");
	}

	/// <summary>
	/// TypeScript declares no local that the statements after it never read, though another block reads a local of its
	/// name, and writes an assignment of a local that is never read as its value.
	/// </summary>
	[VerifyTest]
	public void TypeScriptDeclaresNoLocalItsBlockNeverReads()
	{
		var source = new SourceFile("Unread.cs", """
			internal static class Unread
			{
				private static (int X, bool Positive) Pick(int value) => (value, value > 0);

				public static int Route(int value, bool vertical)
				{
					int route;
					if (vertical)
					{
						var picked = Pick(value);
						route = picked.Positive ? picked.X : 0;
					}
					else
					{
						var picked = Pick(value);
						route = picked.X;
					}

					return route;
				}

				public static int Kind(int[] kinds, bool first) => kinds[0] switch
				{
					1 => 2,
					_ when first => 3,
					_ => 4,
				};
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var unread = result.Files["ts"]["code/Unread.ts"];
		Regex.Matches(unread, "let picked_1: number").Count.Should().Be(2);
		Regex.Matches(unread, "let picked_2: boolean").Count.Should().Be(1);
		unread.Should().Contain("\t\t\troute = picked_1;\n");
		unread.Should().Contain("return ((kinds[0]) === 1) ? 2 : (first ? 3 : 4);");
		Regex.IsMatch(unread, @"t\d+_s").Should().BeFalse();
	}

	/// <summary>
	/// A file imports the runtime names and the types its tree writes, and a Dart library what its parts write. A type that
	/// an expression only has, as the object of a call, is not written.
	/// </summary>
	[VerifyTest]
	public void EachFileImportsOnlyTheRuntimeNamesAndTheTypesItWrites()
	{
		var copier = new SourceFile("Copier.cs", "internal static class Copier\n{\n\tpublic static void Shift(int[] items) => Array.Copy(items, 0, items, 1, items.Length - 1);\n}\n");
		var counter = new SourceFile(
			"Counter.cs",
			"internal static class Counter\n{\n\tpublic static int Count(int size)\n\t{\n\t\tSpan<int> scratch = stackalloc int[size];\n\t\treturn scratch.Length;\n\t}\n\n\tpublic static int None()\n\t{\n\t\tReadOnlySpan<double> none = default;\n\t\treturn none.Length;\n\t}\n}\n");
		var box = new SourceFile("Box.cs", "internal sealed class Box\n{\n\tpublic int Value;\n}\n");
		var maker = new SourceFile("Maker.cs", "internal static class Maker\n{\n\tpublic static Box Make() => new Box();\n}\n");
		var user = new SourceFile("User.cs", "internal static class User\n{\n\tpublic static int Read() => Maker.Make().Value;\n}\n");
		var plain = new SourceFile("Plain.cs", "internal static class Plain\n{\n\tpublic static int One() => 1;\n}\n");

		var result = Transpile([copier, counter, box, maker, user]);
		var alone = Transpile([plain]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		alone.Problems.Should().BeEmpty($"{string.Join('\n', alone.Problems)}");
		var ts = result.Files["ts"];
		Imports(ts["code/Copier.ts"]).Should().Equal(["import { arrayCopy } from '../runtime/array_copy.ts';"]);
		Imports(ts["code/Counter.ts"]).Should().Equal(["import { emptyF64 } from '../runtime/array_empty.ts';", "import { stackArena } from '../runtime/stack_arena.ts';"]);
		Imports(ts["code/Maker.ts"]).Should().Equal(["import { Box } from './Box.ts';"]);
		Imports(ts["code/User.ts"]).Should().Equal(["import { Maker$make } from './Maker.ts';"]);
		Imports(ts["code/Box.ts"]).Should().BeEmpty();
		Imports(alone.Files["ts"]["code/Plain.ts"]).Should().BeEmpty();
		Imports(result.Files["dart"]["code.dart"]).Should().Equal(["import 'dart:typed_data';", "import 'runtime/array_empty.dart';", "import 'runtime/stack_arena.dart';"]);
		Imports(alone.Files["dart"]["code.dart"]).Should().BeEmpty();
		var java = result.Files["java"];
		Imports(java["swim/code/Counter.java"]).Should().Equal(["import swim.runtime.ArrayEmpty;"]);
		Imports(java["swim/code/Copier.java"]).Should().BeEmpty();
		Imports(java["swim/code/User.java"]).Should().BeEmpty();
	}

	/// <summary>
	/// Each unit compiles on its own, so a unit that does not use another does not see its types, as in .NET. A unit sees
	/// the types of a unit that one it uses uses, which the rule unit refuses.
	/// </summary>
	[VerifyTest]
	public void AUnitTakesTypesOnlyFromTheUnitsItUses()
	{
		var below = new SourceFile("Below.cs", "public static class Below\n{\n\tpublic static int One() => 1;\n}\n");
		var above = new SourceFile("Above.cs", "internal static class Above\n{\n\tpublic static int Two() => Below.One() + 1;\n}\n");
		var middle = new SourceFile("Middle.cs", "public static class Middle\n{\n}\n");

		var unseen = Transpile([new Unit("below", [], [below]), new Unit("above", [], [above])]);
		var refused = Transpile([new Unit("below", [], [below]), new Unit("middle", ["below"], [middle]), new Unit("above", ["middle"], [above])]);
		var allowed = Transpile([new Unit("below", [], [below]), new Unit("above", ["below"], [above])]);
		var circular = Transpile([new Unit("below", ["above"], [below]), new Unit("above", ["below"], [above])]);

		Single(unseen.Problems).Should().Be(new Problem("Above.cs", 3, "csharp", "The name 'Below' does not exist in the current context"));
		Single(refused.Problems).Should().Be(new Problem("Above.cs", 3, "unit", "Below is in the unit below, which the unit above does not use."));
		allowed.Problems.Should().BeEmpty($"{string.Join('\n', allowed.Problems)}");
		allowed.Files["ts"]["above/Above.ts"].Should().Contain("import { Below } from '../below/Below.ts';");
		allowed.Files["dart"]["above.dart"].Should().Contain("import 'below.dart';");
		allowed.Files["java"]["swim/above/Above.java"].Should().Contain("import swim.below.Below;");
		circular.Problems.Select(problem => problem.Rule).Should().Equal(["unit", "unit"]);
		circular.Files.Should().BeEmpty();
	}

	/// <summary>
	/// A tuple's shape is one class in Java of the unit that every unit naming it uses, so a unit reads a tuple, a nullable
	/// tuple and a member whose type holds a tuple of a unit it uses as its own: the shape of ints is a class of the unit
	/// every other unit uses, and a shape that holds a type of the sources is a class of that type's unit.
	/// </summary>
	[VerifyTest]
	public void ATupleOfAnotherUnitIsAClassOfTheUnitBothUse()
	{
		var below = new SourceFile("Below.cs", """
			internal sealed record Spot(int X);

			internal static class Below
			{
				public static (int, int) Pair() => (1, 2);

				public static (int, int)? Maybe(bool given) => given ? (1, 2) : null;

				public static int Count(List<(int, int)> pairs) => pairs.Count;

				public static (Spot, int) Placed() => (new Spot(1), 2);
			}

			""");
		var above = new SourceFile("Above.cs", """
			internal static class Above
			{
				public static int Use()
				{
					var pairs = new List<(int, int)>();
					pairs.Add(Below.Pair());
					var spots = new List<(Spot, int)> { Below.Placed() };
					return Below.Count(pairs) + (Below.Maybe(true).HasValue ? 1 : 0) + spots.Count;
				}
			}

			""");

		var result = Transpile([new Unit("below", [], [below]), new Unit("above", ["below"], [above])]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"];
		java.Should().ContainKey("swim/below/BelowTupleIntInt.java");
		java.Should().ContainKey("swim/below/BelowTupleSpotInt.java");
		java.Keys.Where(path => path.StartsWith("swim/above/AboveTuple", StringComparison.Ordinal)).Should().BeEmpty();
		java["swim/above/Above.java"].Should().Contain("import swim.below.BelowTupleIntInt;");
	}

	/// <summary>
	/// A tuple's shape is a class of each unit that names it in Java when no unit that they all use holds it, so a
	/// nullable tuple of such a unit's method is read in its unit, and so is a member of such a unit whose type holds a
	/// tuple, and a tuple of its method read as one value. It is deconstructed, read by element or held in a tuple local.
	/// </summary>
	[VerifyTest]
	public void ATupleOfAnUnsharedShapeIsReadByItsElements()
	{
		var below = new SourceFile("Below.cs", """
			internal static class Below
			{
				public static (int, int) Pair() => (1, 2);

				public static int Count(List<(int, int)> pairs) => pairs.Count;

				public static int First((int A, int B) pair) => pair.A;

				public static (int, int)? Maybe(bool given) => given ? (1, 2) : null;
			}

			""");
		var aside = new SourceFile("Aside.cs", "internal static class Aside\n{\n\tpublic static (int, int) Pair() => (3, 4);\n}\n");
		var above = new SourceFile("Above.cs", """
			internal static class Above
			{
				public static int Use()
				{
					var (x, y) = Below.Pair();
					var pair = Below.Pair();
					var pairs = new List<(int, int)>();
					pairs.Add(Below.Pair());
					pairs.Add(pair);
					return x + y + Below.Pair().Item2 + Below.Count(pairs) + Below.First(pair) + Aside.Pair().Item1;
				}

				public static bool Has() => Below.Maybe(true).HasValue;
			}

			""");

		var result = Transpile([new Unit("below", [], [below]), new Unit("aside", [], [aside]), new Unit("above", ["below", "aside"], [above])]);

		result.Problems.Where(problem => problem.Rule == "tuple").Select(problem => (problem.File, problem.Line)).Should().Equal([("Above.cs", 8), ("Above.cs", 10), ("Above.cs", 13)]);
	}

	/// <summary>Each unit is a module of its own, so two units may each declare a type of one name, and one unit may not.</summary>
	[VerifyTest]
	public void ATypeNameIsItsOwnWithinItsUnit()
	{
		var first = new SourceFile("First.cs", "namespace One;\n\ninternal static class Twice\n{\n}\n");
		var second = new SourceFile("Second.cs", "namespace Two;\n\ninternal static class Twice\n{\n}\n");

		var twoUnits = Transpile([new Unit("first", [], [first]), new Unit("second", ["first"], [second])]);
		var oneUnit = Transpile([first, second]);

		twoUnits.Problems.Should().BeEmpty($"{string.Join('\n', twoUnits.Problems)}");
		twoUnits.Files["ts"].Should().ContainKey("first/Twice.ts");
		twoUnits.Files["ts"].Should().ContainKey("second/Twice.ts");
		oneUnit.Problems.Should().Equal([new Problem("Twice", 0, "type", "The type Twice is named 2 times in the unit code. A type's name is its own within its unit.")]);
		oneUnit.Files.Should().BeEmpty();
	}

	/// <summary>
	/// A file writes a type of another unit qualified where its unit sees two types of the name: TypeScript by an alias of
	/// the import, Dart by the prefix of the unit's import, and Java by the full name, which it does not import. A type of
	/// a name the unit sees once is written by its name.
	/// </summary>
	[VerifyTest]
	public void ATypeOfAnotherUnitIsWrittenQualifiedWhereItsUnitSeesTwoOfItsName()
	{
		var below = new SourceFile("Below.cs", "namespace Below;\n\npublic class Shape\n{\n\tpublic virtual int Sides() => 3;\n}\n\npublic static class Only\n{\n\tpublic static int One() => 1;\n}\n");
		var above = new SourceFile(
			"Above.cs",
			"namespace Above;\n\npublic sealed class Shape : Below.Shape\n{\n\tpublic override int Sides() => base.Sides() + Below.Only.One();\n}\n\ninternal static class User\n{\n\tpublic static int Sum() => new Shape().Sides() + new Below.Shape().Sides();\n}\n");

		var result = Transpile([new Unit("below", [], [below]), new Unit("above", ["below"], [above])]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		Imports(ts["above/Shape.ts"]).Should().Equal(["import { Only } from '../below/Only.ts';", "import { Shape as below$Shape } from '../below/Shape.ts';"]);
		ts["above/Shape.ts"].Should().Contain("export class Shape extends below$Shape");
		ts["above/User.ts"].Should().Contain("(new Shape()).sides() + (new below$Shape()).sides()");
		var dart = result.Files["dart"];
		Imports(dart["above.dart"]).Should().Equal(["import 'below.dart';", "import 'below.dart' as below$;"]);
		dart["above/shape.dart"].Should().Contain("class Shape extends below$.Shape");
		dart["above/user.dart"].Should().Contain("(Shape()).sides() + (below$.Shape()).sides()");
		var java = result.Files["java"];
		Imports(java["swim/above/Shape.java"]).Should().Equal(["import swim.below.Only;"]);
		java["swim/above/Shape.java"].Should().Contain("class Shape extends swim.below.Shape");
		java["swim/above/User.java"].Should().Contain("(new Shape()).sides() + (new swim.below.Shape()).sides()");
	}

	[VerifyTest]
	[RowSource(nameof(RefusedMembers))]
	public void AConstructOutsideTheSubsetIsRefusedWithItsLineAndRule(string member, string rule, int line)
	{
		var source = "internal static class Sample\n{\n" + member + "\n}\n";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Member, string Rule, int Line)[] RefusedMembers =
	[
		("public static float Twice(float value) => value * 2;", "type", 3),
		("public static long? Maybe() => null;", "type", 3),
		("public static int Bump((int A, int B) pair)\n\t{\n\t\tpair.A = 2;\n\t\treturn pair.A;\n\t}", "tuple", 5),
		("public static void Fill(string?[] names, int i) => names[i++] ??= \"a\";", "expression", 3),
		("public static int Last(int[] values) => Same(values)[^1];\n\tpublic static int[] Same(int[] values) => values;", "expression", 3),
		("public static bool Has(List<(int, int)> pairs) => pairs.Contains((1, 2));", "call", 3),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic static int Bump((Cell C, int N) p)\n\t{\n\t\tp.C.X = 5;\n\t\treturn p.C.X;\n\t}", "tuple", 8),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic static int Count(List<(Cell C, int N)> cells) => cells.Count;", "tuple", 8),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic sealed class Holder\n\t{\n\t\tprivate (Cell C, int N)? _a;\n\n\t\tpublic int Read() => _a.HasValue ? _a.Value.N : 0;\n\t}", "tuple", 10),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic static int Read((Cell? C, int N) p) => p.C.HasValue ? p.C.Value.X : 0;", "tuple", 8),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic static int Read((Cell C, int N)? p) => p.HasValue ? p.Value.C.X : 0;", "tuple", 8),
		("public static List<(T, int)> Pair<T>(T value) => [(value, 1)];", "tuple", 3),
		("public static bool Same((int, int) a) => a == Next();\n\tpublic static (int, int) Next() => (1, 2);", "tuple", 3),
		("public static int Nested()\n\t{\n\t\tvar (a, (b, c)) = (1, (2, 3));\n\t\treturn a;\n\t}", "tuple", 5),
		("public static int First((int, int)? pair) => pair.GetValueOrDefault().Item1;", "tuple", 3),
		("public static bool Same(int? a) => -a == 3;", "nullable", 3),
		("public static int? Add() => Next() + 1;\n\tpublic static int? Next() => 1;", "nullable", 3),
		("public static int Wrap(double value) => (sbyte)value;", "expression", 3),
		("public static int Step(sbyte value) => value++;", "expression", 3),
		("public static int Step(byte value) => value++;", "expression", 3),
		("public static int Step(short value) => value--;", "expression", 3),
		("public static int Step(ushort[] values) => values[0]++;", "expression", 3),
		("public static int Swap(int value) => System.Buffers.Binary.BinaryPrimitives.ReverseEndianness(value);", "call", 3),
		("public static int Read(byte[] bytes) => System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(bytes);", "call", 3),
		("public static void Write(byte[] bytes) => System.Buffers.Binary.BinaryPrimitives.WriteUInt16BigEndian(bytes, 1);", "call", 3),
		("public enum Tone : byte\n\t{\n\t\tA,\n\t}\n\n\tpublic static Tone Step(Tone value) => value++;", "expression", 8),
		("public enum Wide : long\n\t{\n\t\tA,\n\t}", "type", 3),
		("public static int Negate(int? a) => -a ?? 0;", "nullable", 3),
		("public static double? Widen(int? a) => a;", "nullable", 3),
		("public static int Sum(int[] values) => System.Linq.Enumerable.Sum(values);", "linq", 3),
		("public static int Count(int[] values) => (from value in values select value).Count();", "linq", 3),
		("public static double Sine(double value) => Math.Sin(value);", "call", 3),
		("public static void Cut(ref ReadOnlySpan<char> text) { text = text.Slice(1); }\n\tpublic ref struct Reader\n\t{\n\t\tprivate ReadOnlySpan<char> _text;\n\t\tpublic void Skip() => Cut(ref _text);\n\t}", "out", 7),
		("public struct Cell\n\t{\n\t\tpublic int X;\n\t}\n\n\tpublic static Cell[] Tail(Cell[] cells) => cells[1..];", "struct-copy", 8),
		("public static int[] Make() => [1, 2];\n\tpublic static int Count()\n\t{\n\t\tvar n = 0;\n\t\twhile (Make()[1..].Length > n)\n\t\t\tn++;\n\t\treturn n;\n\t}", "expression", 7),
		("public static int Cut(string text, int at)\n\t{\n\t\tvar n = 0;\n\t\twhile (text[(at++)..].Length > n)\n\t\t\tn++;\n\t\treturn n;\n\t}", "span", 6),
		("public static System.Collections.Immutable.ImmutableArray<int> Tail(System.Collections.Immutable.ImmutableArray<int> values) => values[1..];", "expression", 3),
		("public static int Kind(ReadOnlySpan<char> text) => text is ['a', .. var rest] ? rest.Length : 0;", "span", 3),
		("public static bool Bump(ref int at) => at++ < 3;\n\tprivate static int _at;\n\tpublic static void Use()\n\t{\n\t\twhile (Bump(ref _at))\n\t\t{\n\t\t}\n\t}", "out", 7),
		("public static int Bump(ref int at, int by) => at += by;\n\tpublic static int Next() => 1;\n\tpublic static int Use(int[] values) => Bump(ref values[0], Next());", "out", 5),
		("public static int Bump(ref int at) => at++;\n\tpublic static void Use(int at)\n\t{\n\t\tfor (var i = 0; Bump(ref at) < 3; i++)\n\t\t{\n\t\t}\n\t}", "out", 6),
		("public static void Bump(ref int? at) => at = 1;", "out", 3),
		("public static int Count(params HashSet<int> values) => values.Count;", "member", 3),
		("public static T Last<T>(params T[] items) => items[0];\n\tpublic static int Use() => Last(4, 5);", "call", 4),
		("public static int Sum(int[][] rows) => Total(rows);\n\tpublic static int Total(IEnumerable<IEnumerable<int>> rows) => 0;", "type", 3),
		("public static int Text(string text) => Count(text);\n\tpublic static int Count(IEnumerable<char> items) => 0;", "type", 3),
		("public static void Order(List<double> values) => values.Sort();", "call", 3),
		("public static void Order(List<string> values) => values.Sort();", "call", 3),
		("public static bool Drop(List<(int, int)> values) => values.Remove((1, 2));", "call", 3),
		("public static System.Collections.Immutable.ImmutableArray<double> Drop(System.Collections.Immutable.ImmutableArray<double> values) => values.Remove(0.5);", "call", 3),
		("public static (string, int) First(List<(string, int)> values) => values.Find(value => value.Item2 > 0);", "call", 3),
		("public static KeyValuePair<string, int> Last(List<KeyValuePair<string, int>> pairs) => pairs.FindLast(pair => pair.Value > 0);", "call", 3),
		("public static int Where(IList<(int, int)> values) => values.IndexOf((1, 2));", "call", 3),
		("public static List<int> Make() => new List<int> { [0] = 1 };", "initializer", 3),
		("public static int Count(int size)\n\t{\n\t\tvar i = 0;\n\t\twhile (new List<int>(size++).Count > i)\n\t\t\ti++;\n\t\treturn i;\n\t}", "expression", 6),
		("public static int Room(List<int> values) => values.Capacity;", "member", 3),
		("public static void Grow(List<int> values) => values.Capacity += 4;", "member", 3),
		("public static void Order(List<(int, double)> values) => values.Sort();", "call", 3),
		("public static void Order(List<string> values) => values.Sort(StringComparer.OrdinalIgnoreCase);", "call", 3),
		("public static void Order(List<string?> values) => values.Sort(StringComparer.Ordinal);", "call", 3),
		("private sealed class ByLength : IComparer<string>\n\t{\n\t\tpublic int Compare(string? x, string? y) => (x?.Length ?? 0) - (y?.Length ?? 0);\n\t}\n\n\tpublic static void Order(List<string> values) => values.Sort(new ByLength());", "call", 8),
		("public static List<long> Join(SortedSet<int> a) => [.. a];", "expression", 3),
		("public static List<int> Join(ReadOnlySpan<char> a) => [.. a];", "expression", 3),
		("private static readonly List<int> Shared = [1];", "static-state", 3),
		("public static List<long> Join(List<int> a, List<long> b) => [.. a, .. b];", "expression", 3),
		("public static List<int> Join(Queue<int> a) => [.. a];", "expression", 3),
		("public static List<int>[,] Rows() => new List<int>[2, 2];", "type", 3),
		("public static int Count(ISet<int> values) => values.Count;", "type", 3),
		("""
			public static bool Name(ref (int, int)? value)
			{
				value = (1, 2);
				return true;
			}
			""", "out", 3),
		("""
			public static bool Get(out int value) => Take(1, out value);
			public static bool Take<T>(T given, out T value)
			{
				value = given;
				return true;
			}
			""", "out", 3),
		("""
			public static void Fill(int[] values)
			{
				while (Set(out values[0]))
				{
				}
			}
			public static bool Set(out int value)
			{
				value = 1;
				return false;
			}
			""", "out", 5),
		("public static int Calls { get; set; }", "static-state", 3),
		("""
			private static readonly int count = 1;
			public static int Count { get; } = 2;
			""", "member", 4),
		("""
			public static int Value
			{
				set { }
			}
			""", "member", 3),
		("private static int _calls;", "static-state", 3),
		("public static string Show(float value) => \"x\" + value;", "format", 3),
		("public static string Show(double value) => value.ToString(\"N2\");", "format", 3),
		("public static string Show(double value) => value.ToString(\"0.00\", System.Globalization.CultureInfo.InvariantCulture);", "format", 3),
		("public static string Show(double value, string format) => value.ToString(format, System.Globalization.CultureInfo.InvariantCulture);", "format", 3),
		("public static string Show(double value) => value.ToString(\"G0\", System.Globalization.CultureInfo.InvariantCulture);", "format", 3),
		("public static string Show(double value) => $\"{value:F2}\";", "format", 3),
		("public static string Show(double value) => value.ToString(System.Globalization.CultureInfo.CurrentCulture);", "culture", 3),
		("public static string Show(int value) => $\"{value:N0}\";", "format", 3),
		("public static string Show(int value) => $\"{value,5}\";", "format", 3),
		("public static string Show(object value) => \"x\" + value;", "expression", 3),
		("public static bool Starts(string text) => text.StartsWith(\"a\");", "culture", 3),
		("public static int Find(string text) => text.IndexOf(\"a\");", "culture", 3),
		("public static bool Starts(string text) => text.StartsWith(\"a\", StringComparison.CurrentCultureIgnoreCase);", "culture", 3),
		("public static bool Same(string text) => text.Equals(\"a\", StringComparison.InvariantCultureIgnoreCase);", "culture", 3),
		("public static int Last(string text) => text.LastIndexOf(\"a\", StringComparison.OrdinalIgnoreCase);", "call", 3),
		("public static int Find(string text) => text.IndexOf('a', StringComparison.OrdinalIgnoreCase);", "call", 3),
		("public static string Upper(string text) => string.Create(text.Length, text, (span, state) => state.AsSpan().CopyTo(span));", "call", 3),
		("public static string[] Parts(string text, StringSplitOptions options) => text.Split(',', options);", "call", 3),
		("public static string[] Parts(string text) => text.Split(',', 2, StringSplitOptions.None);", "call", 3),
		("public static int Hash(string text) => StringComparer.OrdinalIgnoreCase.GetHashCode(text);", "call", 3),
		("public static void Set(System.Text.StringBuilder text) => text[0] = 'a';", "binding", 3),
		("public static int Capacity(System.Text.StringBuilder text) => text.Capacity;", "member", 3),
		("public static int Read(string text) => int.Parse(text, System.Globalization.CultureInfo.CurrentCulture);", "culture", 3),
		("public static string Upper(string text) => text.ToUpper();", "call", 3),
		("public static string Joined(int a, int b) => string.Join(\",\", a, b);", "call", 3),
		("public static string Joined(object[] parts) => string.Concat(parts);", "call", 3),
		("public static string Joined(string[] parts) => new System.Text.StringBuilder().AppendJoin(',', parts).ToString();", "call", 3),
		("public static string Shown(int value) => $\"{value:x2} {(short)value:X}\";", "format", 3),
		("public static int Cut(System.Text.StringBuilder text) => text.Length--;", "binding", 3),
		("""
			public static void Size(string? text)
			{
				var size = text?.Length;
			}
			""", "expression", 5),
		("public static int? First(int[]? values) => values?[0];", "expression", 3),
		("public static int Size(string?[]? texts, int at) => texts?[at++]?.Length ?? 0;", "expression", 3),
		("public static int Size(string?[]? texts, int[] sizes) => texts?[0]?.Length ?? sizes[Next()];\n\tpublic static int Next() => 0;", "expression", 3),
		("public static int Count(List<int>? values) => values?[1..].Count ?? 0;", "expression", 3),
		("public static int Next(int value) => unchecked(value++);", "expression", 3),
		("""
			public static int Pick(int value)
			{
			start:
				if (value > 0)
				{
					value--;
					goto start;
				}

				return value;
			}
			""", "statement", 5),
		("""
			public static int Pick(int value)
			{
				var result = 0;
				switch (value)
				{
					case 1:
						if (result == 0)
							break;
						result = 2;
						break;
				}
				return result;
			}
			""", "switch", 10),
		("""
			public static int Pick(int value)
			{
				switch (value)
				{
					case 1:
						var held = 2;
						return held;
					default:
						held = 3;
						return held;
				}
			}
			""", "switch", 11),
		("public static int Pick(int value) => value switch { 1 => 2, 2 => 3 };", "switch", 3),
		("public static int Pick(int value) => value switch { 1 => 2, _ when value > 0 => 3 };", "switch", 3),
		("public static int Pick(int[] values) => values switch { [1, .. var rest] => rest.Length, _ => 3 };", "expression", 3),
		("public static int Sum(ReadOnlySpan<int> values) => values.Length;\n\tpublic static void Use(int[] values, bool given)\n\t{\n\t\twhile (given && Sum([.. values]) > 0)\n\t\t\tgiven = false;\n\t}", "span", 6),
		("public static int Sum(ReadOnlySpan<int> values) => values.Length;\n\tpublic static void Use(int count)\n\t{\n\t\twhile (Sum(stackalloc int[count]) > 0)\n\t\t\tcount--;\n\t}", "span", 6),
		("private static readonly int[] Table = [1, Environment.ProcessorCount];", "expression", 3),
		("public sealed class Bag\n\t{\n\t\tpublic int Count => 1;\n\t\tpublic int this[int index] => index;\n\t}\n\tpublic static bool Pair(Bag bag) => bag is [1];", "expression", 8),
		("public static bool Any(int[]? values) => values?.Length > 0;", "expression", 3),
		("public static bool Normal(double value) => double.IsNormal(value);", "call", 3),
		("public static int Broken() => missing;", "csharp", 3),
		("""
			public static int Count(ReadOnlySpan<char> text) => text.Length;
			public static string Make() => "made";
			public static void Use(bool given)
			{
				while (given && Count(Make()) > 0)
					given = false;
			}
			""", "span", 7),
		("public static void Use(ReadOnlySpan<char> text, bool given)\n\t{\n\t\twhile (given && text.Trim().Length > 0)\n\t\t\tgiven = false;\n\t}", "span-return", 5),
		("public static bool Same(ReadOnlySpan<char> text) => text.Equals(\"a\", StringComparison.CurrentCulture);", "culture", 3),
		("public static bool Same(ReadOnlySpan<char> text) => text.SequenceEqual(\"a\", EqualityComparer<char>.Default);", "call", 3),
		("public static void Skip(ReadOnlySpan<char> text, int at, bool given)\n\t{\n\t\twhile (given && text.Slice(at++).Length > 0)\n\t\t\tgiven = false;\n\t}", "span", 5),
		("public static int Sum(ReadOnlySpan<ulong> values) => values.Length;", "span", 3),
		("public static int Count(ReadOnlySpan<int?> values) => values.Length;", "span", 3),
		("""
			public static int Count(ReadOnlySpan<int> values) => values.Length;
			public static int[] Make() => new int[2];
			public static void Use(bool given)
			{
				while (given && Count(Make()) > 0)
					given = false;
			}
			""", "span", 7),
		("""
			public static int Count(ReadOnlySpan<char> text) => text.Length;
			public static bool Next(ref int at) => at++ > 0;
			public static void Use(string text, int at)
			{
				while (Count(Next(ref at) ? text : "") > 0)
					at = 0;
			}
			""", "span", 7),
		("public static int Count(System.Buffers.SearchValues<byte> values) => values.Contains(1) ? 1 : 0;", "type", 3),
		("public static bool Has(string text) => text.AsSpan().ContainsAny(System.Buffers.SearchValues.Create([\"ab\"], StringComparison.Ordinal));", "call", 3),
		("""
			public static int Count(ReadOnlySpan<int> values) => values.Length;
			public static int Use(int[] values)
			{
				var count = 0;
				while (Count(values.Length > 0 ? values : new int[1]) > count)
					count++;
				return count;
			}
			""", "span", 7),
		("""
			public static int Use(Span<long> values)
			{
				Span<long> scratch = stackalloc long[] { 1, 2 };
				return scratch.Length + values.Length;
			}
			""", "span", 5),
		("public static int Size(int[] values) => values.AsMemory().Length;", "type", 3),
		("public static int Size(string text) => text.AsMemory(start: 1).Length;", "call", 3),
		("public static int Size(string text) => text.AsMemory(^1).Length;", "call", 3),
		("public static bool Shared(string text) => text.AsSpan().Overlaps(text.AsSpan(1));", "span", 3),
		("public static bool Has(ReadOnlySpan<long> values) => values.Contains(3L);", "call", 3),
		("public static bool Write(Span<char> buffer, int n) => buffer.TryWrite(System.Globalization.CultureInfo.CurrentCulture, $\"{n}\", out _);", "culture", 3),
		("""
			public static bool Next(int[] at) => at[0]++ > 0;
			public static void Use(ReadOnlySpan<char> text, int[] at)
			{
				while ((at[0] switch { 0 when Next(at) => text, _ => text[1..] }).Length > 0)
					at[0] = 0;
			}
			""", "span", 6),
		("public static int Make() => new System.Collections.Concurrent.ConcurrentDictionary<string, int>(4, 8).Count;", "call", 3),
		("public static int Make() => new System.Collections.Concurrent.ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase).Count;", "call", 3),
		("public static bool Update(System.Collections.Concurrent.ConcurrentDictionary<string, int> d) => d.TryUpdate(\"a\", 1, 0);", "call", 3),
		("public static bool Make() => new System.Runtime.CompilerServices.ConditionalWeakTable<string, string>().TryAdd(\"a\", \"b\");", "key", 3),
		("public sealed class Box\n\t{\n\t}\n\n\tpublic static int Count(System.Runtime.CompilerServices.ConditionalWeakTable<Box, string> t)\n\t{\n\t\tvar n = 0;\n\t\tforeach (var pair in t)\n\t\t\tn++;\n\t\treturn n;\n\t}", "statement", 10),
		("public static bool Same(int a, int b) => EqualityComparer<int>.Default.Equals(a, b);", "call", 3),
		("public sealed class Modulo : IEqualityComparer<int>\n\t{\n\t\tpublic bool Equals(int x, int y) => x == y;\n\n\t\tpublic int GetHashCode(int obj) => obj;\n\t}", "type", 3),
		("public static System.Collections.Immutable.ImmutableArray<int> Move() => System.Collections.Immutable.ImmutableArray.CreateBuilder<int>(1).MoveToImmutable();", "call", 3),
		("public sealed class View(SortedDictionary<int, int> d) : System.Collections.ObjectModel.ReadOnlyDictionary<int, int>(d)\n\t{\n\t}", "call", 3),
	];

	[VerifyTest]
	[RowSource(nameof(RefusedSources))]
	public void AConstructOutsideTheSubsetIsRefusedInItsFile(string source, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Source, string Rule, int Line)[] RefusedSources =
	[
		("""
			using System.Runtime.CompilerServices;

			internal sealed class Writer
			{
				public int Parts;

				public void Write([InterpolatedStringHandlerArgument("")] ref Handler value)
				{
				}
			}

			[InterpolatedStringHandler]
			internal ref struct Handler
			{
				private readonly Writer _writer;

				public Handler(int literalLength, int formattedCount, Writer writer) => _writer = writer;

				public void AppendLiteral(string text) => _writer.Parts++;

				public void AppendFormatted(int value) => _writer.Parts++;

				public void AppendFormatted(int value, string format) => _writer.Parts++;
			}

			internal static class Writes
			{
				public static void Hex(Writer writer, int value) => writer.Write($"{value:x}");
			}
			""", "call", 28),
		("""
			internal sealed class Sample
			{
				private readonly char[] _chars = new char[4];

				public ReadOnlySpan<char> this[int index]
				{
					get => _chars.AsSpan(index);
					set => value.CopyTo(_chars);
				}
			}
			""", "member", 5),
		("""
			internal sealed class Cells
			{
				private readonly int[] _values = new int[4];

				public ref int this[int at] => ref _values[at];

				public void Fill() => this[0] = 3;

				public int First()
				{
					ref var first = ref this[0];
					return first;
				}
			}
			""", "expression", 11),
		("""
			internal sealed class Cells
			{
				private readonly int[] _values = new int[4];

				public ref int this[int at] => ref _values[at];

				public static int Read(in int value) => value;

				public int First() => Read(in this[0]);
			}
			""", "expression", 9),
		("""
			internal struct Cell
			{
				public int X;
			}

			internal sealed class Cells
			{
				private readonly Cell[] _cells = new Cell[2];

				public ref readonly Cell this[int at] => ref _cells[at];
			}
			""", "member", 10),
		("""
			internal struct Cell
			{
				public int X;
			}

			internal static class Sample
			{
				public static Cell[] Copy(ReadOnlySpan<Cell> cells) => cells.ToArray();
			}
			""", "struct-copy", 8),
		("""
			internal static class Sample
			{
				public static int Count(System.Buffers.ArrayBufferWriter<int> writer) => writer.WrittenCount;
			}
			""", "type", 3),
		("""
			internal static class Sample
			{
				public static int Size(System.Buffers.ArrayBufferWriter<byte> writer) => writer.GetMemory().Length;
			}
			""", "type", 3),
		("""
			internal static class Sample
			{
				public static void Write(System.Buffers.IBufferWriter<byte> writer) => writer.Advance(1);
			}
			""", "type", 3),
		("""
			internal sealed class Output : System.Buffers.IBufferWriter<byte>
			{
				private readonly System.Buffers.ArrayBufferWriter<byte> _inner = new();

				public void Advance(int count) => _inner.Advance(count);

				public Memory<byte> GetMemory(int sizeHint = 0) => _inner.GetMemory(sizeHint);

				public Span<byte> GetSpan(int sizeHint = 0) => _inner.GetSpan(sizeHint);

				public static void Write(Output output)
				{
					using var json = new System.Text.Json.Utf8JsonWriter(output);
				}
			}
			""", "type", 13),
		("""
			internal static class Sample
			{
				public static int Size() => System.Buffers.ArrayPool<int>.Create().Rent(4).Length;
			}
			""", "call", 3),
		("""
			internal static class Sample
			{
				public static void Write(System.IO.Stream stream, byte[] bytes) => stream.Write(bytes.AsSpan());
			}
			""", "call", 3),
		("""
			internal static class Sample
			{
				public static void Write(System.IO.TextWriter writer) => writer.Write(42);
			}
			""", "call", 3),
		("""
			internal static class Sample
			{
				public static System.Text.Json.JsonWriterOptions Indented()
				{
					var options = new System.Text.Json.JsonWriterOptions();
					options.Indented = true;
					return options;
				}
			}
			""", "initializer", 6),
		("""
			internal static class Sample
			{
				public static readonly System.Text.Json.JsonWriterOptions Options = new() { NewLine = "\n" };
			}
			""", "initializer", 3),
		("""
			internal static class Sample
			{
				private static readonly System.IO.StringWriter Log = new();

				public static void Write(string text) => Log.Write(text);
			}
			""", "static-state", 3),
		("""
			internal class Cells
			{
				public virtual int this[int at] => at;
			}
			""", "member", 3),
		("""
			internal sealed class Tree
			{
				private readonly int[] _values = new int[4];
				private int _start;

				public Span<int> Low => _values.AsSpan(Next(), 2);

				public int Next() => _start++;

				public int Use()
				{
					var count = 0;
					while (Low[0] > count)
						count++;
					return count;
				}
			}
			""", "span-return", 13),
		("""
			internal delegate int Step(int value);

			internal sealed class Counter
			{
				public int Next(int value) => value + 1;

				public static Counter Make() => new Counter();

				public static int Count()
				{
					var count = 0;
					while (Use(Make().Next, count))
						count++;
					return count;
				}

				private static bool Use(Step step, int count) => step(count) < 3;
			}
			""", "expression", 12),
		("""
			internal sealed class Sample
			{
				static Sample()
				{
				}
			}
			""", "member", 3),
		("""
			internal sealed class Box
			{
				public int Value { get; set; }
			}

			internal static class Sample
			{
				public static int Read(Box box) => box.Value;

				public static int Use()
				{
					var count = 0;
					while (Read(new Box { Value = count }) < 3)
						count++;
					return count;
				}
			}
			""", "initializer", 13),
		("""
			internal sealed class Box
			{
				public Box? Inner { get; set; }

				public int Value { get; set; }

				public static Box Make() => new Box { Inner = { Value = 2 } };
			}
			""", "initializer", 7),
		("""
			internal sealed class Box
			{
				public int A { get; set; }
			}

			internal sealed class Sample
			{
				private readonly Box?[] _boxes = new Box?[2];
				private int _n;

				private int Next() => _n++;

				public void Fill() => _boxes[Next()] = new Box { A = Next() };
			}
			""", "initializer", 13),
		("""
			internal sealed class Box
			{
				public int A { get; set; }

				public Box? Inner { get; set; }
			}

			internal static class Sample
			{
				public static void Fill(Box box)
				{
					box.Inner = new Box { A = 1 };
				}
			}
			""", "initializer", 12),
		("""
			internal sealed class Sample
			{
				private readonly bool _parsed = Parse(1, out var digit);

				public static bool Parse(int value, out int digit)
				{
					digit = value;
					return true;
				}
			}
			""", "out", 3),
		("""
			internal sealed class Sample
			{
				public Sample()
				{
				}

				public Sample(int value)
				{
				}

				public int OfInt() => 1;
			}
			""", "overload", 7),
		("""
			internal enum Wide : long
			{
				One,
			}
			""", "type", 1),
		("""
			internal enum Side
			{
				North, Up = 0,
			}

			internal static class Sample
			{
				public static string Show(Side side) => $"{side}";
			}
			""", "expression", 8),
		("""
			internal static partial class Sample
			{
				static partial void Hook();
			}
			""", "member", 3),
		("""
			internal struct Counter
			{
				public int Count;
			}

			internal static class Sample
			{
				public static void Reset(ref Counter counter) => counter = new Counter();
			}
			""", "struct-copy", 8),
		("""
			internal static class Sample
			{
				[InauguralSwim.TargetName("scale")]
				public static int Scale(int value) => value;

				public static double Scale(double value) => value;
			}
			""", "target-name", 3),
		(StructSample("public static T Keep<T>(T value)\n\t\twhere T : struct\n\t{\n\t\tvar kept = value;\n\t\treturn kept;\n\t}"), "struct-copy", 11),
		(StructSample("public static void Fill(Counter[] counters) => Array.Fill(counters, new Counter());"), "struct-copy", 8),
		(StructSample("public static Counter[] Listed(List<Counter> counters) => counters.ToArray();"), "struct-copy", 8),
		(StructSample("public static Counter[] Make() => new Counter[2];", "\n\n\tpublic Counter() => Count = 1;"), "struct", 10),
		(StructSample("public static Counter Zero() => default;", "\n\n\tpublic Counter() => Count = 1;"), "struct", 10),
		(StructSample("public static int Count() => 1;", "\n\n\tpublic Counter Copy() => this;"), "member", 5),
		("internal readonly struct Pair\n{\n\tpublic Pair()\n\t{\n\t\tA = 1;\n\t}\n\n\tpublic int A { get; }\n}\n\ninternal static class Sample\n{\n\tpublic static int Read()\n\t{\n\t\tPair pair;\n\t\tpair = new Pair();\n\t\treturn pair.A;\n\t}\n}\n", "struct", 15),
		("internal readonly struct Pair\n{\n\tpublic Pair()\n\t{\n\t\tA = 1;\n\t}\n\n\tpublic int A { get; }\n}\n\ninternal static class Sample\n{\n\tpublic static int Read() => default(Pair).A;\n}\n", "struct", 13),
		("internal sealed record Point(int X)\n{\n\tpublic bool Equals(Point? other) => other is not null && X == other.X;\n}\n", "record", 3),
		("internal readonly struct Pair\n{\n\tpublic int A { get; }\n\n\tpublic override bool Equals(object? obj) => obj is Pair;\n\n\tpublic override int GetHashCode() => 1;\n}\n", "record", 5),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static int Length(Point p) => p.ToString().Length;\n}\n", "record", 5),
		("internal record Mark(string Name)\n{\n\tpublic override string ToString() => Name;\n}\n\ninternal sealed record Pin(string Name, int Size) : Mark(Name);\n", "record", 3),
		("internal record Mark(string Name)\n{\n\tpublic virtual bool Equals(Mark? other) => other is not null && Name == other.Name;\n\n\tpublic override int GetHashCode() => Name.Length;\n}\n\ninternal sealed record Pin(string Name, int Size) : Mark(Name)\n{\n\tpublic bool Equals(Pin? other) => other is not null && Size == other.Size;\n\n\tpublic override int GetHashCode() => Size;\n}\n", "record", 10),
		("internal sealed class Failure : NotSupportedException\n{\n\tpublic Failure()\n\t{\n\t}\n}\n", "exception", 3),
		("internal sealed class Failure : NotSupportedException;\n", "exception", 1),
		("internal sealed class Tile\n{\n\tpublic override bool Equals(object? obj) => obj is Tile;\n\n\tpublic bool Equals(Tile? other) => other is not null;\n\n\tpublic override int GetHashCode() => 1;\n}\n", "member", 3),
		("internal sealed class Tile : IEquatable<Tile>\n{\n\tpublic bool Equals(Tile? other) => other is not null;\n\n\tpublic bool Equals(int other) => other > 0;\n\n\tpublic override bool Equals(object? obj) => obj is Tile;\n\n\tpublic override int GetHashCode() => 1;\n}\n", "member", 7),
		("internal sealed class Tile : IEquatable<string>\n{\n\tpublic bool Equals(string? other) => other is not null;\n}\n", "type", 1),
		("internal static class Sample\n{\n\tpublic static bool Same(object a) => a is int;\n}\n", "expression", 3),
		("internal static class Sample\n{\n\tpublic static object Box(int a) => a;\n}\n", "object", 3),
		("internal struct Cell\n{\n\tpublic int A;\n}\n\ninternal static class Sample\n{\n\tpublic static object Box(Cell c) => c;\n}\n", "object", 8),
		("internal static class Sample\n{\n\tpublic static object Box<T>(T value) => value;\n}\n", "object", 3),
		("internal static class Sample\n{\n\tpublic static object Box<T>(T value)\n\t\twhere T : IComparable<T> => (object)value;\n}\n", "object", 4),
		("internal static class Sample\n{\n\tpublic static bool Has(object a) => a is List<int>;\n}\n", "expression", 3),
		("internal static class Sample\n{\n\tpublic static bool Same(object a, object b) => a == b;\n}\n", "expression", 3),
		("internal static class Sample\n{\n\tpublic static bool Same(string a, string b) => Equals(a, b);\n}\n", "call", 3),
		("internal class Open\n{\n}\n\ninternal sealed class Sub : Open\n{\n\tpublic Sub Twin() => (Sub)MemberwiseClone();\n}\n", "call", 7),
		("internal sealed class Fixed\n{\n\tprivate readonly List<int> _items = new();\n\n\tpublic Fixed Twin() => (Fixed)MemberwiseClone();\n}\n", "member", 3),
		("internal static class Sample\n{\n\tpublic static long Get(long[,] grid) => grid[0, 0];\n}\n", "type", 3),
		("internal static class Sample\n{\n\tpublic static int Get()\n\t{\n\t\tvar g = new int[,] { { 1 } };\n\t\treturn g[0, 0];\n\t}\n}\n", "expression", 5),
		("internal static class Sample\n{\n\tpublic static int Hash(string a) => a.GetHashCode(StringComparison.Ordinal);\n}\n", "call", 3),
		("internal sealed class Tile\n{\n\tpublic override bool Equals(object? obj) => ReferenceEquals(obj, this);\n\n\tpublic override int GetHashCode() => 1;\n}\n", "call", 3),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static void Moved(Point p, bool given)\n\t{\n\t\twhile (given && (p with { X = 1 }).X > 0)\n\t\t\tgiven = false;\n\t}\n}\n", "initializer", 7),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static void Moved(Point p, bool given, bool far)\n\t{\n\t\twhile (given && (far ? p with { X = 9 } : p).X > 0)\n\t\t\tgiven = false;\n\t}\n}\n", "initializer", 7),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static void Fill(Point?[] points, int i) => points[i] = new Point(i++) { X = 1 };\n}\n", "initializer", 5),
		("internal sealed record Point(int X)\n{\n\tpublic int X { get; init; } = 2;\n}\n", "record", 1),
		("internal sealed class Point\n{\n\tpublic int X;\n\n\tpublic void Deconstruct(out int x, out int y)\n\t{\n\t\tx = X;\n\t\ty = X;\n\t}\n}\n\ninternal static class Sample\n{\n\tpublic static int Sum(Point p)\n\t{\n\t\tvar (x, y) = p;\n\t\treturn x + y;\n\t}\n}\n", "tuple", 16),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static bool Same(Point?[] a, int i, Point b) => a[i++] == b;\n}\n", "record", 5),
		("internal sealed class Box(int value)\n{\n\tpublic int Value => value;\n\n\tpublic int _value => 1;\n}\n", "member", 1),
		("internal struct Counter\n{\n\tpublic int Count;\n\n\tpublic static Counter Reset(ref Counter counter) => counter with { Count = 0 };\n}\n", "record", 5),
		("internal static class Sample\n{\n\tpublic static int Count(IEnumerable<IReadOnlyList<int>> rows) => 0;\n\n\tpublic static int Rows(List<int[]> rows) => Count(rows);\n}\n", "type", 5),
		(StructSample("public static int Reset(Counter[] counters)\n\t{\n\t\tref var counter = ref counters[0];\n\t\tcounter = default;\n\t\treturn counter.Count;\n\t}"), "struct-copy", 11),
		("internal sealed class Sample\n{\n\tprivate int _count;\n\n\tpublic int Bump()\n\t{\n\t\tref var count = ref _count;\n\t\treturn ++count;\n\t}\n}\n", "expression", 7),
		("[System.Runtime.CompilerServices.InlineArray(4)]\ninternal struct Four\n{\n\tprivate int _element;\n}\n\ninternal sealed class Sample\n{\n\tprivate Four _four;\n\n\tpublic int First()\n\t{\n\t\tvar copy = _four;\n\t\treturn copy[0];\n\t}\n}\n", "struct-copy", 13),
		("[System.Runtime.CompilerServices.InlineArray(4)]\ninternal struct Four\n{\n\tprivate int _element;\n}\n\ninternal record struct Held(int Size)\n{\n\tpublic Four Values;\n}\n", "struct-copy", 9),
		("[System.Runtime.CompilerServices.InlineArray(4)]\ninternal struct Four\n{\n\tprivate int _element;\n}\n\ninternal struct Holder\n{\n\tpublic Four Values;\n}\n\ninternal static class Sample\n{\n\tpublic static int First(Holder holder)\n\t{\n\t\tvar copy = holder;\n\t\treturn copy.Values[0];\n\t}\n}\n", "struct-copy", 16),
		(StructSample("public static int Reset(Counter[] counters, Counter other)\n\t{\n\t\tref var counter = ref counters[0];\n\t\tcounters[1] = other;\n\t\treturn counter.Count;\n\t}"), "struct-copy", 11),
		("internal static class Sample\n{\n\tpublic static int Sum(int[,] grid)\n\t{\n\t\tvar sum = 0;\n\t\tforeach (var cell in grid)\n\t\t\tsum += cell;\n\t\treturn sum;\n\t}\n}\n", "statement", 6),
		("internal static class Sample\n{\n\tpublic static long Half(long value) => value >>> 1;\n}\n", "expression", 3),
		("internal static class Sample\n{\n\tpublic static int Size()\n\t{\n\t\t(string Name, int Size) entry = default;\n\t\treturn entry.Size;\n\t}\n}\n", "tuple", 5),
		("internal static class Sample\n{\n\tprivate static int Pair(int a, int b) => a - b;\n\n\tpublic static int Count(int[] values)\n\t{\n\t\tvar i = 0;\n\t\twhile (Pair(b: values[i++], a: values[i++]) > 0)\n\t\t{\n\t\t}\n\n\t\treturn i;\n\t}\n}\n", "call", 8),
		("internal sealed class Slots\n{\n\tprivate readonly int[] _values = new int[2];\n\n\tpublic int this[int at]\n\t{\n\t\tget => _values[at];\n\t\tset => _values[at] = value;\n\t}\n\n\tpublic int Fill(int n)\n\t{\n\t\twhile ((this[0] = n--) > 0)\n\t\t{\n\t\t}\n\n\t\treturn n;\n\t}\n}\n", "expression", 13),
		("internal sealed class Sample\n{\n\tpublic static int Count(List<int>[] lists, int at)\n\t{\n\t\twhile ((lists[at++]?.Count ?? 0) > 0)\n\t\t{\n\t\t}\n\n\t\treturn at;\n\t}\n}\n", "expression", 5),
		("internal sealed record Point(int X);\n\ninternal static class Sample\n{\n\tpublic static bool Drop(List<Point> points) => points.Remove(new Point(1));\n}\n", "call", 5),
	];

	/// <summary>A struct Counter that is not readonly, with <paramref name="counter"/> as its last members, and a class Sample of <paramref name="members"/>.</summary>
	private static string StructSample(string members, string counter = "") =>
		"internal struct Counter\n{\n\tpublic int Count;" + counter + "\n}\n\ninternal static class Sample\n{\n\t" + members + "\n}\n";

	[VerifyTest]
	[Row("public static int Top()\n\t{\n\t\tvar cents = new List<int> { 199, 250 };\n\t\treturn cents.Max();\n\t}", 6)]
	[Row("public static int Top(int[] cents)\n\t{\n\t\tvar top = cents.Max();\n\t\treturn top;\n\t}", 5)]
	[Row("public static int Top(int[] cents)\n\t{\n\t\tvar all = from cent in cents where cent > 0 select cent;\n\t\treturn 0;\n\t}", 5)]
	public void LinqIsRefusedOnceAtItsLineWithTheRuleLinq(string member, int line)
	{
		var source = "internal static class Sample\n{\n\t" + member + "\n}\n";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == "csharp").Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Problems.Where(problem => problem.Line == line).Select(problem => problem.Rule).Should().Equal(["linq"]);
		result.Problems.Single(problem => problem.Line == line).Text.Should().Contain("Write a loop.");
	}

	[VerifyTest]
	[Row("public static int Size(System.Collections.ObjectModel.Collection<int> cents)\n\t{\n\t\treturn cents.Count;\n\t}", 5)]
	[Row("public static int Size(System.Collections.ObjectModel.Collection<int> cents) => cents.Count;", 3)]
	[Row("public static int Size(System.Collections.ObjectModel.Collection<int> cents) => cents[0] + cents.IndexOf(250);", 3)]
	[Row("public static int Size()\n\t{\n\t\tvar cents = new System.Collections.ObjectModel.Collection<int> { 199, 250 };\n\t\treturn cents.Count;\n\t}", 5)]
	[Row("public static int Size()\n\t{\n\t\tvar cents = new System.Collections.ObjectModel.Collection<int> { 199, 250 };\n\t\treturn cents.Count;\n\t}", 6)]
	public void WhatIsDoneWithAValueOfARefusedTypeIsRefusedOnceAsTheType(string member, int line)
	{
		var source = "internal static class Sample\n{\n\t" + member + "\n}\n";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Line == line).Should().Equal(
			[new Problem("Sample.cs", line, "type", "The type System.Collections.ObjectModel.Collection<int> has no lowering.")]);
		result.Problems.Where(problem => problem.Rule != "type").Should().BeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// TypeScript makes a static field whose value names another type of its unit, and one that reads such a field of its
	/// own type, a getter that makes the value on its first read. Dart and Java, whose static fields are made after the
	/// types they name, keep the fields.
	/// </summary>
	[VerifyTest]
	public void TypeScriptMakesAStaticFieldThatNamesAnotherTypeOfItsUnitOnItsFirstRead()
	{
		var source = """
			internal sealed record Leaf(int Size);

			internal static class Sample
			{
				private static readonly Leaf First = new Leaf(1);

				public static readonly int Size = First.Size;

				public static readonly int Plain = 2 * 3;
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("\tprivate static First_v: Leaf | null = null;\n\tprivate static First_m: boolean = false;\n");
		ts.Should().Contain("\tstatic readonly Plain: number = 6;\n");
		ts.Should().Contain(
			"\tprivate static get First(): Leaf {\n\t\tif (!Sample.First_m) {\n\t\t\tSample.First_m = true;\n\t\t\tSample.First_v = new Leaf(1);\n\t\t}\n\t\treturn Sample.First_v!;\n\t}\n");
		ts.Should().Contain("\tstatic get Size(): number {\n");
		result.Files["dart"]["code/sample.dart"].Should().Contain("\tstatic final Leaf First = Leaf(1);\n");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("\tprivate static final Leaf First = new Leaf(1);\n");
	}

	[VerifyTest]
	public void StaticFieldsAreGettersOnlyForATargetWithoutLazyStaticFields()
	{
		var getters = Pass.All.OfType<StaticFieldsAsGetters>().Single();

		foreach (var target in Target.All)
			getters.Selects(target.Profile).Should().Be(target.Name == "ts", target.Name);
	}

	[VerifyTest]
	public void OutsAreCellsOnlyForATargetWithOutCells()
	{
		var cells = Pass.All.OfType<OutsAsCells>().Single();

		foreach (var target in Target.All)
			cells.Selects(target.Profile).Should().Be(target.Name == "ts", target.Name);
	}

	[VerifyTest]
	public void SlicesAreReadsOnlyForATargetWithoutPackedSpans()
	{
		var slices = Pass.All.OfType<SlicesAsReads>().Single();

		foreach (var target in Target.All)
			slices.Selects(target.Profile).Should().Be(target.Name == "ts", target.Name);
	}

	/// <summary>
	/// TypeScript writes the offset and the length of a member that only slices at its call, and reads a receiver or an
	/// argument with a side effect once and first. A virtual member and an override return the packed number. Dart and Java
	/// keep it for each.
	/// </summary>
	[VerifyTest]
	public void TypeScriptWritesAReturnedSliceAtTheCallWhereTheMemberOnlyReads()
	{
		var source = """
			using System;

			public class Text
			{
				private readonly int[] _items = new int[8];
				private int _at;

				public ReadOnlySpan<int> Rest => _items.AsSpan(_at);

				public ReadOnlySpan<int> Tail => Rest[1..];

				private ReadOnlySpan<int> Before => _items.AsSpan(0, _at);

				public virtual ReadOnlySpan<int> Part => _items.AsSpan(0, _at);

				public ReadOnlySpan<int> From(int start, int end) => _items.AsSpan(_at + start, Math.Max(end - start, 0));

				public int Move() => ++_at;

				public int Own()
				{
					var before = Before;
					return before.Length;
				}
			}

			public sealed class Heir : Text
			{
				public override ReadOnlySpan<int> Part => Rest;
			}

			public static class Sample
			{
				public static int Read(ReadOnlySpan<int> values) => values.Length + values[0];

				public static Text Make() => new Text();

				public static int Plain(Text text)
				{
					var rest = text.Rest;
					return Read(rest);
				}

				public static int Nested(Text text)
				{
					var tail = text.Tail;
					return Read(tail);
				}

				public static int Moved(Text text)
				{
					var from = text.From(text.Move(), 3);
					return Read(from);
				}

				public static int Made()
				{
					var made = Make().Rest;
					return Read(made);
				}

				public static int Loop(Text text)
				{
					var i = 0;
					while (i < text.Rest.Length)
						i++;
					return i;
				}

				public static int Packed(Text text)
				{
					var filled = text.Part;
					return Read(filled);
				}
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var text = result.Files["ts"]["code/Text.ts"];
		text.Should().Contain("\t_at: number = 0;\n");
		text.Should().Contain("\tget rest(): number {\n");
		text.Should().NotContain("before(): number");
		text.Should().Contain("\t\tlet before_n: number = this._at;\n");
		var ts = result.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("\t\tlet rest_o: number = text._at;\n\t\tlet rest_n: number = text._items.length - text._at;\n\t\tlet rest_a: Int32Array = text._items;\n");
		ts.Should().Contain("\t\tlet tail_o: number = text._at + 1;\n\t\tlet tail_n: number = (text._items.length - text._at) - 1;\n");
		Regex.IsMatch(ts, @"let (\$s\d+): Text = text;\n\t\tlet (\$s\d+): number = text\.move\(\);\n\t\tlet from_o: number = \1\._at \+ \2;\n\t\tlet from_n: number = Math\.max\(3 - \2, 0\);").Should().BeTrue(ts);
		Regex.Matches(ts, @"= Sample\.make\(\);").Count.Should().Be(1, ts);
		ts.Should().Contain("while (i < (text._items.length - text._at)) {");
		ts.Should().Contain("let filled_p: number = text.part;");
		result.Files["dart"]["code/sample.dart"].Should().Contain("int rest_p = text.rest;");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("long rest_p = text.rest();");
	}

	/// <summary>
	/// TypeScript passes the slice of a member that runs statements, or returns from several places, through the static cells
	/// of its class, which each return writes last and the caller reads right after the call. A member with a finally, a
	/// virtual one and one with an out parameter return the packed number, and Dart and Java keep it for each.
	/// </summary>
	[VerifyTest]
	public void TypeScriptPassesASliceThroughCellsWhereTheMemberDoesMoreThanRead()
	{
		var source = """
			using System;

			public class Text
			{
				private readonly int[] _items = new int[8];
				private int _at;

				public ReadOnlySpan<int> Skip(int count)
				{
					_at += count;
					return _items.AsSpan(_at);
				}

				public ReadOnlySpan<int> Again(int count) => Skip(count);

				public ReadOnlySpan<int> Counted() => _items.AsSpan(Move());

				public ReadOnlySpan<int> Undone()
				{
					try
					{
						return _items.AsSpan(_at);
					}
					finally
					{
						_at--;
					}
				}

				public virtual ReadOnlySpan<int> Open()
				{
					_at++;
					return _items.AsSpan(_at);
				}

				public ReadOnlySpan<int> Told(out int at)
				{
					at = _at++;
					return _items.AsSpan(_at);
				}

				public ReadOnlySpan<int> Uncalled()
				{
					_at++;
					return _items.AsSpan(_at);
				}

				public int Own()
				{
					var half = Half(4);
					return half.Length;
				}

				private int Move() => ++_at;

				private ReadOnlySpan<int> Half(int count)
				{
					if (count > _at)
						return [];
					return _items.AsSpan(_at, count / 2);
				}
			}

			public static class Sample
			{
				public static int Read(ReadOnlySpan<int> values) => values.Length + values[0];

				public static int Cells(Text text)
				{
					var again = text.Again(text.Counted().Length);
					return Read(again);
				}

				public static int Packed(Text text)
				{
					var undone = text.Undone();
					var open = text.Open();
					var told = text.Told(out var at);
					return Read(undone) + Read(open) + Read(told) + at;
				}
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var text = result.Files["ts"]["code/Text.ts"];
		text.Should().Contain("\tstatic $offset: number = 0;\n").And.Contain("\tstatic $count: number = 0;\n");
		text.Should().Contain("\tskip(count: number): number {\n\t\tthis.skip$cells(count);\n\t\treturn Text.$offset * 67108864 + Text.$count;\n\t}\n");
		text.Should().Contain("\tskip$cells(count: number): void {\n\t\tthis._at += count;\n\t\tText.$offset = this._at;\n\t\tText.$count = this._items.length - this._at;\n\t}\n");
		Regex.IsMatch(text, @"again\$cells\(count: number\): void \{\n\t\tthis\.skip\$cells\(count\);\n\t\tlet (\$o\d+): number = Text\.\$offset;\n\t\tlet (\$n\d+): number = Text\.\$count;\n\t\tText\.\$offset = \1;\n\t\tText\.\$count = \2;\n").Should().BeTrue(text);
		Regex.IsMatch(text, @"let (\w+): number = this\.move\(\);\n\t\tText\.\$offset = \1;\n\t\tText\.\$count = this\._items\.length - \1;\n").Should().BeTrue(text);
		text.Should().Contain("\t\tthis.half$cells(4);\n\t\tlet half_n: number = Text.$count;\n").And.Contain("\tprivate half$cells(count: number): void {\n");
		foreach (var member in new[] { "half(count", "undone$cells", "open$cells", "told$cells", "uncalled$cells" })
			text.Should().NotContain(member);
		var ts = result.Files["ts"]["code/Sample.ts"];
		Regex.IsMatch(ts, @"text\.counted\$cells\(\);\n\t\tlet (\w+): number = Text\.\$count;\n[^}]*text\.again\$cells\(\1\);\n\t\tlet again_o: number = Text\.\$offset;\n\t\tlet again_n: number = Text\.\$count;\n").Should().BeTrue(ts);
		foreach (var call in new[] { "text.undone()", "text.open()", "text.told(" })
			ts.Should().Contain($"_p: number = {call}");
		result.Files["dart"]["code/sample.dart"].Should().Contain("int again_p = text.again(");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("long again_p = text.again(");
	}

	/// <summary>
	/// Each class whose members write cells has two of its own. Those of a class that extends another with cells, in its unit
	/// or below it, are written <c>override</c>, which the package's noImplicitOverride asks for and which tsc refuses where
	/// no base class has them.
	/// </summary>
	[VerifyTest]
	public void TypeScriptWritesTheCellsOfADerivedClassAsOverrides()
	{
		static string Class(string name, string? extended) => $$"""
			using System;
			using Below;

			namespace {{(name == "Root" ? "Below" : "Above")}};

			public class {{name}}{{(extended is null ? "" : " : " + extended)}}
			{
				private readonly int[] _of{{name}} = new int[8];
				private int _at{{name}};

				public ReadOnlySpan<int> Skip{{name}}()
				{
					_at{{name}}++;
					return _of{{name}}.AsSpan(_at{{name}});
				}

				public int Count{{name}}()
				{
					var rest = Skip{{name}}();
					return rest.Length;
				}
			}
			""";
		var below = new SourceFile("Below.cs", "namespace Below;\n\npublic class Bare\n{\n\tpublic int Size;\n}\n");
		var above = new SourceFile("Plain.cs", "using Below;\n\nnamespace Above;\n\npublic class Plain : Root\n{\n}\n");

		var result = Transpile(
		[
			new Unit("below", [], [below, new SourceFile("Root.cs", Class("Root", "Bare"))]),
			new Unit("above", ["below"], [above, new SourceFile("Heir.cs", Class("Heir", "Plain")), new SourceFile("Last.cs", Class("Last", "Heir"))]),
		]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts["below/Root.ts"].Should().Contain("\tstatic $offset: number = 0;\n\tstatic $count: number = 0;\n");
		foreach (var file in new[] { "above/Heir.ts", "above/Last.ts" })
			ts[file].Should().Contain("\tstatic override $offset: number = 0;\n\tstatic override $count: number = 0;\n");
		foreach (var file in new[] { "below/Bare.ts", "above/Plain.ts" })
			ts[file].Should().NotContain("$offset");
	}

	/// <summary>
	/// A private slice that no call reaches is dropped, and so is one that only a dropped slice called. A field that only
	/// they read is not private, and one that is still read stays private, because tsc refuses a private name nothing reads.
	/// </summary>
	[VerifyTest]
	public void TypeScriptKeepsNoPrivateNameThatOnlyADroppedSliceRead()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var chain = result.Files["ts"]["src/samples/ReturnedSliceChain.ts"];
		foreach (var member in new[] { "rest", "tail", "same" })
			chain.Should().NotContain($"get {member}()");
		chain.Should().Contain("\tprivate _at: number = 0;\n");
		var length = result.Files["ts"]["src/samples/ReturnedSliceLength.ts"];
		length.Should().NotContain("get part()");
		length.Should().Contain("\treadonly _start: number = 0;\n").And.Contain("\t_moves: number = 0;\n").And.Contain("\tprivate readonly _size: number = 0;\n");
	}

	/// <summary>
	/// A field whose last read was the receiver or an argument of a slice written at its call is not private, though its
	/// class is kept whole. A read in the capacity of a list or a StringBuilder does not count, because TypeScript writes none.
	/// </summary>
	[VerifyTest]
	public void TypeScriptKeepsNoPrivateFieldThatOnlyTheCallOfASliceRead()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var reads = result.Files["ts"]["src/samples/ReturnedSliceReads.ts"];
		foreach (var field in new[] { "First", "_argument", "_receiver", "_own", "_capacity", "_builder", "start" })
			Regex.IsMatch(reads, $@"\n\t(static )?readonly {field}\b").Should().BeTrue($"{field} in {reads}");
		foreach (var field in new[] { "_argumentPart", "_kept" })
			Regex.IsMatch(reads, $@"\n\tprivate readonly {field}\b").Should().BeTrue($"{field} in {reads}");
	}

	/// <summary>
	/// TypeScript passes an out argument of a local through a static cell of a method that only the run's calls reach, and
	/// keeps the array of a public method, an override, a method that a call passes a field, a local inside a try or a
	/// local a lambda names. Dart and Java keep every array.
	/// </summary>
	[VerifyTest]
	public void TypeScriptPassesAnOutOfALocalThroughACellWhereEveryCallCanTakeOne()
	{
		var source = """
			using System;

			public sealed class Sample
			{
				private int _field;

				internal static bool Half(int value, out int half, out double exact)
				{
					half = value / 2;
					exact = value / 2.0;
					return value % 2 == 0;
				}

				public static void Open(out int value) => value = 1;

				internal static void Fielded(out int value) => value = 2;

				internal static void Tried(out int value) => value = 3;

				internal static void Named(out int value) => value = 4;

				public int Run()
				{
					var sum = Half(7, out var half, out var exact) ? 1 : half + (int)exact;
					Half(4, out _, out _);
					Open(out var open);
					Fielded(out _field);
					var tried = 0;
					try
					{
						Tried(out tried);
					}
					catch (InvalidOperationException)
					{
					}

					Named(out var named);
					Func<int> read = () => named;
					return sum + open + tried + read();
				}
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("\tstatic readonly $doubles: Float64Array = (/* @__PURE__ */ new Float64Array(1));\n\tstatic Half$half: number = 0;\n");
		ts.Should().Contain("\tstatic half(value: number): boolean {\n\t\tlet half: number = 0;\n\t\tlet exact: number = 0.0;\n");
		ts.Should().Contain("\t\t\tSample.Half$half = half;\n\t\t\tSample.$doubles[0] = exact;\n\t\t\treturn (value % 2) === 0;\n");
		ts.Should().Contain("Sample.half(7), half = Sample.Half$half, exact = Sample.$doubles[0], ");
		ts.Should().Contain("\t\tSample.half(4);\n");
		ts.Should().Contain("\tstatic open(value: (number)[]): void {\n");
		ts.Should().Contain("\tstatic fielded(value: (number)[]): void {\n");
		ts.Should().Contain("\tstatic tried(value: (number)[]): void {\n");
		ts.Should().Contain("\tstatic named(value: (number)[]): void {\n");
		result.Files["dart"]["code/sample.dart"].Should().Contain("static bool half(int value, Int32List half, Float64List exact) {");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("static boolean half(int value, int[] half, double[] exact) {");
	}

	/// <summary>
	/// An array that a call takes in a static readonly field's value is the call's, so its elements need not be constants,
	/// and a params call makes its array there too.
	/// </summary>
	[VerifyTest]
	public void AStaticReadonlyFieldsValueMayPassACallAnArrayOfAnyElements()
	{
		var source = """
			internal static class Sample
			{
				private static readonly int Letters = Count(["a", Text()]) + Count("b", "cd") + Count();

				public static int Read() => Letters;

				private static string Text() => "xyz";

				private static int Count(params string[] words)
				{
					var sum = 0;
					foreach (var word in words)
						sum += word.Length;
					return sum;
				}
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>A JSON file takes no comment, and an XML file's first line is its declaration.</summary>
	[VerifyTest]
	public void TheFirstLineOfEveryWrittenFileNamesInauguralSwim()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var (target, files) in result.Files)
		{
			foreach (var (path, text) in files)
			{
				text.Should().NotContain("SplashTheMusical", $"{target} {path}");
				if (path.EndsWith(".json", StringComparison.Ordinal))
					continue;
				var lines = text.Split('\n');
				var first = lines[0].StartsWith("<?xml", StringComparison.Ordinal) ? lines[1] : lines[0];
				first.Should().Contain("InauguralSwim", $"{target} {path}");
			}
		}
	}

	[VerifyTest]
	public void ConstructorsAreNamedByAPassThatOnlyTheTargetsWithoutOverloadsSelect()
	{
		var naming = Pass.All.OfType<NameConstructors>().Single();

		var result = Subset();

		naming.Selects(Target.ByName["ts"].Profile).Should().BeTrue();
		naming.Selects(Target.ByName["dart"].Profile).Should().BeTrue();
		naming.Selects(Target.ByName["java"].Profile).Should().BeFalse();
		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["src/samples/IntList.ts"].Should().Contain("\tofIntArrayInt(items: Int32Array, count: number): IntList {");
		result.Files["ts"]["src/probe/TranspileProbe.ts"].Should().Contain("new IntList().ofInt(0)");
		result.Files["dart"]["lib/src/samples/int_list.dart"].Should().Contain("\tIntList.ofIntArrayInt(Int32List items, int count) {");
		result.Files["dart"]["lib/src/probe/transpile_probe.dart"].Should().Contain("IntList.ofInt(0)");
		result.Files["java"]["src/main/java/example/swim/samples/IntList.java"].Should().Contain("\tpublic IntList(int[] items, int count) {");
		result.Files["java"]["src/main/java/example/swim/samples/IntList.java"].Should().NotContain("ofInt");
		result.Files["java"]["src/main/java/example/swim/probe/TranspileProbe.java"].Should().Contain("new IntList(0)");
	}

	[VerifyTest]
	public void TwoConstructorsOfTheSameTypesInJavaAreToldApartByAParameterThatOnlyJavaHas()
	{
		var marking = Pass.All.OfType<MarkConstructors>().Single();
		var source = new SourceFile(
			"Sample.cs",
			"""
			internal enum Side
			{
				North,
			}

			internal class Sample
			{
				public Sample(int value)
				{
				}

				public Sample(Side side)
					: this((int)side)
				{
				}

				public Sample(Side side, int value)
					: this(side)
				{
				}

				public static Sample Make() => new Sample(Side.North);
			}

			internal sealed class Derived : Sample
			{
				public Derived()
					: base(Side.North)
				{
				}
			}

			""");

		var result = Transpiler.Run([new Unit("code", [], [source])], Target.All);

		marking.Selects(Target.ByName["java"].Profile).Should().BeTrue();
		marking.Selects(Target.ByName["ts"].Profile).Should().BeFalse();
		marking.Selects(Target.ByName["dart"].Profile).Should().BeFalse();
		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("\tpublic Sample(int value) {");
		java.Should().Contain("\tpublic Sample(int side, boolean $overload) {\n\t\tthis(side);");
		java.Should().Contain("\tpublic Sample(int side, int value) {\n\t\tthis(side, false);");
		java.Should().Contain("new Sample(0, false)");
		result.Files["java"]["swim/code/Derived.java"].Should().Contain("super(0, false);");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("\tofSide(side: number): Sample {");
		result.Files["ts"]["code/Sample.ts"].Should().NotContain("$overload");
		result.Files["dart"]["code/sample.dart"].Should().Contain("Sample.ofSide(0)");
		result.Files["dart"]["code/sample.dart"].Should().NotContain("$overload");
	}

	[VerifyTest]
	public void AParameterThatTellsAConstructorApartIsAddedUntilItsTypesAreItsOwn()
	{
		var source = new SourceFile(
			"Sample.cs",
			"""
			internal enum Side
			{
				North,
			}

			internal enum Turn
			{
				Left,
			}

			internal sealed class Sample
			{
				public Sample(int value)
				{
				}

				public Sample(Side side)
				{
				}

				public Sample(int value, bool flag)
				{
				}

				public Sample(Turn turn)
				{
				}

				public static Sample Make(bool which) => which ? new Sample(Side.North) : new Sample(Turn.Left);
			}

			""");

		var result = Transpiler.Run([new Unit("code", [], [source])], [Target.ByName["java"]]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("\tpublic Sample(int value) {");
		java.Should().Contain("\tpublic Sample(int side, boolean $overload, boolean $overload2) {");
		java.Should().Contain("\tpublic Sample(int value, boolean flag) {");
		java.Should().Contain("\tpublic Sample(int turn, boolean $overload, boolean $overload2, boolean $overload3) {");
		java.Should().Contain("return which ? (new Sample(0, false, false)) : (new Sample(0, false, false, false));");
	}

	[VerifyTest]
	public void OverloadsOfTheSameTypesInJavaAreNamedAndTheOthersKeepTheirName()
	{
		var source = new SourceFile(
			"Sample.cs",
			"""
			internal enum Side
			{
				North,
			}

			internal interface IShape
			{
			}

			internal class Sample
			{
				public int Pick(int value) => value;

				public int Pick(string text) => text.Length;

				public int Size<T>(T item)
					where T : IShape => 1;

				public int Size(IShape item) => 2;

				public int Count(List<int> values) => values.Count;

				public int Count(List<string> values) => 0;
			}

			internal sealed class Derived : Sample
			{
				public int Pick(Side side) => Pick((int)side) + Pick("a");

				public Func<Side, int> Get() => Pick;

				public int Sum() => Count([1]) + Count(["a"]);
			}
			""");

		var result = Transpiler.Run([new Unit("code", [], [source])], Target.All);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("\tpublic int pickInt(int value) {");
		java.Should().Contain("\tpublic int pick(String text) {");
		java.Should().Contain(" int sizeIShape(IShape item) {");
		java.Should().NotContain(" size(");
		java.Should().NotContain(" count(");
		var derived = result.Files["java"]["swim/code/Derived.java"];
		derived.Should().Contain("\tpublic int pickSide(int side) {");
		derived.Should().Contain("pickInt(side)");
		derived.Should().Contain("pick(\"a\")");
		derived.Should().Contain("this::pickSide");
		derived.Should().Contain("countListInt(");
		derived.Should().Contain("countListString(");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("\tcountListInt(values: number[]): number {");
		result.Files["dart"]["code/sample.dart"].Should().Contain(" countListString(List<String> ");
	}

	[VerifyTest]
	public void TheNameOfAnOverloadThatAnotherMethodOfTheSameTypesHasIsRefusedForJava()
	{
		var source = new SourceFile(
			"Sample.cs",
			"""
			internal enum Side
			{
				North,
			}

			internal class Sample
			{
				public int PickSide(int value) => 2;
			}

			internal sealed class Derived : Sample
			{
				public int Pick(int value) => value;

				public int Pick(Side side) => 1;
			}
			""");

		var result = Transpiler.Run([new Unit("code", [], [source])], [Target.ByName["java"]]);

		result.Problems.Should().Equal([new Problem("Sample.cs", 15, "overload", "The overload PickSide of Derived has the name of another member in the output.")]);
	}

	[VerifyTest]
	public void APassRefusesAMemberWhenTheFrontEndRefusesAnotherAndNothingIsWritten()
	{
		var source = new SourceFile(
			"Sample.cs",
			"""
			internal static class Sample
			{
				public static int Grow(List<int> values) => values[0]++;
			}

			internal sealed class Log
			{
				static Log()
				{
				}
			}

			""");

		var result = Transpiler.Run([new Unit("code", [], [source])], Target.All);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal(
		[
			new Problem("Sample.cs", 8, "member", "A type has no static constructor."),
			new Problem("Sample.cs", 3, "list", "++ and -- of an element of a list whose value is read have no lowering to Java. Write them as a statement of their own."),
		]);
	}

	[VerifyTest]
	public void AConstructorNamedAsAMethodIsRefusedOnceAndOnlyForTheTargetsThatNameIt()
	{
		var source = new SourceFile(
			"Sample.cs",
			"internal sealed class Sample\n{\n\tpublic Sample()\n\t{\n\t}\n\n\tpublic Sample(int value)\n\t{\n\t}\n\n\tpublic int OfInt() => 1;\n}\n");
		var units = new[] { new Unit("code", [], [source]) };

		var named = Transpiler.Run(units, Target.All);
		var java = Transpiler.Run(units, [Target.ByName["java"]]);

		named.Files.Should().BeEmpty();
		named.Problems.Should().Equal([new Problem("Sample.cs", 7, "overload", "The constructor ofInt has the name of a method of Sample.")]);
		java.Problems.Should().BeEmpty($"{string.Join('\n', java.Problems)}");
		java.Files["java"]["swim/code/Sample.java"].Should().Contain("\tpublic Sample(int value) {");
	}

	/// <summary>Each construct of the accounts sample as docs/subset.md gives its lowering to each target.</summary>
	[VerifyTest]
	public void PropertiesInitializersOutParametersAndOverloadsAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		var javaSamples = "src/main/java/example/swim/samples";
		var tsAccount = ts["src/samples/Account.ts"];
		var dartAccount = dart["lib/src/samples/account.dart"];
		var javaAccount = java[$"{javaSamples}/Account.java"];
		var tsProbe = ts["src/probe/TranspileProbe.ts"];
		var dartProbe = dart["lib/src/probe/transpile_probe.dart"];
		var javaProbe = java["src/main/java/example/swim/probe/TranspileProbe.java"];

		// Auto-properties are fields in camel case, and a type with nested types has no private members.
		tsAccount.Should().Contain("\t_limit: number = 0;\n\tname!: string;\n\tbalance: number = 0;\n\topened: number = 0;");
		tsAccount.Should().Contain("\tlast: AccountEntry = new AccountEntry();");
		dartAccount.Should().Contain("\tlate final String name;\n\tint balance = 0;");
		javaAccount.Should().Contain("\tpublic int _limit;\n\tpublic String name;\n\tpublic int balance;");

		// A setter with a body.
		tsAccount.Should().Contain("\tset limit(value: number) {");
		dartAccount.Should().Contain("\tset limit(int value) {");
		javaAccount.Should().Contain("\tpublic void setLimit(int value) {");
		tsProbe.Should().Contain("\tchecking.limit = -5;");
		javaProbe.Should().Contain("\t\tchecking.setLimit(-5);");
		javaAccount.Should().Contain("\t\tthis.setLimit(limit);");

		// A constructor that calls another.
		tsAccount.Should().Contain("\tofString(name: string): Account {\n\t\tthis.ofStringInt(name, 100);\n\t\tthis.opened = 1;\n\t\treturn this;\n\t}");
		dartAccount.Should().Contain("\tAccount.ofString(String name) {\n\t\tthis.initOfStringInt(name, 100);\n\t\tthis.opened = 1;\n\t}");
		dartAccount.Should().Contain("\tAccount.ofStringInt(String name, int limit) {\n\t\tthis.initOfStringInt(name, limit);\n\t}");
		dartAccount.Should().Contain("\tvoid initOfStringInt(String name, int limit) {");
		javaAccount.Should().Contain("\tpublic Account(String name) {\n\t\tthis(name, 100);\n\t\tthis.opened = 1;\n\t}");

		// Object initializers and target-typed new.
		tsProbe.Should().Contain("\tlet savings: Account = new Account().ofString(\"savings\");\n\tsavings.balance = 50;\n");
		dartProbe.Should().Contain("\t\tAccount checking = Account.ofStringInt(\"checking\", 20);\n\t\tchecking.balance = 5;\n\t\tchecking.opened = 2;\n");
		javaProbe.Should().Contain("\t\tAccount checking = new Account(\"checking\", 20);\n");
		Regex.IsMatch(tsAccount, @"\t\tlet (t\d+_new): AccountEntry = new AccountEntry\(\);\n\t\t\1\.amount = credit \? amount : \(-amount\);\n\t\t\1\.note = note;\n\t\tthis\.last = \1;\n")
			.Should().BeTrue(tsAccount);

		// Named and optional arguments.
		tsProbe.Should().Contain("savings.post(9, \"move\", true)");
		dartProbe.Should().Contain("savings.post(7, \"move\", false)");
		javaProbe.Should().Contain("Ledger.scale(4, 5)");

		// Out parameters.
		tsAccount.Should().Contain("\tstatic TryWithdraw$left: number = 0;");
		tsAccount.Should().Contain("\ttryWithdraw(amount: number): boolean {\n\t\tlet left: number = 0;");
		dartAccount.Should().Contain("\tbool tryWithdraw(int amount, Int32List left) {");
		javaAccount.Should().Contain("\tpublic boolean tryWithdraw(int amount, int[] left) {");
		tsAccount.Should().Contain("\t\tleft = this.balance;\n\t\t{\n\t\t\tAccount.TryWithdraw$left = left;\n\t\t\treturn true;\n\t\t}");
		tsProbe.Should().Contain("\tlet left: number = 0;\n\tif (($t1 = checking.tryWithdraw(20), left = Account.TryWithdraw$left, $t1)) {");
		tsProbe.Should().Contain("Ledger$tryParseDigit(52) ? 1 : 0");
		dartProbe.Should().Contain("\t\tList<Account?> found = List<Account?>.filled(1, null);");
		javaProbe.Should().Contain("\t\tAccount[] found = new Account[1];");

		// Overloads.
		ts["src/samples/Ledger.ts"].Should().Contain("export function Ledger$scaleInt(value: number): number {");
		ts["src/samples/Ledger.ts"].Should().Contain("export function Ledger$scaleDouble(value: number): number {");
		dart["lib/src/samples/ledger.dart"].Should().Contain("\tstatic int scaleIntInt(int value, int by) {");
		java[$"{javaSamples}/Ledger.java"].Should().Contain("\tpublic static double scale(double value) {");
		tsProbe.Should().Contain("Ledger$scaleIntInt(4, 5)");

		// A nested type is a file of its own with the joined name.
		ts["src/samples/AccountEntry.ts"].Should().Contain("export class AccountEntry {");
		dart["lib/src/samples/account_entry.dart"].Should().Contain("final class AccountEntry {");
		java[$"{javaSamples}/AccountEntry.java"].Should().Contain("public final class AccountEntry {");
		dart["lib/samples.dart"].Should().Contain("part 'src/samples/account_entry.dart';");

		// Arrays with elements in any expression.
		tsProbe.Should().Contain("let weights: Int32Array = new Int32Array([3, 1, 4]);");
		dartProbe.Should().Contain("Int32List weights = Int32List.fromList([3, 1, 4]);");
		javaProbe.Should().Contain("int[] weights = new int[] {3, 1, 4};");
		tsProbe.Should().Contain("let accounts: (Account | null)[] = [savings, checking, new Account().ofStringInt(\"spare\", 0)];");
		dartProbe.Should().Contain("List<Account?> accounts = <Account?>[savings, checking, Account.ofStringInt(\"spare\", 0)];");
		javaProbe.Should().Contain("Account[] accounts = new Account[] {savings, checking, new Account(\"spare\", 0)};");
	}

	/// <summary>
	/// Spans of a record struct and of long, and the locals of an array that is not a name and of a call that returns a span,
	/// as docs/subset.md gives them to each target.
	/// </summary>
	[VerifyTest]
	public void SpansOfAnyElementAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var tsProbe = result.Files["ts"]["src/probe/TranspileProbe.ts"];
		var dartProbe = result.Files["dart"]["lib/src/probe/transpile_probe.dart"];
		var javaProbe = result.Files["java"]["src/main/java/example/swim/probe/TranspileProbe.java"];

		// A span of a record struct is the array of its objects, and an element read is asserted.
		result.Files["ts"]["src/samples/SpanValues.ts"].Should().Contain("export function SpanValues$total(readings_a: (Reading | null)[], readings_o: number, readings_n: number): bigint {");
		result.Files["dart"]["lib/src/samples/span_values.dart"].Should().Contain("\tstatic int total(List<Reading?> readings_a, int readings_o, int readings_n) {");
		result.Files["java"]["src/main/java/example/swim/samples/SpanValues.java"].Should().Contain("\tpublic static long total(Reading[] readings_a, int readings_o, int readings_n) {");
		result.Files["ts"]["src/samples/SpanValues.ts"].Should().Contain("if (readings_a[readings_o + i]!.equals(wanted)) {");

		// A span of long is a BigInt64Array, a List<int> and a long[], and Clear writes the long's zero.
		tsProbe.Should().Contain("values_a.fill(0n, values_o, values_o + 2);");
		dartProbe.Should().Contain("values_a.fillRange(values_o, values_o + 2, 0);");
		javaProbe.Should().Contain("java.util.Arrays.fill(values_a, values_o, values_o + 2, 0L);");
		tsProbe.Should().Contain("let copies: BigInt64Array = new BigInt64Array(4);");
		dartProbe.Should().Contain("List<int> copies = List<int>.filled(4, 0);");

		// default of a span of objects or of longs.
		tsProbe.Should().Contain("SpanValues$total(emptyList, 0, 0)");
		dartProbe.Should().Contain("SpanValues.total(const <Reading?>[], 0, 0)");
		javaProbe.Should().Contain("SpanValues.total(new Reading[0], 0, 0)");
		javaProbe.Should().Contain("long[] none_a = ArrayEmpty.EMPTY_I64;");

		// A span of tuples or of a type parameter is the array of their objects, and its default is an empty one.
		var tsElements = result.Files["ts"]["src/samples/SpanElements.ts"];
		var dartElements = result.Files["dart"]["lib/src/samples/span_elements.dart"];
		var javaElements = result.Files["java"]["src/main/java/example/swim/samples/SpanElements.java"];
		tsElements.Should().Contain("export function SpanElements$rule(selector: string, declarations_a: ([string, string] | null)[], declarations_o: number, declarations_n: number): string {");
		dartElements.Should().Contain("\tstatic String rule(String selector, List<(String, String)?> declarations_a, int declarations_o, int declarations_n) {");
		javaElements.Should().Contain("\tpublic static String rule(String selector, HelpersTupleStringString[] declarations_a, int declarations_o, int declarations_n) {");
		dartElements.Should().Contain("List<T?> items_a = List<T?>.empty();");
		javaElements.Should().Contain("T[] items_a = GenericArray.<T>of(Object.class, 0);");

		// stackalloc of tuples and a spread into a span are new arrays before their statements.
		tsElements.Should().Contain(" = new Array<[number, number] | null>(3).fill(null);");
		javaElements.Should().Contain(" = new HelpersTupleIntDouble[3];");
		tsElements.Should().Contain(" = Int32Array.from([...values, 100]);");

		// An array that is not a name, and a call that returns a span inside an expression, are read into locals first.
		Regex.IsMatch(tsProbe, @"let (t\d+_a): \(Reading \| null\)\[\] = SpanValues\$make\(6\);\n\tsum = TranspileProbe\$mix\(sum, LongMath\$low\(SpanValues\$total\(\1, 0, \1\.length\)\)\);")
			.Should().BeTrue();
		Regex.IsMatch(javaProbe, @"long (t\d+_p) = SpanValues\.from\(readings, 0, readings\.length, 20\);\n\t\tReading\[\] (t\d+_a) = readings;\n\t\tint (t\d+_o) = \(int\) \(\1 / 67108864L\);\n\t\tint (t\d+_n) = \(int\) \(\1 % 67108864L\);\n\t\tsum = TranspileProbe\.mix\(sum, LongMath\.low\(SpanValues\.total\(\2, \3, \4\)\)\);")
			.Should().BeTrue();
	}

	/// <summary>long, uint, records, readonly structs, tuples and nullable values as docs/subset.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void ValuesAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		const string Samples = "src/main/java/example/swim/samples/";

		// A long is a bigint in TypeScript, the VM's int in Dart and a long in Java, and a wrapping product is cut back to 64 bits.
		ts["src/samples/LongMath.ts"].Should().Contain("export function LongMath$next(state: bigint): bigint {\n\treturn BigInt.asIntN(64, (BigInt.asIntN(64, state * 6364136223846793005n)) + 1442695040888963407n);");
		dart["lib/src/samples/long_math.dart"].Should().Contain("return (state * 6364136223846793005) + 1442695040888963407;");
		java[Samples + "LongMath.java"].Should().Contain("return (state * 6364136223846793005L) + 1442695040888963407L;");
		ts["src/samples/LongMath.ts"].Should().Contain("return Number(BigInt.asIntN(32, value >> 32n));");

		// A uint is a number read as unsigned in TypeScript and Dart, and an int of the same bits that Java's unsigned methods read.
		ts["src/samples/LongMath.ts"].Should().Contain("hash = Math.imul(hash, 16777619) >>> 0;");
		dart["lib/src/samples/long_math.dart"].Should().Contain("hash = (hash * 16777619).toUnsigned(32);");
		java[Samples + "LongMath.java"].Should().Contain("int hash = -2128831035;");
		java[Samples + "LongMath.java"].Should().Contain("return Integer.compareUnsigned(a, b) < 0;");
		java[Samples + "LongMath.java"].Should().Contain("return Integer.toUnsignedLong((int) value);");

		// A record is a class with equals and copy, and Dart's and Java's hash its fields too.
		ts["src/samples/Point.ts"].Should().Contain("equals(other: Point): boolean {\n\t\treturn this.x === other.x && this.y === other.y;");
		Regex.IsMatch(ts["src/samples/Point.ts"], @"let t\d+_new: Point = this\.copy\(\);").Should().BeTrue();
		ts["src/samples/Marker.ts"].Should().Contain("this.at.equals(other.at) && (this.weight === other.weight || (Number.isNaN(this.weight) && Number.isNaN(other.weight)))");
		dart["lib/src/samples/point.dart"].Should().Contain("bool operator ==(Object other) {\n\t\treturn other is Point && this.x == other.x && this.y == other.y;");
		dart["lib/src/samples/point.dart"].Should().Contain("int get hashCode => Object.hash(this.x, this.y);");
		dart["lib/src/samples/settings.dart"].Should().Contain("\tSettings();\n\n\tSettings._copy(Settings other) {");
		java[Samples + "Point.java"].Should().Contain("public final class Point implements Cloneable {");
		java[Samples + "Point.java"].Should().Contain("return other instanceof Point that && this.x == that.x && this.y == that.y;");
		ts["src/probe/TranspileProbe.ts"].Should().Contain("TranspileProbe$mix(0, (a.equals(b)) ? 1 : 0)");
		dart["lib/src/probe/transpile_probe.dart"].Should().Contain("TranspileProbe.mix(0, (a == b) ? 1 : 0)");

		// A tuple is an array in TypeScript, a record in Dart, and a class in Java of the unit every other unit uses, helpers. A tuple local is a local per element.
		ts["src/samples/Pairs.ts"].Should().Contain("export function Pairs$divMod(value: number, by: number): [number, number] {\n\treturn [Math.trunc(value / by), value % by];");
		dart["lib/src/samples/pairs.dart"].Should().Contain("static (int, int) divMod(int value, int by) {\n\t\treturn (value ~/ by, value.remainder(by));");
		java[Samples + "Pairs.java"].Should().Contain("return new HelpersTupleIntInt(value / by, value % by);");
		java["src/main/java/example/swim/helpers/HelpersTupleIntInt.java"].Should().Contain("public HelpersTupleIntInt(int item1, int item2) {");
		java.Keys.Should().NotContain(Samples + "SamplesTupleIntInt.java");
		java.Keys.Should().NotContain("src/main/java/example/swim/probe/ProbeTupleIntInt.java");
		Regex.IsMatch(ts["src/probe/TranspileProbe.ts"], @"let (t\d+_t): \[number, number\] = Pairs\$divMod\(47, 5\);\n\tlet quotient: number = \1\[0\];").Should().BeTrue();
		Regex.IsMatch(dart["lib/src/probe/transpile_probe.dart"], @"\(int, int\) (t\d+_t) = Pairs\.divMod\(47, 5\);\n\t\tint quotient = \1\.\$1;").Should().BeTrue();
		Regex.IsMatch(java["src/main/java/example/swim/probe/TranspileProbe.java"], @"HelpersTupleIntInt (t\d+_t) = Pairs\.divMod\(47, 5\);\n\t\tint quotient = \1\.item1;").Should().BeTrue();
		ts["src/samples/Pairs.ts"].Should().Contain("let pair_1: string = name;");
		ts.Keys.Should().NotContain("src/samples/SamplesTupleIntInt.ts");

		// Java names a tuple's class with the type arguments of its elements, so shapes that differ only in them are classes of their own.
		java[Samples + "TupleShapes.java"].Should().Contain("return new HelpersTupleDictionaryStringListStringDictionaryStringListString(preds, succs);");
		java[Samples + "TupleShapes.java"].Should().Contain("return new HelpersTupleDictionaryStringDoubleDictionaryStringDouble(low, high);");
		java[Samples + "TupleShapes.java"].Should().Contain("return new HelpersTupleListIntListInt(evens, odds);");
		java[Samples + "TupleShapes.java"].Should().Contain("return new HelpersTupleListStringListString(shorter, longer);");
		java.Keys.Should().NotContain("src/main/java/example/swim/helpers/HelpersTupleListList.java");

		// A tuple held outside a local is one object: a field holds its zero, and a whole assignment makes a new one.
		ts["src/samples/Placed.ts"].Should().Contain("private _bounds: [number, number] = [0, 0];");
		ts["src/samples/Placed.ts"].Should().Contain("this._bounds = [value, this._bounds[1]];");
		ts["src/samples/Placed.ts"].Should().Contain("let same: number = ((this._named[0] === name) && (this._named[1] === 1)) ? 1 : 0;");
		dart["lib/src/samples/placed.dart"].Should().Contain("static (double, double) shift((double, double) point, double by) {\n\t\treturn (point.$1 + by, point.$2 * 2.0);");
		dart["lib/src/samples/placed.dart"].Should().Contain("(int, int) Function(int) around = (int v) => (v - 1, v + 1);");
		java[Samples + "Placed.java"].Should().Contain("this._edges.set(e, new HelpersTupleIntIntDouble(from, to, Math.max(weight, this._edges.get(e).item3)));");
		java[Samples + "Placed.java"].Should().Contain("int same = ((java.util.Objects.equals(this._named.item1, name)) && (this._named.item2 == 1)) ? 1 : 0;");

		// A nullable value is a number or null in TypeScript, int? in Dart and a boxed Integer in Java, where ?? is a conditional.
		ts["src/samples/Gauge.ts"].Should().Contain("return this._last ?? fallback;");
		dart["lib/src/samples/gauge.dart"].Should().Contain("return this._last ?? fallback;");
		java[Samples + "Gauge.java"].Should().Contain("return (this._last != null) ? this._last.intValue() : fallback;");
		java[Samples + "Gauge.java"].Should().Contain("return (b == 0) ? null : Double.valueOf(((double) a) / ((double) b));");
		ts["src/samples/Gauge.ts"].Should().Contain("sum += a!;");
	}

	[VerifyTest]
	public void TuplesAndCoalescingAreRewrittenOnlyForATargetWithoutThem()
	{
		var tuples = Pass.All.OfType<TuplesAsClasses>().Single();
		var coalescing = Pass.All.OfType<CoalesceAsConditional>().Single();

		foreach (var target in Target.All)
		{
			tuples.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
			coalescing.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
		}
	}

	/// <summary>Java unboxes an int a generic method gives, and reads an element of a tuple local from a local of its own type.</summary>
	[VerifyTest]
	public void JavaUnboxesATypeParametersValueAndNotATuplesElement()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal static class Sample
			{
				public static T Same<T>(T value) => value;

				public static int Sum(int count)
				{
					var pair = (count, 2);
					return pair.Item2 + Same(count);
				}
			}
			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("\t\treturn pair_2 + ((int) Sample.<Integer>same(count));\n");
	}

	/// <summary>A construct that one target cannot write is refused only when that target is listed.</summary>
	[VerifyTest]
	[Row(
		"internal static class Sample\n{\n\tpublic static int Pick(int value) => value;\n\n\tpublic static int Pick(double value) => 1;\n\n\tpublic static int PickInt() => 2;\n}\n",
		"ts", 3, "overload", "The overload PickInt of Sample has the name of another member in the output.")]
	[Row(
		"internal sealed class Sample\n{\n\tpublic int ScaleInt { get; set; }\n\n\tpublic int Scale(int value) => value;\n\n\tpublic int Scale(double value) => 1;\n}\n",
		"ts", 5, "overload", "The overload ScaleInt of Sample has the name of another member in the output.")]
	[Row(
		"internal sealed class Box\n{\n\tpublic Box()\n\t{\n\t}\n\n\tpublic Box(int value)\n\t{\n\t}\n\n\tpublic int OfInt { get; set; }\n}\n",
		"ts", 7, "overload", "The constructor ofInt has the name of a field of Box.")]
	[Row(
		"internal sealed class Box\n{\n\tprivate int _value;\n\n\tpublic int Value\n\t{\n\t\tget => _value;\n\t\tset => _value = value;\n\t}\n\n\tpublic void Grow() => Value += 1;\n}\n",
		"java", 11, "property", "A compound assignment of a property with a setter has no lowering to Java. Write the assignment in full.")]
	[Row(
		"internal sealed class Box\n{\n\tprivate int _value;\n\n\tpublic int Value\n\t{\n\t\tget => _value;\n\t\tset => _value = value;\n\t}\n\n\tpublic int Reset() => Value = 0;\n}\n",
		"java", 11, "property", "An assignment to a property with a setter is a statement of its own in Java, where the setter gives no value.")]
	[Row(
		"internal sealed class Box\n{\n\tprivate int _value;\n\n\tpublic int Value\n\t{\n\t\tget => _value;\n\t\tset => _value = value;\n\t}\n\n\tpublic void Grow() => Value++;\n}\n",
		"java", 11, "property", "++ and -- of a property with a setter have no lowering to Java. Write the assignment in full.")]
	[Row(
		"internal sealed class Box\n{\n\tprivate int _value;\n\n\tpublic int Value\n\t{\n\t\tget => _value;\n\t\tset => _value = value;\n\t}\n\n\tpublic void SetValue(int value) => _value = value;\n}\n",
		"java", 8, "property", "The setter of Value is the method SetValue in Java, which Box has already.")]
	[Row(
		"internal sealed class Box\n{\n\tpublic Box()\n\t\t: this(1)\n\t{\n\t}\n\n\tpublic Box(int value)\n\t{\n\t}\n\n\tpublic void InitOfInt()\n\t{\n\t}\n}\n",
		"dart", 8, "overload", "The constructor's body is the method InitOfInt in Dart, whose name Box has already.")]
	[Row(
		"internal sealed class Box\n{\n\tpublic Box()\n\t\t: this(1)\n\t{\n\t}\n\n\tpublic Box(int value)\n\t{\n\t}\n\n\tpublic int InitOfInt { get; set; }\n}\n",
		"dart", 8, "overload", "The constructor's body is the method InitOfInt in Dart, whose name Box has already.")]
	[Row(
		"internal sealed class Box\n{\n\tpublic Box(string? text)\n\t\t: this(Make(text) ?? Make(text), 0)\n\t{\n\t\ttext = null;\n\t}\n\n\tprivate Box(string? text, int weight)\n\t{\n\t}\n\n\tpublic static string? Make(string? text) => text;\n}\n",
		"java", 4, "coalesce", CoalesceOutsideAStatement)]
	[Row(
		"internal sealed class Box\n{\n\tpublic Box(string? text)\n\t\t: this(Make(text) ?? Make(text = \"x\"), 0)\n\t{\n\t}\n\n\tprivate Box(string? text, int weight)\n\t{\n\t}\n\n\tpublic static string? Make(string? text) => text;\n}\n",
		"java", 4, "coalesce", CoalesceOutsideAStatement)]
	[Row(
		"internal static class Box\n{\n\tpublic static int Set(List<int> values) => values[0] = 5;\n}\n",
		"java", 3, "list", "An assignment to an element of a list is a statement of its own in Java, whose set gives the element it replaced.")]
	[Row(
		"internal static class Box\n{\n\tpublic static int Next() => 0;\n\n\tpublic static void Grow(List<int> values) => values[Next()] += 1;\n}\n",
		"java", 5, "list",
		"Java reads an element of a list with get and writes it with set, so the list and the index of a compound assignment or ++ are locals, parameters, fields, constants, elements of arrays at those, or a length, a sum or a difference of those.")]
	[Row(
		"internal static class Box\n{\n\tpublic static void Grow(List<char> values) => values[0]++;\n}\n",
		"java", 3, "list",
		"A compound assignment or ++ of an element of a list of chars has no lowering to Java, whose char arithmetic gives an int. Write the assignment in full.")]
	[Row(
		"internal static class Box\n{\n\tpublic static int Grow(List<int> values) => values[0]++;\n}\n",
		"java", 3, "list", "++ and -- of an element of a list whose value is read have no lowering to Java. Write them as a statement of their own.")]
	public void AConstructOneTargetCannotWriteIsRefusedOnlyForThatTarget(string source, string target, int line, string rule, string text)
	{
		var units = new[] { new Unit("code", [], [new SourceFile("Sample.cs", source)]) };

		var listed = Transpiler.Run(units, Target.All);
		var others = Transpiler.Run(units, [.. Target.All.Where(other => other.Name != target && !(target == "ts" && other.Name == "dart"))]);

		listed.Files.Should().BeEmpty();
		listed.Problems.Should().Equal([new Problem("Sample.cs", line, rule, text)]);
		others.Problems.Should().BeEmpty($"{string.Join('\n', others.Problems)}");
	}

	private const string CoalesceOutsideAStatement =
		"Java has no ??, and outside a statement the output gives its right from a lambda, which neither assigns a local nor reads one that changes. Write the ?? in a statement of a method.";

	/// <summary>
	/// Java evaluates the left of a ?? once and its right only when the left is null: into a local declared before the
	/// statement, or with Optional.orElseGet outside a statement.
	/// </summary>
	[VerifyTest]
	public void JavaWritesACoalesceOfCallsWithALocalOrALambda()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal sealed class Failure(string message) : Exception(message);

			internal sealed class Sample
			{
				private static readonly string Shared = Next() ?? Next() ?? "none";

				public Sample(int at)
					: this(Next() ?? Other(at), 0)
				{
				}

				private Sample(string? text, int weight)
				{
				}

				public static string Pick(int at) => Next() ?? throw new Failure($"none {at}");

				public static int Count()
				{
					var count = 0;
					while ((Step(count) ?? Step(-1) ?? 0) >= 0)
						count++;
					return count;
				}

				public static string? Next() => null;

				public static string? Other(int at) => at > 0 ? "other" : null;

				public static int? Step(int at) => at < 3 && at >= 0 ? at : null;
			}
			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("\tprivate static final String Shared = java.util.Optional.ofNullable(Sample.next()).orElseGet(() -> java.util.Objects.requireNonNullElse(Sample.next(), \"none\"));\n");
		java.Should().Contain("\t\tthis(java.util.Optional.ofNullable(Sample.next()).orElseGet(() -> Sample.other(at)), 0);\n");
		java.Should().Contain("\t\tString t1_coalesce;\n\t\treturn ((t1_coalesce = Sample.next()) != null) ? t1_coalesce : (ThrowExpression.<String>raise(new Failure(\"none \" + at)));\n");
		java.Should().Contain("\t\tInteger t2_coalesce;\n\t\twhile ((((t2_coalesce = Sample.step(count)) != null) ? t2_coalesce.intValue() : (java.util.Objects.requireNonNullElse(Sample.step(-1), 0))) >= 0) {\n");
	}

	/// <summary>
	/// A ?. on the left of ?? whose member may be null is the left of the ??, so its right is taken when the member is null
	/// too. One whose member is a struct that is not nullable is one conditional.
	/// </summary>
	[VerifyTest]
	public void AConditionalAccessOfAMemberThatMayBeNullIsTheLeftOfCoalesce()
	{
		var result = Transpile([new SourceFile(
			"Box.cs",
			"""
			internal sealed class Box
			{
				public int Rank;

				public Box? Parent { get; set; }

				public double? Padding { get; set; }

				public static double Margin(Box? box) => box?.Padding ?? 15;

				public static double Inner(Box? box) => box?.Parent?.Padding ?? 15;

				public static int RankOf(Box? box) => box?.Rank ?? -1;
			}
			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Box.ts"];
		ts.Should().Contain("\t\treturn ((box === null) ? null : box!.padding) ?? 15.0;\n");
		ts.Should().Contain("\t\treturn ((box === null) ? null : ((box!.parent === null) ? null : box!.parent!.padding)) ?? 15.0;\n");
		ts.Should().Contain("\t\treturn (box === null) ? (-1) : box!.Rank;\n");
		var dart = result.Files["dart"]["code/box.dart"];
		dart.Should().Contain("\t\treturn ((box == null) ? null : box!.padding) ?? 15.0;\n");
		dart.Should().Contain("\t\treturn (box == null) ? (-1) : box!.Rank;\n");
		var java = result.Files["java"]["swim/code/Box.java"];
		java.Should().Contain("\t\treturn (((box == null) ? null : box.padding) != null) ? ((box == null) ? null : box.padding).doubleValue() : 15.0;\n");
		java.Should().Contain("\t\treturn (box == null) ? (-1) : box.Rank;\n");
	}

	/// <summary>The output makes the object before the assignment, which is C#'s order when the target cannot move.</summary>
	[VerifyTest]
	public void AnObjectWithAnInitializerIsAssignedToALocalOrAMemberOfThisOrOfAType()
	{
		var source = new SourceFile(
			"Box.cs",
			"internal sealed class Box\n{\n\tprivate static readonly int Seed = 3;\n\tprivate Box? _held;\n\n\tpublic int A { get; set; }\n\n\tpublic static int Fill(Box other)\n\t{\n\t\tBox local;\n\t\tlocal = new Box { A = Seed };\n\t\tother._held = local;\n\t\tother.Keep();\n\t\treturn local.A;\n\t}\n\n\tpublic void Keep()\n\t{\n\t\t_held = new Box { A = 1 };\n\t\tthis._held = new Box { A = 2 };\n\t}\n}\n");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var box = result.Files["ts"]["code/Box.ts"];
		box.Should().Contain("\t\tlet t1_new: Box = new Box();\n\t\tt1_new.a = Box.Seed;\n\t\tlocal = t1_new;\n");
		box.Should().Contain("\t\tlet t2_new: Box = new Box();\n\t\tt2_new.a = 1;\n\t\tthis._held = t2_new;\n");
		box.Should().Contain("\t\tlet t3_new: Box = new Box();\n\t\tt3_new.a = 2;\n\t\tthis._held = t3_new;\n");
	}

	[VerifyTest]
	public void APropertyWithASetterIsAssignedAsAFieldWhereATargetHasProperties()
	{
		var source = new SourceFile(
			"Box.cs",
			"internal sealed class Box\n{\n\tprivate int _value;\n\n\tpublic int Value\n\t{\n\t\tget => _value;\n\t\tset => _value = value;\n\t}\n\n\tpublic void Grow()\n\t{\n\t\tValue += 2;\n\t\tValue++;\n\t}\n}\n");

		var result = Transpiler.Run([new Unit("code", [], [source])], [Target.ByName["ts"], Target.ByName["dart"]]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Box.ts"].Should().Contain("\t\tthis.value += 2;\n\t\tthis.value++;\n");
		result.Files["ts"]["code/Box.ts"].Should().Contain("\tprivate _value: number = 0;");
		result.Files["dart"]["code/box.dart"].Should().Contain("\t\tthis.value += 2;\n\t\tthis.value++;\n");
	}

	[VerifyTest]
	public void APartialTypeIsMergedFromItsPartsInOneUnit()
	{
		var first = new SourceFile("First.cs", "internal static partial class Both\n{\n\tpublic static int One() => 1;\n}\n");
		var second = new SourceFile("Second.cs", "internal static partial class Both\n{\n\tpublic static int Two() => One() + 1;\n}\n");

		var merged = Transpile([first, second]);
		var split = Transpile([new Unit("below", [], [first]), new Unit("above", ["below"], [second])]);

		merged.Problems.Should().BeEmpty($"{string.Join('\n', merged.Problems)}");
		merged.Files["ts"]["code/Both.ts"].Split("export class Both").Length.Should().Be(2);
		merged.Files["dart"]["code/both.dart"].Should().Contain("static int two()");
		merged.Files["java"]["swim/code/Both.java"].Should().Contain("public static int one()");
		Single(split.Problems).Should().Be(new Problem("Second.cs", 3, "csharp", "The name 'One' does not exist in the current context"));
		split.Files.Should().BeEmpty();
	}

	/// <summary>The bound sample as docs/escape-hatches.md gives it: each call is the target's template, and each file imports what the templates need once.</summary>
	[VerifyTest]
	public void ACallOfABoundMemberIsTheTargetsTemplateAndEachFileImportsWhatItNeedsOnce()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/probe/TranspileProbe.ts"];
		var dart = result.Files["dart"]["lib/src/probe/transpile_probe.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/probe/TranspileProbe.java"];
		ts.Should().Contain("\tsum = TranspileProbe$mix(sum, Math.clz32(-1) + (Math.clz32(0) * 2));\n");
		dart.Should().Contain("\t\tsum = TranspileProbe.mix(sum, (32 - ((-1) & 0xFFFFFFFF).bitLength) + ((32 - (0 & 0xFFFFFFFF).bitLength) * 2));\n");
		java.Should().Contain("\t\tsum = TranspileProbe.mix(sum, Integer.numberOfLeadingZeros(-1) + (Integer.numberOfLeadingZeros(0) * 2));\n");
		ts.Should().Contain("(new Label(\"Swim\")).text.toUpperCase().length");
		java.Should().Contain("(new Label(\"Swim\")).text.toUpperCase(Locale.ROOT).length()");
		dart.Should().Contain("math.pi.floorToDouble().toInt()");

		// Square writes its argument twice, so a call is read once into a local, and a name is written in place.
		Regex.IsMatch(ts, @"\tlet (t\d+_b): number = label\.next\(\);\n\tlet squared: number = \1 \* \1;\n").Should().BeTrue(ts);
		Regex.IsMatch(java, @"\t\tint (t\d+_b) = label\.next\(\) \+ 2;\n\t\tsum = TranspileProbe\.mix\(sum, \1 \* \1\);\n").Should().BeTrue(java);

		Imports(java).Count(line => line == "import java.util.Locale;").Should().Be(1);
		Imports(result.Files["dart"]["lib/probe.dart"]).Count(line => line == "import 'dart:math' as math;").Should().Be(1);
		Imports(ts).Where(line => line.Contains("/Bits.ts'", StringComparison.Ordinal)).Should().BeEmpty();

		// The bodies of bound members are not written.
		result.Files["ts"]["src/samples/Bits.ts"].Should().NotContain("clz32");
		result.Files["ts"]["src/samples/Label.ts"].Should().NotContain("upper");
		result.Files["java"]["src/main/java/example/swim/samples/Label.java"].Should().NotContain("Locale");
	}

	[VerifyTest]
	public void AMemberBoundForSomeTargetsIsRefusedOnlyWhenATargetWithoutABindingIsListed()
	{
		var source = new SourceFile(
			"Sample.cs",
			"using InauguralSwim;\n\ninternal static class Sample\n{\n\t[Bind(\"ts\", \"Math.sin({0})\")]\n\t[Bind(\"dart\", \"math.sin({0})\", Import = \"dart:math as math\")]\n\tpublic static double Sine(double x) => Math.Sin(x);\n\n\tpublic static double Twice(double x) => Sine(x) * 2.0;\n}\n");
		var units = new[] { new Unit("code", [], [source]) };

		var withJava = Transpiler.Run(units, Target.All);
		var withoutJava = Transpiler.Run(units, [Target.ByName["ts"], Target.ByName["dart"]]);

		withJava.Files.Should().BeEmpty();
		withJava.Problems.Should().Equal([new Problem("Sample.cs", 7, "binding", "Sample.Sine has a binding for dart and ts and none for java, which swim.json lists.")]);
		withoutJava.Problems.Should().BeEmpty($"{string.Join('\n', withoutJava.Problems)}");
		withoutJava.Files["ts"]["code/Sample.ts"].Should().Contain("\t\treturn Math.sin(x) * 2.0;\n");
		withoutJava.Files["ts"]["code/Sample.ts"].Should().NotContain("sine(");
		withoutJava.Files["dart"]["code/sample.dart"].Should().Contain("\t\treturn math.sin(x) * 2.0;\n");
		Imports(withoutJava.Files["dart"]["code.dart"]).Should().Equal(["import 'dart:math' as math;"]);
	}

	/// <summary>A template and an import are checked when they are read, at the attribute's line, and the member at its name's line.</summary>
	[VerifyTest]
	[RowSource(nameof(UnwritableBindings))]
	public void ABindingThatCannotBeWrittenIsRefusedAtItsLineWithTheRuleBinding(string member, int line)
	{
		var source = "using InauguralSwim;\n\ninternal sealed class Sample\n{\n\tprivate int _n;\n\n\tpublic int Next() => ++_n;\n\n" + member + "\n}\n";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == "binding" && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// A binding that writes its value twice, on the right of &amp;&amp;, reads its value into a local inside the if that
	/// tests the left, so Next runs only when C# runs it.
	/// </summary>
	[VerifyTest]
	public void ABindingOnTheRightOfAndReadsItsLocalsInsideTheIfThatTestsTheLeft()
	{
		var source = """
			using InauguralSwim;

			internal sealed class Sample
			{
				private int _n;

				public int Next() => ++_n;

				[Bind("ts", "g({0}, {0})")]
				[Bind("dart", "g({0}, {0})")]
				[Bind("java", "g({0}, {0})")]
				public static int G(int a) => a;

				public bool Both(bool a) => a && G(Next()) > 0;
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Sample.ts"].Should().Contain(
			"\t\tlet t2_b: boolean = a;\n\t\tif (t2_b) {\n\t\t\tlet t1_b: number = this.next();\n\t\t\tt2_b = g(t1_b, t1_b) > 0;\n\t\t}\n\t\treturn t2_b;\n");
	}

	public static readonly (string Member, int Line)[] UnwritableBindings =
	[
		("""
			[Bind("ts", "f({x})")]
			public static int F(int a) => a;
			""", 9),
		("""
			[Bind("ts", "f({1})")]
			public static int F(int a) => a;
			""", 9),
		("""
			[Bind("ts", "{this}.f()")]
			public static int F() => 1;
			""", 9),
		("""
			[Bind("go", "f()")]
			public static int F() => 1;
			""", 9),
		("""
			[Bind("ts", "f({0)")]
			public static int F(int a) => a;
			""", 9),
		("""
			[Bind("ts", "f(})")]
			public static int F(int a) => a;
			""", 9),
		("""
			[Bind("ts", " ")]
			public static int F(int a) => a;
			""", 9),
		("""
			[Bind("ts", "sin({0})", Import = "mathjs")]
			public static double F(double a) => a;
			""", 9),
		("""
			[Bind("dart", "sin({0})", Import = "'dart:math'")]
			public static double F(double a) => a;
			""", 9),
		("""
			[Bind("java", "Trig.sin({0})", Import = "Trig")]
			public static double F(double a) => a;
			""", 9),
		("""
			[Bind("ts", "f({0})")]
			[Bind("ts", "g({0})")]
			public static int F(int a) => a;
			""", 10),
		("""
			[Bind("ts", "f({0})")]
			public static int F(ReadOnlySpan<char> a) => a.Length;
			""", 10),
		("""
			[Bind("ts", "f({0})")]
			public static long F(int a) => a;
			""", 10),
		("""
			[Bind("ts", "f")]
			public int F
			{
				get => 1;
				set { }
			}
			""", 10),
		("""
			public int F
			{
				[Bind("ts", "f")]
				get => 1;
			}
			""", 11),
		("""
			[Bind("ts", "g({0}, {0})")]
			public static int G(int a) => a;

			public int Loop()
			{
				while (G(Next()) > 0)
				{
				}

				return 0;
			}
			""", 14),
		("""
			[Bind("ts", "g({0}, {0})")]
			public static int G(int a) => a;

			public int Either(int? a) => a ?? G(Next());
			""", 12),
		("""
			[Bind("ts", "{1} - {0}")]
			public static int G(int a, int b) => a;

			public int Field = G(new Sample().Next(), 2);
			""", 12),
		("""
			[Bind("ts", "g({0})")]
			public int G(int a) => a;

			public Func<int, int> Make() => G;
			""", 12),
	];

	[VerifyTest]
	public void ATemplateThatIsAValueTwiceAtAllOrOutOfOrderReadsEachValueOnceInCSharpsOrder()
	{
		var source = new SourceFile(
			"Counter.cs",
			"using InauguralSwim;\n\ninternal sealed class Counter\n{\n\tprivate int _n;\n\n\tpublic int Next() => ++_n;\n\n\t[Bind(\"ts\", \"{1} - {0}\")]\n\t[Bind(\"dart\", \"{1} - {0}\")]\n\t[Bind(\"java\", \"{1} - {0}\")]\n\tpublic static int Back(int a, int b) => b - a;\n\n\tpublic int Use(int k) => Back(Next(), Next() * k) + Back(k, 1);\n}\n");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Counter.ts"].Should().Contain(
			"\t\tlet t1_b: number = this.next();\n\t\tlet t2_b: number = this.next() * k;\n\t\treturn (t2_b - t1_b) + (1 - k);\n");
		result.Files["java"]["swim/code/Counter.java"].Should().Contain("\t\tint t1_b = this.next();\n\t\tint t2_b = this.next() * k;\n\t\treturn (t2_b - t1_b) + (1 - k);\n");
	}

	/// <summary>Two bindings that import names of one module import them in one line, and an import used twice is written once.</summary>
	[VerifyTest]
	public void TheImportsOfTheBindingsAFileCallsAreWrittenOnce()
	{
		var angles = new SourceFile(
			"Angles.cs",
			"using InauguralSwim;\n\ninternal static class Angles\n{\n\t[Bind(\"ts\", \"sin({0})\", Import = \"{ sin } from 'mathjs'\")]\n\t[Bind(\"dart\", \"trig.sin({0})\", Import = \"package:trig/trig.dart as trig\")]\n\t[Bind(\"java\", \"Trig.sin({0})\", Import = \"org.trig.Trig\")]\n\tpublic static double Sin(double x) => Math.Sin(x);\n\n\t[Bind(\"ts\", \"cos({0})\", Import = \"{ cos, sin } from 'mathjs'\")]\n\t[Bind(\"dart\", \"trig.cos({0})\", Import = \"package:trig/trig.dart as trig\")]\n\t[Bind(\"java\", \"Trig.cos({0})\", Import = \"org.trig.Trig\")]\n\tpublic static double Cos(double x) => Math.Cos(x);\n}\n");
		var user = new SourceFile("User.cs", "internal static class User\n{\n\tpublic static double Both(double x) => Angles.Sin(x) + Angles.Cos(x) + Angles.Sin(x + 1.0);\n}\n");

		var result = Transpile([angles, user]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Imports(result.Files["ts"]["code/User.ts"]).Should().Equal(["import { cos, sin } from 'mathjs';"]);
		result.Files["ts"]["code/User.ts"].Should().Contain("return (sin(x) + cos(x)) + sin(x + 1.0);");
		Imports(result.Files["ts"]["code/Angles.ts"]).Should().BeEmpty();
		Imports(result.Files["dart"]["code.dart"]).Should().Equal(["import 'package:trig/trig.dart' as trig;"]);
		Imports(result.Files["java"]["swim/code/User.java"]).Should().Equal(["import org.trig.Trig;"]);
		Imports(result.Files["java"]["swim/code/Angles.java"]).Should().BeEmpty();
	}

	/// <summary>
	/// A struct that is not readonly is a class with the member copy, which the output calls where C# copies the struct, and
	/// not where it passes it by ref, makes it or takes it from a call.
	/// </summary>
	[VerifyTest]
	public void AMutableStructIsCopiedWhereCSharpCopiesIt()
	{
		var result = Transpile([new SourceFile(
			"Counter.cs",
			"""
			internal struct Inner
			{
				public int Count;
			}

			internal struct Counter
			{
				public Inner Held;

				public void Add(int by) => Held.Count += by;
			}

			internal static class Sample
			{
				public static int Twice(ref Counter counter)
				{
					counter.Add(2);
					var copy = counter;
					copy.Add(1);
					var made = Make();
					return counter.Held.Count + made.Held.Count;
				}

				public static Counter Make() => new Counter();

				public static void Bump(List<Counter> counters) => counters[0].Add(1);

				public static int First(Span<Counter> counters)
				{
					var first = counters[0];
					first.Add(1);
					return counters[0].Held.Count;
				}

				public static T Keep<T>(T value)
					where T : struct => value;

				public static bool Marks()
				{
					var mark = new Mark(1);
					var other = mark;
					other.X = 2;
					return mark == other;
				}
			}

			internal record struct Mark(int X);
			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts["code/Counter.ts"].Should().Contain("\tHeld: Inner = new Inner();\n");
		ts["code/Counter.ts"].Should().Contain("\tcopy(): Counter {\n\t\treturn Object.assign(Object.create(Counter.prototype) as Counter, this, { Held: this.Held.copy() });\n\t}");
		ts["code/Inner.ts"].Should().Contain("\tcopy(): Inner {\n\t\treturn Object.assign(Object.create(Inner.prototype) as Inner, this);\n\t}");
		ts["code/Inner.ts"].Should().NotContain("equals");
		ts["code/Sample.ts"].Should().Contain("\t\tlet copy: Counter = counter.copy();\n");
		ts["code/Sample.ts"].Should().Contain("\t\tlet made: Counter = Sample.make();\n");
		ts["code/Sample.ts"].Should().Contain("\t\tcounters[0].copy().add(1);\n");
		ts["code/Sample.ts"].Should().Contain("\t\tlet first: Counter = counters_a[counters_o].copy();\n");
		ts["code/Sample.ts"].Should().Contain("\t\treturn value;\n");
		ts["code/Sample.ts"].Should().Contain("\t\tlet other: Mark = mark.copy();\n");
		ts["code/Mark.ts"].Should().Contain("\tequals(other: Mark): boolean {");
		var dart = result.Files["dart"];
		dart["code/counter.dart"].Should().Contain("\tCounter._copy(Counter other) {\n\t\tthis.Held = other.Held.copy();\n\t}");
		dart["code/counter.dart"].Should().NotContain("operator ==");
		var java = result.Files["java"]["swim/code/Counter.java"];
		java.Should().Contain("public final class Counter implements Cloneable {");
		java.Should().Contain("\t\t\tCounter copied = (Counter) super.clone();\n\t\t\tcopied.Held = this.Held.copy();\n\t\t\treturn copied;\n");
		java.Should().NotContain("hashCode");
	}

	/// <summary>
	/// The draws, nextLong and setSeed of a long as ELK calls them: nextLong from the root graph's Random, then setSeed
	/// of that value before each graph's tries, for the seeds 1 to 9 a graph sets.
	/// </summary>
	[VerifyTest]
	[Row(1)]
	[Row(2)]
	[Row(3)]
	[Row(4)]
	[Row(5)]
	[Row(6)]
	[Row(7)]
	[Row(8)]
	[Row(9)]
	[Row(int.MinValue)]
	public void JavaRandomsLongsAreWhatTheDocumentedAlgorithmGives(int seed)
	{
		var expected = new DocumentedRandom(seed);
		var actual = new JavaRandom(seed);

		for (var i = 0; i < 1000; i++)
		{
			var value = expected.NextLong();
			var halves = actual.NextLong();
			(((long)halves.High << 32) | unchecked((uint)halves.Low)).Should().Be(value);
			if (i % 3 == 0)
			{
				expected.SetSeed(value);
				actual.SetSeedLong(halves);
			}

			actual.NextBoolean().Should().Be(expected.Next(1) != 0);
			actual.NextDouble().Should().Be((((long)expected.Next(26) << 27) + expected.Next(27)) * (1.0 / (1L << 53)));
			actual.NextFloat().Should().Be(expected.Next(24) / (float)(1 << 24));
			actual.NextIntBounded(1000).Should().Be(expected.NextInt(1000));
		}

		foreach (var value in new[] { long.MinValue, long.MaxValue, -1L, 0L, 1L << 47, (1L << 48) | 5L, 0x123456789ABCDEF0L, -0x123456789ABCDEF0L })
		{
			expected.SetSeed(value);
			actual.SetSeedLong(new JavaLong((int)(value >> 32), unchecked((int)value)));
			for (var i = 0; i < 10; i++)
				actual.NextInt().Should().Be(expected.Next(32));
		}
	}

	/// <summary>The algorithm of java.util.Random's documentation, written with the 64-bit integer the subset has none of.</summary>
	[VerifyTest]
	[Row(1)]
	[Row(42)]
	[Row(-7)]
	[Row(2026)]
	[Row(int.MaxValue)]
	[Row(int.MinValue)]
	public void JavaRandomDrawsWhatTheDocumentedAlgorithmDraws(int seed)
	{
		var expected = new DocumentedRandom(seed);
		var actual = new JavaRandom(seed);

		for (var i = 0; i < 2000; i++)
		{
			var bound = 1 + i * 7919 % 100000;
			actual.NextInt().Should().Be(expected.Next(32));
			actual.NextIntBounded(bound).Should().Be(expected.NextInt(bound));
			actual.NextIntBounded(16).Should().Be(expected.NextInt(16));
			actual.NextIntBounded(1073741825).Should().Be(expected.NextInt(1073741825));
			actual.NextBoolean().Should().Be(expected.Next(1) != 0);
			actual.NextDouble().Should().Be((((long)expected.Next(26) << 27) + expected.Next(27)) * (1.0 / (1L << 53)));
			actual.NextFloat().Should().Be(expected.Next(24) / (float)(1 << 24));
		}
	}

	private const string Clock =
		"using InauguralSwim;\n\n[Native]\ninternal sealed class Clock\n{\n\tprivate readonly int[] _ticks = [1, 2];\n\tprivate long _calls;\n\n\tpublic Clock(int start)\n\t{\n\t\t_calls = start;\n\t}\n\n\tpublic int Now() => System.Linq.Enumerable.Sum(_ticks) + $\"{_calls}\".Length;\n\n\tpublic int Start { get; } = 1;\n}\n";

	private const string ClockUser = "internal static class User\n{\n\tpublic static int Read() => new Clock(3).Now() + new Clock(4).Start;\n}\n";

	private static readonly Dictionary<string, Dictionary<string, string>> ClockFiles = new()
	{
		["ts"] = new() { ["code/Clock.ts"] = "export class Clock {}\n" },
		["dart"] = new() { ["code/clock.dart"] = "class Clock {}\n" },
		["java"] = new() { ["code/Clock.java"] = "package swim.code;\n\npublic final class Clock {}\n" },
	};

	/// <summary>
	/// A native type's body is not lowered, so it may use anything. Each target copies its native folder beside its units'
	/// folders, and the transpiled code imports the type from its file there as it imports a transpiled type.
	/// </summary>
	[VerifyTest]
	public void ANativeTypeIsTakenFromTheFileOfEachTargetsNativeFolder()
	{
		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Clock.cs", Clock), new SourceFile("User.cs", ClockUser)])], WithNatives(ClockFiles));

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Clock.ts"].Should().Be("export class Clock {}\n");
		result.Files["ts"]["code/User.ts"].Should().Contain("import { Clock } from './Clock.ts';");
		result.Files["ts"]["code/User.ts"].Should().Contain("(new Clock(3)).now()");
		result.Files["ts"]["code.ts"].Should().Contain("export { Clock } from './code/Clock.ts';");
		result.Files["dart"]["code/clock.dart"].Should().Be("class Clock {}\n");
		result.Files["dart"]["code.dart"].Should().Contain("import 'code/clock.dart';");
		result.Files["dart"]["code.dart"].Should().Contain("export 'code/clock.dart';");
		result.Files["dart"]["code.dart"].Should().NotContain("part 'code/clock.dart';");
		result.Files["java"]["swim/code/Clock.java"].Should().Be("package swim.code;\n\npublic final class Clock {}\n");
		result.Files["java"]["swim/code/User.java"].Should().Contain("(new Clock(3)).now()");

		// An auto-property of a native type is a getter in the files written by hand.
		result.Files["ts"]["code/User.ts"].Should().Contain("(new Clock(4)).start");
		result.Files["java"]["swim/code/User.java"].Should().Contain("(new Clock(4)).start()");
	}

	/// <summary>A unit that names a native type of a unit it uses imports it from that unit, which exports it.</summary>
	[VerifyTest]
	public void ANativeTypeOfAnotherUnitIsImportedFromItsUnit()
	{
		var files = ClockFiles.ToDictionary(pair => pair.Key, pair => pair.Value.ToDictionary(file => file.Key.Replace("code/", "below/", StringComparison.Ordinal), file => file.Value.Replace("swim.code", "swim.below", StringComparison.Ordinal)));

		var result = Transpiler.Run([new Unit("below", [], [new SourceFile("Clock.cs", Clock)]), new Unit("above", ["below"], [new SourceFile("User.cs", ClockUser)])], WithNatives(files));

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["above/User.ts"].Should().Contain("import { Clock } from '../below/Clock.ts';");
		result.Files["dart"]["above.dart"].Should().Contain("import 'below.dart';");
		result.Files["dart"]["below.dart"].Should().Contain("export 'below/clock.dart';");
		result.Files["dart"]["below.dart"].Should().NotContain("import 'below/clock.dart';");
		result.Files["java"]["swim/above/User.java"].Should().Contain("import swim.below.Clock;");
	}

	[VerifyTest]
	public void ATargetWithoutTheFileOfANativeTypeIsRefusedAtTheTypeAndNothingIsWritten()
	{
		var units = new[] { new Unit("code", [], [new SourceFile("Clock.cs", Clock), new SourceFile("User.cs", ClockUser)]) };
		var withoutDart = ClockFiles.ToDictionary(pair => pair.Key, pair => pair.Key == "dart" ? [] : pair.Value);

		var missing = Transpiler.Run(units, WithNatives(withoutDart));
		var noFolder = Transpiler.Run(units, [Target.ByName["ts"]]);

		missing.Files.Should().BeEmpty();
		missing.Problems.Should().Equal([new Problem("Clock.cs", 4, "native", "The native folder of the target dart has no file code/clock.dart for Clock.")]);
		noFolder.Files.Should().BeEmpty();
		noFolder.Problems.Should().Equal([new Problem("Clock.cs", 4, "native", "Clock is native, and swim.json gives the target ts no native folder to take it from as code/Clock.ts.")]);
	}

	[VerifyTest]
	public void ANativeFileInThePlaceOfAWrittenFileOrInAnotherJavaPackageIsRefused()
	{
		var units = new[] { new Unit("code", [], [new SourceFile("Clock.cs", Clock), new SourceFile("User.cs", ClockUser)]) };
		var files = ClockFiles.ToDictionary(pair => pair.Key, pair => new Dictionary<string, string>(pair.Value));
		files["ts"]["code/User.ts"] = "export class User {}\n";
		files["java"]["code/Clock.java"] = "package other;\n\npublic final class Clock {}\n";

		var result = Transpiler.Run(units, WithNatives(files));

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal(
		[
			new Problem(Path.Combine("native/ts", "code/User.ts"), 0, "native", "The native file code/User.ts of the target ts is in the place of a file the transpiler writes."),
			new Problem("Clock.cs", 4, "native", "The native file code/Clock.java of the target java does not declare package swim.code;, the package of its unit."),
		]);
	}

	/// <summary>The members of a native type that other types call are written by hand in each target, so they take and give types of the subset.</summary>
	[VerifyTest]
	[Row("public float Now() => 1;", 6)]
	[Row("public int Now() => 1;\n\tpublic int Now(int at) => at;", 7)]
	[Row("public Clock()\n\t{\n\t}\n\n\tpublic Clock(int at)\n\t{\n\t}", 10)]
	[Row("public ReadOnlySpan<char> Text() => default;", 6)]
	[Row("public int Read(ref int at) => at;", 6)]
	[Row("public System.Collections.ObjectModel.Collection<int> Ticks = new();", 6)]
	[Row("public int this[int at] => at;", 6)]
	[Row("public T Echo<T>(T value) => value;", 6)]
	public void AMemberOfANativeTypeThatOtherTypesCallIsRefusedOutsideTheSubset(string member, int line)
	{
		var source = "using InauguralSwim;\n\n[Native]\ninternal sealed class Clock\n{\n\t" + member + "\n}\n";

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Clock.cs", source)])], WithNatives(ClockFiles));

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == "native").Select(problem => problem.Line).Distinct().Should().Equal([line], $"{string.Join('\n', result.Problems)}");
	}

	/// <summary>A member for .NET only is in no target's output, and may use what the subset refuses.</summary>
	[VerifyTest]
	public void AMemberOrATypeForDotNetOnlyIsInNoTargetsOutput()
	{
		var source = new SourceFile(
			"Calc.cs",
			"using InauguralSwim;\n\ninternal enum Mode\n{\n\tFast,\n\t[DotNetOnly]\n\tTrace,\n}\n\ninternal sealed class Calc\n{\n\tpublic int Value;\n\n\tpublic Calc(int value)\n\t{\n\t\tValue = value;\n\t}\n\n\t[DotNetOnly]\n\tpublic Calc(string text)\n\t{\n\t\tValue = int.Parse(text);\n\t}\n\n\tpublic static int Twice(int value) => value * 2;\n\n\t[DotNetOnly]\n\tpublic static long Twice(long value) => value * 2;\n\n\t[DotNetOnly]\n\tpublic override string ToString() => $\"Calc {Value}\";\n\n\t[DotNetOnly]\n\tprivate sealed class View\n\t{\n\t\tpublic List<int> Shown = new();\n\t}\n}\n\n[DotNetOnly]\ninternal static class Debug\n{\n\tpublic static string Dump(Calc calc) => calc.ToString();\n}\n");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var (target, files) in result.Files)
		{
			foreach (var (path, text) in files)
			{
				text.Should().NotContain("toString", $"{target} {path}");
				text.Should().NotContain("Trace", $"{target} {path}");
				text.Should().NotContain("View", $"{target} {path}");
				text.Should().NotContain("Debug", $"{target} {path}");
				path.Should().NotContain("ebug", $"{target} {path}");
			}
		}

		result.Files["ts"]["code/Calc.ts"].Should().Contain("constructor(value: number)");
		result.Files["ts"]["code/Calc.ts"].Should().NotContain("ofString");
		result.Files["java"]["swim/code/Calc.java"].Should().Contain("public static int twice(int value)");
		result.Files["java"]["swim/code/Calc.java"].Should().NotContain("long");
	}

	/// <summary>Transpiled code that uses a type or a member for .NET only is refused at the use, once on its line.</summary>
	[VerifyTest]
	[Row("public static int Use() => Calc.Show(1).Length;", "Show is DotNetOnly, so no target has it.")]
	[Row("public static int Use() => Debug.Dump(1).Length;", "Debug is DotNetOnly, so no target has it.")]
	[Row("public static int Use(Log log) => 1;", "Log is DotNetOnly, so no target has it.")]
	[Row("public static int Use() => new Calc(\"1\").Value;", "This constructor of Calc is DotNetOnly, so no target has it.")]
	[Row("public static int Use() => (int)Mode.Trace;", "Trace is DotNetOnly, so no target has it.")]
	public void TranspiledCodeThatUsesWhatIsForDotNetOnlyIsRefusedAtTheUse(string member, string text)
	{
		var marked = new SourceFile(
			"Marked.cs",
			"using InauguralSwim;\n\ninternal enum Mode\n{\n\tFast,\n\t[DotNetOnly]\n\tTrace,\n}\n\ninternal sealed class Calc\n{\n\tpublic int Value;\n\n\t[DotNetOnly]\n\tpublic Calc(string text)\n\t{\n\t\tValue = int.Parse(text);\n\t}\n\n\t[DotNetOnly]\n\tpublic static string Show(int value) => $\"{value}\";\n}\n\n[DotNetOnly]\ninternal static class Debug\n{\n\tpublic static string Dump(int value) => $\"{value}\";\n}\n\n[DotNetOnly]\ninternal sealed class Log\n{\n}\n");
		var user = new SourceFile("User.cs", "internal static class User\n{\n\t" + member + "\n}\n");

		var result = Transpile([marked, user]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal([new Problem("User.cs", 3, "dotnet-only", text)]);
	}

	/// <summary>A name TargetName gives is the name in the output, in every target or in the one it names, and files and imports follow it.</summary>
	[VerifyTest]
	public void ATypeOrAMemberTakesTheNameTargetNameGivesIt()
	{
		var book = new SourceFile(
			"Book.cs",
			"using InauguralSwim;\n\n[TargetName(\"Ledger\")]\ninternal sealed class Book\n{\n\t[TargetName(\"total\", Target = \"java\")]\n\tpublic int Sum;\n\n\t[TargetName(\"pageCount\")]\n\tpublic int Pages { get; set; }\n\n\t[TargetName(\"countAll\")]\n\t[TargetName(\"CountAll\", Target = \"dart\")]\n\tpublic int Count() => Sum;\n}\n");
		var reader = new SourceFile("Reader.cs", "internal static class Reader\n{\n\tpublic static int Read(Book book) => book.Count() + book.Sum;\n\n\tpublic static Book Make() => new Book();\n}\n");

		var result = Transpile([book, reader]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts.Keys.Should().NotContain("code/Book.ts");
		ts["code/Ledger.ts"].Should().Contain("export class Ledger {");
		ts["code/Ledger.ts"].Should().Contain("\tcountAll(): number {");
		ts["code/Ledger.ts"].Should().Contain("\tSum: number = 0;");
		ts["code/Ledger.ts"].Should().Contain("\tpageCount: number = 0;");
		ts["code/Ledger.ts"].Should().NotContain("pages");
		ts["code.ts"].Should().Contain("export { Ledger } from './code/Ledger.ts';");
		ts["code/Reader.ts"].Should().Contain("import { Ledger } from './Ledger.ts';");
		ts["code/Reader.ts"].Should().Contain("static read(book: Ledger): number {");
		ts["code/Reader.ts"].Should().Contain("return book.countAll() + book.Sum;");
		ts["code/Reader.ts"].Should().Contain("return new Ledger();");
		result.Files["dart"]["code/ledger.dart"].Should().Contain("\tint CountAll() {");
		result.Files["dart"]["code/reader.dart"].Should().Contain("return book.CountAll() + book.Sum;");
		result.Files["java"]["swim/code/Ledger.java"].Should().Contain("\tpublic int total;");
		result.Files["java"]["swim/code/Reader.java"].Should().Contain("return book.countAll() + book.total;");
	}

	/// <summary>A member whose camel case name Java or Dart reserves takes a <c>_</c> in every target, where it is declared and where it is used.</summary>
	[VerifyTest]
	public void AMemberWhoseNameATargetReservesTakesAnUnderscore()
	{
		var source = new SourceFile("Sample.cs", """
			internal sealed class Sample
			{
				public int Class { get; set; }

				public int Return => Class + 1;

				public static int Throws(Sample sample) => sample.Return + sample.Class;
			}
			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var files = new[] { result.Files["ts"]["code/Sample.ts"], result.Files["dart"]["code/sample.dart"], result.Files["java"]["swim/code/Sample.java"] };
		foreach (var file in files)
		{
			file.Should().Contain("throws_(");
			file.Should().Contain("sample.return_");
			file.Should().Contain("sample.class_");
			file.Should().NotContain(" throws(");
		}
	}

	[VerifyTest]
	public void TwoTypesOfOneNameInATargetsOutputAreRefused()
	{
		var source = new SourceFile(
			"Sample.cs",
			"using InauguralSwim;\n\n[TargetName(\"Other\", Target = \"dart\")]\ninternal static class Sample\n{\n}\n\ninternal static class Other\n{\n}\n");

		var result = Transpile([source]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal([new Problem("Other", 0, "type", "The type Other is named 2 times in the unit code in the target dart. A type's name is its own within its unit.")]);
	}

	[VerifyTest]
	public void ATypeNameTheFrontEndRefusesIsNotRefusedAgainForEachTarget()
	{
		var first = new SourceFile("First.cs", "namespace One;\n\ninternal static class Twice\n{\n}\n");
		var second = new SourceFile(
			"Second.cs",
			"using InauguralSwim;\n\nnamespace Two;\n\ninternal static class Twice\n{\n}\n\n[TargetName(\"Other\", Target = \"dart\")]\ninternal static class Sample\n{\n}\n\ninternal static class Other\n{\n}\n");

		var result = Transpile([first, second]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal(
		[
			new Problem("Twice", 0, "type", "The type Twice is named 2 times in the unit code. A type's name is its own within its unit."),
			new Problem("Other", 0, "type", "The type Other is named 2 times in the unit code in the target dart. A type's name is its own within its unit."),
		]);
	}

	/// <summary>
	/// A bound member's body is not lowered, so it may call a member for .NET only, and a type renamed by TargetName
	/// writes the binding's expression and imports its library.
	/// </summary>
	[VerifyTest]
	public void ABoundMemberMayUseWhatIsForDotNetOnlyAndARenamedTypeCallsIt()
	{
		var source = new SourceFile(
			"Signal.cs",
			"using InauguralSwim;\n\ninternal static class Trig\n{\n\t[Bind(\"ts\", \"Math.sin({0})\")]\n\t[Bind(\"dart\", \"math.sin({0})\", Import = \"dart:math as math\")]\n\t[Bind(\"java\", \"Math.sin({0})\")]\n\tpublic static double Sin(double x) => Helper(x);\n\n\t[DotNetOnly]\n\tprivate static double Helper(double x) => Math.Sin(x);\n}\n\n[TargetName(\"Wave\")]\ninternal static class Signal\n{\n\tpublic static double At(double x) => Trig.Sin(x);\n}\n");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Wave.ts"].Should().Contain("return Math.sin(x);");
		result.Files["dart"]["code.dart"].Should().Contain("import 'dart:math' as math;");
		result.Files["dart"]["code/wave.dart"].Should().Contain("return math.sin(x);");
		result.Files["java"]["swim/code/Wave.java"].Should().Contain("return Math.sin(x);");
		foreach (var files in result.Files.Values)
			files.Where(file => file.Value.Contains("elper", StringComparison.Ordinal)).Select(file => file.Key).Should().BeEmpty();
	}

	/// <summary>
	/// The transpiler compiles the sources with the attributes of InauguralSwim.Annotations, so a source that declares a type
	/// of one of their full names is refused at the type. A type of another namespace is the source's own.
	/// </summary>
	[VerifyTest]
	public void ASourceThatDeclaresAnAttributeOfInauguralSwimAnnotationsIsRefused()
	{
		var attribute = new SourceFile(
			"DotNetOnlyAttribute.cs",
			"namespace InauguralSwim;\n\n[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]\ninternal sealed class DotNetOnlyAttribute : Attribute\n{\n}\n");
		var own = new SourceFile(
			"NativeAttribute.cs",
			"namespace Library;\n\n[InauguralSwim.DotNetOnly]\n[AttributeUsage(AttributeTargets.Class)]\ninternal sealed class NativeAttribute : Attribute\n{\n}\n");
		var source = new SourceFile(
			"Sample.cs",
			"using InauguralSwim;\n\ninternal static class Sample\n{\n\t[DotNetOnly]\n\tpublic static string Show(int value) => $\"{value}\";\n}\n");

		var refused = Transpile([attribute, own, source]);
		var kept = Transpile([own, source]);

		refused.Problems.Should().Equal(
			[new Problem("DotNetOnlyAttribute.cs", 4, "csharp", "The sources declare InauguralSwim.DotNetOnlyAttribute, which InauguralSwim.Annotations declares. Remove this declaration.")]);
		kept.Problems.Should().BeEmpty($"{string.Join('\n', kept.Problems)}");
		kept.Files["ts"]["code/Sample.ts"].Should().NotContain("show");
	}

	/// <summary>Each target with the native files of <paramref name="files"/>, by the target's name, in the folder native/&lt;target&gt;.</summary>
	private static Target[] WithNatives(IReadOnlyDictionary<string, Dictionary<string, string>> files) =>
	[
		.. Target.All.Select(target => files.TryGetValue(target.Name, out var native) ? target.WithNative(new NativeFolder("native/" + target.Name, native)) : target),
	];

	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void TypeScriptGivesDotNetsResults()
	{
		NeedTool(Runs("node", "--experimental-strip-types", "-e", "0"), "This needs a node that strips types, 22.6 or later.");
		var folder = Emit("ts", "main.ts", TypeScriptMain);

		var lines = Run(folder, "node", "--experimental-strip-types", "--no-warnings", "main.ts");

		lines.Should().Equal(Expected());
	}

	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void DartGivesDotNetsResults()
	{
		NeedTool(Runs("dart", "--version"), "This needs the Dart SDK on the path.");
		var folder = Emit("dart", Path.Combine("bin", "main.dart"), DartMain);

		Run(folder, "dart", "pub", "get");
		var lines = Run(folder, "dart", "run", Path.Combine("bin", "main.dart"));

		lines.Should().Equal(Expected());
	}

	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void JavaGivesDotNetsResultsAndTheJdksRandom()
	{
		var javac = JavaTool("javac");
		var java = JavaTool("java");
		NeedTool(Runs(javac, "-version") && Runs(java, "-version"), "This needs a JDK on the path or in JAVA_HOME.");
		var folder = Emit("java", Path.Combine("src", "main", "java", "example", "swim", "Main.java"), JavaMain);
		var sources = Directory.GetFiles(Path.Combine(folder, "src", "main", "java"), "*.java", SearchOption.AllDirectories);

		Run(folder, javac, ["-Xlint:all", "-Werror", "-d", "classes", .. sources]);
		var lines = Run(folder, java, "-cp", "classes", "example.swim.Main");

		lines.Should().Equal([.. Expected(), "java.util.Random true"]);
	}

	/// <summary>
	/// The package builds with its own tools, under the strict settings of its tsconfig.json, and a module imports the
	/// built JavaScript by the package's name and gives .NET's results.
	/// </summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void TheTypeScriptPackageBuildsWithNpmAndTsc()
	{
		NeedTool(Runs("npm", "--version") && Runs("node", "--version"), "This needs node and npm on the path.");
		var folder = Package("ts");

		Run(folder, "npm", "install", "--no-audit", "--no-fund");
		Run(folder, "npx", "tsc");
		var lines = Run(folder, "node", "--input-type=module", "-e", TypeScriptPackageMain);

		lines.Should().Equal(Expected());
	}

	/// <summary>
	/// esbuild bundles the package from a main that calls one method, and the bundle holds the one feature of the runtime
	/// that method uses and none of the others, which the unit's other types use.
	/// </summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void AnEsbuildBundleOfOneMethodHoldsOnlyTheFeatureItUses()
	{
		NeedTool(Runs("npm", "--version") && Runs("node", "--version"), "This needs node and npm on the path.");
		string[] sources =
		[
			"internal static class Text\n{\n\tpublic static int First(string text)\n\t{\n\t\tReadOnlySpan<char> units = text;\n\t\tif (text.Length == 0)\n\t\t\tunits = new char[1];\n\t\treturn units[0];\n\t}\n}\n",
			"internal static class Scratch\n{\n\tpublic static int Count(int size)\n\t{\n\t\tSpan<int> scratch = stackalloc int[size];\n\t\treturn scratch.Length;\n\t}\n}\n",
			"internal static class Copier\n{\n\tpublic static void Shift(int[] items) => Array.Copy(items, 0, items, 1, items.Length - 1);\n}\n",
			"internal static class None\n{\n\tpublic static int Count()\n\t{\n\t\tReadOnlySpan<double> none = default;\n\t\treturn none.Length;\n\t}\n}\n",
		];
		var result = Transpiler.Run(
			[new Unit("code", [], [.. sources.Select((source, index) => new SourceFile($"Source{index}.cs", source))])],
			[new TypeScriptTarget(new PackageInfo("bundle-test", "1.0.0", []))]);
		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"].Keys.Where(path => path.StartsWith("src/runtime/", StringComparison.Ordinal)).Should().HaveCount(4);
		var artifacts = Path.GetDirectoryName(SwimJson().Targets.Single(configured => configured.Target.Name == "ts").Out)!;
		var folder = Path.Combine(artifacts, "bundle");
		if (Directory.Exists(folder))
			Directory.Delete(folder, recursive: true);
		Transpiler.Write(result.Files["ts"], folder);
		File.WriteAllText(Path.Combine(folder, "main.ts"), "import { Text } from './src/code.ts';\n\nconsole.log(Text.first('A'));\n");

		Run(folder, Esbuild(artifacts), "main.ts", "--bundle", "--format=esm", "--outfile=bundle.js", "--log-level=warning");
		var bundle = File.ReadAllText(Path.Combine(folder, "bundle.js"));
		var lines = Run(folder, "node", "bundle.js");

		lines.Should().Equal(["65"]);
		bundle.Should().Contain("charCodeAt");
		foreach (var unused in new[] { "StackArena", "allocI32", "arrayCopy", "copyWithin", "emptyF64", "Float64Array(0)", "Scratch", "Copier" })
			bundle.Should().NotContain(unused, $"the bundle of Text.first holds no {unused}");
	}

	/// <summary>The path of esbuild, which npm installs at <see cref="EsbuildVersion"/> once under the artifacts' folder.</summary>
	private static string Esbuild(string artifacts)
	{
		var folder = Path.Combine(artifacts, "esbuild-" + EsbuildVersion);
		var tool = Path.Combine(folder, "node_modules", ".bin", OperatingSystem.IsWindows() ? "esbuild.cmd" : "esbuild");
		if (!File.Exists(tool))
		{
			Directory.CreateDirectory(folder);
			File.WriteAllText(Path.Combine(folder, "package.json"), "{ \"private\": true }\n");
			Run(folder, "npm", "install", $"esbuild@{EsbuildVersion}", "--no-audit", "--no-fund", "--no-save");
		}

		return tool;
	}

	/// <summary>The package resolves with pub and passes the analyzer under the strict modes of its analysis_options.yaml.</summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void TheDartPackagePassesPubGetAndAnalyze()
	{
		NeedTool(Runs("dart", "--version"), "This needs the Dart SDK on the path.");
		var folder = Package("dart");

		Run(folder, "dart", "pub", "get");
		Run(folder, "dart", "analyze", "--fatal-infos");
	}

	/// <summary>The package builds its jar with Maven, whose compiler fails on any warning of -Xlint:all.</summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void TheJavaPackageBuildsWithMaven()
	{
		NeedTool(Runs("mvn", "--version"), "This needs Maven on the path and a JDK on the path or in JAVA_HOME.");
		var folder = Package("java");

		Run(folder, "mvn", "-q", "package");

		File.Exists(Path.Combine(folder, "target", "swim-example-1.0.0.jar")).Should().BeTrue();
	}

	/// <summary>
	/// Each target writes each operand of a chain of binary operators once, so a chain of 64 terms, as STM's ClassLexer
	/// joins 51 strings in a constant, is written at once and not in time that doubles with each term.
	/// </summary>
	[VerifyTest]
	public void EachTargetWritesALongChainOfBinaryOperatorsOnce()
	{
		static string Chain(Func<int, string> term, string op) => string.Join(op, Enumerable.Range(0, 64).Select(term));
		var source = new SourceFile(
			"Sample.cs",
			$$"""
			internal static class Sample
			{
				public const string Text = {{Chain(i => $"\"p{i}\"", " + ")}};

				public static bool Any(int value) => {{Chain(i => $"value == {i}", " || ")}};

				public static uint Mix(uint value) => {{Chain(i => $"value ^ {i}u", " ^ ")}};

				public static long Spread(long value) => {{Chain(i => $"value ^ {i}L", " ^ ")}};

				public static double Sum(double value) => {{Chain(i => $"value * {i}.5", " + ")}};
			}
			""");

		var run = Task.Run(() => Transpile([source]));

		run.Wait(TimeSpan.FromSeconds(60)).Should().BeTrue("a chain of 64 terms is written in time linear in its length");
		run.Result.Problems.Should().BeEmpty($"{string.Join('\n', run.Result.Problems)}");
		foreach (var (target, path) in new[] { ("ts", "code/Sample.ts"), ("dart", "code/sample.dart"), ("java", "swim/code/Sample.java") })
		{
			var text = run.Result.Files[target][path];
			text.Should().Contain("p63");
			Regex.Count(text, @" \|\| ").Should().Be(63);
			Regex.Count(text, @" \^ ").Should().Be(2 * 127);
			Regex.Count(text, @"\.5").Should().Be(64);
		}
	}

	private static string[] Imports(string file) => [.. file.Split('\n').Where(line => line.StartsWith("import ", StringComparison.Ordinal))];

	private static TranspileResult Subset()
	{
		var config = SwimJson();
		return Transpiler.Run(Units(), [.. config.Targets.Select(target => target.Target)], config.ReadBindings(), config.References);
	}

	/// <summary>Sources as the one unit <c>code</c>, written in every target with its default options.</summary>
	private static TranspileResult Transpile(IReadOnlyList<SourceFile> sources) => Transpile([new Unit("code", [], sources)]);

	private static TranspileResult Transpile(IReadOnlyList<Unit> units) => Transpiler.Run(units, Target.All);

	/// <summary>The tests' swim.json, whose units list their folders in place.</summary>
	private static Config SwimJson()
	{
		var problems = new List<Problem>();
		var config = Config.Read(Path.Combine(TestsFolder(), Config.FileName), problems);
		problems.Should().BeEmpty($"{string.Join('\n', problems)}");
		return config!;
	}

	/// <summary>The units of the tests' swim.json, with the class Probes in the probe unit and more sources in the helpers'.</summary>
	private static Unit[] Units(params SourceFile[] helpers) =>
	[
		.. SwimJson().ReadUnits().Select(unit => unit.Name switch
		{
			"helpers" => unit with { Sources = [.. unit.Sources, .. helpers] },
			"probe" => unit with { Sources = [.. unit.Sources, ProbesSource()] },
			_ => unit,
		}),
	];

	private static string TestsFolder() => Path.Combine(Repository(), "tests", "InauguralSwim.Tests");

	private static string HelpersFolder() => Path.Combine(TestsFolder(), "Helpers");

	/// <summary>
	/// Writes one target's files to its out folder of the tests' swim.json, under .artifacts, with its main, and gives the
	/// folder.
	/// </summary>
	private static string Emit(string target, string mainPath, string main)
	{
		var folder = SwimJson().Targets.Single(configured => configured.Target.Name == target).Out;
		Write(target, folder);
		var path = Path.Combine(folder, mainPath);
		Directory.CreateDirectory(Path.GetDirectoryName(path)!);
		File.WriteAllText(path, main);
		return folder;
	}

	/// <summary>
	/// Writes one target's package to <c>packages/&lt;target&gt;</c> beside its out folder of the tests' swim.json, as
	/// swim build writes it with nothing added, and gives the folder.
	/// </summary>
	private static string Package(string target)
	{
		var folder = Path.Combine(Path.GetDirectoryName(SwimJson().Targets.Single(configured => configured.Target.Name == target).Out)!, "packages", target);
		Write(target, folder);
		return folder;
	}

	/// <summary>Writes one target's files of the tests' units to the folder, which it empties first.</summary>
	private static void Write(string target, string folder)
	{
		var result = Subset();
		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		if (Directory.Exists(folder))
			Directory.Delete(folder, recursive: true);
		Transpiler.Write(result.Files[target], folder);
	}

	/// <summary>
	/// Skips the test when its target's tool does not run. With INAUGURALSWIM_REQUIRE_TARGETS set to true, as CI sets it,
	/// the test fails instead, so a run never passes without all three targets.
	/// </summary>
	private static void NeedTool(bool runs, string reason)
	{
		if (string.Equals(Environment.GetEnvironmentVariable("INAUGURALSWIM_REQUIRE_TARGETS"), "true", StringComparison.OrdinalIgnoreCase))
			runs.Should().BeTrue($"{reason} INAUGURALSWIM_REQUIRE_TARGETS is true, so a missing tool fails the test.");
		else
			Skip.Unless(runs, reason);
	}

	private static string JavaTool(string name) =>
		Environment.GetEnvironmentVariable("JAVA_HOME") is { Length: > 0 } home ? Path.Combine(home, "bin", name) : name;

	private static bool Runs(string tool, params string[] arguments)
	{
		try
		{
			using var process = Start(Path.GetTempPath(), tool, arguments);
			process.StandardOutput.ReadToEnd();
			process.StandardError.ReadToEnd();
			process.WaitForExit();
			return process.ExitCode == 0;
		}
		catch (System.ComponentModel.Win32Exception)
		{
			return false;
		}
	}

	private static string[] Run(string folder, string tool, params string[] arguments)
	{
		using var process = Start(folder, tool, arguments);
		var error = process.StandardError.ReadToEndAsync();
		var output = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		process.ExitCode.Should().Be(0, $"{tool} {string.Join(' ', arguments)}\n{output}\n{error.Result}");
		return output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
	}

	private static Process Start(string folder, string tool, string[] arguments)
	{
		var start = new ProcessStartInfo(tool) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
		foreach (var argument in arguments)
			start.ArgumentList.Add(argument);
		return Process.Start(start)!;
	}

	private static string Repository()
	{
		for (var folder = AppContext.BaseDirectory; folder is not null; folder = Path.GetDirectoryName(folder))
		{
			if (File.Exists(Path.Combine(folder, "InauguralSwim.slnx")))
				return folder;
		}

		throw new InvalidOperationException("InauguralSwim.slnx not found above " + AppContext.BaseDirectory);
	}

	private sealed class DocumentedRandom(int seed)
	{
		private const long Mask = (1L << 48) - 1;
		private long _seed = (seed ^ 0x5DEECE66DL) & Mask;

		public void SetSeed(long value) => _seed = (value ^ 0x5DEECE66DL) & Mask;

		public long NextLong() => unchecked(((long)Next(32) << 32) + Next(32));

		public int Next(int bits)
		{
			_seed = unchecked(_seed * 0x5DEECE66DL + 0xBL) & Mask;
			return unchecked((int)(_seed >>> (48 - bits)));
		}

		public int NextInt(int bound)
		{
			var r = Next(31);
			var m = bound - 1;
			if ((bound & m) == 0)
				return (int)((bound * (long)r) >> 31);
			for (var u = r; unchecked(u - (r = u % bound) + m) < 0; u = Next(31))
			{
			}

			return r;
		}
	}
}
