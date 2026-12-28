namespace InauguralSwim.Tests;

/// <summary>What of Encoding, Ascii and Rune the features utf8_encoding, ascii and rune do not replace, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// A member of Encoding, UTF8Encoding, Ascii or Rune that the features do not declare is refused, and so are a static
	/// field of an encoding, a conversion to a Rune and a Rune in a string.
	/// </summary>
	[VerifyTest]
	[Row("public static byte[] Bytes(string text) => System.Text.Encoding.Latin1.GetBytes(text);", "member")]
	[Row("public static int Count(byte[] bytes) => System.Text.Encoding.UTF8.GetCharCount(bytes);", "call")]
	[Row("public static char[] Chars(byte[] bytes) => System.Text.Encoding.UTF8.GetChars(bytes);", "call")]
	[Row("private static readonly System.Text.Encoding Strict = new System.Text.UTF8Encoding(false, true);", "static-state")]
	[Row("public static bool Same(System.ReadOnlySpan<byte> a, System.ReadOnlySpan<char> b) => System.Text.Ascii.Equals(a, b);", "call")]
	[Row("public static int Code(char c) => ((System.Text.Rune)c).Value;", "expression")]
	[Row("public static string Text(System.Text.Rune rune) => $\"{rune}\";", "expression")]
	[Row("public static int Count(string text) => text.EnumerateRunes().GetEnumerator().Current.Value;", "type")]
	public void AnEncodingAsciiOrRuneMemberTheFeaturesDoNotReplaceIsRefusedAtItsLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// GetString, GetBytes and GetByteCount of Encoding.UTF8 call the feature encoding_utf8 in every target, a span over a
	/// string as the string, its offset and its length, and a UTF8Encoding made to throw calls its class of utf8_encoding.
	/// </summary>
	[VerifyTest]
	public void EncodingUtf8ConvertsThroughTheTargetsOwnCodec()
	{
		var result = Transpile([new SourceFile("Sample.cs", """
			internal static class Sample
			{
				public static string Text(System.ReadOnlySpan<byte> bytes) => System.Text.Encoding.UTF8.GetString(bytes);

				public static int Write(string text, byte[] into) => System.Text.Encoding.UTF8.GetBytes(text.AsSpan(1), into) + System.Text.Encoding.UTF8.GetByteCount(text);

				public static string Strict(byte[] bytes) => new System.Text.UTF8Encoding(false, true).GetString(bytes);
			}

			""")]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		ts.Should().Contain("import { utf8ByteCount, utf8Decode, utf8EncodeInto } from '../runtime/encoding_utf8.ts';");
		foreach (var file in new[] { ts, dart })
		{
			file.Should().Contain("return utf8Decode(bytes_a, bytes_o, bytes_n);");
			file.Should().Contain("return (utf8EncodeInto(text, 1, text.length - 1, into, 0, into.length)) + (utf8ByteCount(text));");
			file.Should().Contain(".getStringByteArray(bytes);");
		}

		result.Files["dart"]["code.dart"].Should().Contain("import 'runtime/encoding_utf8.dart';");
		java.Should().Contain("import swim.runtime.EncodingUtf8;");
		java.Should().Contain("return EncodingUtf8.decode(bytes_a, bytes_o, bytes_n);");
		java.Should().Contain("return (EncodingUtf8.encodeInto(text, 1, text.length() - 1, into, 0, into.length)) + (EncodingUtf8.byteCount(text));");
		java.Should().Contain("return (new Utf8Encoding(false, true)).getString(bytes);");
	}
}
