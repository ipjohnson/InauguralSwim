namespace InauguralSwim.Tests;

/// <summary>Holds what docs/subset/units.md gives for a static method that only the sources call, and for the value of a static field.</summary>
public sealed partial class TranspileTests
{
	private const string StaticMethodsSource = """
		using System;

		public static class Scale
		{
			private static readonly int[] Weights = [3, 1, 4];

			private static int First => Weights[0];

			private static int Weigh(int at) => at < 0 ? First : Weights[at] + Weigh(at - 1);

			internal static T Pick<T>(bool first, T one, T other) => first ? one : other;

			public static int Total(int at) => Weigh(at) + Pick(true, 1, 2);
		}

		internal static class Reader
		{
			private static int Apply(Func<int, int> step) => step(1);

			internal static int Read() => Apply(Scale.Total) + Apply(Steps.Next) + Scale.Pick(false, 1, 2);
		}

		internal static class Steps
		{
			internal static int Next(int value) => value + 1;
		}
		""";

	[VerifyTest]
	public void TypeScriptWritesAStaticMethodThatOnlyTheSourcesCallAsAFunction()
	{
		var result = Transpile([new SourceFile("Sample.cs", StaticMethodsSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var scale = result.Files["ts"]["code/Scale.ts"];
		scale.Should().Contain("\n/** @internal */\nexport function Scale$weigh(at: number): number {\n");
		scale.Should().Contain("\n/** @internal */\nexport function Scale$pick<T>(first: boolean, one: T, other: T): T {\n");
		scale.Should().Contain("\n/** @internal */\nexport function Scale$first(): number {\n");
		scale.Should().Contain("Scale.Weights[at] + Scale$weigh(at - 1)");
		scale.Should().Contain("\t/** @internal */\n\tstatic readonly Weights: ", "a function may not read a private member");
		scale.Should().Contain("\tstatic total(at: number): number {\n", "a public method is the package's API");

		var reader = result.Files["ts"]["code/Reader.ts"];
		reader.Should().Contain("import { Scale$pick } from './Scale.ts';\n");
		reader.Should().Contain("import { Steps$next } from './Steps.ts';\n");
		reader.Should().Contain("Reader$apply(Scale.total)");
		reader.Should().Contain("Reader$apply(Steps$next)");
		reader.Should().Contain("\tstatic read(): number {\n", "no type names Reader, so only code written by hand can call it");

		result.Files["dart"]["code/scale.dart"].Should().Contain("\tstatic int weigh(int at)");
		result.Files["java"]["swim/code/Scale.java"].Should().Contain("\tprivate static int weigh(int at)");
	}

	/// <summary>TypeScript makes a static field's value while it defines the class, so what the value calls may not read the class from outside it.</summary>
	[VerifyTest]
	public void AMethodThatAStaticFieldsValueMayReachStaysInTheClassItNames()
	{
		var source = """
			internal static class Table
			{
				private static readonly int[] Steps = [1, 2];

				private static readonly int[] Squares = Make(4);

				private static int[] Make(int count) => [Near(count), Product(count, count)];

				private static int Near(int value) => value + Steps[0];

				private static int Product(int one, int other) => one * other;

				public static int At(int index) => Squares[index];
			}
			""";

		var result = Transpile([new SourceFile("Table.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Table.ts"];
		ts.Should().Contain("\tprivate static near(value: number): number {\n", "it reads a field of the class");
		ts.Should().Contain("\tprivate static make(count: number): ", "it calls a method that stays");
		ts.Should().Contain("\nexport function Table$product(one: number, other: number): number {\n");
	}

	/// <summary>A bundler keeps a class whose static field's value runs code, unless the code is marked as pure.</summary>
	[VerifyTest]
	public void TypeScriptMarksTheValueOfAStaticFieldThatRunsCodeAsPure()
	{
		var source = """
			internal sealed class Part
			{
				public static readonly Part Instance = new();

				public static readonly Part Wide = new(Instance.Size + 1);

				public const int Plain = 3;

				public static readonly int[] Sizes = [1, 2];

				public int Size { get; }

				private Part(int size = 1) => Size = size;
			}
			""";

		var result = Transpile([new SourceFile("Part.cs", source)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Part.ts"];
		ts.Should().Contain("\tstatic readonly Instance: Part = (/* @__PURE__ */ new Part(1));\n");
		ts.Should().Contain("\tstatic readonly Wide: Part = (/* @__PURE__ */ (() => new Part(Part.Instance.size + 1))());\n");
		ts.Should().Contain("\tstatic readonly Sizes: Int32Array = (/* @__PURE__ */ new Int32Array([1, 2]));\n");
	}

	[VerifyTest]
	public void StaticMethodsAreFunctionsOnlyForATargetThatDoesNotTrimStaticMembers()
	{
		var functions = Pass.All.OfType<StaticMethodsAsFunctions>().Single();

		foreach (var target in Target.All)
			functions.Selects(target.Profile).Should().Be(target.Name == "ts", target.Name);
	}
}
