namespace InauguralSwim.Tests;

/// <summary>Interfaces, abstract and open classes, base constructors, overrides, base calls, type tests and casts.</summary>
public sealed partial class TranspileTests
{
	[VerifyTest]
	public void InterfacesAndInheritanceAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		var javaSamples = "src/main/java/example/swim/samples";

		// An interface is a type only in TypeScript, an abstract interface class in Dart and an interface in Java.
		ts["src/samples.ts"].Should().Contain("export type { IShape } from './samples/IShape.ts';");
		ts["src/samples/IShape.ts"].Should().Contain("export interface IShape {\n\treadonly name: string;\n\tlabel: number;\n\tarea(): number;\n\tscaled(by: number): number;\n}");
		ts["src/samples/ICornered.ts"].Should().Contain("import { type IShape } from './IShape.ts';\n\nexport interface ICornered extends IShape {");
		dart["lib/src/samples/i_shape.dart"].Should().Contain("abstract interface class IShape {\n\n\tString get name;\n\n\tint get label;\n\n\tset label(int value);\n\n\tint area();\n\n\tint scaled(int by);\n}");
		dart["lib/src/samples/i_cornered.dart"].Should().Contain("abstract interface class ICornered implements IShape {");
		java[$"{javaSamples}/IShape.java"].Should().Contain("public interface IShape {\n\tString name();\n\tint label();\n\tvoid setLabel(int value);\n\tint area();\n\tint scaled(int by);\n}");
		java[$"{javaSamples}/ICornered.java"].Should().Contain("public interface ICornered extends IShape {");

		// Abstract, open and sealed classes, with abstract members.
		ts["src/samples/Shape.ts"].Should().Contain("export abstract class Shape implements IShape {");
		ts["src/samples/Shape.ts"].Should().Contain("\tabstract area(): number;\n");
		ts["src/samples/Rect.ts"].Should().Contain("export class Rect extends Shape implements ICornered {");
		dart["lib/src/samples/shape.dart"].Should().Contain("abstract base class Shape implements IShape {");
		dart["lib/src/samples/shape.dart"].Should().Contain("\tint area();\n");
		dart["lib/src/samples/rect.dart"].Should().Contain("base class Rect extends Shape implements ICornered {");
		dart["lib/src/samples/square.dart"].Should().Contain("final class Square extends Rect {");
		java[$"{javaSamples}/Shape.java"].Should().Contain("public abstract class Shape implements IShape {");
		java[$"{javaSamples}/Shape.java"].Should().Contain("\tpublic abstract int area();\n");
		java[$"{javaSamples}/Rect.java"].Should().Contain("public class Rect extends Shape implements ICornered {");
		java[$"{javaSamples}/Square.java"].Should().Contain("public final class Square extends Rect {");

		// The call of the base's constructor, with the default of an optional parameter, and an implicit one.
		ts["src/samples/Square.ts"].Should().Contain("\tconstructor(side: number) {\n\t\tsuper(side, side, 0);\n\t}");
		dart["lib/src/samples/square.dart"].Should().Contain("\tSquare(int side) : super(side, side, 0) {\n\t}");
		java[$"{javaSamples}/Square.java"].Should().Contain("\tpublic Square(int side) {\n\t\tsuper(side, side, 0);\n\t}");
		ts["src/samples/Doubler.ts"].Should().Contain("\tconstructor(start: number) {\n\t\tsuper();\n");
		dart["lib/src/samples/doubler.dart"].Should().Contain("\tDoubler(int start) {\n");
		java[$"{javaSamples}/Doubler.java"].Should().Contain("\tpublic Doubler(int start) {\n\t\tsuper();\n");

		// Overrides, and base calls of a getter, a setter and a method.
		ts["src/samples/Square.ts"].Should().Contain("\toverride set label(value: number) {\n\t\tsuper.label = value + 1;\n\t}");
		ts["src/samples/Rect.ts"].Should().Contain("\toverride scaled(by: number): number {\n\t\treturn super.scaled(by) + 1;\n\t}");
		dart["lib/src/samples/square.dart"].Should().Contain("\t@override\n\tset label(int value) {\n\t\tsuper.label = value + 1;\n\t}");
		java[$"{javaSamples}/Square.java"].Should().Contain("\t@Override\n\tpublic void setLabel(int value) {\n\t\tsuper.setLabel(value + 1);\n\t}");
		java[$"{javaSamples}/Square.java"].Should().Contain("return super.label() * 2;");

		// An override of one overload of a virtual method has the overload's name where the target names overloads.
		ts["src/samples/Shape.ts"].Should().Contain("\tfitInt(size: number): number {");
		ts["src/samples/Shape.ts"].Should().Contain("\tfitIntInt(width: number, height: number): number {");
		ts["src/samples/Rect.ts"].Should().Contain("\toverride fitInt(size: number): number {");
		dart["lib/src/samples/circle.dart"].Should().Contain("\t@override\n\tint fitInt(int size) {");
		java[$"{javaSamples}/Rect.java"].Should().Contain("\t@Override\n\tpublic int fit(int size) {");

		// Type tests, patterns, as and casts.
		var tsShapes = ts["src/samples/Shapes.ts"];
		var dartShapes = dart["lib/src/samples/shapes.dart"];
		var javaShapes = java[$"{javaSamples}/Shapes.java"];
		tsShapes.Should().Contain("\t\tlet circle: Circle | null = null;\n\t\tif ((circle = shape instanceof Circle ? shape : null) === null) {\n\t\t\treturn -1;\n\t\t}\n\t\treturn circle!.radius;");
		dartShapes.Should().Contain("\t\tCircle? circle = null;\n\t\tif ((circle = shape is Circle ? shape as Circle : null) == null) {");
		javaShapes.Should().Contain("\t\tCircle circle = null;\n\t\tif ((circle = shape instanceof Circle ? (Circle) shape : null) == null) {");
		tsShapes.Should().Contain("return (shape instanceof Square) ? (shape as Square).width : (-2);");
		dartShapes.Should().Contain("return (shape is Square) ? (shape as Square).width : (-2);");
		javaShapes.Should().Contain("return (shape instanceof Square) ? ((Square) shape).width : (-2);");
		tsShapes.Should().Contain("return (shape as Shape).weight;");
		tsShapes.Should().Contain("return (shape instanceof Circle) && (!(shape instanceof Rect));");
	}

	[VerifyTest]
	public void MembersOfHierarchiesAndRecordsAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		var dart = result.Files["dart"];
		var java = result.Files["java"];
		var javaSamples = "src/main/java/example/swim/samples";

		// An override of a virtual getter by an auto-property is a getter over a private field, which the constructor assigns.
		ts["src/samples/Brick.ts"].Should().Contain("\tprivate _size: number = 0;\n");
		ts["src/samples/Brick.ts"].Should().Contain("\t\tthis._size = size;\n");
		ts["src/samples/Brick.ts"].Should().Contain("\toverride get size(): number {\n\t\treturn this._size;\n\t}");
		java[$"{javaSamples}/Brick.java"].Should().Contain("\t@Override\n\tpublic int size() {\n\t\treturn this._size;\n\t}");

		// The field of an override of an auto-property is numbered, so it is not its base's.
		ts["src/samples/Stone.ts"].Should().Contain("\tprivate _kind1: string = \"stone\";\n");

		// A member with a default body is abstract in the interface and the class's own where it takes the body.
		dart["lib/src/samples/i_tally.dart"].Should().Contain("\tint get weight;\n");
		ts["src/samples/Counted.ts"].Should().Contain("\tget weight(): number {\n\t\treturn (this.title.length * 10) + this.count;\n\t}");
		java[$"{javaSamples}/HeavyTally.java"].Should().Contain("\tpublic int twice(int by) {");

		// An explicit implementation that forwards to a method of its name is not written.
		ts["src/samples/Slab.ts"].Should().Contain("export abstract class Slab implements IRanked {");
		ts["src/samples/Slab.ts"].Should().Contain("\trank(seed: number): number {\n\t\treturn seed + this.size;\n\t}");

		// field is the property's field, which may be null until ??= assigns it.
		ts["src/samples/LazyText.ts"].Should().Contain("\tprivate _text: string | null = null;\n");
		dart["lib/src/samples/lazy_text.dart"].Should().Contain("\t\treturn this._text = this._text ?? this.make();\n");

		// A record's and a readonly struct's own Equals and GetHashCode are their equality.
		dart["lib/src/samples/badge.dart"].Should().Contain("\tbool operator ==(Object other) => other is Badge && equals(other);");
		dart["lib/src/samples/badge.dart"].Should().Contain("\tint get hashCode => getHashCode();");
		java[$"{javaSamples}/Stamp.java"].Should().Contain("\t\treturn other instanceof Stamp that && this.equals(that);");
		ts["src/samples/Stamp.ts"].Should().Contain("\thashCode(): number {");

		// IDisposable, IComparer<T> and IComparable<T> are not written, and a nested type's joined name is kept apart.
		ts["src/samples/Ticket.ts"].Should().Contain("export class Ticket {");
		java[$"{javaSamples}/Grade.java"].Should().Contain("public final class Grade {");
		ts.Should().ContainKey("src/samples/Crate_Lid.ts");
	}

	[VerifyTest]
	[Row("internal interface IShape\n{\n\tstatic int Make() => 1;\n}\n", "member", 3)]
	[Row("internal interface IShape\n{\n\tstatic abstract int Make();\n}\n", "member", 3)]
	[Row("internal interface IShape\n{\n\tint Area();\n}\n\ninternal sealed class Dot : IShape\n{\n\tint IShape.Area() => 0;\n}\n", "member", 8)]
	[Row("internal interface IShape\n{\n\tint Size { get; }\n}\n\ninternal sealed record Dot(int Size) : IShape;\n", "member", 6)]
	[Row("internal class Base\n{\n\tpublic int Size() => 1;\n}\n\ninternal sealed class Derived : Base\n{\n\tpublic new int Size() => 2;\n}\n", "member", 8)]
	[Row("internal class Base\n{\n\tprivate readonly int _count = 1;\n\n\tpublic int Count() => _count;\n}\n\ninternal sealed class Derived : Base\n{\n\tprivate readonly int _count = 2;\n\n\tpublic int More() => _count;\n}\n", "member", 10)]
	[Row("internal class Base\n{\n\tpublic int Size() => 1;\n}\n\ninternal sealed class Derived : Base\n{\n\tpublic int size;\n}\n", "member", 8)]
	[Row("internal class Base\n{\n\tprivate int _size;\n\n\tpublic virtual int Size { get; set; }\n\n\tpublic int Read() => _size;\n}\n", "member", 5)]
	[Row("internal class Base\n{\n\tpublic virtual int Size { get; set; }\n}\n\ninternal sealed class Derived : Base\n{\n\tprivate int _size;\n\n\tpublic int Read() => _size;\n}\n", "member", 8)]
	[Row("internal class Base\n{\n\tprivate int _size;\n\n\tpublic virtual int Size\n\t{\n\t\tget => _size;\n\t\tset => _size = value;\n\t}\n}\n\ninternal sealed class Derived : Base\n{\n\tpublic override int Size => 2;\n}\n", "member", 14)]
	[Row("internal abstract class Base\n{\n\tprotected Base()\n\t{\n\t\tSize = Area();\n\t}\n\n\tpublic int Size { get; }\n\n\tpublic abstract int Area();\n}\n", "member", 5)]
	[Row("internal abstract class Base\n{\n\tpublic abstract int Area();\n}\n\ninternal abstract class Middle : Base\n{\n\tpublic abstract override int Area();\n}\n", "member", 8)]
	[Row("internal sealed class Failure : InvalidOperationException\n{\n}\n", "type", 1)]
	[Row("internal class Box<T>\n{\n}\n\ninternal sealed class IntBox : Box<int>\n{\n}\n", "type", 5)]
	[Row("internal class Base\n{\n\t[InauguralSwim.TargetName(\"other\")]\n\tpublic virtual int Size() => 1;\n}\n", "target-name", 3)]
	[Row("internal class Base\n{\n\t[InauguralSwim.DotNetOnly]\n\tpublic virtual int Size() => 1;\n}\n", "dotnet-only", 3)]
	[Row("internal class Box\n{\n}\n\ninternal sealed class Tin : Box\n{\n}\n\ninternal static class Sample\n{\n\tpublic static int Count(Box[] boxes)\n\t{\n\t\tvar at = 0;\n\t\twhile ((boxes[at++] as Tin) != null)\n\t\t{\n\t\t}\n\n\t\treturn at;\n\t}\n}\n", "expression", 14)]
	public void AConstructOfInheritanceOutsideTheSubsetIsRefusedInItsFile(string source, string rule, int line)
	{
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == line && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>A construct of inheritance that one target cannot write is refused only when that target is listed.</summary>
	[VerifyTest]
	[Row(
		"internal class Base\n{\n\tpublic Base(int size = 1)\n\t{\n\t}\n\n\tpublic Base(string name)\n\t{\n\t}\n}\n\ninternal sealed class Derived : Base\n{\n}\n",
		"ts", 12, "overload", "Derived declares no constructor and extends Base, whose constructors TypeScript and Dart name and which has none without parameters. Declare a constructor that calls one of them.")]
	public void AConstructOfInheritanceOneTargetCannotWriteIsRefusedOnlyForThatTarget(string source, string target, int line, string rule, string text) =>
		AConstructOneTargetCannotWriteIsRefusedOnlyForThatTarget(source, target, line, rule, text);

	/// <summary>
	/// TypeScript writes a class whose base names it in its base's file, after the base and after the class it extends, and
	/// every file imports it from there. Dart and Java write it in a file of its own.
	/// </summary>
	[VerifyTest]
	public void TypeScriptWritesAClassThatItsBaseNamesInTheFileOfItsBase()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal sealed class Speck : Dot
			{
			}

			internal abstract class Shape
			{
				public static Shape Unit() => new Dot();
			}

			internal class Dot : Shape
			{
				public Dot Smaller() => new Speck();
			}

			internal sealed class Line : Shape
			{
			}

			internal static class Sample
			{
				public static Shape Pick(bool dot) => dot ? new Dot().Smaller() : new Line();
			}

			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts.Keys.Should().NotContain("code/Dot.ts");
		ts.Keys.Should().NotContain("code/Speck.ts");
		var shape = ts["code/Shape.ts"];
		shape.Should().Contain("export abstract class Shape {");
		(shape.IndexOf("class Shape ", StringComparison.Ordinal) < shape.IndexOf("class Dot extends Shape", StringComparison.Ordinal)).Should().BeTrue();
		(shape.IndexOf("class Dot extends Shape", StringComparison.Ordinal) < shape.IndexOf("class Speck extends Dot", StringComparison.Ordinal)).Should().BeTrue();
		shape.Should().NotContain("import");
		ts["code.ts"].Should().Contain("export { Shape, Dot, Speck } from './code/Shape.ts';");
		ts["code.ts"].Should().Contain("export { Line } from './code/Line.ts';");
		ts["code/Line.ts"].Should().Contain("import { Shape } from './Shape.ts';");
		ts["code/Sample.ts"].Should().Contain("import { Dot } from './Shape.ts';");
		ts["code/Sample.ts"].Should().Contain("import { Line } from './Line.ts';");
		result.Files["dart"].Keys.Should().Contain("code/dot.dart");
		result.Files["java"].Keys.Should().Contain("swim/code/Speck.java");
	}

	/// <summary>
	/// A class with several constructors extends a class and is extended: TypeScript calls a base's named constructor as
	/// the base's method, and Dart as the base's named constructor, or redirects to another of the type.
	/// </summary>
	[VerifyTest]
	public void ANamedConstructorCallsItsBasesByName()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal class Tint
			{
				public Tint(int ink)
				{
					Ink = ink;
				}

				public int Ink { get; }
			}

			internal class Named : Tint
			{
				public Named(string name)
					: this(name, name.Length)
				{
				}

				public Named(string name, int ink)
					: base(ink)
				{
					Name = name;
				}

				public string Name { get; }
			}

			internal sealed class Deep : Named
			{
				public Deep(string name, int ink)
					: base(name, ink + 1)
				{
				}
			}

			internal static class Sample
			{
				public static int Run() => new Deep("a", 2).Ink + new Named("b").Ink + new Tint(3).Ink;
			}

			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts["code/Tint.ts"].Should().Contain("\tofInt(ink: number): Tint {");
		ts["code/Named.ts"].Should().Contain("\tofStringInt(name: string, ink: number): Named {\n\t\tsuper.ofInt(ink);\n");
		ts["code/Named.ts"].Should().Contain("\t\tthis.ofStringInt(name, name.length);\n");
		ts["code/Deep.ts"].Should().Contain("\tconstructor(name: string, ink: number) {\n\t\tsuper();\n\t\tsuper.ofStringInt(name, ink + 1);\n");
		ts["code/Sample.ts"].Should().Contain("((new Deep(\"a\", 2)).ink + (new Named().ofString(\"b\")).ink) + (new Tint().ofInt(3)).ink");
		var dart = result.Files["dart"];
		dart["code/named.dart"].Should().Contain("\tNamed.ofString(String name) : this.ofStringInt(name, name.length);\n");
		dart["code/named.dart"].Should().Contain("\tNamed.ofStringInt(String name, int ink) : super.ofInt(ink) {");
		dart["code/deep.dart"].Should().Contain("\tDeep(String name, int ink) : super.ofStringInt(name, ink + 1)");
		dart["code/sample.dart"].Should().Contain("((Deep(\"a\", 2)).ink + (Named.ofString(\"b\")).ink) + (Tint.ofInt(3)).ink");
		result.Files["java"]["swim/code/Named.java"].Should().Contain("\t\tsuper(ink);\n");
	}

	/// <summary>
	/// TypeScript erases an interface, so a class that implements one that a type test names has a getter, which the test
	/// reads. A class that extends such a class has it from that class. Dart and Java test the interface.
	/// </summary>
	[VerifyTest]
	public void TypeScriptTestsAnInterfaceByAGetterOfTheClassesThatImplementIt()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal interface IShape
			{
				int Area();
			}

			internal interface IRound : IShape
			{
			}

			internal interface IPlain
			{
			}

			internal class Dot : IRound, IPlain
			{
				public int Area() => 1;
			}

			internal sealed class Speck : Dot
			{
			}

			internal static class Sample
			{
				public static int Area(object thing) => thing is IShape shape ? shape.Area() : 0;

				public static IRound? Round(object thing) => thing as IRound;
			}

			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"];
		ts["code/Dot.ts"].Should().Contain("\tget isIRound(): boolean {\n\t\treturn true;\n\t}");
		ts["code/Dot.ts"].Should().Contain("\tget isIShape(): boolean {");
		ts["code/Dot.ts"].Should().NotContain("isIPlain");
		ts["code/Speck.ts"].Should().NotContain("isIShape");
		ts["code/Sample.ts"].Should().Contain("(thing as unknown as { readonly isIShape?: boolean } | null)?.isIShape === true");
		ts["code/Sample.ts"].Should().Contain("(thing as unknown as { readonly isIRound?: boolean } | null)?.isIRound === true ? thing as unknown as IRound : null");
		result.Files["dart"]["code/dot.dart"].Should().NotContain("isIShape");
		result.Files["dart"]["code/sample.dart"].Should().Contain("thing is IRound ? thing as IRound : null");
		result.Files["java"]["swim/code/Dot.java"].Should().NotContain("isIShape");
	}
}
