using System.Text.RegularExpressions;

namespace InauguralSwim.Tests;

public sealed partial class TranspileTests
{
	/// <summary>List&lt;T&gt;, its interfaces and arrays of arrays as docs/subset.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void ListsAreWrittenAsEachTargetsOwnList()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/ListWork.ts"];
		var dart = result.Files["dart"]["lib/src/samples/list_work.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/ListWork.java"];
		var tsProbe = result.Files["ts"]["src/probe/TranspileProbe.ts"];
		var dartProbe = result.Files["dart"]["lib/src/probe/transpile_probe.dart"];
		var javaProbe = result.Files["java"]["src/main/java/example/swim/probe/TranspileProbe.java"];

		// A list and each of its interfaces is an array, a List and an ArrayList, and a capacity is Java's only.
		ts.Should().Contain("static squares(count: number): number[] {\n\t\tlet squares: number[] = [];");
		dart.Should().Contain("static List<int> squares(int count) {\n\t\tList<int> squares = <int>[];");
		java.Should().Contain("java.util.ArrayList<Integer> squares = new java.util.ArrayList<Integer>(count);");
		ts.Should().Contain("static weighted(values: number[]): number {");
		java.Should().Contain("public static void rotate(java.util.ArrayList<Integer> values) {");

		// Java reads an element with get, unboxed where it is compared, and writes it with set.
		java.Should().Contain("int first = (int) values.get(0);");
		java.Should().Contain("counts.set(digit, counts.get(digit) + 1);");
		java.Should().Contain("counts.set(digit, counts.get(digit) + 2);");
		dart.Should().Contain("counts[digit]++;\n\t\t\t\tcounts[digit] += 2;");
		javaProbe.Should().Contain("(((int) picked.get(picked.size() - 2)) == ((int) picked.get(picked.size() - 1)))");

		// foreach reads the list and its count once.
		Regex.IsMatch(ts, @"let t\d+_l: number\[\] = values;\n\t\tlet t\d+_n: number = t\d+_l\.length;").Should().BeTrue();
		Regex.IsMatch(java, @"int value = t\d+_l\.get\(t\d+_i\);").Should().BeTrue();

		// The members are the bindings of the built-in binding file, two of them features of the runtime.
		tsProbe.Should().Contain("listAddRange(picked, squares);");
		tsProbe.Should().Contain("import { listAddRange } from '../runtime/list_add_range.ts';");
		dartProbe.Should().Contain("listAddRange(picked, squares);");
		dartProbe.Should().Contain("listReverse(picked);");
		javaProbe.Should().Contain("java.util.Collections.reverse(picked);");
		tsProbe.Should().Contain("picked.sort((a: number, b: number): number => a - b);");
		javaProbe.Should().Contain("picked.sort((a, b) -> ((int) a) - ((int) b));");
		javaProbe.Should().Contain("int[] array = picked.stream().mapToInt(Integer::intValue).toArray();");
		javaProbe.Should().Contain("Racer[] fastest = racers.toArray(new Racer[0]);");

		// A collection expression is the target's list literal.
		tsProbe.Should().Contain("let picked: number[] = [5, -3, 12, 7, 5, 0];");
		dartProbe.Should().Contain("List<int> picked = <int>[5, -3, 12, 7, 5, 0];");
		javaProbe.Should().Contain("new java.util.ArrayList<Integer>(java.util.Arrays.<Integer>asList(5, -3, 12, 7, 5, 0));");

		// An array of arrays holds null until its elements are written.
		ts.Should().Contain("let triangle: (Int32Array | null)[] = new Array<Int32Array | null>(rows).fill(null);");
		dart.Should().Contain("List<Int32List?> triangle = List<Int32List?>.filled(rows, null);");
		java.Should().Contain("int[][] triangle = new int[rows][];");
	}

	[VerifyTest]
	public void AListsElementIsWrittenWithSetOnlyForATargetWithoutAListIndexer()
	{
		var writing = Pass.All.OfType<ListElementsAsCalls>().Single();

		foreach (var target in Target.All)
			writing.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
	}
}
