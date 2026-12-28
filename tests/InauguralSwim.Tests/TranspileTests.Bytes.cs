namespace InauguralSwim.Tests;

/// <summary>Arrays of bytes, which are TypeScript's Uint8Array and Dart's Uint8List, and UTF-8 literals, which are made once.</summary>
public sealed partial class TranspileTests
{
	private const string BytesSource = """
		internal static class Sample
		{
			public static int Tags(System.ReadOnlySpan<byte> text) => text.IndexOf("<a"u8) + text.IndexOf("<a"u8) + text.IndexOf("</a>"u8);

			public static byte[] Made(int count) => new byte[count];

			public static int Copies(byte[] source, byte[] target)
			{
				System.Array.Copy(source, 1, target, 2, 3);
				System.Span<byte> scratch = stackalloc byte[4];
				scratch[0] = source[0];
				System.ReadOnlySpan<byte> none = default;
				return scratch[0] + none.Length + System.Array.Empty<byte>().Length;
			}
		}

		internal class Base
		{
			public virtual bool Opens(System.ReadOnlySpan<byte> text) => text.StartsWith("<"u8);
		}

		internal sealed class Derived : Base
		{
			public override bool Opens(System.ReadOnlySpan<byte> text) => text.StartsWith("<"u8) || text.StartsWith("</"u8);
		}

		""";

	/// <summary>
	/// A UTF-8 literal is a private static readonly field of its type, which the literals of one text share, in every
	/// target, and a byte array is a Uint8Array in TypeScript, a Uint8List in Dart and an array of ints in Java. Dart copies
	/// bytes with setRange, takes a stackalloc of bytes from the arena's run of bytes and has an empty array of bytes. A
	/// derived class names its fields apart from its base's, which TypeScript requires of a private static field.
	/// </summary>
	[VerifyTest]
	public void AUtf8LiteralIsAStaticFieldOfItsTypeAndAByteArrayIsTheTargetsOwn()
	{
		var result = Transpile([new SourceFile("Sample.cs", BytesSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("private static readonly U8_1: Uint8Array = new Uint8Array([60, 97]);");
		ts.Should().Contain("private static readonly U8_2: Uint8Array = new Uint8Array([60, 47, 97, 62]);");
		ts.Should().NotContain("U8_3");
		ts.Should().Contain("return new Uint8Array(count);");
		dart.Should().Contain("static final Uint8List U8_1 = Uint8List.fromList([60, 97]);");
		dart.Should().Contain("return Uint8List(count);");
		dart.Should().Contain("static int copies(Uint8List source, Uint8List target) {");
		dart.Should().Contain("target.setRange(2, 2 + 3, source, 1);");
		dart.Should().Contain("Uint8List scratch_a = stack.u8;");
		dart.Should().Contain("stack.freeU8(scratch_ma, scratch_mo);");
		dart.Should().Contain("Uint8List none_a = emptyU8;");
		dart.Should().NotContain("Int32List");
		java.Should().Contain("private static final int[] U8_1 = new int[] {60, 97};");
		java.Should().Contain("return new int[count];");
		foreach (var file in new[] { ts, dart, java })
			file.Should().Contain("Sample.U8_1, 0, 2");
		result.Files["ts"]["code/Base.ts"].Should().Contain("private static readonly U8_1: Uint8Array = new Uint8Array([60]);");
		var derived = result.Files["ts"]["code/Derived.ts"];
		derived.Should().Contain("private static readonly U8_1_1: Uint8Array = new Uint8Array([60]);");
		derived.Should().Contain("private static readonly U8_1_2: Uint8Array = new Uint8Array([60, 47]);");
		derived.Should().NotContain(" U8_1:");
	}
}
