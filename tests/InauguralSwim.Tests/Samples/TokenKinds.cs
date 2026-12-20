using System.Globalization;

namespace InauguralSwim.Tests.Samples;

/// <summary>The kind of a token of a parser, whose name an error message writes.</summary>
internal enum LexemeKind
{
	Id,
	Arrow,
	Number = 7,
}

/// <summary>The sides of a box that a border draws, whose text joins the names of its set flags.</summary>
[Flags]
internal enum Sides
{
	None = 0,
	Top = 1,
	Right = 2,
	Bottom = 4,
	Left = 8,
	Vertical = 5,
	All = 15,
	Mark = int.MinValue,
}

/// <summary>A token whose kind a property reads, which counts its reads.</summary>
internal sealed class Lexeme
{
	private readonly LexemeKind _kind;

	public Lexeme(LexemeKind kind)
	{
		_kind = kind;
	}

	public int Reads { get; private set; }

	public LexemeKind Kind
	{
		get
		{
			Reads++;
			return _kind;
		}
	}
}

/// <summary>
/// Enum values written as text, in a hole of a string and by ToString, of an enum with [Flags] too, double.IsNegative,
/// casts to float, char and a Func as SplashTheMusical's app writes them, checked arithmetic of ints, == and !=
/// of nullable values, ushort.Parse, uint.CompareTo and bool.CompareTo.
/// </summary>
internal static class TokenKinds
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Mix(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return Mix(sum, text.Length);
	}

	private static bool Match(string text, out LexemeKind? kind)
	{
		if (text.Length == 0)
			kind = null;
		else
			kind = text == "->" ? LexemeKind.Arrow : LexemeKind.Id;
		return text.Length > 0;
	}

	private static int? Count(int index) => index == 0 ? null : index + 2;

	private static bool? Flag(int index) => index == 0 ? null : index == 1;

	private static string Error(int line, Lexeme token) => $"Parse error on line {line}: got '{token.Kind}'";

	public static int ProbeEnumText()
	{
		var sum = 0;
		var token = new Lexeme(LexemeKind.Arrow);
		sum = Mix(sum, Error(3, token));
		sum = Mix(sum, token.Reads);
		sum = Mix(sum, $"{LexemeKind.Number} {(LexemeKind)3} {(LexemeKind)(-4)} {LexemeKind.Id}");
		sum = Mix(sum, new Lexeme(LexemeKind.Number).Kind.ToString());
		Sides[] all = [Sides.None, Sides.Top, Sides.Top | Sides.Right, Sides.Vertical, (Sides)7, (Sides)16, Sides.All, (Sides)31, Sides.Mark, Sides.Mark | Sides.Top, Sides.Left | Sides.Mark];
		foreach (var sides in all)
		{
			sum = Mix(sum, sides.ToString());
			sum = Mix(sum, $"[{sides}]");
		}

		return sum;
	}

	private static (double Width, double Height) Size(double width, double height) => ((float)(width / 3), (float)height);

	private static double Wide(double width) => width * 2;

	public static int ProbeCasts()
	{
		var sum = 0;
		double tenth = 0.1, third = 1.0 / 3, huge = 1e40, zero = -0.0;
		var odd = 16777217;
		sum = Mix(sum, $"{(double)(float)tenth} {Wide((float)third)} {(double)(float)odd} {(double.IsPositiveInfinity((double)(float)huge) ? 1 : 0)} {(double)(float)zero} {(double)(float)double.NaN}");
		var (width, height) = Size(1, 0.2);
		sum = Mix(sum, $"{width} {height}");
		var digits = new char[6];
		var fraction = 123456L;
		for (var i = digits.Length - 1; i >= 0; i--)
		{
			digits[i] = (char)('0' + (fraction % 10));
			fraction /= 10;
		}

		sum = Mix(sum, new string(digits));
		var wide = 70000u;
		sum = Mix(sum, unchecked((char)(wide + 65)));
		var length = (Func<string, int>)(text => text.Length * 2);
		sum = Mix(sum, length("abc"));
		var total = 0;
		foreach (var part in new[] { "ab", "cde", "f" })
			total = checked(total + part.Length * 3 - 1);
		sum = Mix(sum, total);
		var one = 1;
		try
		{
			sum = Mix(sum, checked(int.MaxValue - 1 + one));
			sum = Mix(sum, checked(int.MaxValue + one));
		}
		catch
		{
			sum = Mix(sum, 77);
		}

		try
		{
			sum = Mix(sum, checked(65536 * (one * 32768)));
		}
		catch
		{
			sum = Mix(sum, 78);
		}

		var bytes = 0L;
		foreach (var part in new[] { "ab", "cde" })
			bytes = checked(bytes + part.Length + 128);
		sum = Mix(sum, (int)bytes);
		try
		{
			bytes = checked(long.MaxValue - 200 + bytes);
			sum = Mix(sum, (int)(bytes % 1000));
			bytes = checked(long.MinValue + 5 - bytes);
		}
		catch
		{
			sum = Mix(sum, 80);
		}

		return sum;
	}

	public static int ProbeNumberMembers()
	{
		var sum = 0;
		double[] values = [-0.0, 0.0, -1.5, 2, double.NegativeInfinity, double.PositiveInfinity, double.NaN, -double.Epsilon];
		foreach (var value in values)
			sum = Mix(sum, double.IsNegative(value) ? 1 : 0);
		foreach (var text in new[] { "->", "id", "" })
		{
			var matched = Match(text, out var kind);
			sum = Mix(sum, (matched && kind == LexemeKind.Arrow) ? 1 : 0);
			sum = Mix(sum, kind != LexemeKind.Id ? 1 : 0);
			sum = Mix(sum, LexemeKind.Arrow == kind ? 1 : 0);
		}

		for (var i = 0; i < 3; i++)
		{
			var a = Count(i);
			for (var j = 0; j < 3; j++)
			{
				var b = Count(j);
				sum = Mix(sum, (a == b ? 2 : 0) + (a != b ? 1 : 0) + (a == 3 ? 4 : 0) + (a != 4 ? 8 : 0));
			}
		}

		for (var i = 0; i < 3; i++)
		{
			var flag = Flag(i);
			sum = Mix(sum, flag == true ? 1 : flag == false ? 2 : 3);
		}
		const string escaped = "\\u00e9\\uFFFF";
		sum = Mix(sum, ushort.Parse(escaped.AsSpan(2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
		sum = Mix(sum, (char)ushort.Parse(escaped.AsSpan(8, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
		sum = Mix(sum, ushort.Parse("65535", CultureInfo.InvariantCulture));
		try
		{
			sum = Mix(sum, ushort.Parse("10000".AsSpan(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
		}
		catch
		{
			sum = Mix(sum, 79);
		}

		uint[] bits = [0u, 7u, 0x80000000u, 0xFFFFFFFFu];
		foreach (var a in bits)
		{
			foreach (var b in bits)
				sum = Mix(sum, a.CompareTo(b));
		}

		bool[] truths = [false, true];
		foreach (var a in truths)
		{
			foreach (var b in truths)
				sum = Mix(sum, a.CompareTo(b));
		}
		return sum;
	}

	private static readonly LexemeKind[] Operators = BuildOperators();

	private static LexemeKind[] BuildOperators() => [LexemeKind.Arrow, LexemeKind.Number, LexemeKind.Arrow];

	/// <summary>Array.IndexOf and Array.LastIndexOf of an array of enums, as STM's <c>Array.IndexOf(ScreenActions, kind)</c>.</summary>
	public static int ProbeEnumIndexOf()
	{
		var sum = 0;
		foreach (var kind in new[] { LexemeKind.Id, LexemeKind.Arrow, LexemeKind.Number })
		{
			sum = Mix(sum, Array.IndexOf(Operators, kind));
			sum = Mix(sum, Array.IndexOf(Operators, kind, 1));
			sum = Mix(sum, Array.LastIndexOf(Operators, kind));
		}

		return sum;
	}
}
