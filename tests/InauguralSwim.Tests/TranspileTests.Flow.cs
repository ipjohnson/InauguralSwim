namespace InauguralSwim.Tests;

/// <summary>
/// Holds local functions, lambdas that capture, patterns, exceptions and using as docs/subset.md gives them: what each
/// target writes, and what is refused.
/// </summary>
public sealed partial class TranspileTests
{
	/// <summary>A static field's value that reads values into locals is what a private static method of its type returns.</summary>
	[VerifyTest]
	public void AStaticFieldsValueThatReadsLocalsIsWhatAMethodReturns()
	{
		var result = Transpile([new SourceFile("Sample.cs", "internal static class Sample\n{\n\tprivate static readonly bool Big = Next() is > 3 and < 9;\n\n\tpublic static int Next() => 4;\n}\n")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("private static readonly Big: boolean = (/* @__PURE__ */ Sample.makeBig());");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("private static makeBig(): boolean {");
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("private static final boolean Big = Sample.makeBig();");
	}

	[VerifyTest]
	public void LocalFunctionsAndCapturedLocalsAreRewrittenOnlyForATargetWithoutThem()
	{
		var lifting = Pass.All.OfType<LocalFunctionsAsMethods>().Single();
		var holding = Pass.All.OfType<HoldCapturedLocals>().Single();

		foreach (var target in Target.All)
		{
			lifting.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
			holding.Selects(target.Profile).Should().Be(target.Name == "java", target.Name);
		}
	}

	/// <summary>
	/// The JVM makes a class's static fields in one method of at most 64 KB, so Java makes each table of a class of large
	/// ones in a method of its own, and a class of small ones keeps each in its field.
	/// </summary>
	[VerifyTest]
	public void JavaMakesEachLargeStaticTableInAMethodOfItsOwn()
	{
		static string Table(string name, int count) => $"\tprivate static readonly int[] {name} = [{string.Join(", ", Enumerable.Range(1000, count))}];\n";
		static SourceFile Tables(string name, int count) => new(
			$"{name}.cs", $"internal static class {name}\n{{\n{Table("First", count)}{Table("_second", count)}\tpublic const int Shown = 3;\n\n\tpublic static int Sum(int at) => First[at] + _second[at] + makeFirst();\n\n\tprivate static int makeFirst() => 1;\n}}\n");

		var result = Transpile([Tables("Large", 2049), Tables("Small", 2048)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var large = result.Files["java"]["swim/code/Large.java"];
		large.Should().Contain("private static final int[] First = Large.makeFirst_2();\n");
		large.Should().Contain("private static final int[] _second = Large.makeSecond();\n");
		large.Should().Contain("private static int[] makeSecond() {\n\t\treturn new int[] {1000, 1001, ");
		large.Should().Contain("public static final int Shown = 3;\n");
		result.Files["java"]["swim/code/Small.java"].Should().Contain("private static final int[] First = new int[] {1000, 1001, ");
		result.Files["ts"]["code/Large.ts"].Should().NotContain("makeSecond");
		result.Files["dart"]["code/large.dart"].Should().NotContain("makeSecond");
	}

	/// <summary>
	/// A local whose block already declares its name takes another in every target, and one that hides a local around it
	/// takes another in Java alone, which refuses it.
	/// </summary>
	[VerifyTest]
	public void ALocalTheOutputWouldDeclareTwiceTakesANameOfItsOwn()
	{
		var source = new SourceFile("Sample.cs", """
			internal sealed class Item(int size)
			{
				public int Size { get; } = size;
			}

			internal static class Sample
			{
				public static int InOneBlock(Stack<Item> first, Stack<Item> second)
				{
					var sum = 0;
					while (first.TryPop(out var item))
						sum += item.Size;
					while (second.TryPop(out var item))
					{
						var item_2 = item.Size;
						sum += item_2;
					}

					return sum;
				}

				public static int Inside(Item?[] items, List<Item> others)
				{
					var sum = 0;
					while (items[sum] is { } item)
						sum += item.Size;
					foreach (var item in others)
						sum += item.Size;
					return sum;
				}

				public static int InALambda(List<Item> items, int size) => items.Find(item => item.Size == size) is { } item ? item.Size : 0;

				public static int Stacked(Stack<Item> items)
				{
					var sum = 0;
					while (items.TryPop(out var size_n))
						sum += size_n.Size;
					Span<int> size = stackalloc int[2];
					size[0] = sum;
					return size[0] + size.Length;
				}

				public static int Apart(int[] items)
				{
					var sum = 0;
					for (var i = 0; i < items.Length; i++)
						sum += items[i];
					for (var i = 0; i < items.Length; i++)
						sum += items[i];
					return sum;
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("while (second.tryPop(item_2, null)) {\n\t\t\tlet item_2_2: number = item_2[0]!.size;\n\t\t\tsum += item_2_2;\n");
		dart.Should().Contain("while (second.tryPop(item_2, null)) {\n\t\t\tint item_2_2 = item_2[0]!.size;\n\t\t\tsum += item_2_2;\n");
		java.Should().Contain("while (second.tryPop(item_2, null)) {\n\t\t\tint item_2_2 = item_2[0].size;\n\t\t\tsum += item_2_2;\n");
		ts.Should().Contain("\t\t\tsum += item.size;\n");
		dart.Should().Contain("\t\t\tsum += item.size;\n");
		java.Should().Contain("\t\t\tsum += item_2.size;\n");
		ts.Should().Contain("(item: Item): boolean => item.size === size");
		java.Should().Contain("(item_2) -> item_2.size == size");
		ts.Should().Contain("size_2_a[size_2_o] = sum;\n");
		dart.Should().Contain("size_2_a[size_2_o] = sum;\n");
		java.Should().Contain("size_2_a[size_2_o] = sum;\n");
		java.Should().NotContain("i_2", "a local whose block ended is no longer in scope");
	}

	/// <summary>
	/// TypeScript and Dart declare a local function in its block and capture a local that changes as it is. Java holds the
	/// local in an array of one element and makes the function a method that takes what it captures.
	/// </summary>
	[VerifyTest]
	public void EachTargetWritesLocalFunctionsAndCapturedLocalsAsItsLanguageAllows()
	{
		var source = new SourceFile("Sample.cs", """
			internal delegate int Draw();

			internal static class Sample
			{
				public static Draw Counter(int start)
				{
					var next = start;
					return () => next++;
				}

				public static int Sum(int[] values, int scale)
				{
					var total = 0;
					foreach (var value in values)
						Add(value);
					return total;

					void Add(int value) => total += value * scale;
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("\t\tlet next: number = start;\n\t\treturn (): number => next++;\n");
		ts.Should().Contain("\t\tlet total: number = 0;\n\t\tconst add = (value: number): void => {\n\t\t\ttotal += value * scale;\n\t\t};\n");
		dart.Should().Contain("\t\tint next = start;\n\t\treturn () => next++;\n");
		dart.Should().Contain("\t\tint total = 0;\n\t\tvoid add(int value) => total += value * scale;\n");
		java.Should().Contain("\t\tint[] next = new int[] {start};\n\t\treturn () -> next[0]++;\n");
		java.Should().Contain("\t\t\tSample.sum_add(value, total, scale);\n");
		java.Should().Contain("\tprivate static void sum_add(int value, int[] total, int scale) {\n\t\ttotal[0] += value * scale;\n\t}\n");
	}

	/// <summary>
	/// Java holds a captured local that changes of a type it makes no array of, as a list, a type parameter or a nullable
	/// int, and such a parameter, in the class of the feature captured_local, and the other targets capture it as it is. The
	/// method of a local function of a generic method takes the method's type parameters.
	/// </summary>
	[VerifyTest]
	public void JavaHoldsACapturedLocalOfATypeWithoutAnArrayInTheFeatureCapturedLocal()
	{
		var source = new SourceFile("Sample.cs", """
			internal static class Sample
			{
				public static int Count(int[] values)
				{
					var current = new List<int>();
					void Flush() => current = new List<int>();
					foreach (var value in values)
						current.Add(value);
					Flush();
					return current.Count;
				}

				public static T Last<T>(List<T> items, T fallback)
				{
					Action<T> keep = item => fallback = item;
					foreach (var item in items)
						keep(item);
					return fallback;
				}

				public static int? First(int[] values)
				{
					int? found = null;
					Action<int> see = value => found ??= value;
					foreach (var value in values)
						see(value);
					return found;
				}

				public static T Kept<T>(List<T> items)
				{
					var kept = items[0];
					void Keep(T item) => kept = item;
					foreach (var item in items)
						Keep(item);
					return kept;
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("import swim.runtime.CapturedLocal;");
		java.Should().Contain("\t\tCapturedLocal<java.util.List<Integer>> current = new CapturedLocal<java.util.List<Integer>>(new java.util.ArrayList<Integer>());\n");
		java.Should().Contain("\t\t\tcurrent.value.add(value);\n");
		java.Should().Contain("\t\treturn current.value.size();\n");
		java.Should().Contain("private static void count_flush(CapturedLocal<java.util.List<Integer>> current) {");
		java.Should().Contain("\t\tCapturedLocal<T> fallback = new CapturedLocal<T>(t5_p);\n");
		java.Should().Contain("\t\treturn fallback.value;\n");
		java.Should().Contain("\t\tCapturedLocal<Integer> found = new CapturedLocal<Integer>(null);\n");
		java.Should().Contain("\tprivate static <T> void kept_keep(T item, CapturedLocal<T> kept) {\n\t\tkept.value = item;\n\t}\n");
		result.Files["java"].Keys.Should().Contain("swim/runtime/CapturedLocal.java");
		result.Files["java"]["swim/runtime/CapturedLocal.java"].Should().Contain("public final class CapturedLocal<T> {");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("\t\tlet current: number[] = [];\n");
		result.Files["dart"]["code/sample.dart"].Should().Contain("\t\tList<int> current = <int>[];\n");
		foreach (var target in new[] { "ts", "dart" })
			result.Files[target].Keys.Where(key => key.Contains("captured_local", StringComparison.Ordinal)).Should().BeEmpty(target);
	}

	/// <summary>
	/// A local that a deconstruction declares is held in Java only when a local function or a lambda captures it and it
	/// changes, as another local is. The method of a local function takes and passes the holder of one that is held and
	/// the value of one that is not, and the locals of a foreach that deconstructs its elements are not held.
	/// </summary>
	[VerifyTest]
	public void JavaHoldsADeconstructedLocalOnlyWhenACapturedOneChanges()
	{
		var source = new SourceFile("Sample.cs", """
			internal static class Sample
			{
				public static int Count(List<int> values)
				{
					var (low, high) = Split(values);
					var (seen, count) = (new List<int>(), 0);
					bool Hits(int value) => low.Contains(value) || high.Contains(value);
					void Mark(int value)
					{
						if (Hits(value) && !seen.Contains(value))
						{
							seen.Add(value);
							count++;
						}
					}

					void Restart() => seen = new List<int>();
					foreach (var value in values)
						Mark(value);
					Restart();
					return count + seen.Count + low.Count;
				}

				public static int Weigh(List<(int Key, int Weight)> pairs)
				{
					var total = 0;
					var adds = new List<Action>();
					foreach (var (key, weight) in pairs)
						adds.Add(() => total += key * weight);
					foreach (var add in adds)
						add();
					return total;
				}

				private static (List<int> Low, List<int> High) Split(List<int> values) => (values, values);
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("private static boolean count_hits(int value, java.util.List<Integer> low, java.util.List<Integer> high) {");
		java.Should().Contain("private static void count_mark(int value, java.util.List<Integer> low, java.util.List<Integer> high, CapturedLocal<java.util.List<Integer>> seen, int[] count) {");
		java.Should().Contain("if (Sample.count_hits(value, low, high) && (!seen.value.contains(value))) {");
		java.Should().Contain("\t\t\tSample.count_mark(value, low, high, seen, count);\n");
		java.Should().Contain("\t\treturn (count[0] + seen.value.size()) + low.size();\n");
		java.Should().NotContain("low.value");
		java.Should().NotContain("key.value");
		java.Should().Contain("total[0] += key * weight");
	}

	/// <summary>
	/// A Func or an Action of more than two parameters is a function type in TypeScript and Dart and an interface of the
	/// feature functions in Java. A parameter that changes and that a lambda captures is held in an array in Java, under
	/// its own name, and the parameter takes a fresh one.
	/// </summary>
	[VerifyTest]
	public void JavaWritesWideFunctionsWithTheFeatureAndHoldsAParameterThatALambdaCaptures()
	{
		var source = new SourceFile("Sample.cs", """
			internal static class Sample
			{
				public static int Run(Func<int, int, int, int> add, Action<string, int, int> log) => add(1, 2, 3);

				public static Func<int, int> Scale(int by)
				{
					by++;
					return value => value * by;
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("static run(add: (arg0: number, arg1: number, arg2: number) => number, _log: (arg0: string, arg1: number, arg2: number) => void): number {\n");
		ts.Should().Contain("\t\tby++;\n\t\treturn (value: number): number => value * by;\n");
		dart.Should().Contain("static int run(int Function(int, int, int) add, void Function(String, int, int) log) {\n");
		java.Should().Contain("import swim.runtime.Functions;\n");
		java.Should().Contain(
			"public static int run(Functions.Func3<Integer, Integer, Integer, Integer> add, Functions.Action3<String, Integer, Integer> log) {\n\t\treturn (int) add.invoke(1, 2, 3);\n");
		java.Should().Contain(
			"public static java.util.function.Function<Integer, Integer> scale(int t1_p) {\n\t\tint[] by = new int[] {t1_p};\n\t\tby[0]++;\n\t\treturn (value) -> ((int) value) * by[0];\n");
	}

	/// <summary>
	/// TypeScript and Dart declare a local function inside a lambda of a field's value in the lambda. Java makes it a method
	/// named after the field.
	/// </summary>
	[VerifyTest]
	public void EachTargetWritesALocalFunctionInALambdaOfAFieldsValue()
	{
		var source = new SourceFile("Sample.cs", """
			internal delegate int Draw();

			internal sealed class Sample
			{
				private readonly Draw _f = () =>
				{
					var n = 2;
					return G();

					int G() => n + 1;
				};

				public int Pick() => _f();
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("\t\tlet n: number = 2;\n\t\tconst g = (): number => n + 1;\n\t\treturn g();\n");
		dart.Should().Contain("\t\tint n = 2;\n\t\tint g() => n + 1;\n\t\treturn g();\n");
		java.Should().Contain("\tprivate Draw _f = () -> {\n\t\tint n = 2;\n\t\treturn this._f_g(n);\n\t};\n");
		java.Should().Contain("\tprivate int _f_g(int n) {\n\t\treturn n + 1;\n\t}\n");
	}

	/// <summary>
	/// An exception of the sources is each target's own, and TypeScript and Dart test a caught exception against each
	/// clause in one catch, where Dart's RangeError, which extends ArgumentError, is not an ArgumentException.
	/// </summary>
	[VerifyTest]
	public void EachTargetCatchesTheExceptionsOfItsOwnThatDotNetsAre()
	{
		var source = new SourceFile("Sample.cs", """
			internal sealed class Failure : Exception
			{
				public Failure(string message)
					: base(message)
				{
				}
			}

			internal static class Sample
			{
				public static int Pick(int value, int[] log)
				{
					try
					{
						if (value > 0)
							throw new Failure("positive");
						return value;
					}
					catch (Failure failure)
					{
						return failure.Message.Length;
					}
					catch (ArgumentException)
					{
						return 2;
					}
					catch
					{
						throw;
					}
					finally
					{
						log[0]++;
					}
				}
			}

			""");

		var result = Transpile([source]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		result.Files["ts"]["code/Failure.ts"].Should().Contain("export class Failure extends Error {\n\n\tconstructor(message: string) {\n\t\tsuper(message);\n\t}\n}");
		result.Files["dart"]["code/failure.dart"].Should().Contain("final class Failure implements Exception {\n\tfinal String message;\n\n\tFailure(String message) : message = message {\n\t}\n}");
		result.Files["java"]["swim/code/Failure.java"].Should().Contain(
			"public final class Failure extends RuntimeException {\n\tprivate static final long serialVersionUID = 1L;\n\n\tpublic Failure(String message) {\n\t\tsuper(message);\n\t}\n}");
		ts.Should().Contain("import { ArgumentException } from '../runtime/exceptions.ts';\n");
		ts.Should().Contain(
			"\t\t} catch (t1_e) {\n\t\t\tif (t1_e instanceof Failure) {\n\t\t\t\tlet failure: Failure = t1_e;\n\t\t\t\treturn failure.message.length;\n\t\t\t} else if (t1_e instanceof ArgumentException) {\n\t\t\t\treturn 2;\n\t\t\t} else {\n\t\t\t\tthrow t1_e;\n\t\t\t}\n\t\t} finally {\n\t\t\tlog[0]++;\n\t\t}\n");
		dart.Should().Contain("\t\t\t} else if (t1_e is ArgumentError && t1_e is! RangeError) {\n\t\t\t\treturn 2;\n\t\t\t} else {\n\t\t\t\trethrow;\n\t\t\t}\n");
		java.Should().Contain(
			"\t\t} catch (Failure failure) {\n\t\t\treturn failure.getMessage().length();\n\t\t} catch (IllegalArgumentException t1_e) {\n\t\t\treturn 2;\n\t\t} catch (RuntimeException t1_e) {\n\t\t\tthrow t1_e;\n\t\t} finally {\n\t\t\tlog[0]++;\n\t\t}\n");
	}

	[VerifyTest]
	[RowSource(nameof(RefusedFlow))]
	public void AConstructOfFlowOutsideTheSubsetIsRefusedInItsFile(string source, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Source, string Rule, int Line)[] RefusedFlow =
	[
		(Caught("catch (ArgumentException) when (value > 0)"), "exception", 9),
		(Caught("catch (DivideByZeroException)"), "exception", 9),
		("""
			internal static class Sample
			{
				public static string Pick()
				{
					try
					{
						throw new InvalidOperationException("no");
					}
					catch (InvalidOperationException failure)
					{
						return failure.Message;
					}
				}
			}
			""", "exception", 11),
		("internal sealed class Failure : Exception\n{\n\tpublic Failure(string message)\n\t\t: base(message)\n\t{\n\t}\n\n\tpublic string Name => \"failure\";\n}\n", "exception", 8),
		("""
			internal static class Sample
			{
				public static int Pick()
				{
					try
					{
						return 1;
					}
					catch (Exception failure)
					{
						return Keep(failure);
					}
				}

				private static int Keep(Exception failure) => 2;
			}
			""", "exception", 11),
		("""
			internal static class Sample
			{
				public static string Pick(string? text)
				{
					try
					{
						return text!;
					}
					catch (ArgumentException failure)
					{
						return text ?? throw failure;
					}
				}
			}
			""", "exception", 11),
		("""
			internal static class Sample
			{
				public static int Pick(int value)
				{
					return Made<int>().Count + value;

					static List<T> Made<T>() => [];
				}
			}
			""", "local-function", 7),
		("""
			internal static class Sample
			{
				public static int Pick(int value)
				{
					var pair = (value, 2);
					pair.Item1++;
					return Sum();

					int Sum() => pair.Item1 + pair.Item2;
				}
			}
			""", "local-function", 9),
		("""
			internal delegate int Step(ref int value);

			internal static class Sample
			{
				public static Step Pick()
				{
					return Twice;

					static int Twice(ref int value) => value * 2;
				}
			}
			""", "local-function", 7),
		("""
			internal static class Sample
			{
				public static int Pick(string text)
				{
					var count = 0;
					while (Use(Made(text).Trim, count))
						count++;
					return count;
				}

				private static string Made(string text) => text + " ";

				private static bool Use(Func<string> read, int count) => read().Length > count;
			}
			""", "expression", 6),
		("""
			internal static class Sample
			{
				public static int Pick(int value)
				{
					Set(value);
					int total;
					total = 0;
					return total;

					void Set(int by) => total = by;
				}
			}
			""", "local-function", 5),
		("""
			internal static class Sample
			{
				public static bool Pick(int value)
				{
					return IsEven(value);

					bool IsEven(int n) => n == 0 || IsOdd(n - 1);
					bool IsOdd(int n) => n != 0 && IsEven(n - 1);
				}
			}
			""", "local-function", 7),
		("""
			internal static class Sample
			{
				public static int Pick(int value)
				{
					var twice = 2;
					var twiceFn = 3;
					return Twice(value) + twice + twiceFn;

					static int Twice(int by) => by * 2;
				}
			}
			""", "local-function", 9),
		("""
			internal delegate int Draw();

			internal static class Sample
			{
				public static Draw Pick()
				{
					Draw draw = () => 0;
					for (var i = 0; i < 3; i++)
						draw = () => i;
					return draw;
				}
			}
			""", "lambda", 9),
		("""
			internal ref struct Scope
			{
				public void Dispose()
				{
				}
			}

			internal static class Sample
			{
				public static int Pick()
				{
					using var scope = new Scope();
					return 1;
				}
			}
			""", "statement", 12),
		("internal sealed record Point(int X, int Y);\n\ninternal static class Sample\n{\n\tpublic static bool Pick(Point point) => point is (1, 2);\n}\n", "expression", 5),
		("internal sealed record Point(int X, int Y);\n\ninternal static class Sample\n{\n\tpublic static int Pick(Point point) => point is var (x, y) ? x + y : 0;\n}\n", "expression", 5),
		("internal abstract class Shape\n{\n}\n\ninternal static class Sample\n{\n\tpublic static bool Pick<T>(Shape shape)\n\t\twhere T : Shape => shape is T;\n}\n", "expression", 8),
		("internal static class Sample\n{\n\tpublic static int Pick(int[] values) => values is [_, .. [var second, ..]] ? second : 0;\n}\n", "expression", 3),
		("internal static class Sample\n{\n\tpublic static int Pick(string text)\n\t{\n\t\tif (text is var held)\n\t\t\theld = \"x\";\n\t\treturn text.Length;\n\t}\n}\n", "expression", 5),
		("internal static class Sample\n{\n\tpublic static int Pick(int value)\n\t{\n\t\tif (value is > 0 and var positive)\n\t\t\treturn ++positive;\n\t\treturn 0;\n\t}\n}\n", "expression", 5),
	];

	/// <summary>A try whose catch clause is <paramref name="clause"/>, on line 9.</summary>
	private static string Caught(string clause) => $$"""
		internal static class Sample
		{
			public static int Pick(int value)
			{
				try
				{
					return 10 / value;
				}
				{{clause}}
				{
					return 0;
				}
			}
		}
		""";

	/// <summary>A construct of control flow that one target cannot write is refused only when that target is listed.</summary>
	[VerifyTest]
	[Row(
		"internal sealed class Failure : Exception\n{\n\tpublic Failure(string message)\n\t\t: base(message)\n\t{\n\t}\n\n\tpublic Failure(int code)\n\t\t: this(\"code\")\n\t{\n\t\tCode = code;\n\t}\n\n\tpublic int Code { get; }\n}\n",
		"dart", 8, "overload",
		"This constructor of Failure calls one that calls its base's with arguments or gives an exception its message, which Dart writes as a redirecting constructor, and such a constructor has no statement of its own. Move its statements into the constructor it calls.")]
	public void AConstructOfFlowOneTargetCannotWriteIsRefusedOnlyForThatTarget(string source, string target, int line, string rule, string text)
	{
		var units = new[] { new Unit("code", [], [new SourceFile("Sample.cs", source)]) };

		var listed = Transpiler.Run(units, Target.All);
		var others = Transpiler.Run(units, [.. Target.All.Where(other => other.Name != target && !(target == "ts" && other.Name == "dart"))]);

		listed.Files.Should().BeEmpty();
		listed.Problems.Should().Equal([new Problem("Sample.cs", line, rule, text)]);
		others.Problems.Should().BeEmpty($"{string.Join('\n', others.Problems)}");
	}

	/// <summary>A type test that no target can make is refused once, with what to write instead.</summary>
	[VerifyTest]
	[Row(
		"internal static class Sample\n{\n\tpublic static int Pick(object part) => part is int number ? number : 0;\n}\n",
		3, "An object holds a reference, a string, a double or a bool, and not a int. TypeScript holds every number as one, so an object's test tells only a double from the rest. Hold the number as a double.")]
	[Row(
		"internal static class Sample\n{\n\tpublic static int Pick(object part) => part is List<string> texts ? texts.Count : 0;\n}\n",
		3, "A type test, as and a cast of an object to List<string> have no lowering, because Java and TypeScript erase its type arguments. Hold the value in a class of the sources that is not generic, and test that class.")]
	[Row(
		"internal class Shape\n{\n}\n\ninternal static class Sample\n{\n\tpublic static T? Pick<T>(Shape shape)\n\t\twhere T : class => shape as T;\n}\n",
		8, "A type test, as and a cast to the type parameter T have no lowering, because Java and TypeScript erase its type argument. Test a class of the sources, or pass the test in as a delegate.")]
	public void ATypeTestNoTargetCanMakeIsRefusedOnceWithWhatToWrite(string source, int line, string text)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Problems.Should().Equal([new Problem("Sample.cs", line, "expression", text)]);
	}
}
