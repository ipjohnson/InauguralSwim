namespace InauguralSwim.Tests;

/// <summary>Generic classes, interfaces, methods and delegates, constraints, and Func, Action, Predicate and Comparison.</summary>
public sealed partial class TranspileTests
{
	[VerifyTest]
	public void GenericsAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		var javaSamples = "src/main/java/example/swim/samples";
		var tsProbe = ts["src/probe/TranspileProbe.ts"];
		var dartProbe = dart["lib/src/probe/transpile_probe.dart"];
		var javaProbe = java["src/main/java/example/swim/probe/TranspileProbe.java"];

		// A generic class that implements a generic interface, and its members of its type parameter.
		ts["src/samples/Box.ts"].Should().Contain("export class Box<T> implements IHolder<T> {\n\tprivate _value!: T;");
		ts["src/samples/IHolder.ts"].Should().Contain("export interface IHolder<T> {\n\treadonly value: T;");
		dart["lib/src/samples/box.dart"].Should().Contain("base class Box<T> implements IHolder<T> {\n\tlate T _value;");
		dart["lib/src/samples/i_holder.dart"].Should().Contain("abstract interface class IHolder<T> {\n\n\tT get value;");
		java[$"{javaSamples}/Box.java"].Should().Contain("public class Box<T> implements IHolder<T> {\n\tprivate T _value;");
		java[$"{javaSamples}/IHolder.java"].Should().Contain("public interface IHolder<T> {\n\tT value();");

		// A generic method of a generic class and a generic delegate of the sources.
		ts["src/samples/Box.ts"].Should().Contain("\tmap<TResult>(mapper: Mapper<T, TResult>): TResult {");
		ts["src/samples/Mapper.ts"].Should().Contain("export type Mapper<T, TResult> = (value: T) => TResult;");
		dart["lib/src/samples/box.dart"].Should().Contain("\tTResult map<TResult>(Mapper<T, TResult> mapper) {");
		dart["lib/src/samples/mapper.dart"].Should().Contain("typedef Mapper<T, TResult> = TResult Function(T value);");
		java[$"{javaSamples}/Box.java"].Should().Contain("\tpublic <TResult> TResult map(Mapper<T, TResult> mapper) {\n\t\treturn mapper.invoke(this._value);");
		java[$"{javaSamples}/Mapper.java"].Should().Contain("public interface Mapper<T, TResult> {\n\tTResult invoke(T value);\n}");

		// Func, Action, Predicate and Comparison are each target's own function types.
		ts["src/samples/Box.ts"].Should().Contain("\tpick(choose: (arg0: T, arg1: T) => T): T {");
		ts["src/samples/Generics.ts"].Should().Contain("\tstatic larger<T>(a: T, b: T, comparison: (arg0: T, arg1: T) => number): T {");
		dart["lib/src/samples/box.dart"].Should().Contain("\tvoid each(void Function(T) action) {");
		dart["lib/src/samples/generics.dart"].Should().Contain("\tstatic int count<T>(IHolder<T> holder, bool Function(T) test) {");
		java[$"{javaSamples}/Box.java"].Should().Contain("\tpublic T pick(java.util.function.BiFunction<T, T, T> choose) {\n\t\treturn choose.apply(this.last, this._value);");
		java[$"{javaSamples}/Box.java"].Should().Contain("\tpublic void each(java.util.function.Consumer<T> action) {\n\t\taction.accept(this.last);");
		java[$"{javaSamples}/Generics.java"].Should().Contain("\tpublic static <T> T larger(T a, T b, java.util.Comparator<T> comparison) {\n\t\treturn (comparison.compare(a, b) >= 0) ? a : b;");
		java[$"{javaSamples}/Generics.java"].Should().Contain("java.util.function.Predicate<T> test) {\n\t\treturn test.test(holder.value()) ? 1 : 0;");
		javaProbe.Should().Contain("\t\tRunnable tick = tally::tick;\n\t\ttick.run();");

		// A constraint of an interface of the sources, and class, which makes default null.
		ts["src/samples/Heaviest.ts"].Should().Contain("export class Heaviest<T extends IShape> {");
		ts["src/samples/Heaviest.ts"].Should().Contain("\t\tthis._best = null;");
		dart["lib/src/samples/heaviest.dart"].Should().Contain("final class Heaviest<T extends IShape> {");
		java[$"{javaSamples}/Heaviest.java"].Should().Contain("public final class Heaviest<T extends IShape> {");
		java[$"{javaSamples}/Generics.java"].Should().Contain("\tpublic static <T extends IShape> int total(T item, java.util.function.Supplier<Integer> start) {");

		// A class that extends a generic class with a class of the sources, and overrides the member that takes it.
		ts["src/samples/ShapeBox.ts"].Should().Contain("export class ShapeBox extends Box<Shape> {");
		ts["src/samples/ShapeBox.ts"].Should().Contain("\toverride score(item: Shape): number {");
		dart["lib/src/samples/shape_box.dart"].Should().Contain("final class ShapeBox extends Box<Shape> {");
		java[$"{javaSamples}/ShapeBox.java"].Should().Contain("public final class ShapeBox extends Box<Shape> {");
		java[$"{javaSamples}/Shelf.java"].Should().Contain("public final class Shelf implements IHolder<Rect> {");

		// Type arguments of a created object and of a call, which Java boxes, and Java's lambdas of a generic delegate.
		tsProbe.Should().Contain("let ints: Box<number> = new Box<number>(1000);");
		tsProbe.Should().Contain("(Generics.pick<number>(true, 1000, 5) === Generics.pick<number>(false, 5, 1000))");
		dartProbe.Should().Contain("Box<int> ints = Box<int>(1000);");
		dartProbe.Should().Contain("Shape picked = Generics.pick<Shape>(false, rect, Square(3));");
		javaProbe.Should().Contain("Box<Integer> ints = new Box<Integer>(1000);");
		javaProbe.Should().Contain("Shape picked = Generics.<Shape>pick(false, rect, new Square(3));");

		// Java reads a boxed value as its value, so two boxes compare as numbers.
		javaProbe.Should().Contain("(((int) Generics.<Integer>pick(true, 1000, 5)) == ((int) Generics.<Integer>pick(false, 5, 1000)))");
		javaProbe.Should().Contain("ints.pick((a, b) -> (((int) a) > ((int) b)) ? ((int) a) : ((int) b))");
		javaProbe.Should().Contain("((boolean) Generics.<Boolean>pick(false, true, false)) ? 1 : 0");
		tsProbe.Should().Contain("ints.pick((a: number, b: number): number => (a > b) ? a : b)");
	}

	/// <summary>An array of lists, of a type parameter or of a generic class is the feature generic_array's only in Java.</summary>
	[VerifyTest]
	public void JavaMakesAGenericArrayWithTheFeatureAndTheOtherTargetsWithTheirOwn()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		var javaSamples = "src/main/java/example/swim/samples";

		ts["src/samples/GenericArrays.ts"].Should().Contain("let result: (number[] | null)[] = new Array<number[] | null>(maxRank + 1).fill(null);");
		ts["src/samples/Bins.ts"].Should().Contain("this._items = new Array<T | null>(capacity).fill(null);");
		ts["src/samples/GenericArrays.ts"].Should().Contain(": [number, number] = centers[ends[i]![0]]!;");
		dart["lib/src/samples/generic_arrays.dart"].Should().Contain("List<List<int>?> result = List<List<int>?>.filled(maxRank + 1, null);");
		dart["lib/src/samples/bins.dart"].Should().Contain("this._items = List<T?>.filled(capacity, null);");
		ts.Keys.Where(key => key.Contains("runtime/generic_array", StringComparison.Ordinal)).Should().BeEmpty();
		dart.Keys.Where(key => key.Contains("runtime/generic_array", StringComparison.Ordinal)).Should().BeEmpty();

		var arrays = java[$"{javaSamples}/GenericArrays.java"];
		arrays.Should().Contain("java.util.List<Integer>[] result = GenericArray.<java.util.List<Integer>>of(java.util.List.class, maxRank + 1);");
		arrays.Should().Contain("java.util.LinkedHashMap<Integer, Integer>[] byLength = GenericArray.<java.util.LinkedHashMap<Integer, Integer>>of(java.util.LinkedHashMap.class, 2);");
		arrays.Should().Contain("GenericArray.<java.util.List<Integer>>of(java.util.List.class, new Object[] {new java.util.ArrayList<Integer>(");
		arrays.Should().Contain("rows.toArray(GenericArray.<java.util.List<Integer>>of(java.util.List.class, 0))");
		arrays.Should().Contain("Bins<String>[] shelves = GenericArray.<Bins<String>>of(Bins.class, new Object[] {slots, new Bins<String>(2)});");
		arrays.Should().Contain("HelpersTupleDoubleDouble[] centers = new HelpersTupleDoubleDouble[count];");
		java[$"{javaSamples}/Bins.java"].Should().Contain("this._items = GenericArray.<T>of(Object.class, capacity);");
		java[$"{javaSamples}/Bins.java"].Should().Contain("_resized = GenericArray.<T>of(Object.class, t");
		java[$"{javaSamples}/Bins.java"].Should().Contain("import example.swim.runtime.GenericArray;");
	}

	[VerifyTest]
	[RowSource(nameof(RefusedGenerics))]
	public void AConstructOfGenericsOutsideTheSubsetIsRefusedInItsFile(string source, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Source, string Rule, int Line)[] RefusedGenerics =
	[
		(Make("""
			public static T One<T>()
				where T : new() => new T();
			"""), "expression", 4),
		(Make("""
			public static T One<T>()
				where T : new() => new T();
			"""), "type", 3),
		(Make("public static T? None<T>() => default;"), "expression", 3),
		(Make("public static T? None<T>()\n\twhere T : notnull => default(T);"), "expression", 4),
		("""
			internal interface IMade
			{
				static abstract int Size();
			}

			internal static class Make
			{
				public static int Size<T>()
					where T : IMade => T.Size();
			}
			""", "member", 9),
		("""
			internal interface IReader<out T>
			{
				T Read();
			}
			""", "type", 1),
		("internal delegate void Sink<in T>(T value);\n", "type", 1),
		("""
			internal sealed class Bag<T>
			{
				private T[] _items = [];

				public Span<T> AsSpan() => _items.AsSpan();
			}

			internal static class Bags
			{
				public static int Count(Bag<char> bag) => bag.AsSpan().Length;
			}
			""", "type", 10),
		("""
			internal class Box
			{
			}

			internal sealed class Tin : Box
			{
			}

			internal static class Make
			{
				public static Func<Box> Widen(Func<Tin> make) => make;
			}
			""", "type", 11),
		(Make("public static int Zero<T>(T value)\n\twhere T : unmanaged => 0;"), "type", 3),
		(Make("public static int Zero<T>(T value)\n\twhere T : IComparable<T> => 0;"), "type", 3),
		("""
			internal interface IOne
			{
			}

			internal interface ITwo
			{
			}

			internal static class Make
			{
				public static int Zero<T>(T value)
					where T : IOne, ITwo => 0;
			}
			""", "type", 11),
		(Make("public static bool Same<T>(T a, T b)\n\twhere T : class => a == b;"), "expression", 4),
		("""
			internal sealed class Box<T>
				where T : class
			{
				public T[] Make(int count) => new T[count];
			}

			internal static class Use
			{
				public static int Count(Box<string> box) => box.Make(2).Length;
			}
			""", "type", 9),
		("""
			internal interface IShape
			{
			}

			internal static class Make
			{
				public static int Count<T>(T[] items)
					where T : IShape => items.Length;
			}
			""", "type", 7),
		(Make("public static T[] Fresh<T>(int count)\n\twhere T : class => new T[count];\npublic static string[] Strings() => Fresh<string>(2);"), "type", 5),
		(Make("public static T[] Fresh<T>(int count) => new T[count];"), "expression", 3),
		(Make("public static T?[] Fresh<T>(int count) => new T?[count];"), "expression", 3),
		(Make("public static int Grow<T>(T[] items)\n{\n\tArray.Resize(ref items, 4);\n\treturn items.Length;\n}"), "expression", 5),
		(Make("public static void Empty<T>(T[] items) => Array.Clear(items, 0, items.Length);"), "expression", 3),
		(Make("public static void Empty<T>(T[] items) => Array.Clear(items);"), "expression", 3),
		("""
			internal sealed class Box<T>
			{
				public static int Count() => 1;
			}
			""", "member", 3),
		("""
			internal sealed class Box<T>
			{
				internal sealed class Inner
				{
				}
			}
			""", "type", 3),
		("internal ref struct Pair<T>\n{\n}\n", "type", 1),
		("internal readonly record struct Pair<T>(T First, T Second);\n", "type", 1),
		("""
			internal sealed class Holder<T>
			{
				public int Count(T[] items) => items.Length;
			}

			internal static class Sample
			{
				public static int Run() => new Holder<byte>().Count(new byte[2]);
			}
			""", "type", 8),
		("""
			using System;

			internal struct Cell
			{
				public int X;
			}

			internal sealed class Pool<T>(T first, T second)
			{
				private T[] _items = [first, second];

				public ReadOnlySpan<T> Take()
				{
					var all = _items.AsSpan();
					_items = [all[1]];
					return all;
				}
			}

			internal static class Sample
			{
				public static int Run()
				{
					var pool = new Pool<int>(1, 2);
					var all = pool.Take();
					return all.Length;
				}
			}
			""", "type", 25),
		("""
			using System;

			internal struct Cell
			{
				public int X;
			}

			internal sealed class Pool<T>(T first, T second)
			{
				private T[] _items = [first, second];

				public ReadOnlySpan<T> Take()
				{
					var all = _items.AsSpan();
					_items = [all[1]];
					return all;
				}
			}

			internal static class Sample
			{
				public static int Run()
				{
					var pool = new Pool<Cell>(new Cell(), new Cell());
					var all = pool.Take();
					return all.Length;
				}
			}
			""", "type", 25),
		("""
			internal interface IHolder<T>
			{
				T Get();
			}

			internal sealed class Ints : IHolder<int>
			{
				public int Get() => 1;
			}
			""", "type", 6),
		(Make("""
			public static T Same<T>(T value) => value;

			public static Func<int, int> Get() => Same<int>;
			"""), "expression", 5),
	];

	/// <summary>A generic construct that one target cannot write is refused only when that target is listed.</summary>
	[VerifyTest]
	[Row(
		"internal interface IShape\n{\n}\n\ninternal static class Sample\n{\n\tpublic static int Size<T>(T item)\n\t\twhere T : IShape => 1;\n\n\tpublic static int Size(IShape item) => 2;\n}\n",
		"java", 10, "overload", "Two overloads of Sample.Size take the same types in the output, where an enum is an int, an out or ref parameter is an array and a type argument is erased, and a target with overloads cannot tell them apart.")]
	public void AConstructOfGenericsOneTargetCannotWriteIsRefusedOnlyForThatTarget(string source, string target, int line, string rule, string text) =>
		AConstructOneTargetCannotWriteIsRefusedOnlyForThatTarget(source, target, line, rule, text);

	/// <summary>A static class Make around the members of a refused row.</summary>
	private static string Make(string members) => "internal static class Make\n{\n" + string.Join('\n', members.Split('\n').Select(line => line.Length == 0 ? line : "\t" + line)) + "\n}\n";
}
