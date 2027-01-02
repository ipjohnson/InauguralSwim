using System.Reflection;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the members of .NET that the transpiler lowers itself, as docs/subset.md gives them: Array's Resize, Clone, Empty,
/// IndexOf and Sort, ArgumentNullException.ThrowIfNull and object.ReferenceEquals, and the refusal of Math's functions
/// whose results differ between engines.
/// </summary>
public sealed partial class TranspileTests
{
	private const string FrameworkSource = """
		internal sealed class Node
		{
			public int Value;
		}

		internal sealed class Sample
		{
			private int[]? _held;
			private string?[] _names = new string?[1];

			public void Grow(int size)
			{
				Array.Resize(ref _held, size);
				Array.Resize(ref _names, 4);
			}

			public static int Use(Node? node, Node other, int[] values, double[] doubles)
			{
				ArgumentNullException.ThrowIfNull(node);
				var copy = (int[])values.Clone();
				Array.Sort(copy);
				doubles.AsSpan().Sort();
				var empty = Array.Empty<int>();
				return Array.IndexOf(copy, 3) + empty.Length + (ReferenceEquals(node, other) ? 1 : 0);
			}
		}

		""";

	/// <summary>
	/// Resize makes a new array of another size and copies what fits, and a new one of null. ThrowIfNull throws the
	/// target's ArgumentException. Clone, Empty and ReferenceEquals are each target's own, and Sort and IndexOf call the
	/// features array_sort and array_index_of.
	/// </summary>
	[VerifyTest]
	public void TheMembersOfDotNetTheTranspilerLowersAreWrittenAsTheSubsetGivesThem()
	{
		var result = Transpile([new SourceFile("Sample.cs", FrameworkSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain(
			"""
					if (size < 0) {
						throw new ArgumentException("ArgumentOutOfRangeException: newSize");
					}
					if (this._held === null) {
						this._held = new Int32Array(size);
					} else if (this._held!.length !== size) {
						let t1_resized: Int32Array = new Int32Array(size);
						arrayCopy(this._held!, 0, t1_resized, 0, (size < this._held!.length) ? size : this._held!.length);
						this._held = t1_resized;
					}
					if (this._names.length !== 4) {

			""".Replace("\r\n", "\n", StringComparison.Ordinal));
		ts.Should().Contain("if (node === null) {\n\t\t\tthrow new ArgumentException(\"ArgumentNullException: node\");\n\t\t}");
		ts.Should().Contain("let copy: Int32Array = values.slice();\n\t\tArraySort.sortIntSpan(copy, 0, copy.length);\n\t\tArraySort.sortDoubleSpan(doubles, 0, doubles.length);");
		ts.Should().Contain("let empty: Int32Array = emptyI32;");
		ts.Should().Contain("ArrayIndexOf.indexOfIntArrayInt(copy, 3)");
		ts.Should().Contain("(node! === other)");
		dart.Should().Contain("Int32List copy = values.sublist(0);");
		dart.Should().Contain("t1_resized.setRange(0, (size < this._held!.length) ? size : this._held!.length, this._held!, 0);");
		dart.Should().Contain("identical(node!, other)");
		dart.Should().Contain("throw ArgumentError(\"ArgumentNullException: node\");");
		java.Should().Contain("int[] copy = values.clone();\n\t\tArraySort.sort(copy, 0, copy.length);");
		java.Should().Contain("System.arraycopy(this._held, 0, t1_resized, 0, (size < this._held.length) ? size : this._held.length);");
		java.Should().Contain("int[] empty = ArrayEmpty.EMPTY_I32;");
		java.Should().Contain("ArrayIndexOf.indexOf(copy, 3)");
		java.Should().Contain("(node == other)");
		java.Should().Contain("throw new IllegalArgumentException(\"ArgumentNullException: node\");");
	}

	/// <summary>
	/// A ThrowIf method is an if that throws the target's ArgumentException, HashCode is the struct of the feature
	/// hash_code, which a ref parameter passes as the object and a copy copies, and a class's Equals of IEquatable of itself
	/// is named as an overload beside equals in TypeScript and Dart. FormatException and InvalidDataException are bound.
	/// </summary>
	[VerifyTest]
	public void ThrowIfHashCodeIEquatableAndTheBoundExceptionsAreWrittenAsTheSubsetGivesThem()
	{
		var source = new SourceFile("Sample.cs", """
			using System.IO;

			internal sealed class Tile : IEquatable<Tile>
			{
				public int Rank;

				public bool Equals(Tile? other) => other is not null && Rank == other.Rank;

				public override bool Equals(object? obj) => obj is Tile other && Equals(other);

				public override int GetHashCode() => Rank;
			}

			internal static class Sample
			{
				public static int Hash(string text, long size)
				{
					ArgumentOutOfRangeException.ThrowIfNegative(size);
					var hash = new HashCode();
					hash.Add(text, StringComparer.Ordinal);
					Fill(ref hash);
					var copy = hash;
					return copy.ToHashCode();
				}

				private static void Fill(ref HashCode hash) => hash.Add(1);

				public static int Pick(int value)
				{
					try
					{
						throw new FormatException($"bad {value}");
					}
					catch (FormatException)
					{
						throw new InvalidDataException("data");
					}
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("if (size < 0n) {\n\t\t\tthrow new ArgumentException(\"ArgumentOutOfRangeException: size\");\n\t\t}");
		ts.Should().Contain("let hash: HashCode = new HashCode();\n\t\thash.add(HashCodeCombine.hashString(text));\n\t\tSample$fill(hash);\n\t\tlet copy: HashCode = hash.copy();");
		ts.Should().Contain("throw new FormatException(`bad ${value}`);");
		ts.Should().Contain("if (t1_e instanceof FormatException) {\n\t\t\t\tthrow new InvalidDataException(\"data\");");
		result.Files["ts"]["code/Tile.ts"].Should().Contain("equalsTile(other: Tile | null): boolean {");
		result.Files["ts"]["code/Tile.ts"].Should().Contain("equals(obj: unknown): boolean {");
		result.Files["ts"]["code/Tile.ts"].Should().Contain("&& this.equalsTile(other!);");
		dart.Should().Contain("throw ArgumentError(\"ArgumentOutOfRangeException: size\");");
		dart.Should().Contain("HashCode copy = hash.copy();");
		dart.Should().Contain("if (t1_e is FormatException) {\n\t\t\t\tthrow InvalidDataException(\"data\");");
		result.Files["dart"]["code/tile.dart"].Should().Contain("bool equalsTile(Tile? other) {");
		result.Files["dart"]["code/tile.dart"].Should().Contain("bool operator ==(Object other) => equals(other);");
		java.Should().Contain("if (size < 0L) {\n\t\t\tthrow new IllegalArgumentException(\"ArgumentOutOfRangeException: size\");\n\t\t}");
		java.Should().Contain("hash.add(HashCodeCombine.hash(text));");
		java.Should().Contain("} catch (Exceptions.FormatException t1_e) {\n\t\t\tthrow new Exceptions.InvalidDataException(\"data\");");
		result.Files["java"]["swim/code/Tile.java"].Should().Contain("public boolean equals(Tile other) {");
		result.Files["java"]["swim/code/Tile.java"].Should().Contain("public boolean equals(Object obj) {");
	}

	/// <summary>
	/// A function of Math whose results differ between engines is refused with a text that points to JsMath of
	/// InauguralSwim.Portable, or to a port in the subset where JsMath has no function of its name.
	/// </summary>
	[VerifyTest]
	[Row("Sin(value)", true)]
	[Row("Cos(value)", true)]
	[Row("Tan(value)", true)]
	[Row("Asin(value)", true)]
	[Row("Atan2(value, 1.0)", true)]
	[Row("Pow(value, 2.0)", true)]
	[Row("Log2(value)", true)]
	[Row("Log10(value)", true)]
	[Row("Sinh(value)", false)]
	[Row("Exp(value)", false)]
	public void AFunctionOfMathWhoseResultsDifferBetweenEnginesIsRefusedWithATextThatPointsToJsMath(string call, bool portable)
	{
		var name = call[..call.IndexOf('(', StringComparison.Ordinal)];
		var source = $"internal static class Sample\n{{\n\tpublic static double Of(double value) => Math.{call};\n}}\n";
		var then = portable
			? $"Call JsMath.{name} of the package InauguralSwim.Portable, which gives V8's result in every target."
			: $"The package InauguralSwim.Portable has no JsMath.{name}, so call a port of it written in the subset.";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Contain(
			new Problem("Sample.cs", 3, "call", $"Math.{name} gives results that differ between the engines of the targets, so it has no lowering. {then}"),
			$"{string.Join('\n', result.Problems)}");
	}

	/// <summary>Each function of Math the refusal points to JsMath for is a public static method of JsMath of one double or two.</summary>
	[VerifyTest]
	public void EachFunctionTheRefusalPointsToIsAMethodOfJsMath()
	{
		foreach (var name in Lowerer.PortableMath)
		{
			var method = typeof(JsMath).GetMethod(name, BindingFlags.Public | BindingFlags.Static);
			method.Should().NotBeNull(name);
			method!.ReturnType.Should().Be(typeof(double), name);
			method.GetParameters().All(parameter => parameter.ParameterType == typeof(double)).Should().BeTrue(name);
		}
	}

	/// <summary>A use of one of these members outside what the subset takes is refused at its line with the rule call.</summary>
	[VerifyTest]
	[RowSource(nameof(RefusedFrameworkCalls))]
	public void AUseOfAMemberOfDotNetTheTranspilerLowersOutsideTheSubsetIsRefused(string member, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal sealed class Node\n{{\n}}\n\ninternal static class Sample\n{{\n{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem is { File: "Sample.cs", Rule: "call" } && problem.Line == line).Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// A compound assignment of the Length of a StringBuilder with a side effect, a span of a list that is passed or is not a local's, a type test or as of a type
	/// parameter, Contains made a delegate of a field or of doubles, and var of the parts of what is not a tuple are refused
	/// at their line with their rule.
	/// </summary>
	[VerifyTest]
	[Row("\tpublic static void Cut(System.Text.StringBuilder[] all, int i) => all[i++].Length -= 1;", "binding", 7)]
	[Row("\tpublic static int Sum(List<int> list)\n\t{\n\t\tvar span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list);\n\t\treturn Total(span);\n\t}\n\n\tprivate static int Total(Span<int> span) => span.Length;", "span", 10)]
	[Row("\tpublic static int First(List<int> list) => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list)[0];", "span", 7)]
	[Row("\tpublic static T? Pick<T>(Node node)\n\t\twhere T : class => node as T;", "expression", 8)]
	[Row("\tprivate static readonly HashSet<int> Seen = [];\n\n\tpublic static bool Any(List<int> list) => list.Exists(Seen.Contains);", "binding", 9)]
	[Row("\tpublic static bool Any(List<double> list, List<double> other) => list.Exists(other.Contains);", "binding", 7)]
	[Row("\tpublic static int Of(KeyValuePair<int, int> pair) => pair is var (a, b) ? a + b : 0;", "expression", 7)]
	public void AWriteOfALengthASpanOfAListAndAPatternOutsideTheSubsetAreRefused(string member, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal sealed class Node\n{{\n}}\n\ninternal static class Sample\n{{\n{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.File == "Sample.cs" && problem.Rule == rule && problem.Line == line).Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// double.Parse and double.TryParse call the feature double_parse with the bits of the style: of a string,
	/// of a span of chars as its array, offset and length, and of AsSpan of a string as its Substring. TryParse's out value
	/// is its array, which TypeScript passes as the feature's cell when the value is a local that takes one.
	/// </summary>
	[VerifyTest]
	public void DoubleParseAndTryParseCallTheFeatureDoubleParse()
	{
		const string source = """
			using System.Globalization;

			internal static class Sample
			{
				public static double Of(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);

				public static double Grouped(string text) => double.Parse(text, CultureInfo.InvariantCulture);

				public static bool Try(ReadOnlySpan<char> span, int at, out double value) => double.TryParse(span[at..], NumberStyles.Float, CultureInfo.InvariantCulture, out value);

				public static double Token(string text, int at, int length) => double.Parse(text.AsSpan(at, length), NumberStyles.Float, CultureInfo.InvariantCulture);

				public static bool Pixels(string text, out double value) => double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
			}

			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("import { doubleParse, doubleParsedCell, doubleTryParse, doubleTryParseSpan } from '../runtime/double_parse.ts';");
		ts.Should().Contain("return doubleParse(text, 167);");
		ts.Should().Contain("return doubleParse(text, 231);");
		ts.Should().Contain("doubleTryParseSpan(span_a, span_o + at, span_n - at, 167, doubleParsedCell);\n\t\t\tvalue = doubleParsedCell[0];");
		ts.Should().Contain("return doubleParse(text.substring(at, at + length), 167);");
		ts.Should().Contain("doubleTryParse(text, 36, doubleParsedCell);\n\t\t\tvalue = doubleParsedCell[0];");
		result.Files["ts"].Keys.Should().Contain("runtime/double_parse.ts");
		result.Files["ts"].Keys.Should().Contain("runtime/exceptions.ts");
		result.Files["ts"].Keys.Should().Contain("runtime/string_from_chars.ts");
		result.Files["dart"]["code.dart"].Should().Contain("import 'runtime/double_parse.dart';");
		dart.Should().Contain("return doubleParse(text, 167);");
		dart.Should().Contain("return doubleTryParseSpan(span_a, span_o + at, span_n - at, 167, value);");
		java.Should().Contain("import swim.runtime.DoubleParse;");
		java.Should().Contain("return DoubleParse.parse(text, 231);");
		java.Should().Contain("return DoubleParse.tryParse(span_a, span_o + at, span_n - at, 167, value);");
		result.Files["java"].Keys.Should().Contain("swim/runtime/DoubleParse.java");
	}

	/// <summary>
	/// A double's text calls Format of the feature double_to_string: ToString() and "R" in the invariant culture, and a
	/// double in an interpolated string and in +. TryFormat into a span of chars calls its TryFormat with the span's array,
	/// offset and length, and the out value's array. The feature reads the digits of String in TypeScript, toString in Dart
	/// and Double.toString in Java, returns that text between the limits of each target, and calls double_parse.
	/// </summary>
	[VerifyTest]
	public void ADoublesTextCallsTheFeatureDoubleToString()
	{
		const string source = """
			using System.Globalization;

			internal static class Sample
			{
				public static string Plain(double value) => value.ToString();

				public static string Round(double value) => value.ToString("R", CultureInfo.InvariantCulture);

				public static string Pair(double x, double y) => $"{x},{y}";

				public static string Pixels(double value) => value + "px";

				public static bool Write(double value, Span<char> text, out int written) => value.TryFormat(text, out written, provider: CultureInfo.InvariantCulture);
			}

			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("import { DoubleToString } from '../runtime/double_to_string.ts';");
		ts.Should().Contain("return DoubleToString.format(value);");
		ts.Should().Contain("${DoubleToString.format(x)},${DoubleToString.format(y)}");
		ts.Should().Contain("DoubleToString.tryFormat(value, text_a, text_o, text_n, written)");
		result.Files["ts"]["runtime/double_to_string.ts"].Should().Contain("String(magnitude)");
		result.Files["ts"]["runtime/double_to_string.ts"].Should().Contain("(magnitude >= (1e-4)) && (magnitude < 1e17)");
		result.Files["ts"].Keys.Should().Contain("runtime/double_parse.ts");
		result.Files["dart"]["code.dart"].Should().Contain("import 'runtime/double_to_string.dart';");
		dart.Should().Contain("return DoubleToString.format(value);");
		result.Files["dart"]["runtime/double_to_string.dart"].Should().Contain("magnitude.toString()");
		result.Files["dart"]["runtime/double_to_string.dart"].Should().Contain("(magnitude >= (1e-4)) && (magnitude < 1e17)");
		java.Should().Contain("import swim.runtime.DoubleToString;");
		java.Should().Contain("return DoubleToString.format(value);");
		java.Should().Contain("DoubleToString.tryFormat(value, text_a, text_o, text_n, written)");
		result.Files["java"]["swim/runtime/DoubleToString.java"].Should().Contain("Double.toString(magnitude)");
		result.Files["java"]["swim/runtime/DoubleToString.java"].Should().Contain("(magnitude >= (1e-3)) && (magnitude < 1e7)");
	}

	/// <summary>
	/// double.Parse and double.TryParse of another style, of another culture, of the current culture, with named
	/// arguments or of UTF-8 bytes are refused at their line, and so are a double's text in another format or culture and
	/// TryFormat into UTF-8 bytes.
	/// </summary>
	[VerifyTest]
	[RowSource(nameof(RefusedDoubleParses))]
	public void ADoubleParseOutsideTheSubsetIsRefused(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"using System.Globalization;\n\ninternal static class Sample\n{{\n{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem is { File: "Sample.cs", Line: 5 } && problem.Rule == rule).Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Member, string Rule)[] RefusedDoubleParses =
	[
		("\tpublic static double Of(string text) => double.Parse(text);", "culture"),
		("\tpublic static double Of(string text) => double.Parse(text, NumberStyles.Float);", "culture"),
		("\tpublic static bool Of(string text, out double value) => double.TryParse(text, out value);", "culture"),
		("\tpublic static double Of(ReadOnlySpan<char> text) => double.Parse(text);", "culture"),
		("\tpublic static double Of(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.CurrentCulture);", "culture"),
		("\tpublic static double Of(string text) => double.Parse(text, NumberStyles.Any, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static double Of(string text) => double.Parse(text, NumberStyles.Float | NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static double Of(string text) => double.Parse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowTrailingSign, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static double Of(string text, NumberStyles style) => double.Parse(text, style, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static double Of(string text) => double.Parse(provider: CultureInfo.InvariantCulture, s: text);", "call"),
		("\tpublic static double Of(ReadOnlySpan<byte> text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static bool Of(double value, Span<char> text, out int written) => value.TryFormat(text, out written, \"F2\", CultureInfo.InvariantCulture);", "format"),
		("\tpublic static bool Of(double value, Span<char> text, out int written) => value.TryFormat(text, out written, default, CultureInfo.CurrentCulture);", "culture"),
		("\tpublic static bool Of(double value, Span<byte> text, out int written) => value.TryFormat(text, out written, default, CultureInfo.InvariantCulture);", "call"),
	];

	public static readonly (string Member, int Line)[] RefusedFrameworkCalls =
	[
		("\tpublic static int[] Twice(int[] values)\n\t{\n\t\tfor (var i = 1; i < 3; Array.Resize(ref values, i * 2))\n\t\t\ti++;\n\t\treturn values;\n\t}", 9),
		("\tpublic static object Copy(int[] values) => values.Clone();", 7),
		("\tpublic static int[] Copy(int[] values) => (int[])((Array)values).Clone();", 7),
		("\tpublic static void Sort(int[] keys, int[] items) => keys.AsSpan().Sort(items.AsSpan(), (a, b) => a.CompareTo(b));", 7),
		("\tpublic static void Sort(string[] keys, int[] items) => Array.Sort(keys, items, StringComparer.Ordinal);", 7),
		("\tpublic static void Sort(double[] keys, int[] items) => Array.Sort(keys, items, 0, 2);", 7),
		("\tpublic static void Sort(string[] keys, int[] items) => Array.Sort(keys, items, 0, 2, StringComparer.Ordinal);", 7),
		("\tpublic static void Sort(int[] keys, int[] items) => Array.Sort(keys, items);", 7),
		("\tpublic static void Sort(int[] values) => Array.Sort(values, Comparer<int>.Default);", 7),
		("\tpublic static void Sort(string[] values) => Array.Sort(values);", 7),
		("\tpublic static int Find(object[] items, Node node) => Array.IndexOf(items, node);", 7),
		("\tprivate static Node Make() => new();\n\n\tpublic static int Find(Node[] nodes)\n\t{\n\t\tvar found = 0;\n\t\tfor (var i = 0; i < 1; found = Array.IndexOf(nodes, Make()))\n\t\t\ti++;\n\t\treturn found;\n\t}", 12),
		("\tprivate sealed class ByLength : IComparer<string>\n\t{\n\t\tpublic int Compare(string? x, string? y) => (x?.Length ?? 0) - (y?.Length ?? 0);\n\t}\n\n\tprivate static string[] Make() => [];\n\n\tpublic static void Sort() => Array.Sort(Make(), new ByLength());", 14),
		("\tprivate sealed class ByLength : IComparer<string>\n\t{\n\t\tint IComparer<string>.Compare(string? x, string? y) => 0;\n\t}\n\n\tpublic static void Sort(string[] values) => Array.Sort(values, new ByLength());", 12),
		("\tpublic static int Find(long[] values) => Array.LastIndexOf(values, 2L);", 7),
		("\tpublic static bool Any(int[] values) => Array.Exists(match: v => v > 0, array: values);", 7),
		("\tpublic static bool Same(string a, string b) => ReferenceEquals(a, b);", 7),
		("\tpublic static void Check(int value) => ArgumentNullException.ThrowIfNull(value);", 7),
		("\tpublic static int[] Grow(int[][] all)\n\t{\n\t\tArray.Resize(ref all[0], 2);\n\t\treturn all[0];\n\t}", 9),
		("\tpublic static void Check(Node? node)\n\t{\n\t\tfor (var i = 0; i < 1; ArgumentNullException.ThrowIfNull(node))\n\t\t\ti++;\n\t}", 9),
		("\tpublic static void Check(double value) => ArgumentOutOfRangeException.ThrowIfNegative(value);", 7),
		("\tpublic static void Check(int value) => ArgumentOutOfRangeException.ThrowIfZero(value, Name());\n\n\tprivate static string Name() => \"value\";", 7),
		("\tpublic static void Check(string? text)\n\t{\n\t\tfor (var i = 0; i < 1; ArgumentException.ThrowIfNullOrEmpty(text))\n\t\t\ti++;\n\t}", 9),
		("\tpublic static int Hash(string text)\n\t{\n\t\tvar hash = new HashCode();\n\t\thash.Add(text, StringComparer.OrdinalIgnoreCase);\n\t\treturn hash.ToHashCode();\n\t}", 10),
		("\tpublic static int Hash(byte[] bytes)\n\t{\n\t\tvar hash = new HashCode();\n\t\thash.AddBytes(bytes);\n\t\treturn hash.ToHashCode();\n\t}", 10),
		("\tpublic static int Hash(string text) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(text);", 7),
		("\tpublic static int Hash<T>(T item)\n\t\twhere T : class => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(item);", 8),
		("\tpublic static int[] Cells(int[]? cells) => LazyInitializer.EnsureInitialized(ref cells, () =>\n\t{\n\t\treturn [1];\n\t});", 7),
	];
}
