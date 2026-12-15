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

	/// <summary>A function of Math whose results differ between engines is refused with a text that points to a port in the subset.</summary>
	[VerifyTest]
	[Row("Sin(value)")]
	[Row("Cos(value)")]
	[Row("Tan(value)")]
	[Row("Asin(value)")]
	[Row("Atan2(value, 1.0)")]
	[Row("Pow(value, 2.0)")]
	[Row("Log2(value)")]
	public void AFunctionOfMathWhoseResultsDifferBetweenEnginesIsRefusedWithATextThatPointsToAPort(string call)
	{
		var name = call[..call.IndexOf('(', StringComparison.Ordinal)];
		var source = $"internal static class Sample\n{{\n\tpublic static double Of(double value) => Math.{call};\n}}\n";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Contain(
			new Problem(
				"Sample.cs", 3, "call",
				$"Math.{name} gives results that differ between the engines of the targets, so it has no lowering. Call a port of it written in the subset, as SplashTheMusical's JsMath is."),
			$"{string.Join('\n', result.Problems)}");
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

	public static readonly (string Member, int Line)[] RefusedFrameworkCalls =
	[
		("\tpublic static int[] Twice(int[] values)\n\t{\n\t\tfor (var i = 1; i < 3; Array.Resize(ref values, i * 2))\n\t\t\ti++;\n\t\treturn values;\n\t}", 9),
		("\tpublic static object Copy(int[] values) => values.Clone();", 7),
		("\tpublic static int[] Copy(int[] values) => (int[])((Array)values).Clone();", 7),
		("\tpublic static void Sort(int[] values) => Array.Sort(values, (a, b) => b - a);", 7),
		("\tpublic static void Sort(string[] values) => Array.Sort(values);", 7),
		("\tpublic static int Find(Node[] nodes, Node node) => Array.IndexOf(nodes, node);", 7),
		("\tpublic static bool Same(string a, string b) => ReferenceEquals(a, b);", 7),
		("\tpublic static void Check(int value) => ArgumentNullException.ThrowIfNull(value);", 7),
		("\tpublic static int[] Grow(int[][] all)\n\t{\n\t\tArray.Resize(ref all[0], 2);\n\t\treturn all[0];\n\t}", 9),
		("\tpublic static void Check(Node? node)\n\t{\n\t\tfor (var i = 0; i < 1; ArgumentNullException.ThrowIfNull(node))\n\t\t\ti++;\n\t}", 9),
	];
}
