using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// double.Parse and double.TryParse of strings and spans with NumberStyles.Float and the invariant culture, and with
/// AllowThousands too as an overload without a style takes it, over texts of each part of .NET's grammar.
/// </summary>
internal static class ParsedDoubles
{
	private const string OnePlusHalf = "1.00000000000000011102230246251565404236316680908203125";

	private const string BelowPointOne = "9.9999999999999998612221219218554324470460414886474609375";

	private const string AboveGreatest =
		"1.79769313486231580793728971405303415079934132710037826936173778980444968292764750946649017977587207"
		+ "0963302864166928879109465555478519404026306574886715058206819089020007083836762738548458177115317644"
		+ "7573027006985557136695962284291481986083493647529271907416844436551070434271155969950809304288017790"
		+ "4174497792";

	private const string HalfOfLeast =
		"2.47032822920623272088284396434110686182529901307162382212792841250337753635104375932649918180817996"
		+ "1898982823477228588654633283551779698981993873980053909390631503565951557022639229085839244910518443"
		+ "5931802849936536152500319370457678249219365623669863658480757001585769269903706311928279558551332927"
		+ "8343384093519780155312465972635795746227664652728272200563740064854999770965994704540208281662262378"
		+ "5739345073633900796776193057750674017632467360096895134053553745851666113422376667860416215968046191"
		+ "4467291840300530057530849048765391711386591646239524912623653881879636239373280423891018672348497668"
		+ "2350898633885879256283027559956575244555072551893136908362547791869486679949683240497058210285131854"
		+ "51396213837722826145437693412532098591327667236328125";

	private const string ThreeHalvesOfLeast =
		"7.41098468761869816264853189302332058547589703921487146638378523751013260905313127797949754542453988"
		+ "5696948470431685765963899850655339096945981621940161728171894510697854671067917687257517734731555330"
		+ "7795408549809608457500958111373034747658096871009590975442271004757307809711118935784838675653998783"
		+ "5030152280559340465937397917907387238682993958184816601691220194564999312897984113620624844986787135"
		+ "7218035220901702390328579173252022052897402080290685402160661237554998340267130003581248647904138574"
		+ "3401875520901590172592547146296175134159774938718574737870961645638908718119841271673056017045493004"
		+ "7052695901657637768849082679869725733665217655679410725087643375608460039849049721491174630855395563"
		+ "54188641513168478436313080237596295773983001708984375";

	private const string BelowLeastNormal =
		"2.22507385850720113605740979670913197593481954635164564802342610972482222202107694551652952390813508"
		+ "7914149158913039621106870086438694594645527657207407820621743379988141063267329253552286881372149012"
		+ "9811224514518898490572223072852551331557550159143974763979834118019993239625482890171070818506906306"
		+ "6665599493827577257201576306269066333264756530000924588831643303777979186961204949739037782970490505"
		+ "1080609940730262937128958950003583799967207254304360284078895771796150945516748243471030702609144621"
		+ "5722898802581825451803257070188608721131280795122334262883686223215037756666225039825343359745688844"
		+ "2390026549819838548794829220689472168983109969836584681402285424333066033985088644580400103493397042"
		+ "756718644338377048603786162277173854562306587467901408672332763671875";

	/// <summary>Texts .NET reads as numbers: signs, white space, points, exponents and a trailing '\0'.</summary>
	public static string[] Numbers() =>
	[
		"0", "-0", "+0", "1", "-1", "+1", " 1 ", "\t1\n", "\v1\f", "\r-2.5\r", "1.", ".5", "-.5", "1.5e3", "1E5", "1e+05", "1e-5", "-0e5",
		"00012.3400", "0.1", "1e-1", "100e-3", "1\0", "1\0\0", "1 \0", "123456789", "4503599627370497.5", "1.e5", "0e999999999999",
		"1e0000000001", "-0.0e-999999999999",
	];

	/// <summary>Texts past 17 significant digits, and near the halfway points between two doubles, which round to even.</summary>
	public static string[] Digits() =>
	[
		"3.14159265358979323846264338327950288419716939937510", "0.30000000000000000000000000000000000001", "123456789012345678901234567890",
		"9007199254740993", "9007199254740993.0000000000000000000001", "9007199254740995", "9007199254740992.9999999999999999999999",
		"2.2250738585072011e-308", "2.2250738585072012e-308", "0.1000000000000000055511151231257827021181583404541015625",
		"1.7976931348623157e308", "1.7976931348623158e308", "1.7976931348623159e308", "0.000001234567890123456789012345678901234567890",
	];

	/// <summary>Texts at either end of the doubles: subnormals, overflow to an infinity and underflow to zero.</summary>
	public static string[] Extremes() =>
	[
		"4.9406564584124654e-324", "5e-324", "2.4703282292062327e-324", "2.4703282292062328e-324", "1e-323", "2.225073858507201e-308",
		"1e308", "1e309", "-1e309", "1e-400", "-1e-400", "1e2147483647", "1e2147483648", "-1e999999999999", "1e-99999999999",
		"0.000000000000000000000000000000000000000000000000000000000000000000000000000000001e-243",
	];

	/// <summary>Infinity, -Infinity and NaN in any case and with a sign, which .NET reads between any of Unicode's white space.</summary>
	public static string[] Symbols() =>
	[
		"Infinity", "infinity", "INFINITY", "-Infinity", "+Infinity", "-infinity", "+iNfInItY", "NaN", "nan", "NAN", "-NaN", "+NaN", " NaN ",
		"\u00A0NaN\u00A0", "\u2000Infinity", "\u0085-Infinity\u3000", "\tInfinity\t", "\u2028nan\u2029",
	];

	/// <summary>Texts .NET does not read: each malformed form, and forms that the targets' own parsers read.</summary>
	public static string[] Malformed() =>
	[
		"", " ", "\0", ".", "-", "+", "-.", "e5", "-e5", ".e1", "+.e1", "1e", "1e+", "1e-", "1e5.5", "1.2.3", "1..2", "--1", "+-1", "-+1", "- 1",
		"+ 1", "1-", "1+", "(1)", "\u22121", "\u20131", "1\u00A0", "\u00A01", "\u20001", "1 1", "\01", "1\0 ", "1\0x", "1 \0 \0", "1_000",
		"0x10", "1d", "1f", "1L", "\uFF11", "\u0661", "Inf", "-Inf", "\u221E", "NaN\0", "\0NaN", "Infinity\0", "Infinityx", "Infinity 1",
		"- Infinity", "- NaN", "--Infinity", "+-Infinity", "-+NaN", "++NaN", "Infinity+", "\u0131nfinity", "1e1,0", "\u200B1", "1\uFEFF",
	];

	/// <summary>Texts with ',' among the digits, which only a style with AllowThousands skips, after a digit and before the point.</summary>
	public static string[] Grouped() =>
	[
		"1,2", "1,,2", "1,", "1, ", "1,\0", "1,.5", "1,e5", "0,1", "0,,.", "1,234,567.25", "-1,000e-3", ",1", "-,1", "+,1", ".,5", "1.5,",
		"1,2.3,4", "1, 2", ",", "1.2e3,4", "1e,1",
	];

	/// <summary>
	/// Halfway points between two doubles, written exactly, each as its significand: 1 + 2^-53, the one below 0.1,
	/// 2^1024 - 2^970 above the greatest double, 2^-1075 and 3 * 2^-1075 among the subnormals, and 2^-1022 - 2^-1075 below
	/// the least normal double, of 768 significant digits.
	/// </summary>
	public static string[] Halves() => [OnePlusHalf, BelowPointOne, AboveGreatest, HalfOfLeast, ThreeHalvesOfLeast, BelowLeastNormal];

	/// <summary>The exponent of each of <see cref="Halves"/> in order.</summary>
	public static int[] HalfExponents() => [0, -2, 308, -324, -324, -308];

	/// <summary>TryParse of a string, with NumberStyles.Float, or with the style of the overload without one.</summary>
	public static bool TryRead(string? text, bool grouped, out double value) =>
		grouped ? double.TryParse(text, CultureInfo.InvariantCulture, out value) : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);

	/// <summary>TryParse of the text between the first and the last char of a span, as a parser reads a token of its source.</summary>
	public static bool TryReadSpan(string text, bool grouped, out double value)
	{
		ReadOnlySpan<char> source = "<" + text + ">";
		var end = source.Length - 1;
		if (grouped)
			return double.TryParse(source[1..end], CultureInfo.InvariantCulture, out value);
		return double.TryParse(source.Slice(1, text.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
	}

	/// <summary>Parse of a string, which throws for a text that is not a number and for null.</summary>
	public static double Read(string? text, bool grouped)
	{
#pragma warning disable CS8604 // The sample passes null, for which Parse throws ArgumentNullException, and Dart's ! would throw first.
		if (grouped)
			return double.Parse(text, CultureInfo.InvariantCulture);
		return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
#pragma warning restore CS8604
	}

	/// <summary>Parse of the text inside a longer string, as AsSpan of a start and a length gives it.</summary>
	public static double ReadSpan(string text, bool grouped)
	{
		var source = "<" + text + ">";
		var length = text.Length;
		if (grouped)
			return double.Parse(source.AsSpan(1, length), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
		return double.Parse(source.AsSpan(1, length), NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	/// <summary>Parse of the text inside a span of chars.</summary>
	public static double ReadChars(string text, bool grouped)
	{
		ReadOnlySpan<char> source = "<" + text + ">";
		if (grouped)
			return double.Parse(source.Slice(1, text.Length), CultureInfo.InvariantCulture);
		return double.Parse(source.Slice(1, text.Length), NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// A halfway point with its exponent, the texts just above and just below it, and each again past 800 significant
	/// digits, which a parser reads to the last nonzero digit.
	/// </summary>
	public static string[] Around(string significand, int exponent)
	{
		var last = significand.Length - 1;
		var below = significand.Substring(0, last) + (char)(significand[last] - 1);
		var zeros = "";
		for (var i = 0; i < 900; i++)
			zeros += "0";
		var power = "e" + exponent;
		return
		[
			significand + power, significand + "1" + power, below + power, significand + zeros + power, significand + zeros + "1" + power,
			below + zeros + "1" + power,
		];
	}

	/// <summary>Texts of more than 800 digits: a 1 behind 900 zeros, its tenth behind 900 more, and 900 nines.</summary>
	public static string[] LongTexts()
	{
		var zeros = "";
		var nines = "";
		var grouped = "";
		for (var i = 0; i < 900; i++)
		{
			zeros += "0";
			nines += "9";
			grouped += ",000";
		}

		return ["1" + zeros + "e-900", "0." + zeros + "1e901", "0." + nines, nines + "e-900", "-" + nines + "e-1209", "1" + grouped, "1" + zeros + "e-1209"];
	}
}
