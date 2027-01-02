using System.Text.RegularExpressions;

namespace InauguralSwim.Tests;

public sealed partial class TranspileTests
{
	/// <summary>List&lt;T&gt;, its interfaces and arrays of arrays as docs/subset/lists.md gives their lowering to each target.</summary>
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

		// A list and each of its interfaces is an array, a List and a java.util.List made as an ArrayList, and a capacity is Java's only.
		ts.Should().Contain("export function ListWork$squares(count: number): number[] {\n\tlet squares: number[] = [];");
		dart.Should().Contain("static List<int> squares(int count) {\n\t\tList<int> squares = <int>[];");
		java.Should().Contain("java.util.List<Integer> squares = new java.util.ArrayList<Integer>(count);");
		ts.Should().Contain("export function ListWork$weighted(values: number[]): number {");
		java.Should().Contain("public static void rotate(java.util.List<Integer> values) {");

		// Java reads an element with get, unboxed where it is compared, and writes it with set.
		java.Should().Contain("int first = (int) values.get(0);");
		java.Should().Contain("counts.set(digit, counts.get(digit) + 1);");
		java.Should().Contain("counts.set(digit, counts.get(digit) + 2);");
		dart.Should().Contain("counts[digit]++;\n\t\t\t\tcounts[digit] += 2;");
		javaProbe.Should().Contain("(((int) picked.get(picked.size() - 2)) == ((int) picked.get(picked.size() - 1)))");

		// foreach reads the list and its count once.
		Regex.IsMatch(ts, @"let t\d+_l: number\[\] = values;\n\tlet t\d+_n: number = t\d+_l\.length;").Should().BeTrue();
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

	/// <summary>
	/// <c>[]</c> of an array of chars, ints, bytes, doubles or longs is the shared constant of the feature array_empty, as a
	/// params parameter without a value is. An array creation of no elements makes a new array, as .NET does, and a list
	/// and an array of another element make their own.
	/// </summary>
	[VerifyTest]
	public void AnEmptyCollectionExpressionOfNumbersIsTheSharedEmptyArray()
	{
		var result = Transpile([new SourceFile("Sample.cs", """
			internal sealed class Sample
			{
				private static readonly int[] None = [];
				private int[] _ints = [];
				private double[] _doubles = [];
				private char[] _chars = [];
				private byte[] _bytes = [];
				private long[] _longs = [];
				private bool[] _bools = [];
				private List<int> _list = [];
				private IReadOnlyList<int> _view = [];
				private int[] _counted = new int[0];
				private int[] _listed = new int[] { };

				public static int Count(params int[] values) => values.Length;

				public static int Both() => Count() + Count(1);
			}

			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		foreach (var (field, type, suffix) in new[] { ("_ints", "Int32Array", "I32"), ("_doubles", "Float64Array", "F64"), ("_chars", "Uint16Array", "U16"), ("_bytes", "Uint8Array", "U8"), ("_longs", "BigInt64Array", "I64") })
		{
			ts.Should().Contain($"{field}: {type} = empty{suffix};");
			dart.Should().Contain($"{field} = empty{suffix};");
			java.Should().Contain($"{field} = ArrayEmpty.EMPTY_{suffix};");
		}

		ts.Should().Contain("None: Int32Array = (/* @__PURE__ */ (() => emptyI32)());");
		ts.Should().Contain("Sample.count(emptyI32) + Sample.count(new Int32Array([1]))");
		ts.Should().Contain("_bools: boolean[] = [];");
		ts.Should().Contain("_list: number[] = [];");
		ts.Should().Contain("_view: number[] = [];");
		ts.Should().Contain("_counted: Int32Array = new Int32Array(0);");
		ts.Should().Contain("_listed: Int32Array = new Int32Array([]);");
		dart.Should().Contain("_list = <int>[];");
		dart.Should().Contain("_view = <int>[];");
		dart.Should().Contain("_counted = Int32List(0);");
		dart.Should().Contain("_listed = Int32List.fromList([]);");
		java.Should().Contain("_list = new java.util.ArrayList<Integer>();");
		java.Should().Contain("_view = new java.util.ArrayList<Integer>();");
		java.Should().Contain("_counted = new int[0];");
		java.Should().Contain("_listed = new int[] {};");
	}

	/// <summary>
	/// An element of an array of arrays in the right side of a deconstruction, where Roslyn gives no flow state, is read as
	/// not null in TypeScript and Dart, as the annotation of the array's element type gives it.
	/// </summary>
	[VerifyTest]
	public void AnElementOfAnArrayOfArraysInADeconstructionIsReadAsNotNull()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/JaggedElements.ts"];
		var dart = result.Files["dart"]["lib/src/samples/jagged_elements.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/JaggedElements.java"];

		Regex.IsMatch(ts, @"let t\d+_t: \[number, number\] = \(alignTo >= 0\) \? JaggedElements\$extremes\(xss\[alignTo\]!\) : \[NaN, NaN\];").Should().BeTrue(ts);
		Regex.IsMatch(ts, @"let t\d+_t: \[number, number\] = JaggedElements\$extremes\(xss\[a\]!\);").Should().BeTrue(ts);
		ts.Should().Contain("let first: Float64Array | null = xss[0]!;");
		Regex.IsMatch(dart, @"\(double, double\) t\d+_t = \(alignTo >= 0\) \? JaggedElements\.extremes\(xss\[alignTo\]!\) : \(double\.nan, double\.nan\);").Should().BeTrue(dart);
		Regex.IsMatch(dart, @"\(double, double\) t\d+_t = JaggedElements\.extremes\(xss\[a\]!\);").Should().BeTrue(dart);
		java.Should().Contain("JaggedElements.extremes(xss[a]);");
	}

	/// <summary>
	/// A capacity with a side effect, the setter of Capacity, spreads of a span and of a sorted set, and Sort by the default
	/// comparer, as docs/subset/lists.md gives their lowering to each target.
	/// </summary>
	[VerifyTest]
	public void ACapacityWithASideEffectRunsBeforeItsStatementAndSortTakesTheDefaultComparison()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/Gathering.ts"];
		var dart = result.Files["dart"]["lib/src/samples/gathering.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/Gathering.java"];

		// The capacity is a local before the statement, which TypeScript does not declare, because nothing it writes reads it.
		ts.Should().Contain("\tMath.max(0, first.length - 5);\n\tlet empty: string[] = [];");
		Regex.IsMatch(dart, @"int t\d+_c = math\.max\(0, first\.length - 5\);\n\t\tList<String> empty = <String>\[\];").Should().BeTrue(dart);
		Regex.IsMatch(java, @"int (t\d+_c) = Math\.max\(0, first\.size\(\) - 5\);\n\t\tjava\.util\.List<String> empty = new java\.util\.ArrayList<String>\(\1\);").Should().BeTrue(java);
		Regex.IsMatch(ts, @"\tGathering\$logged\(log, 4\);\n\tlet counts: Map<string, number> = new Map<string, number>\(\);").Should().BeTrue(ts);

		// Capacity is set through the feature list_members.
		ts.Should().Contain("ListMembers.setCapacity<number>(first, Gathering$logged(log, 8));");
		java.Should().Contain("int given = ListMembers.<Integer>setCapacity(first, first.size() + 1);");

		// TypeScript asserts the type of a list literal of tuples that slice() or a spread reads, which give it no context.
		ts.Should().Contain("Gathering$named(\"-head\", ([[\"refX\", \"9\"], ...common] as ([string, string] | null)[]).slice());");
		ts.Should().Contain("[...([[\"id\", 61, null], [\"lang\", 126, \"en\"]] as ([string, number, string | null])[])]");

		// A span is spread as a copy of its range, and a sorted set from its items.
		ts.Should().Contain("...sizes_a.slice(sizes_o, sizes_o + sizes_n)");
		java.Should().Contain(".addAll(java.util.Arrays.copyOfRange(sizes_a, sizes_o, sizes_o + sizes_n))");
		dart.Should().Contain("<TimeSpan>[...times.items, TimeSpan.fromTicks(1)]");
		java.Should().Contain(".addAll(lanes.valueItems())");

		// Sort() is the target's sort with .NET's default comparison, and Sort(StringComparer.Ordinal) with CompareOrdinal.
		Regex.IsMatch(ts, @"times\.sort\(\(t\d+_a: TimeSpan, t\d+_b: TimeSpan\): number => t\d+_a\.compareTo\(t\d+_b\)\);").Should().BeTrue(ts);
		Regex.IsMatch(java, @"names\.sort\(\(t\d+_a, t\d+_b\) -> StringCompareOrdinal\.compareOrdinal\(t\d+_a, t\d+_b\)\);").Should().BeTrue(java);
	}

	/// <summary>
	/// An array as a list and a list as a list of a base type of its elements, as docs/subset/lists.md gives their lowering to each
	/// target: the array itself in TypeScript and Dart, a view of it in Java, and the list itself or a read-only view.
	/// </summary>
	[VerifyTest]
	public void AnArrayIsAListAndAListIsAListOfItsBaseWithoutACopy()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/ArraysAsLists.ts"];
		var dart = result.Files["dart"]["lib/src/samples/arrays_as_lists.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/ArraysAsLists.java"];

		// TypeScript asserts the type of a typed array or of an array whose elements may be null, and passes any other as it is.
		ts.Should().Contain("let list: number[] = values as unknown as number[];");
		ts.Should().Contain("let list: Peak[] = peaks as unknown as Peak[];");
		ts.Should().Contain("let flagList: boolean[] = flags;");
		ts.Should().Contain("let nothing: number[] | null = none as unknown as number[] | null;");
		ts.Should().Contain("let copy: number[] = Array.from(values as unknown as number[]);");

		// Dart's typed list is a List, and a list of elements that may be null is cast with a view.
		dart.Should().Contain("List<int> list = values;");
		dart.Should().Contain("List<Peak> list = peaks.cast<Peak>();");
		dart.Should().Contain("List<List<int>> grid = rows.cast<List<int>>();");

		// Java's list type is java.util.List, and an array is a view of the feature list_views.
		java.Should().Contain("java.util.List<Integer> list = ListViews.of(values);");
		java.Should().Contain("java.util.List<Peak> list = ListViews.<Peak>of(peaks);");
		java.Should().Contain("java.util.List<Panel> fromArray = ListViews.<Panel>of(array);");
		java.Should().Contain("import example.swim.runtime.ListViews;");

		// By variance, the list itself in TypeScript and Dart, and a read-only view in Java.
		ts.Should().Contain("let panels: Panel[] = glass;");
		dart.Should().Contain("List<Panel> panels = glass;");
		java.Should().Contain("java.util.List<Panel> panels = ListViews.<Panel>readOnly(glass);");

		result.Files["ts"].Keys.Where(key => key.Contains("list_views", StringComparison.Ordinal)).Should().BeEmpty();
		result.Files["dart"].Keys.Where(key => key.Contains("list_views", StringComparison.Ordinal)).Should().BeEmpty();
	}

	[VerifyTest]
	public void AListsElementIsWrittenWithSetOnlyForATargetWithoutAListIndexer()
	{
		var writing = Pass.All.OfType<ListElementsAsCalls>().Single();

		foreach (var target in Target.All)
			writing.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
	}

	/// <summary>Dictionary, IReadOnlyDictionary and HashSet as docs/subset/dictionaries-and-sets.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void DictionariesAndSetsAreWrittenAsEachTargetsOwnMapAndSet()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/DictionaryWork.ts"];
		var dart = result.Files["dart"]["lib/src/samples/dictionary_work.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/DictionaryWork.java"];

		// A dictionary is a Map, a Map and a LinkedHashMap, and a set a Set, a Set and a LinkedHashSet, which each enumerate in the order of insertion.
		ts.Should().Contain("let counts: Map<string, number> = new Map<string, number>();");
		dart.Should().Contain("Map<String, int> counts = <String, int>{};");
		java.Should().Contain("java.util.LinkedHashMap<String, Integer> counts = new java.util.LinkedHashMap<String, Integer>();");
		ts.Should().Contain("export function DictionaryWork$weighted(counts: Map<string, number>): number {");
		ts.Should().Contain("let seen: Set<number> = new Set<number>([3, 1, repeated, 2]);");
		dart.Should().Contain("Set<int> seen = <int>{3, 1, repeated, 2};");
		java.Should().Contain("new java.util.LinkedHashSet<Integer>(java.util.Arrays.<Integer>asList(3, 1, repeated, 2));");

		// The indexer reads with the feature dictionary_get, which throws, and writes with the target's set.
		ts.Should().Contain("counts.set(word, (dictionaryGet(counts, word)) + 1);");
		ts.Should().Contain("import { dictionaryGet } from '../runtime/dictionary_get.ts';");
		dart.Should().Contain("counts[word] = (dictionaryGet<String, int>(counts, word)) + 1;");
		java.Should().Contain("counts.put(word, (DictionaryGet.get(counts, word)) + 1);");
		java.Should().Contain("return (int) (DictionaryGet.get(counts, key));");
		ts.Should().Contain("runs.set(c, `${dictionaryGet(runs, c)}${String.fromCharCode(c)}`);");

		// Count, TryGetValue with its default, and the members of the built-in binding file.
		ts.Should().Contain("((counts.size * 100) + (dictionaryGet(counts, \"a\"))) + (counts.has(\"zz\") ? 1000 : 0)");
		ts.Should().Contain("dictionaryTryGetValue(bySuit, suit, (dictionaryValueCell as (number)[]), 0);\n\t\t\theld = (dictionaryValueCell as (number)[])[0];");
		dart.Should().Contain("dictionaryTryGetValue<int, int>(bySuit, suit, held, 0);");
		java.Should().Contain("DictionaryTryGetValue.tryGetValue(bySuit, suit, held);");
		ts.Should().Contain("hashSetAdd(seen, value)");
		dart.Should().Contain("dictionaryRemove(counts, key)");
		java.Should().Contain("counts.keySet().remove(key)");
		Regex.IsMatch(ts, @"if \(t\d+_e instanceof KeyNotFoundException\) \{").Should().BeTrue();
		java.Should().Contain("catch (java.util.NoSuchElementException t");

		// foreach over keys, values, pairs and a set is the target's own loop, which reads only what the body reads.
		ts.Should().Contain("for (const key of counts.keys()) {");
		ts.Should().Contain("for (const [word, count] of counts) {");
		Regex.IsMatch(ts, @"for \(const \[, t\d+_v\] of powers\) \{").Should().BeTrue();
		dart.Should().Contain("for (final String key in counts.keys) {");
		dart.Should().Contain("for (final MapEntry(key: word, value: count) in counts.entries) {");
		java.Should().Contain("for (int value : counts.values()) {");
		Regex.IsMatch(java, @"for \(java\.util\.Map\.Entry<String, Integer> (t\d+_e) : counts\.entrySet\(\)\) \{\n\t+String word = \1\.getKey\(\);\n\t+int count = \1\.getValue\(\);").Should().BeTrue();
		java.Should().Contain("for (Racer racer : seats.values()) {");

		// A record compares a dictionary field by its reference, as C# does, and Java's maps compare their entries.
		result.Files["java"]["src/main/java/example/swim/samples/WordTally.java"].Should().Contain("this.counts == that.counts");
	}

	/// <summary>FrozenSet and FrozenDictionary as docs/subset/dictionaries-and-sets.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void FrozenSetsAndDictionariesAreWrittenAsEachTargetsOwnSetAndMap()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/FrozenLookups.ts"];
		var dart = result.Files["dart"]["lib/src/samples/frozen_lookups.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/FrozenLookups.java"];

		// FrozenSet.Create is a set of its elements, and a static readonly field may hold one.
		ts.Should().Contain("private static readonly Shapes: Set<string> = (/* @__PURE__ */ new Set<string>([\"rect\", \"circle\", \"line\"]));");
		dart.Should().Contain("static final Set<String> Shapes = <String>{\"rect\", \"circle\", \"line\"};");
		java.Should().Contain("private static final java.util.LinkedHashSet<String> Shapes = new java.util.LinkedHashSet<String>(java.util.Arrays.<String>asList(\"rect\", \"circle\", \"line\"));");
		ts.Should().Contain("new Set<string>([...FrozenLookups.Extra, \"g\", ...FrozenLookups.Shapes])");
		dart.Should().Contain("<String>{...FrozenLookups.Extra, \"g\", ...FrozenLookups.Shapes};");
		java.Should().Contain("new java.util.LinkedHashSet<String>(new ListSpread<String>().addAll(FrozenLookups.Extra).add(\"g\").addAll(FrozenLookups.Shapes).toList());");
		ts.Should().Contain("let local: Set<string> = new Set<string>([\"b\", \"a\", \"b\"]);");

		// ToFrozenDictionary copies the dictionary.
		ts.Should().Contain("return new Map(widths);");
		dart.Should().Contain("this._rows = Map<String, List<int>>.of(rows);");
		java.Should().Contain("return new java.util.LinkedHashMap<String, Integer>(widths);");

		// Contains and ContainsKey are the bindings of the built-in binding file.
		ts.Should().Contain("FrozenLookups.Shapes.has(\"rect\")");
		dart.Should().Contain("FrozenLookups.Widths.containsKey(\"thin\")");
		java.Should().Contain("FrozenLookups.Primes.contains(7) ? FrozenLookups.Primes.size() : (-1)");
	}

	/// <summary>The alternate lookups by a span of chars as docs/subset/dictionaries-and-sets.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void AnAlternateLookupIsItsCollectionFoundByTheSpansText()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/AlternateLookups.ts"];
		var dart = result.Files["dart"]["lib/src/samples/alternate_lookups.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/AlternateLookups.java"];

		// The lookup is its collection, in a field as in a local.
		ts.Should().Contain("private readonly _byClassSpan!: Map<string, number[]>;");
		ts.Should().Contain("this._byClassSpan = this._byClass;");
		dart.Should().Contain("late final Map<String, List<int>> _byClassSpan;");
		java.Should().Contain("java.util.LinkedHashMap<String, Integer> lookup = counts;");

		// The key is the span's text: a string's substring, or a new string of the span's chars.
		ts.Should().Contain("dictionaryTryGetValue(this._byClassSpan, name_a.substring(name_o, name_o + name_n), (dictionaryValueCell as (number[] | null)[]), null), rules = (dictionaryValueCell as (number[] | null)[])[0]");
		dart.Should().Contain("AlternateLookups.Functions.contains(value.substring(0, open))");
		java.Should().Contain("AlternateLookups.Functions.contains(value.substring(0, open))");
		ts.Should().Contain("stringFromChars(lower_a, lower_o, color.length)");
		ts.Should().Contain("lookup.has(text.substring(8))");

		// TryGetValue of the actual key finds the key before its statement, and writes it or null.
		Regex.IsMatch(ts, @"let (t\d+_k): string = id_a\.substring\(id_o, id_o \+ id_n\);\n\t+let (t\d+_f): boolean = dictionaryTryGetValue\(markers, \1, \(dictionaryValueCell as \(number\)\[\]\), 0\);\n\t+actual = \2 \? \1 : null;\n\t+let name: string = \2 \? actual! :").Should().BeTrue(ts);
		Regex.IsMatch(java, @"boolean (t\d+_f) = lookup\.contains\((t\d+_k)\);\n\t+actual\[0\] = \1 \? \2 : null;").Should().BeTrue(java);
	}

	/// <summary>An OrderedDictionary by index, a KeyValuePair as a tuple, and the spreads of a dictionary as docs/subset/dictionaries-and-sets.md gives them.</summary>
	[VerifyTest]
	public void AnOrderedDictionaryIsReadByIndexAndAKeyValuePairIsATuple()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/OrderedPairs.ts"];
		var dart = result.Files["dart"]["lib/src/samples/ordered_pairs.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/OrderedPairs.java"];

		// IndexOf and GetAt call the feature ordered_dictionary, and GetAt gives a tuple of the unit.
		ts.Should().Contain("entryAt(index: number): [string, number] {\n\t\treturn orderedDictionaryGetAt(this._entries, index);");
		dart.Should().Contain("(String, int) entryAt(int index) {\n\t\treturn orderedDictionaryGetAt<String, int>(this._entries, index);");
		java.Should().Contain("public HelpersTupleStringInt entryAt(int index) {\n\t\treturn OrderedDictionary.getAt(this._entries, index, HelpersTupleStringInt::new);");
		ts.Should().Contain("return orderedDictionaryIndexOf(this._entries, key);");
		java.Should().Contain("return OrderedDictionary.indexOf(this._entries, key);");

		// Remove with an out value is TryGetValue and then Remove.
		ts.Should().Contain("dictionaryTryGetValue(counts, 2, (dictionaryValueCell as (string | null)[]), null), name = (dictionaryValueCell as (string | null)[])[0], $t");
		ts.Should().Contain(") && counts.delete(2)) ? name!.length : 0");
		dart.Should().Contain("(dictionaryTryGetValue<int, String>(counts, 2, name, null)) && dictionaryRemove(counts, 2)");
		java.Should().Contain("(DictionaryTryGetValue.tryGetValue(counts, 2, name)) && counts.keySet().remove(2)");

		// A KeyValuePair is made and read as a tuple.
		ts.Should().Contain("pairs.push([\"wwww\", 40]);");

		// A pair of a foreach over a dictionary that the body reads whole is a new tuple of the entry.
		Regex.IsMatch(ts, @"for \(const \[(t\d+_k), (t\d+_v)\] of entries\) \{\n\t+let pair: \[string, number\] = \[\1, \2\];\n\t+\{\n\t+held\.push\(pair\);\n\t+sum = OrderedPairs\$mix\(sum, \2\);").Should().BeTrue(ts);
		java.Should().Contain("held.add(pair);");
		java.Should().Contain("pairs.add(new HelpersTupleStringInt(\"vvvvv\", 50));");
		dart.Should().Contain("sum = OrderedPairs.mix(sum, pair.$2 - pair.$1.length);");

		// A spread of a dictionary adds its pairs, its keys or its values.
		ts.Should().Contain("let pairs: ([string, number])[] = [...(entries)];");
		dart.Should().Contain("List<(String, int)> pairs = <(String, int)>[...(dictionaryPairs<String, int>(entries))];");
		java.Should().Contain("new ListSpread<HelpersTupleStringInt>().addAll(DictionaryPairs.pairs(entries, HelpersTupleStringInt::new)).toList()");
		ts.Should().Contain("let keys: string[] = [...(entries.keys()), \"end\"];");
		java.Should().Contain("new ListSpread<String>().addAll(entries.keySet()).add(\"end\").toList()");

		// A dictionary read as an IReadOnlyDictionary is copied, and a ReadOnlyCollection is the list it wraps.
		ts.Should().Contain("let ordered: Map<string, number> = new Map(pairs.entries);");
		ts.Should().Contain("let wrapped: string[] = names;\n\tlet made: string[] = names;");

		// BinarySearch calls the feature array_binary_search, of an int array for shorts and ushorts.
		ts.Should().Contain("ArrayBinarySearch.binarySearchIntArrayIntIntInt(seconds, 3, 3, 9)");
		java.Should().Contain("ArrayBinarySearch.binarySearch(names, \"default\")");
		ts.Should().Contain("ListMembers.findLast<OrderedPairsLeg>(legs, ");
	}

	/// <summary>
	/// ICollection&lt;T&gt; and IReadOnlyCollection&lt;T&gt; as the target's list, IReadOnlySet&lt;T&gt; as its set, a type
	/// pattern of one list interface on another as a test of null, Array.AsReadOnly as a view of the array, AddRange of a
	/// span as a loop of Add, UnionWith, and LinkedList&lt;T&gt; and LinkedListNode&lt;T&gt; as the classes of their
	/// features, as docs/subset/lists.md, docs/subset/dictionaries-and-sets.md and docs/subset/queues-and-stacks.md give them.
	/// </summary>
	[VerifyTest]
	public void TheCollectionInterfacesAreListsAndSetsAndALinkedListIsItsFeature()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/CollectionViews.ts"];
		var dart = result.Files["dart"]["lib/src/samples/collection_views.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/CollectionViews.java"];

		ts.Should().Contain("export function CollectionViews$gather(into: Remark[] | null, text: string): number {");
		dart.Should().Contain("static int gather(List<Remark>? into, String text) {");
		java.Should().Contain("private static int gather(java.util.List<Remark> into, String text) {");
		ts.Should().Contain("sum = CollectionViews$mix(sum, ((none !== null) && (none.length === 0)) ? 3 : 4);");
		ts.Should().Contain("sum = CollectionViews$mix(sum, view.size);");
		java.Should().Contain("sum = CollectionViews.mix(sum, view.size());");

		// UnionWith adds each element with the set's own add, so a set of value keys adds as its class does.
		Regex.IsMatch(ts, @"t\d+_b\.forEach\(held\.add, held\);").Should().BeTrue(ts);
		Regex.IsMatch(dart, @"held\.addAll\(t\d+_b\);").Should().BeTrue(dart);
		Regex.IsMatch(java, @"held\.addAll\(t\d+_b\);").Should().BeTrue(java);

		// AddRange of a span adds each element of its array from its offset.
		Regex.IsMatch(ts, @"ints\.push\(t\d+_a\[t\d+_o \+ t\d+_i\]\);").Should().BeTrue(ts);
		Regex.IsMatch(java, @"ints\.add\(t\d+_a\[t\d+_o \+ t\d+_i\]\);").Should().BeTrue(java);

		ts.Should().Contain("let view: number[] = values as unknown as number[];");
		java.Should().Contain("private static final java.util.List<Integer> KindList = ListViews.of(CollectionViews.Kinds);");

		ts.Should().Contain("new LinkedList<string>().ofIEnumerable([\"a\", \"bb\", \"ccc\"])");
		java.Should().Contain("import example.swim.runtime.LinkedList;");
		java.Should().Contain("LinkedList<Integer> other = new LinkedList<Integer>();");
		result.Files["ts"].Keys.Should().Contain(key => key.EndsWith("linked_list_node.ts", StringComparison.Ordinal));
		result.Files["dart"].Keys.Should().Contain(key => key.EndsWith("linked_list.dart", StringComparison.Ordinal));
	}

	/// <summary>
	/// The Keys and the Values of a dictionary copied by the constructor of a list or a set are a spread of the target's own
	/// view of them, and those of a frozen dictionary are copied as a list. CopyTo checks the array and then writes each key,
	/// SetEquals makes a set of the other collection for the feature set_members, and ContainsValue is each target's own.
	/// </summary>
	[VerifyTest]
	public void DictionaryViewsAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/DictionaryViews.ts"];
		var dart = result.Files["dart"]["lib/src/samples/dictionary_views.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/DictionaryViews.java"];
		ts.Should().Contain("let names: string[] = Array.from([...(views._bySource.keys())]);");
		ts.Should().Contain("let distinct: Set<string> = new Set([...(views._classes.values())]);");
		ts.Should().Contain("return [...(DictionaryViews.Sizes.keys())];");
		ts.Should().Contain("DictionaryCopyTo.check(rows.length, t");
		ts.Should().Contain("SetMembers.setEquals<NamedTag>(tags, new ValueSet<NamedTag>(same))");
		ts.Should().Contain("[...made.values()].includes(\"n#2\")");
		dart.Should().Contain("List<String> names = List.of(<String>[...(views._bySource.keys)]);");
		dart.Should().Contain("return <String>[...(DictionaryViews.Sizes.keys)];");
		dart.Should().Contain("made.containsValue(\"n#2\")");
		java.Should().Contain("java.util.List<String> names = new java.util.ArrayList<>(new ListSpread<String>().addAll(views._bySource.keySet()).toList());");
		java.Should().Contain("return new ListSpread<String>().addAll(DictionaryViews.Sizes.keySet()).toList();");
		java.Should().Contain("positions.containsKey((long) three)");
		java.Should().Contain("for (long t");
	}

	[VerifyTest]
	[RowSource(nameof(RefusedCollections))]
	public void ADictionaryOrASetOutsideTheSubsetIsRefusedWithItsLineAndRule(string member, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", CollectionSample(member))]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == CollectionSampleLine + line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Member, string Rule, int Line)[] RefusedCollections =
	[
		("public static int Count(Dictionary<Mutable, int> points) => points.Count;", "key", 1),
		("public static bool Has(HashSet<Named> names, Named name) => names.Contains(name);", "key", 1),
		("public static int Count(HashSet<string?> names) => names.Count;", "key", 1),
		("public static int Count(HashSet<(Mutable, int)> cells) => cells.Count;", "key", 1),
		("public static int Hash(Mutable value) => HashCode.Combine(value, 1);", "hash", 1),
		("public static int Hash(Point[] points, int i) => HashCode.Combine(points[i++]);", "hash", 1),
		("public static int Hash(int?[] values, int i) => HashCode.Combine(values[i++]);", "hash", 1),
		("public static int Hash(Named?[] names, int i) => HashCode.Combine(names[i++]);", "hash", 1),
		("public static int Hash(IShape shape) => HashCode.Combine(shape);", "hash", 1),
		("public static int Hash(Mutable value)\n\t{\n\t\tvar hash = new HashCode();\n\t\thash.Add(value);\n\t\treturn hash.ToHashCode();\n\t}", "hash", 4),
		("public static int Count(Dictionary<IShape, int> shapes) => shapes.Count;", "key", 1),
		("public static int Count(Dictionary<double, int> values) => values.Count;", "key", 1),
		("public static HashSet<T> Make<T>() where T : notnull => new HashSet<T>();", "key", 1),
		("public static Dictionary<T, int> Make<T>() where T : notnull => [];", "key", 1),
		("public static HashSet<T> Make<T>(List<T> values) where T : notnull => new HashSet<T>(values);", "key", 1),
		("public static bool Has(Dictionary<int, Point> points, Point point) => points.ContainsValue(point);", "call", 1),
		("public static bool Has(OrderedDictionary<string, double> sizes) => sizes.ContainsValue(0.5);", "call", 1),
		("public static bool Same(HashSet<int> values) => values.SetEquals(other: [1]);", "call", 1),
		("public static ICollection<string> Names(Dictionary<string, int> counts) => counts.Keys;", "member", 1),
		("public static IEnumerable<string> Names(Dictionary<string, int> counts) => counts.Keys;", "type", 1),
		("public static int Total(HashSet<int>? values) => Sum(values);\n\tpublic static int Sum(IEnumerable<int>? items) => 0;", "type", 1),
		("public static void Copy(Dictionary<string, int> counts, string[] keys)\n\t{\n\t\tcounts.Keys.CopyTo(index: 0, array: keys);\n\t}", "call", 3),
		("public static Dictionary<Point, int> Same() => new Dictionary<Point, int>(ReferenceEqualityComparer.Instance);", "call", 1),
		("public static void Write(bool given, Dictionary<string, int> counts)\n\t{\n\t\twhile (given && (counts[\"a\"] = 1) > 0)\n\t\t\tgiven = false;\n\t}", "dictionary", 3),
		("public static int Write(Dictionary<string, int> counts, string[] keys, int i) => counts[keys[i++]] = i * 2;", "dictionary", 1),
		("public static int Step(Dictionary<string, int> counts) => counts[\"a\"]++;", "dictionary", 1),
		("public static void Flip(Dictionary<string, bool> flags) => flags[\"a\"] |= true;", "dictionary", 1),
		("public static void Grow(Dictionary<string, char> letters) => letters[\"a\"]++;", "dictionary", 1),
		("public static void Grow(Dictionary<string, int> counts, string[] keys, int i) => counts[keys[i++]] += 1;", "expression", 1),
		("public static Dictionary<string, int> Make() => new Dictionary<string, int> { { \"a\", 1 } };", "initializer", 1),
		("public static HashSet<int> Make(List<int> values) => new HashSet<int>(values) { 1, 2 };", "initializer", 1),
		("private static readonly Dictionary<string, int> Table = new();", "static-state", 1),
		("private static readonly HashSet<int> Seen = [];", "static-state", 1),
		("public static bool Any(Dictionary<string, int> counts) => counts.Any();", "linq", 1),
		("public static bool Any(HashSet<int> values) => values.Any();", "linq", 1),
		("public static int Get(Dictionary<string, int> counts) => CollectionExtensions.GetValueOrDefault(counts, \"a\");", "call", 1),
		("public static int Get(Dictionary<string, int> counts) => counts.GetValueOrDefault(key: \"a\");", "call", 1),
		("public static bool Take(Dictionary<string, int> counts) => counts.Remove(Next(), out _);\n\tpublic static string Next() => \"a\";", "expression", 1),
		("public static bool Take(Dictionary<string, int> counts) => counts.Remove(value: out _, key: \"a\");", "call", 1),
		("public static int Find(OrderedDictionary<(int, int), int> counts) => counts.IndexOf((1, 2));", "call", 1),
		("public static void Put(OrderedDictionary<string, int> counts) => counts.SetAt(0, 1);", "call", 1),
		("public static void Put(OrderedDictionary<string, int> counts) => counts.Insert(0, \"a\", 1);", "call", 1),
		("public static bool Peek(Queue<int> values) => values.TryPeek(out _);", "call", 1),
		("private static readonly Queue<int> Pending = new();", "static-state", 1),
		("public static bool Has(Stack<int> values) => values.Contains(1);", "call", 1),
		("private static readonly Stack<int> Pending = new();", "static-state", 1),
		("public static SortedSet<string> Make() => new SortedSet<string>();", "key", 1),
		("public static int Count(SortedDictionary<(int, string), int> cells) => cells.Count;", "key", 1),
		("public static int Count(SortedSet<int?> values) => values.Count;", "key", 1),
		("public static SortedSet<int> Make(List<int> values) => new SortedSet<int>(values);", "call", 1),
		("public static SortedSet<int> Make() => new SortedSet<int>(Comparer<int>.Default);", "call", 1),
		("public static SortedSet<int> Make() => new SortedSet<int> { 3, 1 };", "initializer", 1),
		("public static int Least(SortedSet<int> values) => values.Min;", "member", 1),
		("public static int Count(SortedDictionary<int, int> counts) => counts.Keys.Count;", "type", 1),
		("public static SortedSet<int> Part(SortedSet<int> values) => values.GetViewBetween(1, 5);", "call", 1),
		("private static readonly SortedSet<int> Seen = new();", "static-state", 1),
		("private static readonly SortedDictionary<int, int> Table = new();", "static-state", 1),
		("public static bool Any(SortedSet<int> values) => values.Any();", "linq", 1),
		("public static System.Collections.Immutable.ImmutableArray<int> More(System.Collections.Immutable.ImmutableArray<int> values) => values.Add(1);", "call", 1),
		("public static Dictionary<string, int> Make() => new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);", "call", 1),
		("public static bool Same(KeyValuePair<string, int> pair, KeyValuePair<string, int> other) => pair.Equals(other);", "call", 1),
		("public static int Size(KeyValuePair<(int, int), int> pair) => pair.Value;", "tuple", 1),
		("public static bool Has(List<KeyValuePair<string, int>> pairs) => pairs.Contains(new(\"a\", 1));", "call", 1),
		("public static List<long> Keys(Dictionary<int, int> counts) => [.. counts.Keys];", "expression", 1),
		("public static Dictionary<string, int> Copy(Dictionary<string, int> other) => new Dictionary<string, int>(other, StringComparer.OrdinalIgnoreCase);", "call", 1),
		("public static HashSet<Point> Same() => new HashSet<Point>(ReferenceEqualityComparer.Instance);", "call", 1),
		("public static FrozenSet<string> Make() => FrozenSet.Create(StringComparer.OrdinalIgnoreCase, \"a\");", "call", 1),
		("public static FrozenSet<string> Make(ReadOnlySpan<string> names) => FrozenSet.Create(StringComparer.Ordinal, names);", "call", 1),
		("public static FrozenSet<string> Make() => FrozenSet.Create(equalityComparer: StringComparer.Ordinal, source: [\"a\"]);", "call", 1),
		("public static FrozenSet<int> Make(List<int> values) => FrozenSet.ToFrozenSet(values);", "call", 1),
		("public static FrozenSet<double> Make() => FrozenSet.Create(1.5);", "key", 1),
		("public static FrozenDictionary<string, int> Copy(Dictionary<string, int> counts) => counts.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);", "call", 1),
		("public static FrozenDictionary<string, string> Copy(List<string> names) => names.ToFrozenDictionary(name => name, StringComparer.Ordinal);", "call", 1),
		("public static bool Find(FrozenSet<string> names) => names.TryGetValue(\"a\", out _);", "call", 1),
		("public static bool Has(Dictionary<int, int> counts) => counts.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(\"1\");", "type", 1),
		("public static bool Has(HashSet<string> names) => names.GetAlternateLookup<string>().Contains(\"a\");", "type", 1),
		("public static bool Has(Dictionary<string, int> counts) => counts.TryGetAlternateLookup<ReadOnlySpan<char>>(out _);", "call", 1),
		("public static bool Take(Dictionary<string, int> counts) => counts.GetAlternateLookup<ReadOnlySpan<char>>().Remove(\"a\", out _, out _);", "call", 1),
		("public static bool Has(Dictionary<string, int> counts) => counts.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(key: \"a\");", "call", 1),
		("public static void Find(Dictionary<string, int> counts)\n\t{\n\t\twhile (counts.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(\"a\", out var key, out _))\n\t\t\tcounts.Remove(key);\n\t}", "call", 3),
		("public static int Sized(int n)\n\t{\n\t\tvar i = 0;\n\t\twhile (new Dictionary<string, int>(n++).Count > i)\n\t\t\ti++;\n\t\treturn i;\n\t}", "expression", 4),
		("public static HashSet<int> Sized() => new HashSet<int>(4) { { 1 } };", "initializer", 1),
		("public static List<Mutable> Part(List<Mutable> values) => values.GetRange(0, 1);", "struct-copy", 1),
		("public static List<Mutable> Big(List<Mutable> values) => values.FindAll(value => value.X > 1);", "struct-copy", 1),
		("public static bool Drop(List<Point> values, Point point) => values.Remove(point);", "call", 1),
		("public static Mutable? First(List<Mutable> values) => values.Find(value => value.X > 1);", "struct-copy", 1),
		("public static (string, int) Last(List<(string, int)> values) => values.FindLast(value => value.Item2 > 1);", "call", 1),
		("public static IEnumerable<string> Names(HashSet<string> names) => names;", "type", 1),
		("public static void Copy(List<Mutable> values, Span<Mutable> into) => values.CopyTo(into);", "struct-copy", 1),
		("public static ICollection<int> View(HashSet<int> values) => values;", "type", 1),
		("public static IReadOnlySet<int> View(SortedSet<int> values) => values;", "type", 1),
		("public static void Grow(List<Mutable> values, Mutable[] more) => values.AddRange(more.AsSpan());", "struct-copy", 1),
		("public static void Put(LinkedList<int> values, LinkedListNode<int> node) => values.AddFirst(node);", "call", 1),
		("public static bool Drop(LinkedList<int> values) => values.Remove(1);", "call", 1),
		("private static readonly LinkedList<int> Pending = new();", "static-state", 1),
		("public static int Find(double[] values) => Array.BinarySearch(values, 1.5);", "call", 1),
		("public static int Find(string[] names) => Array.BinarySearch(names, \"a\");", "call", 1),
		("public static int Find(string[] names) => Array.BinarySearch(names, \"a\", StringComparer.OrdinalIgnoreCase);", "call", 1),
		("public static int Find(List<int> values) => values.BinarySearch(1);", "call", 1),
		("""
			public static int Count(HashSet<string> names)
				{
					var count = 0;
					foreach (object name in names)
						count++;
					return count;
				}
			""", "statement", 4),
	];

	[VerifyTest]
	[RowSource(nameof(RefusedLoops))]
	public void AForeachOutsideTheSubsetIsRefusedWithItsLineAndRule(string source, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Source, string Rule, int Line)[] RefusedLoops =
	[
		("""
			internal sealed class Walker : IDisposable
			{
				public int Current => 1;

				public bool MoveNext() => false;

				public void Dispose()
				{
				}
			}

			internal sealed class Walked
			{
				public Walker GetEnumerator() => new();
			}

			internal static class Sample
			{
				public static int Sum()
				{
					var sum = 0;
					foreach (var value in new Walked())
						sum += value;
					return sum;
				}
			}
			""", "statement", 22),
		("""
			internal sealed class Pair
			{
				public int A;

				public void Deconstruct(out int a, out int b)
				{
					a = A;
					b = A;
				}
			}

			internal static class Sample
			{
				public static int Sum(List<Pair> pairs)
				{
					var sum = 0;
					foreach (var (a, b) in pairs)
						sum += a + b;
					return sum;
				}
			}
			""", "statement", 17),
		("""
			internal sealed record Leg(string Name, (int, int) Ends);

			internal static class Sample
			{
				public static int Sum(List<Leg> legs)
				{
					var sum = 0;
					foreach (var (name, (a, b)) in legs)
						sum += a;
					return sum;
				}
			}
			""", "statement", 8),
	];

	/// <summary>The deconstruction of the tuples of a list, which reads only the elements it does not discard.</summary>
	[VerifyTest]
	public void AForeachDeconstructsTheTuplesOfAList()
	{
		var source = """
			internal static class Sample
			{
				public static int Sum(List<(int A, int B)> pairs)
				{
					var sum = 0;
					foreach (var (a, _) in pairs)
						sum += a;
					return sum;
				}
			}
			""";

		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files.Should().NotBeEmpty();
	}

	/// <summary>
	/// A class of the sources with the members of a row, after the types the rows name: a record, a class that overrides
	/// Equals and not GetHashCode, an interface and a struct that is not readonly, whose keys the targets compare
	/// otherwise than .NET does or whose hashes differ.
	/// </summary>
	private static string CollectionSample(string member) => $$"""
		using System.Collections.Frozen;

		internal sealed record Point(int X);

		internal sealed class Named
		{
			public override bool Equals(object? other) => other is Named;
		}

		internal interface IShape
		{
		}

		internal struct Mutable
		{
			public int X;
		}

		internal static class Sample
		{
			{{member}}
		}

		""";

	/// <summary>The line before a row's member in <see cref="CollectionSample"/>.</summary>
	private const int CollectionSampleLine = 20;
}
