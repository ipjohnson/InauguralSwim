using InauguralSwim.Features;
using InauguralSwim.Tests.Samples;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the keys that C# compares by value as docs/subset/dictionaries-and-sets.md gives them: tuples, records, readonly structs and classes
/// that override Equals and GetHashCode, each target's map and set of them, and HashCode.Combine of the feature
/// hash_code_combine.
/// </summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// TypeScript makes a map or a set of such keys with the feature value_keys, and Dart and Java with their own. Java
	/// makes each tuple a class of its unit with equals and hashCode, Dart gives a class that overrides Equals its ==
	/// and hashCode, and == of two of its objects compares their references in every target.
	/// </summary>
	[VerifyTest]
	public void KeysComparedByValueAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/ValueKeys.ts"];
		var dart = result.Files["dart"]["lib/src/samples/value_keys.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/ValueKeys.java"];
		ts.Should().Contain("import { ValueMap, ValueSet } from '../runtime/value_keys.ts';");
		ts.Should().Contain("let pairs: Set<[number, number]> = new ValueSet<[number, number]>();");
		ts.Should().Contain("hashSetAdd(pairs, (v < w) ? [v, w] : [w, v]);");
		ts.Should().Contain("let listed: Set<[number, number]> = new ValueSet<[number, number]>([[1, 1], [2, 2], [1, 1]]);");
		ts.Should().Contain("let counts: Map<Cell, number> = new ValueMap<Cell, number>();");
		ts.Should().Contain("let distinct: Set<Cell> = new ValueSet<Cell>(repeated);");
		ts.Should().Contain("let tiles: Map<Tile, string> = new ValueMap<Tile, string>();");
		dart.Should().Contain("Set<(int, int)> pairs = <(int, int)>{};");
		dart.Should().Contain("for (final (int, int) t");
		dart.Should().Contain("cells[(i.toDouble(), j.toDouble())] = 7;");
		dart.Should().Contain("identical(first, again)");
		java.Should().Contain("java.util.LinkedHashSet<HelpersTupleIntInt> pairs = new java.util.LinkedHashSet<HelpersTupleIntInt>();");
		java.Should().Contain("pairs.add((v < w) ? (new HelpersTupleIntInt(v, w)) : (new HelpersTupleIntInt(w, v)));");

		var tuple = result.Files["java"]["src/main/java/example/swim/helpers/HelpersTupleIntInt.java"];
		tuple.Should().Contain("public boolean equals(Object other) {\n\t\treturn other instanceof HelpersTupleIntInt that && this.item1 == that.item1 && this.item2 == that.item2;");
		tuple.Should().Contain("public int hashCode() {");

		var tsTile = result.Files["ts"]["src/samples/Tile.ts"];
		var dartTile = result.Files["dart"]["lib/src/samples/tile.dart"];
		var javaTile = result.Files["java"]["src/main/java/example/swim/samples/Tile.java"];
		tsTile.Should().Contain("equals(obj: unknown): boolean {");
		tsTile.Should().Contain("hashCode(): number {\n\t\treturn HashCodeCombine.combineIntInt(this.row, HashCodeCombine.hashString(this.name));");
		dartTile.Should().Contain("bool equals(Object? obj) {");
		dartTile.Should().Contain("@override\n\tbool operator ==(Object other) => equals(other);");
		dartTile.Should().Contain("int getHashCode() {");
		dartTile.Should().Contain("@override\n\tint get hashCode => getHashCode();");
		javaTile.Should().Contain("@Override\n\tpublic boolean equals(Object obj) {");
		javaTile.Should().Contain("@Override\n\tpublic int hashCode() {\n\t\treturn HashCodeCombine.combine(this.row, HashCodeCombine.hash(this.name));");
	}

	/// <summary>
	/// A dictionary or a set of tuple keys stays in its unit when no unit that every unit uses holds the tuple's shape, and so
	/// does a tuple a method returns as a key, because Java makes the shape a class of each unit then. A tuple read into a
	/// local is the unit's own.
	/// </summary>
	[VerifyTest]
	public void ATupleKeyOfAnotherUnitIsRefused()
	{
		var below = new SourceFile("Below.cs", """
			internal static class Below
			{
				public static (int, int) Pair() => (1, 2);

				public static int Count(Dictionary<(int, int), int> cells) => cells.Count;
			}

			""");
		var above = new SourceFile("Above.cs", """
			internal static class Above
			{
				public static int Use()
				{
					var mine = new HashSet<(int, int)>();
					mine.Add(Below.Pair());
					var (x, y) = Below.Pair();
					mine.Add((x, y));
					return Below.Count([]);
				}
			}

			""");

		var aside = new SourceFile("Aside.cs", "internal static class Aside\n{\n}\n");

		var result = Transpile([new Unit("below", [], [below]), new Unit("aside", [], [aside]), new Unit("above", ["below", "aside"], [above])]);

		result.Problems.Select(problem => (problem.File, problem.Line, problem.Rule)).Should().Equal([("Above.cs", 6, "tuple"), ("Above.cs", 9, "tuple")]);
	}

	/// <summary>
	/// The result of the probe <see cref="HashProbe"/>, ValueKeys.Hashes with the feature hash_code_combine on .NET and each
	/// value hashed as the transpiler hashes it, which every target gives. .NET's own HashCode takes a seed at random for
	/// each process.
	/// </summary>
	private static int FeatureHashes()
	{
		static int Mix(int sum, int value) => unchecked(sum * 31 + value);
		static int Text(string? text) => HashCodeCombine.Hash(text);
		static int Real(double value) => HashCodeCombine.Hash(value);
		static int Long(long value) => HashCodeCombine.Hash(value);

		var tile = HashCodeCombine.Combine(4, Text("d"));
		var sum = HashCodeCombine.Combine(7);
		sum = Mix(sum, HashCodeCombine.Combine(-1, int.MaxValue));
		sum = Mix(sum, HashCodeCombine.Combine(Text(""), Text("ab"), 'c'));
		sum = Mix(sum, HashCodeCombine.Combine(1, 0, (int)Suit.Spades, 3));
		sum = Mix(sum, HashCodeCombine.Combine(Real(1.5), Real(-0.0), Real(0.0), Real(double.NaN), Real(1e300)));
		sum = Mix(sum, HashCodeCombine.Combine(Real(double.Epsilon), Real(double.PositiveInfinity), Real(double.NegativeInfinity), Real(-2.25), Real(0.1), Real(123456789.125)));
		sum = Mix(sum, HashCodeCombine.Combine(Long(3L), Long(-1L), Long(long.MinValue), Long(1L << 40), 5, 6, 7));
		sum = Mix(sum, HashCodeCombine.Combine(1, 2, 3, 4, 5, 6, 7, 8));
		sum = Mix(sum, HashCodeCombine.Combine(Text(null), tile));
		return Mix(sum, tile);
	}
}
