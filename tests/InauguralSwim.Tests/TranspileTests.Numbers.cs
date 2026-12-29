namespace InauguralSwim.Tests;

/// <summary>
/// The members of numbers and enums that call a feature of C#: Parse and TryParse of an int or a uint with a style or of
/// a span, TryFormat, ToString of an int with a format, Math.Round with digits and a mode, PopCount, double.IsInteger,
/// double.IsNegative, double.Equals, Convert.FromBase64String, an out uint, the text and hash of an enum, ushort.Parse,
/// CompareTo of a uint and a bool, checked arithmetic, a cast to float and == of nullable values.
/// </summary>
public sealed partial class TranspileTests
{
	private const string NumberSource = """
		using System.Globalization;
		using System.Numerics;

		internal enum Shade
		{
			Light = 1,
			Dark = 2,
		}

		[Flags]
		internal enum Edge
		{
			Top = 1,
			Left = 2,
		}

		internal sealed class Holder
		{
			public Shade Shade { get; set; }
		}

		internal static class Sample
		{
			public static bool Nth(string text, out int value) => int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);

			public static int Index(string id) => int.Parse(id.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture);

			public static bool Code(string digits, bool hex, out int value) =>
				int.TryParse(digits, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out value);

			public static bool Color(string text, out uint bits) => uint.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out bits);

			public static bool Write(long value, Span<char> room, out int written) => value.TryFormat(room, out written, provider: CultureInfo.InvariantCulture);

			public static string Hex(int value) => value.ToString("x2", CultureInfo.InvariantCulture);

			public static double Away(double value) => Math.Round(value, 3, MidpointRounding.AwayFromZero);

			public static double Cents(double value) => Math.Round(value, 2);

			public static int Bits(int format) => BitOperations.PopCount((uint)format & 0xFF);

			public static bool Whole(double value) => double.IsInteger(value);

			public static bool Same(double a, double b) => a.Equals(b);

			public static byte[] Bytes(string text) => Convert.FromBase64String(text);

			public static string Name(Shade shade) => shade.ToString();

			public static int Hash(Shade shade) => shade.GetHashCode();

			public static string Edges(Edge edge) => edge.ToString();

			public static string Held(Holder holder) => $"a {holder.Shade} b";

			public static string Dark() => $"{Shade.Dark}";

			public static bool Negative(double value) => double.IsNegative(value);

			public static int Order(uint a, uint b) => a.CompareTo(b);

			public static int Truth(bool a, bool b) => a.CompareTo(b);

			public static int Escape(string text) => ushort.Parse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);

			public static int Sum(int a, int b) => checked(a + b * 2);

			public static double Rounded(double value) => (double)(float)value;

			public static char Digit(long value) => (char)('0' + (value % 10));

			public static bool IsDark(Shade? shade) => shade == Shade.Dark;

			public static bool Differ(int? a, int? b) => a != b;
		}

		""";

	/// <summary>Each member calls its feature of C# in every target, and an out uint is in an array of its type.</summary>
	[VerifyTest]
	public void TheMembersOfNumbersCallTheirFeaturesOfCSharp()
	{
		var result = Transpile([new SourceFile("Sample.cs", NumberSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["code/Sample.ts"];
		var dart = result.Files["dart"]["code/sample.dart"];
		var java = result.Files["java"]["swim/code/Sample.java"];
		foreach (var feature in new[] { "int_parse", "number_format", "math_round", "bit_count", "double_tests", "base64", "enum_text", "checked_math" })
		{
			result.Files["ts"].Keys.Should().Contain($"runtime/{feature}.ts");
			result.Files["dart"].Keys.Should().Contain($"runtime/{feature}.dart");
		}

		ts.Should().Contain("return (shade === 1) ? \"Light\" : ((shade === 2) ? \"Dark\" : NumberFormat.toDecimal(shade, 0));");
		ts.Should().Contain("static hash(shade: number): number {\n\t\treturn shade;");
		ts.Should().Contain("return EnumText.flags(edge, new Int32Array([1, 2]), [\"Top\", \"Left\"]);");
		ts.Should().Contain("return `a ${EnumText.name(holder.shade, new Int32Array([1, 2]), [\"Light\", \"Dark\"])} b`;");
		ts.Should().Contain("return `Dark`;");
		ts.Should().Contain("return DoubleTests.isNegative(value);");
		ts.Should().Contain("return Math.sign(a - b);");
		ts.Should().Contain("return Number(a) - Number(b);");
		ts.Should().Contain("return IntParse.parseUShortOnText(text, 1, text.length - 1, 512);");
		ts.Should().Contain("return CheckedMath.addIntInt(a, CheckedMath.multiply(b, 2));");
		ts.Should().Contain("return Math.fround(value);");
		ts.Should().Contain("return (shade !== null) && (shade! === 2);");
		ts.Should().Contain("return (a === null) ? (b !== null) : ((b === null) || (a! !== b!));");
		ts.Should().Contain("static color(text: string, bits: (number)[]): boolean {\n\t\treturn IntParse.tryParseUIntStringIntOutUInt(text, 512, bits);");
		ts.Should().Contain("return IntParse.parseOnText(id, 4, id.length - 4, 0);");
		ts.Should().Contain("return NumberFormat.tryFormatLongCharSpanOutInt(value, room_a, room_o, room_n, written);");
		ts.Should().Contain("return MathRound.roundIn(value, 3, 1);");
		ts.Should().Contain("return IntParse.tryParseStringIntOutInt(digits, hex ? 512 : 0, value);");
		ts.Should().Contain("return MathRound.roundDoubleInt(value, 2);");
		dart.Should().Contain("return (shade == 1) ? \"Light\" : ((shade == 2) ? \"Dark\" : NumberFormat.toDecimal(shade, 0));");
		dart.Should().Contain("static bool color(String text, List<int> bits) {");
		dart.Should().Contain("return floatRound(value);");
		dart.Should().Contain("return (a ? 1 : 0) - (b ? 1 : 0);");
		dart.Should().Contain("return a.compareTo(b);");
		result.Files["dart"].Keys.Should().Contain("runtime/float_round.dart");
		java.Should().Contain("public static boolean color(String text, Integer[] bits) {\n\t\treturn IntParse.tryParseUInt(text, 512, bits);");
		java.Should().Contain("return MathRound.roundIn(value, 3, 1);");
		java.Should().Contain("return (double) (float) value;");
		java.Should().Contain("return Boolean.compare(a, b);");
		java.Should().Contain("return Integer.compareUnsigned(a, b);");
		java.Should().Contain("return (shade != null) && (shade.intValue() == 2);");
		java.Should().Contain("return (shade == 1) ? \"Light\" : ((shade == 2) ? \"Dark\" : NumberFormat.toDecimal(shade, 0));");
		result.Files["java"].Keys.Should().Contain("swim/runtime/MathRound.java");
	}

	/// <summary>
	/// A long below 2^53 is written from a number in TypeScript, and each long from itself in Dart and Java, whose limit is
	/// 0. GetMaxByteCount has no bigint in TypeScript.
	/// </summary>
	[VerifyTest]
	public void ALongThatADoubleHoldsIsFormattedWithoutBigIntArithmeticInTypeScript()
	{
		var result = Transpile(
		[
			new SourceFile("Sample.cs", """
				using System;
				using System.Text;

				namespace Code;

				internal static class Sample
				{
					public static bool Write(long value, Span<char> room, out int written) => value.TryFormat(room, out written);

					public static int Most(Encoding encoding, int count) => encoding.GetMaxByteCount(count);
				}

				"""),
		]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["runtime/number_format.ts"].Should().Contain("if ((value < 9007199254740992n) && (value > (-9007199254740992n))) {\n\t\t\treturn NumberFormat.tryFormatExact(Number(value), ");
		result.Files["ts"]["runtime/utf8_encoding.ts"].Should().NotContain("BigInt");
		result.Files["dart"]["runtime/number_format.dart"].Should().Contain("if ((value < 0) && (value > (-0))) {");
		result.Files["java"]["swim/runtime/NumberFormat.java"].Should().Contain("if ((value < 0L) && (value > (-0L))) {");
	}

	/// <summary>A member of a number or an enum outside what the subset takes is refused at its line with its rule.</summary>
	[VerifyTest]
	[RowSource(nameof(RefusedNumberMembers))]
	public void AMemberOfANumberOrAnEnumOutsideTheSubsetIsRefused(string member, string rule)
	{
		var source = $"using System.Globalization;\n\n[Flags]\ninternal enum Set {{ A = 1, B = 2 }}\ninternal enum Twice {{ A, B = 0 }}\ninternal enum Wide : long {{ A }}\n\ninternal static class Sample\n{{\n{member}\n}}\n";
		var result = Transpile([new SourceFile("Sample.cs", source)]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem is { File: "Sample.cs", Line: 10 } && problem.Rule == rule).Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Member, string Rule)[] RefusedNumberMembers =
	[
		("\tpublic static int Of(string text) => int.Parse(text, NumberStyles.AllowThousands, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static int Of(string text, NumberStyles style) => int.Parse(text, style, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static uint Of(string text) => uint.Parse(text, NumberStyles.AllowHexSpecifier | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static int Of(string text) => int.Parse(text, NumberStyles.Integer, CultureInfo.CurrentCulture);", "culture"),
		("\tpublic static int Of(ReadOnlySpan<byte> text) => int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static bool Of(string text, out int value) => int.TryParse(provider: CultureInfo.InvariantCulture, s: text, style: NumberStyles.None, result: out value);", "call"),
		("\tpublic static bool Of(int value, Span<char> text, out int written) => value.TryFormat(text, out written, \"x\", CultureInfo.InvariantCulture);", "format"),
		("\tpublic static bool Of(int value, Span<byte> text, out int written) => value.TryFormat(text, out written, default, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static string Of(int value) => value.ToString(\"N0\", CultureInfo.InvariantCulture);", "format"),
		("\tpublic static string Of(int value, string format) => value.ToString(format, CultureInfo.InvariantCulture);", "format"),
		("\tpublic static double Of(double value, MidpointRounding mode) => Math.Round(value, mode);", "call"),
		("\tpublic static string Of(Twice twice) => twice.ToString();", "call"),
		("\tpublic static string Of(Twice twice) => $\"{twice}\";", "expression"),
		("\tpublic static string Of(Wide wide) => $\"{wide}\";", "expression"),
		("\tpublic static string Of(StringComparison comparison) => $\"{comparison}\";", "expression"),
		("\tpublic static int Of(double value) => (int)(float)value;", "expression"),
		("\tpublic static T Of<T>(object value) where T : class => (T)value;", "expression"),
		("\tpublic static string Of(object value) => value.GetType().Name;", "type"),
		("\tpublic static long Of(long a, long b) => checked(a * b);", "expression"),
		("\tpublic static int Of(long a) => checked((int)a);", "expression"),
		("\tpublic static int Of(int a) => checked(-a);", "expression"),
		("\tpublic static int Of(int a) { checked { return a + 1; } }", "statement"),
		("\tpublic static object Of() => 1;", "object"),
		("\tpublic static ushort Of(string text) => ushort.Parse(text, NumberStyles.AllowThousands, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static int Of(Wide wide) => wide.GetHashCode();", "call"),
		("\tpublic static string Of(Set set) => set.ToString(\"G\");", "call"),
		("\tpublic static decimal Of(string text) => decimal.Parse(text, NumberStyles.Number, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static decimal Of(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);", "call"),
		("\tpublic static decimal Of(string text) => decimal.Parse(text);", "culture"),
		("\tpublic static decimal Of(string text) => decimal.Parse(text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture);", "culture"),
		("\tpublic static decimal Of(decimal value, MidpointRounding mode) => decimal.Round(value, mode);", "call"),
		("\tpublic static string Of(decimal value) => value.ToString(\"F2\", CultureInfo.InvariantCulture);", "format"),
		("\tpublic static int Of(decimal value) => value.GetHashCode();", "call"),
		("\tpublic static decimal Of(decimal value) => decimal.Max(value, 1m);", "call"),
		("\tpublic static decimal Of(decimal value) => value % 2m;", "expression"),
		("\tpublic static double Of(decimal value) => (double)value;", "expression"),
		("\tpublic static decimal Of(double value) => (decimal)value;", "expression"),
		("\tpublic static decimal Of(decimal value) => ++value;", "expression"),
		("\tpublic static bool Of(decimal? value) => value < 1m;", "nullable"),
		("\tpublic static string Of(decimal value) => \"x\" + value;", "format"),
		("\tpublic static decimal Of(ulong value) => value;", "expression"),
		("\tpublic static System.Numerics.BigInteger Of(System.Numerics.BigInteger value) => ++value;", "expression"),
		("\tpublic static System.Numerics.BigInteger Of(System.Numerics.BigInteger a) => System.Numerics.BigInteger.DivRem(a, 3).Quotient;", "call"),
		("\tpublic static System.Numerics.BigInteger[] Of() => new System.Numerics.BigInteger[2];", "type"),
		("\tpublic static ulong[] Of() => new ulong[2];", "type"),
		("\tpublic static string Of(System.Numerics.BigInteger value) => value.ToString(\"X\");", "culture"),
	];
}
