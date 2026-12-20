using System.Globalization;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the feature js_math, JsMath of InauguralSwim.Portable, to V8's results: Node 22's, V8 12.4 on macOS arm64, for
/// each function of fdlibm, and lines of SplashTheMusical's fixtures of V8 and of Chromium 157, which its tests pin. A
/// build that calls JsMath writes the feature in each target's runtime, and a unit that declares InauguralSwim.JsMath is
/// refused.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	private const string Wave = """
		using InauguralSwim;

		namespace Test;

		internal static class Wave
		{
			public static double At(double x) => JsMath.Sin(x) + JsMath.Log10(x);
		}
		""";

	private static readonly string[] JsMathFunctions =
	[
		"sin", "cos", "tan", "asin", "acos", "atan", "atan2", "log", "log2", "log10", "pow", "hypot", "round", "chromium-sin", "chromium-cos",
	];

	/// <summary>
	/// Each function of JsMath gives the bits of V8's result on each line of <see cref="V8Results"/>, and NaN where V8 gives
	/// NaN. Each function has lines.
	/// </summary>
	[VerifyTest]
	public void EachFunctionOfJsMathGivesV8sResults()
	{
		var differ = new List<string>();
		var compared = new Dictionary<string, int>(StringComparer.Ordinal);
		foreach (var line in V8Results.Split('\n'))
		{
			var parts = line.Split(' ');
			var x = double.Parse(parts[1], CultureInfo.InvariantCulture);
			var y = parts[2] == "-" ? 0.0 : double.Parse(parts[2], CultureInfo.InvariantCulture);
			var expected = ulong.Parse(parts[3], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
			var actual = parts[0] switch
			{
				"sin" => JsMath.Sin(x),
				"cos" => JsMath.Cos(x),
				"tan" => JsMath.Tan(x),
				"asin" => JsMath.Asin(x),
				"acos" => JsMath.Acos(x),
				"atan" => JsMath.Atan(x),
				"atan2" => JsMath.Atan2(x, y),
				"log" => JsMath.Log(x),
				"log2" => JsMath.Log2(x),
				"log10" => JsMath.Log10(x),
				"pow" => JsMath.Pow(x, y),
				"hypot" => JsMath.Hypot(x, y),
				"round" => JsMath.Round(x),
				"chromium-sin" => JsMath.ChromiumSin(x),
				"chromium-cos" => JsMath.ChromiumCos(x),
				_ => throw new InvalidOperationException(line),
			};
			compared[parts[0]] = compared.GetValueOrDefault(parts[0]) + 1;
			if (BitConverter.DoubleToUInt64Bits(actual) != expected && !(double.IsNaN(actual) && double.IsNaN(BitConverter.UInt64BitsToDouble(expected))))
				differ.Add($"{line}: JsMath gives {BitConverter.DoubleToUInt64Bits(actual):x16}");
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
		JsMathFunctions.Where(function => compared.GetValueOrDefault(function) < 10).Should().BeEmpty();
	}

	/// <summary>
	/// The results that IEEE 754 and JavaScript fix: the powers that are NaN in JavaScript, the edges of the logarithms, the
	/// exponent of each power of two and of ten, and Math.round's halves. Round gives 0 from -0.5 to 0, where V8 gives -0.
	/// </summary>
	[VerifyTest]
	public void JsMathKeepsTheResultsJavaScriptFixes()
	{
		double.IsNaN(JsMath.Pow(1.0, double.PositiveInfinity)).Should().BeTrue();
		double.IsNaN(JsMath.Pow(-1.0, double.NegativeInfinity)).Should().BeTrue();
		double.IsNaN(JsMath.Pow(2.0, double.NaN)).Should().BeTrue();
		JsMath.Pow(double.NaN, 0.0).Should().Be(1.0);
		JsMath.Log(0).Should().Be(double.NegativeInfinity);
		double.IsNaN(JsMath.Log(-1)).Should().BeTrue();
		JsMath.Log(1).Should().Be(0);
		JsMath.Log(double.PositiveInfinity).Should().Be(double.PositiveInfinity);
		JsMath.Log(double.Epsilon).Should().Be(-744.4400719213812);
		JsMath.Log10(-0.0).Should().Be(double.NegativeInfinity);
		double.IsNaN(JsMath.Log10(-1e-300)).Should().BeTrue();
		JsMath.Log10(double.PositiveInfinity).Should().Be(double.PositiveInfinity);
		JsMath.Log10(double.Epsilon).Should().Be(-323.3062153431158);
		for (var k = -1074; k <= 1023; k++)
			JsMath.Log2(Math.ScaleB(1.0, k)).Should().Be(k);
		var ten = 1.0;
		for (var n = 0; n <= 22; n++, ten *= 10.0)
			JsMath.Log10(ten).Should().Be(n);
		JsMath.Round(2.5).Should().Be(3.0);
		JsMath.Round(-2.5).Should().Be(-2.0);
		JsMath.Round(0.49999999999999994).Should().Be(0.0);
		BitConverter.DoubleToInt64Bits(JsMath.Round(-0.0)).Should().Be(BitConverter.DoubleToInt64Bits(-0.0));
		BitConverter.DoubleToInt64Bits(JsMath.Round(-0.4)).Should().Be(0L);
		JsMath.Round(double.NegativeInfinity).Should().Be(double.NegativeInfinity);
		JsMath.Hypot(double.NaN, double.NegativeInfinity).Should().Be(double.PositiveInfinity);
		JsMath.Hypot(3.0, 4.0).Should().Be(5.0);
	}

	/// <summary>
	/// ChromiumSin and ChromiumCos keep Chromium's edges, as SplashTheMusical's tests pin them, and their fast path gives the
	/// exact sum's result on seeded arguments that reach it, its fallback and both sides of its limit.
	/// </summary>
	[VerifyTest]
	public void TheChromiumSineAndCosineKeepTheirEdgesAndTheirFastPathIsExact()
	{
		double.IsNaN(JsMath.ChromiumSin(double.NaN)).Should().BeTrue();
		double.IsNaN(JsMath.ChromiumCos(double.PositiveInfinity)).Should().BeTrue();
		double.IsNegative(JsMath.ChromiumSin(-0.0)).Should().BeTrue();
		JsMath.ChromiumCos(-0.0).Should().Be(1);
		JsMath.ChromiumSin(1e-300).Should().Be(1e-300);
		JsMath.ChromiumCos(7.4e-9).Should().Be(1);
		JsMath.ChromiumCos(1.4e-8).Should().Be(1 - Math.Pow(2, -53));
		JsMath.ChromiumSin(Math.PI).Should().Be(1.2246467991473532e-16);
		JsMath.ChromiumCos(Math.PI / 2).Should().Be(6.123233995736766e-17);

		var random = new Random(0x51c05);
		var differ = new List<string>();
		var edges = new[] { 0.0, -0.0, 1e-300, 1048575.9, 1048576.0, double.NaN, double.PositiveInfinity };
		for (var i = 0; i < 30_000 + edges.Length; i++)
		{
			var x = i < edges.Length ? edges[i] : (i % 6) switch
			{
				0 => (random.NextDouble() - 0.5) * 4 * Math.PI,
				1 => (random.NextDouble() - 0.5) * 2000,
				2 => (random.NextDouble() - 0.5) * 2.2e6,
				3 => (random.NextDouble() - 0.5) * 1e-3,
				4 => (Math.PI / 2 * random.Next(-1000, 1000)) + ((random.NextDouble() - 0.5) * 1e-9),
				_ => random.Next(-720, 720) * Math.PI / 180,
			};
			if (BitConverter.DoubleToInt64Bits(JsMath.ChromiumSin(x)) != BitConverter.DoubleToInt64Bits(JsMath.ChromiumSinExact(x)))
				differ.Add($"sin({x:R}): {JsMath.ChromiumSin(x):R}, the exact sum {JsMath.ChromiumSinExact(x):R}");
			if (BitConverter.DoubleToInt64Bits(JsMath.ChromiumCos(x)) != BitConverter.DoubleToInt64Bits(JsMath.ChromiumCosExact(x)))
				differ.Add($"cos({x:R}): {JsMath.ChromiumCos(x):R}, the exact sum {JsMath.ChromiumCosExact(x):R}");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// ChromiumPow gives the correctly rounded power: each power of ten that a double literal writes, each power of two,
	/// JavaScript's NaN of a negative base to a power that is not whole, the sign of a negative base to an odd power, and
	/// V8's infinity or 0 where the product of the power and the logarithm overflows.
	/// </summary>
	[VerifyTest]
	public void TheChromiumPowerIsCorrectlyRounded()
	{
		for (var d = -22; d <= 22; d++)
			JsMath.ChromiumPow(10.0, d).Should().Be(double.Parse($"1e{d}", CultureInfo.InvariantCulture), $"10^{d}");
		for (var n = -1074; n <= 1023; n++)
			JsMath.ChromiumPow(2.0, n).Should().Be(Math.ScaleB(1.0, n), $"2^{n}");
		double.IsNaN(JsMath.ChromiumPow(-8.0, 1.0 / 3.0)).Should().BeTrue();
		JsMath.ChromiumPow(-3.0, 3.0).Should().Be(-27.0);
		JsMath.ChromiumPow(-3.0, 4.0).Should().Be(81.0);
		JsMath.ChromiumPow(1e300, 2.5).Should().Be(double.PositiveInfinity);
		JsMath.ChromiumPow(1e-300, 2.5).Should().Be(0.0);
		JsMath.ChromiumPow(10.0, 1e308).Should().Be(double.PositiveInfinity);
		JsMath.ChromiumPow(0.1, 1e308).Should().Be(0.0);
		JsMath.ChromiumPow(-10.0, 1e308).Should().Be(double.PositiveInfinity);
		JsMath.ChromiumPow(7.0, -1.7e308).Should().Be(0.0);
	}

	/// <summary>
	/// A build that calls JsMath of InauguralSwim.Portable writes the feature js_math in each target's runtime and calls its
	/// class there, with no binding, and a build that does not name JsMath writes none of it.
	/// </summary>
	[VerifyTest]
	public void ABuildThatCallsJsMathWritesTheFeatureInEachTarget()
	{
		var targets = new Target[] { new TypeScriptTarget(), new DartTarget(), new JavaTarget("com.acme") };

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Wave.cs", Wave)])], targets);
		var plain = Transpiler.Run([new Unit("code", [], [new SourceFile("Plain.cs", Plain)])], targets);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Runtime(result, "ts").Should().Contain("runtime/js_math.ts");
		Runtime(result, "dart").Should().Contain("runtime/js_math.dart");
		Runtime(result, "java").Should().Contain("com/acme/runtime/JsMath.java");
		Imports(result.Files["ts"]["code/Wave.ts"]).Should().Contain("import { JsMath } from '../runtime/js_math.ts';");
		result.Files["ts"]["code/Wave.ts"].Should().Contain("return JsMath.sin(x) + JsMath.log10(x);");
		result.Files["ts"]["runtime/js_math.ts"].Should().Contain("export class JsMath {\n");
		result.Files["dart"]["code/wave.dart"].Should().Contain("return JsMath.sin(x) + JsMath.log10(x);");
		Imports(result.Files["java"]["com/acme/code/Wave.java"]).Should().Contain("import com.acme.runtime.JsMath;");
		result.Files["java"]["com/acme/code/Wave.java"].Should().Contain("return JsMath.sin(x) + JsMath.log10(x);");
		result.Files["java"]["com/acme/runtime/JsMath.java"].Should().Contain("public final class JsMath {\n");
		plain.Problems.Should().BeEmpty($"{string.Join('\n', plain.Problems)}");
		foreach (var target in targets)
			plain.Files[target.Name].Where(file => file.Value.Contains("JsMath", StringComparison.Ordinal)).Select(file => file.Key).Should().BeEmpty(target.Name);
	}

	/// <summary>
	/// The transpiler compiles a unit that names JsMath with the files of InauguralSwim.Portable, so a source that declares
	/// InauguralSwim.JsMath is refused at the type. A JsMath of another namespace is the unit's own.
	/// </summary>
	[VerifyTest]
	public void ASourceThatDeclaresJsMathOfInauguralSwimPortableIsRefused()
	{
		var declared = new SourceFile("JsMath.cs", "namespace InauguralSwim;\n\ninternal static class JsMath\n{\n\tpublic static double Sin(double x) => x;\n}\n");
		var own = new SourceFile("JsMath.cs", "namespace Library;\n\ninternal static class JsMath\n{\n\tpublic static double Sin(double x) => x;\n}\n");
		var caller = new SourceFile("Caller.cs", "namespace Library;\n\ninternal static class Caller\n{\n\tpublic static double Of(double x) => JsMath.Sin(x);\n}\n");

		var refused = Transpiler.Run([new Unit("code", [], [declared, caller])], Target.All);
		var kept = Transpiler.Run([new Unit("code", [], [own, caller])], Target.All);

		refused.Problems.Should().Equal(
			[new Problem("JsMath.cs", 3, "csharp", "The sources declare InauguralSwim.JsMath, which InauguralSwim.Portable declares. Remove this declaration.")]);
		kept.Problems.Should().BeEmpty($"{string.Join('\n', kept.Problems)}");
		Runtime(kept, "ts").Should().BeEmpty();
		kept.Files["ts"]["code/Caller.ts"].Should().Contain("return JsMath.sin(x);");
	}

	/// <summary>
	/// V8's results, each a line of the function, the argument and the second argument or -, and the bits of the result.
	/// Node 22.16, V8 12.4.254.21-node.26 on macOS arm64, gives those of fdlibm's functions, on special and seeded
	/// arguments, and every n-th line of SplashTheMusical's fixtures Cose/math.txt, Math/asin-tan-log2.txt and
	/// Cose/chromium-trig.txt, whose sines and cosines are Chromium 157's, follows them.
	/// </summary>
	private static readonly string V8Results = """
		sin 0 - 0000000000000000
		sin -0 - 8000000000000000
		sin 1 - 3feaed548f090cee
		sin -1 - bfeaed548f090cee
		sin 0.5 - 3fdeaee8744b05f0
		sin -0.5 - bfdeaee8744b05f0
		sin 2 - 3fed18f6ead1b446
		sin 10 - bfe1689ef5f34f52
		sin 1e+22 - bfeb453ab76bf397
		sin Infinity - 7ff8000000000000
		sin -Infinity - 7ff8000000000000
		sin NaN - 7ff8000000000000
		sin 5e-324 - 0000000000000001
		sin 1.7976931348623157e+308 - 3f7452fc98b34e97
		sin 2.2250738585072014e-308 - 0010000000000000
		sin 3.141592653589793 - 3ca1a62633145c07
		sin 1.5707963267948966 - 3ff0000000000000
		sin 0.7853981633974483 - 3fe6a09e667f3bcc
		sin 1e+300 - bfea2c16b010e385
		sin -1e-300 - 81a56e1fc2f8f359
		sin -622100.2283445089 - bfec612fbfab7985
		sin 4.6447394503382255e-301 - 0193e852c8ec83e9
		sin 5.489923994309667e+149 - 3fefa2c4e17cc070
		sin 9.623342533371808 - bfc93fe435c99841
		sin -882119.9883802222 - 3feff90fc7196771
		sin 7.947154531969829e-301 - 01a107e856e05166
		sin 73461354621.31161 - 3feee9a6fb640ec3
		sin -4.720027046624149 - 3fefffc2d38960d0
		sin -139181.60073311502 - bfd7a7d6273b34ff
		sin 3.539558365566624e-301 - 018e5761edf0196d
		sin 1.6128685438976584e-75 - 3067583cc56f5727
		sin -7.977773882540486 - bfefc14f95e3cbff
		sin 58379.55003265694 - 3fe3c6fefe2cf51d
		sin 3.089294857126911e-301 - 018a7b4d4c7f6fdb
		sin 1.932742543286651e-228 - 10a7713c4bda589c
		sin 3.8674745092351293 - bfe53dcf8af32a67
		cos 0 - 3ff0000000000000
		cos -0 - 3ff0000000000000
		cos 1 - 3fe14a280fb5068c
		cos -1 - 3fe14a280fb5068c
		cos 0.5 - 3fec1528065b7d50
		cos -0.5 - 3fec1528065b7d50
		cos 2 - bfdaa22657537205
		cos 10 - bfead9ac890c6b1f
		cos 1e+22 - 3fe0be2cef01c8f4
		cos Infinity - 7ff8000000000000
		cos -Infinity - 7ff8000000000000
		cos NaN - 7ff8000000000000
		cos 5e-324 - 3ff0000000000000
		cos 1.7976931348623157e+308 - bfefffe62ecfab75
		cos 2.2250738585072014e-308 - 3ff0000000000000
		cos 3.141592653589793 - bff0000000000000
		cos 1.5707963267948966 - 3c91a62633145c07
		cos 0.7853981633974483 - 3fe6a09e667f3bcd
		cos 1e+300 - bfe2699022adc4c1
		cos -1e-300 - 3ff0000000000000
		cos 729467.5361713588 - bfe50ac5a7ba33f9
		cos 3.84274237346611e-301 - 3ff0000000000000
		cos 1.952487503821684e+120 - bfebad644f5b4827
		cos 0.3098608923878743 - 3fee79dd39e36621
		cos -31621.3120014186 - bfd843a040695d36
		cos 8.065696465085132e-301 - 3ff0000000000000
		cos 9.439951283528323e+273 - 3fbcca30f94cdc2d
		cos -2.308768108685466 - bfe5877c4609fba6
		cos 720730.7705821453 - 3fe520d5d4b0850d
		cos 2.8225638795628795e-301 - 3ff0000000000000
		cos 6.913245750537697e-204 - 3ff0000000000000
		cos -0.9927916775851742 - 3fe17bbafc88fb34
		cos -362344.5484023615 - 3fec99e6e9435005
		cos 9.80829288883724e-301 - 3ff0000000000000
		cos 2.1272931583225184e+176 - bfe4d7943c7d4c2a
		cos -4.849180375532023 - 3fc1746a1f8c1c05
		tan 0 - 0000000000000000
		tan -0 - 8000000000000000
		tan 1 - 3ff8eb245cbee3a6
		tan -1 - bff8eb245cbee3a6
		tan 0.5 - 3fe17b4f5bf3474a
		tan -0.5 - bfe17b4f5bf3474a
		tan 2 - c0017af62e0950f8
		tan 10 - 3fe4bf5f34be3782
		tan 1e+22 - bffa0f79c1b6b257
		tan Infinity - 7ff8000000000000
		tan -Infinity - 7ff8000000000000
		tan NaN - 7ff8000000000000
		tan 5e-324 - 0000000000000001
		tan 1.7976931348623157e+308 - bf74530cfe729484
		tan 2.2250738585072014e-308 - 0010000000000000
		tan 3.141592653589793 - bca1a62633145c07
		tan 1.5707963267948966 - 434d02967c31cdb5
		tan 0.7853981633974483 - 3fefffffffffffff
		tan 1e+300 - 3ff6be411f37ac77
		tan -1e-300 - 81a56e1fc2f8f359
		tan -859066.8747801327 - c02e77eb4bec4a06
		tan 4.075578687917554e-301 - 019177d3791d4ac4
		tan 3.327899587083382e+36 - 3fe9fba3f00a36e1
		tan -7.830417626375543 - c0453701fbffa569
		tan -76196.92538300305 - bfed0d850fd44cf6
		tan 1.985600119151034e-301 - 0181054ca838ed2a
		tan 1.3528954420276785e+288 - bfdd21a1093c2659
		tan -8.403823397900211 - 3ffa1b1e5fda3688
		tan -218883.8063574643 - 3fd975526c970368
		tan 9.57461971211275e-301 - 01a484c15281f558
		tan 8.630554206840474e+222 - bfb20145d73545d2
		tan 1.2833596497450594 - 400b0fbc19d62598
		tan -936819.1098461775 - 3fe9c3a19f8e86c8
		tan 4.648949661506146e-301 - 0193ecf163a1e531
		tan 9.765173957148722e-108 - 29b6ef15d4c4b8be
		tan -8.402707853828936 - 3ffa2be1f77d94ea
		asin 0 - 0000000000000000
		asin -0 - 8000000000000000
		asin 1 - 3ff921fb54442d18
		asin -1 - bff921fb54442d18
		asin 0.5 - 3fe0c152382d7366
		asin -0.5 - bfe0c152382d7366
		asin 2 - 7ff4000000000000
		asin 10 - 7ff4000000000000
		asin 1e+22 - 7ff4000000000000
		asin Infinity - 7ff4000000000000
		asin -Infinity - 7ff4000000000000
		asin NaN - 7ff4000000000000
		asin 5e-324 - 0000000000000001
		asin 1.7976931348623157e+308 - 7ff4000000000000
		asin 2.2250738585072014e-308 - 0010000000000000
		asin 3.141592653589793 - 7ff4000000000000
		asin 1.5707963267948966 - 7ff4000000000000
		asin 0.7853981633974483 - 3fece8276c3e139c
		asin 1e+300 - 7ff4000000000000
		asin -1e-300 - 81a56e1fc2f8f359
		asin 26133.82852098378 - 7ff4000000000000
		asin 3.261649852995718e-302 - 01565e056323b7f0
		asin 1.8442055983563968e+204 - 7ff4000000000000
		asin 8.79669652862612 - 7ff4000000000000
		asin -258686.73819936495 - 7ff4000000000000
		asin 2.6559383774331336e-301 - 0186c452af04b01c
		asin 1.7616364931802471e+238 - 7ff4000000000000
		asin -6.332218009541773 - 7ff4000000000000
		asin 499549.1872414222 - 7ff4000000000000
		asin 7.7258241282703e-301 - 01a08e7ba3ee4faa
		asin 6.325137341384789e+113 - 7ff4000000000000
		asin 4.938083887167211 - 7ff4000000000000
		asin 559160.9882128696 - 7ff4000000000000
		asin 2.1944129332454354e-301 - 0182cf8755363d3a
		asin 6.703413517763225e-73 - 30f2f3439c284680
		asin 5.529120273827868 - 7ff4000000000000
		acos 0 - 3ff921fb54442d18
		acos -0 - 3ff921fb54442d18
		acos 1 - 0000000000000000
		acos -1 - 400921fb54442d18
		acos 0.5 - 3ff0c152382d7366
		acos -0.5 - 4000c152382d7366
		acos 2 - 7ff4000000000000
		acos 10 - 7ff4000000000000
		acos 1e+22 - 7ff4000000000000
		acos Infinity - 7ff4000000000000
		acos -Infinity - 7ff4000000000000
		acos NaN - 7ff4000000000000
		acos 5e-324 - 3ff921fb54442d18
		acos 1.7976931348623157e+308 - 7ff4000000000000
		acos 2.2250738585072014e-308 - 3ff921fb54442d18
		acos 3.141592653589793 - 7ff4000000000000
		acos 1.5707963267948966 - 7ff4000000000000
		acos 0.7853981633974483 - 3fe55bcf3c4a4694
		acos 1e+300 - 7ff4000000000000
		acos -1e-300 - 3ff921fb54442d18
		acos 702407.7964498895 - 7ff4000000000000
		acos 4.663190152387056e-301 - 3ff921fb54442d18
		acos 1.1816243768968088e-241 - 3ff921fb54442d18
		acos -4.518860709771591 - 7ff4000000000000
		acos 939537.850778026 - 7ff4000000000000
		acos 6.867620059643874e-301 - 3ff921fb54442d18
		acos 223.58433732926656 - 7ff4000000000000
		acos 3.338252638170427 - 7ff4000000000000
		acos -411359.9519573452 - 7ff4000000000000
		acos 2.303453430131709e-301 - 3ff921fb54442d18
		acos 0.7390288768576492 - 3fe7a744fff48c20
		acos 4.104658011712965 - 7ff4000000000000
		acos 529414.6022938684 - 7ff4000000000000
		acos 2.8153890961260186e-301 - 3ff921fb54442d18
		acos 4.1383524758056504e-11 - 3ff921fb54415511
		acos 3.769018892157874 - 7ff4000000000000
		atan 0 - 0000000000000000
		atan -0 - 8000000000000000
		atan 1 - 3fe921fb54442d18
		atan -1 - bfe921fb54442d18
		atan 0.5 - 3fddac670561bb4f
		atan -0.5 - bfddac670561bb4f
		atan 2 - 3ff1b6e192ebbe44
		atan 10 - 3ff789bd2c160054
		atan 1e+22 - 3ff921fb54442d18
		atan Infinity - 3ff921fb54442d18
		atan -Infinity - bff921fb54442d18
		atan NaN - 7ff8000000000000
		atan 5e-324 - 0000000000000001
		atan 1.7976931348623157e+308 - 3ff921fb54442d18
		atan 2.2250738585072014e-308 - 0010000000000000
		atan 3.141592653589793 - 3ff433b8a322ddd2
		atan 1.5707963267948966 - 3ff00fe987ed02ff
		atan 0.7853981633974483 - 3fe54e04c05d06a0
		atan 1e+300 - 3ff921fb54442d18
		atan -1e-300 - 81a56e1fc2f8f359
		atan -393294.4211152389 - bff921f8a9bc5b3b
		atan 7.006438667051298e-301 - 019e07a36ba9e6eb
		atan 2.2115153259533263e+225 - 3ff921fb54442d18
		atan -4.1184369572157165 - bff5524fb7281efc
		atan -813094.8052657043 - bff921fa0a203ae5
		atan 2.004028723022908e-301 - 01812dbd763213c3
		atan 8.31449846527714e+293 - 3ff921fb54442d18
		atan 8.144110759094147 - 3ff72d8beee94d03
		atan 929012.4490919563 - 3ff921fa3351b7bd
		atan 5.954193997025603e-301 - 01998516e2e2371f
		atan 1.0588464068432587e+107 - 3ff921fb54442d18
		atan -8.65825819674318 - bff74afe8624f7e5
		atan -187374.29303228858 - bff921f5bba66ae5
		atan 7.336657771260413e-301 - 019f71f68454441a
		atan 9.846759181932978e+223 - 3ff921fb54442d18
		atan 3.606244635469502 - 3ff4ce03435acf5b
		log 0 - fff0000000000000
		log -0 - fff0000000000000
		log 1 - 0000000000000000
		log -1 - 7ff4000000000000
		log 0.5 - bfe62e42fefa39ef
		log -0.5 - 7ff4000000000000
		log 2 - 3fe62e42fefa39ef
		log 10 - 40026bb1bbb55516
		log 1e+22 - 40495414621954fe
		log Infinity - 7ff0000000000000
		log -Infinity - 7ff4000000000000
		log NaN - 7ff8000000000000
		log 5e-324 - c0874385446d71c3
		log 1.7976931348623157e+308 - 40862e42fefa39ef
		log 2.2250738585072014e-308 - c086232bdd7abcd2
		log 3.141592653589793 - 3ff250d048e7a1bd
		log 1.5707963267948966 - 3fdce6bb25aa1315
		log 0.7853981633974483 - bfceeb95b094c193
		log 1e+300 - 4085963447f87fb5
		log -1e-300 - 7ff4000000000000
		log 520991.9373599172 - 402a53b4f0e592e3
		log 1.5978500220006776e-301 - c085a4e0296b725f
		log 3.3272860043746355e+279 - 40841cfcb80a396d
		log 4.955386411641733 - 3ff99b8bd46b4296
		log -443880.232504315 - 7ff4000000000000
		log 2.956686947884222e-301 - c0859ff3cd24c221
		log 8.686353291729119e+80 - 40674bcb3fb26ab8
		log -1.8738847303979833 - 7ff4000000000000
		log 285477.6251173532 - 40291fb3d6aa440a
		log 9.75958959316086e-301 - c08596661e6275ed
		log 4.1610264512817273e+273 - 4083b0407ef815de
		log 2.066623741114302 - 3fe73ab4ade7f055
		log 997362.627625082 - 402ba030752086b1
		log 4.152337746202699e-301 - c0859d3c4bd3ac13
		log 2.897809925212543e+303 - 4085d5fa582470ad
		log 0.8005960609670382 - bfcc778ff4689897
		log2 0 - fff0000000000000
		log2 -0 - fff0000000000000
		log2 1 - 0000000000000000
		log2 -1 - 7ff4000000000000
		log2 0.5 - bff0000000000000
		log2 -0.5 - 7ff4000000000000
		log2 2 - 3ff0000000000000
		log2 10 - 400a934f0979a371
		log2 1e+22 - 405245465683a05e
		log2 Infinity - 7ff0000000000000
		log2 -Infinity - 7ff4000000000000
		log2 NaN - 7ff8000000000000
		log2 5e-324 - c090c80000000000
		log2 1.7976931348623157e+308 - 4090000000000000
		log2 2.2250738585072014e-308 - c08ff00000000000
		log2 3.141592653589793 - 3ffa6c873498ddf7
		log2 1.5707963267948966 - 3fe4d90e6931bbee
		log2 0.7853981633974483 - bfd64de32d9c8824
		log2 1e+300 - 408f24a09f1a8b89
		log2 -1e-300 - 7ff4000000000000
		log2 -996261.2502485091 - 7ff4000000000000
		log2 9.078716999338365e-301 - c08f25be31a57289
		log2 3.2011586040049644e-172 - c081cd8b579795a2
		log2 -3.654306943820489 - 7ff4000000000000
		log2 134260.54304027656 - 403108e08458aae1
		log2 4.506294353612878e-301 - c08f2dd3cb3f4180
		log2 1.6572735166727439e+299 - 408f0fe1eb4eea2f
		log2 5.656227454618598 - 4003ffac2f7f6052
		log2 -918789.2511355972 - 7ff4000000000000
		log2 9.04349838808699e-301 - c08f25c9ad91b44d
		log2 7.971499471211397e+120 - 40791a0501e5d48b
		log2 -6.633935083867353 - 7ff4000000000000
		log2 261479.67230969414 - 4031ff10171edd77
		log2 6.451367808587696e-301 - c08f29af9e7a31df
		log2 8.788317303716172e-272 - c08c236e4b7398a7
		log2 -8.04749137307355 - 7ff4000000000000
		log10 0 - fff0000000000000
		log10 -0 - fff0000000000000
		log10 1 - 0000000000000000
		log10 -1 - 7ff8000000000000
		log10 0.5 - bfd34413509f79ff
		log10 -0.5 - 7ff8000000000000
		log10 2 - 3fd34413509f79ff
		log10 10 - 3ff0000000000000
		log10 1e+22 - 4036000000000000
		log10 Infinity - 7ff0000000000000
		log10 -Infinity - 7ff8000000000000
		log10 NaN - 7ff8000000000000
		log10 5e-324 - c07434e6420f4374
		log10 1.7976931348623157e+308 - 40734413509f79ff
		log10 2.2250738585072014e-308 - c0733a7146f72a42
		log10 3.141592653589793 - 3fdfd14db31ba3ba
		log10 1.5707963267948966 - 3fc91a74c4f85377
		log10 0.7853981633974483 - bfbadb63b88d410d
		log10 1e+300 - 4072c00000000000
		log10 -1e-300 - 7ff8000000000000
		log10 -878597.5357485436 - 7ff8000000000000
		log10 6.944758361315035e-301 - c072c288928602b4
		log10 7.90886229744971e+199 - 4068fcbd5999cb0c
		log10 0.4481952067171946 - bfd64e5c7c3b1a3f
		log10 -50175.97974663235 - 7ff8000000000000
		log10 2.772492897400987e-301 - c072c8ea00aee33b
		log10 1.4283145777552989e-257 - c0700d85d76831e3
		log10 1.7527483385302967 - 3fcf3233e29dd7ba
		log10 -416043.6697829668 - 7ff8000000000000
		log10 3.957952486778971e-301 - c072c670c2b15f8e
		log10 9.281498985701938e-203 - c069410945b89e03
		log10 4.825929426612355 - 3fe5dfe530f51b3b
		log10 942249.5075550028 - 4017e58bc02e77f2
		log10 4.357662953832739e-301 - c072c5c59dfa9ae3
		log10 7.294184790842691e-30 - c03d2313f47803ae
		log10 -1.0999456774789285 - 7ff8000000000000
		round 0 - 0000000000000000
		round -0 - 8000000000000000
		round 1 - 3ff0000000000000
		round -1 - bff0000000000000
		round 0.5 - 3ff0000000000000
		round 2 - 4000000000000000
		round 10 - 4024000000000000
		round 1e+22 - 4480f0cf064dd592
		round Infinity - 7ff0000000000000
		round -Infinity - fff0000000000000
		round NaN - 7ff8000000000000
		round 5e-324 - 0000000000000000
		round 1.7976931348623157e+308 - 7fefffffffffffff
		round 2.2250738585072014e-308 - 0000000000000000
		round 3.141592653589793 - 4008000000000000
		round 1.5707963267948966 - 4000000000000000
		round 0.7853981633974483 - 3ff0000000000000
		round 1e+300 - 7e37e43c8800759c
		round 303448.98190766113 - 4112856400000000
		round 3.616653769637512e-302 - 0000000000000000
		round 1.9778043933497068e+138 - 5ca54235b1b1cd7b
		round -5.050228176592427 - c014000000000000
		round -807272.7844431768 - c128a2d200000000
		round 5.635220393127388e-301 - 0000000000000000
		round 5.962102565094306e-188 - 0000000000000000
		round 7.049133131065006 - 401c000000000000
		round -991963.2719760347 - c12e45b600000000
		round 1.478868514005487e-301 - 0000000000000000
		round 1.8352184869955637e-248 - 0000000000000000
		round 8.677903027597571 - 4022000000000000
		round -576880.8384348083 - c1219ae200000000
		round 2.4312518350065536e-301 - 0000000000000000
		round 2.296915412574399e-32 - 0000000000000000
		round 8.18733042099445 - 4020000000000000
		atan2 0 0 0000000000000000
		atan2 0 -0.5 400921fb54442d18
		atan2 -0 -0 c00921fb54442d18
		atan2 1 1 3fe921fb54442d18
		atan2 -1 -1 c002d97c7f3321d2
		atan2 -1 -1e-300 bff921fb54442d18
		atan2 0.5 0.5 3fe921fb54442d18
		atan2 -0.5 -0.5 c002d97c7f3321d2
		atan2 -0.5 1.5707963267948966 bfd3b90ac4853d17
		atan2 2 2 3fe921fb54442d18
		atan2 10 10 3fe921fb54442d18
		atan2 10 1.7976931348623157e+308 0024000000000001
		atan2 1e+22 1e+22 3fe921fb54442d18
		atan2 Infinity Infinity 3fe921fb54442d18
		atan2 Infinity -Infinity 4002d97c7f3321d2
		atan2 -Infinity -Infinity c002d97c7f3321d2
		atan2 NaN 10 7ff8000000000000
		atan2 NaN NaN 7ff8000000000000
		atan2 5e-324 5e-324 3fe921fb54442d18
		atan2 1.7976931348623157e+308 0.5 3ff921fb54442d18
		atan2 1.7976931348623157e+308 1.7976931348623157e+308 3fe921fb54442d18
		atan2 2.2250738585072014e-308 2.2250738585072014e-308 3fe921fb54442d18
		atan2 3.141592653589793 -0 3ff921fb54442d18
		atan2 3.141592653589793 3.141592653589793 3fe921fb54442d18
		atan2 1.5707963267948966 1.5707963267948966 3fe921fb54442d18
		atan2 1.5707963267948966 1e+300 01b0d4cab14b6bbf
		atan2 0.7853981633974483 0.7853981633974483 3fe921fb54442d18
		atan2 1e+300 3.141592653589793 3ff921fb54442d18
		atan2 1e+300 1e+300 3fe921fb54442d18
		atan2 -1e-300 -1e-300 c002d97c7f3321d2
		atan2 269794.3083793699 153857.48148594057 3ff0d71dec5464aa
		atan2 1.3985384242535743e-133 1.7774791696941805e-301 3ff921fb54442d18
		atan2 7.1468603221095385e-301 32.5 014e29121d0586a2
		atan2 0.09416880280510975 -7.716714317343289e+167 400921fb54442d18
		atan2 2.6818747873620127e-139 -9.70693128803546 400921fb54442d18
		atan2 -971166661164544200000 341029.32791968563 bff921fb54442d17
		atan2 -7.944711728688796 8.018496768374007e-301 bff921fb54442d18
		atan2 -82.625 118.625 bfe377eade7e0834
		atan2 887684.6267091101 4.974809393616383e-283 3ff921fb54442d18
		atan2 -9.7179427768669e+80 0.4477299565931494 bff921fb54442d18
		atan2 2.3925508143579956e-301 -998156.0202598129 400921fb54442d18
		atan2 -0.17328030710776465 2.39069135665672e-301 bff921fb54442d18
		atan2 9.481479835586928 -4.911110278967086 400063c4e45c7668
		atan2 4.483326243785567 -0.17139672422372687 3ff9be7eae774cb3
		pow 0 0 3ff0000000000000
		pow 0 -0.5 7ff0000000000000
		pow -0 -0 3ff0000000000000
		pow 1 1 3ff0000000000000
		pow -1 -1 bff0000000000000
		pow -1 -1e-300 7ff4000000000000
		pow 0.5 0.5 3fe6a09e667f3bcd
		pow -0.5 -0.5 7ff4000000000000
		pow -0.5 1.5707963267948966 7ff4000000000000
		pow 2 2 4010000000000000
		pow 10 10 4202a05f20000000
		pow 10 1.7976931348623157e+308 7ff0000000000000
		pow 1e+22 1e+22 7ff0000000000000
		pow Infinity Infinity 7ff0000000000000
		pow Infinity -Infinity 0000000000000000
		pow -Infinity -Infinity 0000000000000000
		pow NaN 10 7ff8000000000000
		pow NaN NaN 7ff8000000000000
		pow 5e-324 5e-324 3ff0000000000000
		pow 1.7976931348623157e+308 0.5 5fefffffffffffff
		pow 1.7976931348623157e+308 1.7976931348623157e+308 7ff0000000000000
		pow 2.2250738585072014e-308 2.2250738585072014e-308 3ff0000000000000
		pow 3.141592653589793 -0 3ff0000000000000
		pow 3.141592653589793 3.141592653589793 40423b280bc73ebd
		pow 1.5707963267948966 1.5707963267948966 400042e25dceb2ce
		pow 1.5707963267948966 1e+300 7ff0000000000000
		pow 0.7853981633974483 0.7853981633974483 3fea785136099dd7
		pow 1e+300 3.141592653589793 7ff0000000000000
		pow 1e+300 1e+300 7ff0000000000000
		pow -1e-300 -1e-300 7ff4000000000000
		pow -571100.6669261336 -810228.8354276954 7ff4000000000000
		pow -2.3779438886952874e-216 5.9060988051855694e-301 7ff4000000000000
		pow 6.0359997733429965e-301 -115.125 7ff0000000000000
		pow 0.6564599255885171 1.2368469728270527e+148 0000000000000000
		pow 5.6599536499168324e-182 5.426357558364499 0000000000000000
		pow 2.4876644645124267e+21 -93799.46022883523 0000000000000000
		pow 8.365860103443751 8.008952627350811e-301 3ff0000000000000
		pow -112.5 6.75 7ff4000000000000
		pow 838123.1767761601 6.902643741984744e-196 3ff0000000000000
		pow -4.3820033172924874e+74 -0.14717392636240745 7ff4000000000000
		pow 5.460724215154828e-301 183585.71366775344 0000000000000000
		pow 0.289300952506633 9.491468836089146e-301 3ff0000000000000
		pow 9.070312718638338 1.6631983982664789 40439304111b5f73
		pow 7.664680889151186 4.524730376214116 40c3a0341ceae0e9
		hypot 0 0 0000000000000000
		hypot 0 -0.5 3fe0000000000000
		hypot -0 -0 0000000000000000
		hypot 1 1 3ff6a09e667f3bcd
		hypot -1 -1 3ff6a09e667f3bcd
		hypot -1 -1e-300 3ff0000000000000
		hypot 0.5 0.5 3fe6a09e667f3bcd
		hypot -0.5 -0.5 3fe6a09e667f3bcd
		hypot -0.5 1.5707963267948966 3ffa601176b8de08
		hypot 2 2 4006a09e667f3bcd
		hypot 10 10 402c48c6001f0ac0
		hypot 10 1.7976931348623157e+308 7fefffffffffffff
		hypot 1e+22 1e+22 4487f52c756c4cc6
		hypot Infinity Infinity 7ff0000000000000
		hypot Infinity -Infinity 7ff0000000000000
		hypot -Infinity -Infinity 7ff0000000000000
		hypot NaN 10 7ff8000000000000
		hypot NaN NaN 7ff8000000000000
		hypot 5e-324 5e-324 0000000000000001
		hypot 1.7976931348623157e+308 0.5 7fefffffffffffff
		hypot 1.7976931348623157e+308 1.7976931348623157e+308 7ff0000000000000
		hypot 2.2250738585072014e-308 2.2250738585072014e-308 0016a09e667f3bcd
		hypot 3.141592653589793 -0 400921fb54442d18
		hypot 3.141592653589793 3.141592653589793 4011c5831add62e4
		hypot 1.5707963267948966 1.5707963267948966 4001c5831add62e4
		hypot 1.5707963267948966 1e+300 7e37e43c8800759c
		hypot 0.7853981633974483 0.7853981633974483 3ff1c5831add62e4
		hypot 1e+300 3.141592653589793 7e37e43c8800759c
		hypot 1e+300 1e+300 7e40e4d50f99b211
		hypot -1e-300 -1e-300 01ae4e8d12762226
		hypot 869975.8666474501 796618.9667717529 4131ffd1898ba160
		hypot 5.750423280258141e-74 5.9452265724232535e-301 30ba0289068ce19a
		hypot 3.991803624051662e-301 -105.375 405a580000000000
		hypot -0.395002521663111 2.214157387060876e-119 3fd947b8a8185ba4
		hypot 8.804272536055291e-150 -5.945741047114089 4017c870574f5bf6
		hypot 3.372810073564911e+21 100745.51826841582 4466dae48f7fcbf5
		hypot 6.1114353642316015 9.602644316492373e-301 4018721c1cb3f866
		hypot 17.75 40.125 4045f01756be57ce
		hypot -443618.2696274715 1.014618363239078e+308 7fe20f91019fda0c
		hypot -8.11578273490453e+140 -0.22889538521554886 5d3109aa741e3c0b
		hypot 5.4653080862482466e-301 -953057.6485274531 412d15c34c0bca53
		hypot 0.02868499652117018 7.74020458441188e-302 3f9d5f9987c6f680
		hypot 9.893445072857439 4.248326528952674 402588b5b6a595eb
		hypot 2.7382162461062745 2.0020109836218145 400b22e14b6649e0
		log 96 - 401241e47e07a4f8
		pow 25 1.1894343257698865 4047000000000004
		pow 86 1.3782661126835432 407cfb7ba4b94452
		pow 10 1.1894343257698865 402eef9e74389690
		pow 64 1.3213701433968819 406e72647866d12b
		pow 66 1.1894343257698865 40623ea83d6d03fe
		pow 26 1.2706110025145603 404f64f06476450b
		pow 104 1.2516644203322187 4074eb1d96285096
		pow 162 1.2314868697769252 40807007675d0eb5
		pow 6 1.1894343257698865 4020d97fea293d41
		pow 11 1.1894343257698865 403153260814d5ac
		pow 208 1.1616527770703557 407ecedec5239e1d
		pow 182 1.1343887811981082 4076e44bf963d332
		pow 134 1.1044999092609151 406bf1cdd0b5f5be
		pow 64 1.0714263619049849 405588c1ac080b7e
		pow 219 1.1894343257698865 4082fee426f770cb
		pow 118 1.1894343257698865 407235173d25d5e3
		pow 262 1.04610926708375 40752b1a4468b557
		pow 130 1.04610926708375 406456bce15ee88e
		pow 253 1.1894343257698865 40868d9084b92afe
		pow 89 1.1894343257698865 406a0953578ffb61
		pow 202 1.04610926708375 40702048555ef4b9
		pow -9.0175060571637 6 412068930f43adc0
		log 1.0000003454049105 - 3e972e02995667ef
		pow 8.856637329084042e+130 -3 0000000000000000
		pow -21.637462913058698 -1 bfa7a9a44da58936
		log 0.0005358075853437185 - c01e207f4196e25b
		pow 79807.79558420181 -3 3ce1b83777b3f217
		pow -21.956796950893477 9 c271428ff972c2bc
		log 0.22901725070551038 - bff79554edcefb41
		asin 0 - 0000000000000000
		asin 0.7941936368762981 - 3fed5da145a95c40
		asin 0.8144541173300239 - 3fee750b9db58714
		asin 0.5069049121404532 - 3fe102c9e068c478
		asin 0.7509724444185849 - 3feb2f60e37b854e
		asin 0.7181489657843485 - 3fe9a2eda0a9c431
		asin 0.9359103419992607 - 3ff35f9435b018e1
		tan -746971.333771944 - c0010897beaacbaf
		tan -771793.0931597948 - c002c066d0100b52
		tan 343270.7950472832 - 4039de9d93f617cf
		tan -6900.467723608017 - c038a74a6f90999e
		tan 69011.71505451202 - 3fd74e644ebebab1
		tan 658520.008996129 - 4011a9e83b6b45cf
		log2 133 - 401c389bf5721557
		log2 383 - 402129931f679156
		log2 633 - 40229cb41e254e75
		log2 883 - 40239291eec12d30
		log2 1133 - 40244ab79e4377eb
		log2 1383 - 4024ddfee93386b6
		log2 1633 - 402558bbf7974663
		log2 1883 - 4025c1f456d127c0
		log2 5.0052077379577523e-147 - c07e600000000000
		log2 816383309 - 403d9acbbf748331
		log2 887821149 - 403db9c712380a5a
		log2 998731332 - 403de540e3cefe9e
		log2 740096842 - 403d769044032ad1
		log2 38918917 - 403936c69f317969
		log2 237885316 - 403bd3607bebec6b
		chromium-sin 3.141592653589793 - 3ca1a62633145c07
		chromium-cos 2.0162916183664494 - bfdb93f212fa3751
		chromium-sin 5.4170656658774 - bfe860d67f87064c
		chromium-cos 1.5944096049101142 - bf982d81026a1f2e
		chromium-sin 2.0758509790907556 - 3fec01367209ca84
		chromium-cos 2.279836335417593 - bfe4d5db18b3d061
		chromium-sin 0.8859291283123216 - 3fe8c8baa446934d
		chromium-cos 0.12475872060552058 - 3fefc05458d62ef4
		chromium-sin 1.4017175555079457 - 3fef8b2f0a7bc44c
		chromium-cos 2.095704099332191 - bfe009487bec0c5f
		chromium-sin 3.435298841776964 - bfd2873213881740
		chromium-cos 6.033021447727065 - 3fef00ff940ade43
		chromium-sin 3.857676312408038 - bfe501849783bc94
		chromium-cos 2.2523231590146264 - bfe428cacc1141bf
		chromium-sin 3.478865738772482 - bfd52db64aa906de
		chromium-cos 5.551489582305041 - 3fe7cf3239bced64
		chromium-sin 2.14533689993578 - 3feadcb59ba0e171
		chromium-cos 99 - 3fa4636705f9112e
		chromium-sin 250 - bfef0e90c6f91418
		chromium-cos 400 - bfe0cf3a4465b416
		chromium-sin 551 - bfee10b6fbe7c1d2
		chromium-cos 701 - bfed27c68a9dd8d3
		chromium-sin 852 - bfe2cf9dc26bfb0f
		chromium-cos 1.2674132273167664 - 3fd31eba7311222d
		chromium-sin 7.988807909190655 - 3fefb5a7b64c44cf
		chromium-cos 1883.0952029675245 - bfd246a618dd714d
		chromium-sin 4.635028721036514 - bfefe77fcf94654b
		chromium-cos 1.36281568557024e-7 - 3fefffffffffffac
		chromium-sin 879.0599694475532 - bfe1b243adb0da69
		chromium-cos -1.0824983082711697 - 3fde061e8b228ef4
		""";
}
