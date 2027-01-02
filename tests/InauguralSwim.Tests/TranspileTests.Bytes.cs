namespace InauguralSwim.Tests;

/// <summary>Arrays of bytes, which are TypeScript's Uint8Array, Dart's Uint8List and Java's byte[], and UTF-8 literals, which are made once.</summary>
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
	/// target, and a byte array is a Uint8Array in TypeScript, a Uint8List in Dart and a byte[] in Java. Dart copies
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
		ts.Should().Contain("private static readonly U8_1: Uint8Array = (/* @__PURE__ */ new Uint8Array([60, 97]));");
		ts.Should().Contain("private static readonly U8_2: Uint8Array = (/* @__PURE__ */ new Uint8Array([60, 47, 97, 62]));");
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
		java.Should().Contain("private static final byte[] U8_1 = new byte[] {60, 97};");
		java.Should().Contain("return new byte[count];");
		java.Should().Contain("System.arraycopy(source, 1, target, 2, 3);");
		java.Should().Contain("byte[] none_a = ArrayEmpty.EMPTY_U8;");
		java.Should().NotContain("int[]");
		foreach (var file in new[] { ts, dart, java })
			file.Should().Contain("Sample.U8_1, 0, 2");
		result.Files["ts"]["code/Base.ts"].Should().Contain("private static readonly U8_1: Uint8Array = (/* @__PURE__ */ new Uint8Array([60]));");
		var derived = result.Files["ts"]["code/Derived.ts"];
		derived.Should().Contain("private static readonly U8_1_1: Uint8Array = (/* @__PURE__ */ new Uint8Array([60]));");
		derived.Should().Contain("private static readonly U8_1_2: Uint8Array = (/* @__PURE__ */ new Uint8Array([60, 47]));");
		derived.Should().NotContain(" U8_1:");
	}

	private const string SignedBytesSource = """
		internal static class Sample
		{
			public static int Write(byte[] bytes, int value)
			{
				bytes[0] = 200;
				bytes[1] = 100;
				bytes[2] = unchecked((byte)value);
				bytes[3] = bytes[0];
				bytes[4] += 3;
				int chained = bytes[5] = 255;
				byte[] made = [1, 128, bytes[0]];
				System.Array.Fill(made, (byte)7);
				return chained + bytes[0] + made[1];
			}
		}

		""";

	/// <summary>
	/// Java's byte is signed, so the pass bytes-as-signed masks each read of an element of a byte[] with &amp; 0xFF and
	/// casts each write to the byte, but a constant Java narrows, an element copied from another and an assignment that is
	/// a statement. TypeScript's Uint8Array holds C#'s bytes, so it reads and writes them as they stand.
	/// </summary>
	[VerifyTest]
	public void JavaMasksEachReadOfAByteAndCastsEachWrite()
	{
		var result = Transpile([new SourceFile("Sample.cs", SignedBytesSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("bytes[0] = (byte) 200;");
		java.Should().Contain("bytes[1] = 100;");
		java.Should().Contain("bytes[2] = (byte) value;");
		java.Should().Contain("bytes[3] = bytes[0];");
		java.Should().Contain("bytes[4] = (byte) ((bytes[4] & 0xFF) + 3);");
		java.Should().Contain("int chained = (bytes[5] = (byte) 255) & 0xFF;");
		java.Should().Contain("byte[] made = new byte[] {1, (byte) 128, bytes[0]};");
		java.Should().Contain("java.util.Arrays.fill(made, (byte) 7);");
		java.Should().Contain("return (chained + (bytes[0] & 0xFF)) + (made[1] & 0xFF);");
		var ts = result.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("bytes[0] = 200;");
		ts.Should().Contain("bytes[3] = bytes[0];");
		ts.Should().NotContain("0xFF) + 3");
	}
}
