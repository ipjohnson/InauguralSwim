using System.Globalization;
using System.Numerics;

namespace InauguralSwim.Tests.Samples;

/// <summary>The weight of a font, whose names a CSS reader writes and hashes.</summary>
internal enum Weight
{
	Thin = 100,
	Normal = 400,
	Bold = 700,
}

/// <summary>A flag of a byte, whose hash is its value.</summary>
internal enum GlyphFlag : byte
{
	None,
	Start,
	End = 200,
}

/// <summary>A uint field that a method of NumberMembers shifts by ref.</summary>
internal sealed class Register
{
	private uint _bits = 0x80000001u;

	public uint Shifted(uint low)
	{
		NumberMembers.Shift(ref _bits, low);
		return _bits;
	}
}

/// <summary>
/// int.Parse, int.TryParse, uint.Parse and uint.TryParse of a style and of a span, TryFormat of an int, a uint and a long,
/// ToString of an int with D and X, Math.Round with digits and a MidpointRounding, Math.Min and Math.Max of ints, longs,
/// uints, shorts, ushorts and bytes, PopCount, a uint passed by ref,
/// double.IsInteger and double.Equals, the text and hash of an enum, and Convert.FromBase64String.
/// </summary>
internal static class NumberMembers
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Mix(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return Mix(sum, text.Length);
	}

	/// <summary>An int of a CSS nth argument, or -1 for a text it does not parse.</summary>
	public static int Nth(string text) => int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) ? value : -1;

	/// <summary>The bits of a hex color of six digits, or 0.</summary>
	public static uint Color(string text)
	{
		if (!uint.TryParse(text.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var bits))
			return 0;
		return bits;
	}

	public static int Parses()
	{
		var sum = 0;
		string[] texts = ["42", "-7", "+3", " 12 ", "0x1F", "1F", "ff", "FFFFFFFF", "2147483647", "2147483648", "-2147483648", "4294967295", "", "-0", "12\0"];
		foreach (var text in texts)
		{
			sum = Mix(sum, Nth(text));
			sum = Mix(sum, int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var none) ? none : -2);
			sum = Mix(sum, int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer) ? integer : -3);
			sum = Mix(sum, int.TryParse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var hex) ? hex : -4);
			sum = Mix(sum, uint.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var unsigned) ? (int)(unsigned % 100000u) : -5);
			sum = Mix(sum, uint.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var signed) ? (int)(signed % 7u) : -6);
		}

		var id = "msg:17";
		sum = Mix(sum, int.TryParse(id.AsSpan(4), NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? number : -1);
		sum = Mix(sum, int.Parse(id.AsSpan(4), CultureInfo.InvariantCulture));
		sum = Mix(sum, int.Parse("e-12".AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
		sum = Mix(sum, int.Parse("#80ff00".AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
		sum = Mix(sum, (int)(Color("#ff8000") >> 8));
		sum = Mix(sum, (int)(uint.Parse("ffffffff", NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture) >> 4));
		sum = Mix(sum, (int)(uint.Parse("3000000000", CultureInfo.InvariantCulture) / 1000u));
		sum = Mix(sum, int.Parse(" 99", NumberStyles.AllowLeadingWhite | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
		bool[] radixes = [false, true];
		foreach (var hex in radixes)
			sum = Mix(sum, int.TryParse("&#x41;".AsSpan(3, 2), hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var code) ? code : -7);
		try
		{
			sum = Mix(sum, int.Parse("99999999999", NumberStyles.None, CultureInfo.InvariantCulture));
		}
		catch
		{
			sum = Mix(sum, 77);
		}

		try
		{
			sum = Mix(sum, (int)uint.Parse("-1", NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture));
		}
		catch
		{
			sum = Mix(sum, 78);
		}

		return sum;
	}

	public static int Formats()
	{
		var sum = 0;
		Span<char> room = stackalloc char[24];
		int[] ints = [0, 7, -7, 1234567, int.MaxValue, int.MinValue];
		foreach (var value in ints)
		{
			var written = value.TryFormat(room, out var count, default, CultureInfo.InvariantCulture);
			sum = Mix(sum, written ? new string(room[..count]) : "no");
			written = value.TryFormat(room[20..], out count, provider: CultureInfo.InvariantCulture);
			sum = Mix(sum, written ? new string(room.Slice(20, count)) : "short");
			sum = Mix(sum, value.ToString("x2", CultureInfo.InvariantCulture));
			sum = Mix(sum, value.ToString("X8", CultureInfo.InvariantCulture));
			sum = Mix(sum, value.ToString("D5", CultureInfo.InvariantCulture));
			sum = Mix(sum, value.ToString("x"));
		}

		long[] longs = [0L, -1L, 9007199254740993L, long.MinValue, long.MaxValue];
		foreach (var value in longs)
		{
			sum = Mix(sum, value.TryFormat(room, out var count, provider: CultureInfo.InvariantCulture) ? new string(room[..count]) : "no");
			sum = Mix(sum, value.TryFormat(room[..10], out count, provider: CultureInfo.InvariantCulture) ? count : -1);
			sum = Mix(sum, "Step " + value.ToString(CultureInfo.InvariantCulture));
		}

		var unsigned = 4000000000u;
		sum = Mix(sum, unsigned.TryFormat(room, out var digits, default, CultureInfo.InvariantCulture) ? new string(room[..digits]) : "no");
		sum = Mix(sum, unsigned.ToString() + "/" + unsigned.ToString(CultureInfo.InvariantCulture));
		Span<char> shortest = stackalloc char[32];
		sum = Mix(sum, Math.Abs(-0.1).TryFormat(shortest, out var length, "R", CultureInfo.InvariantCulture) ? new string(shortest[..length]) : "no");
		var chars = new char[3];
		sum = Mix(sum, 255.TryFormat(chars, out var three) ? three * 10 + chars[2] : -1);
		return Mix(sum, Math.Abs(-42).TryFormat(chars.AsSpan(1), out var two) ? two : -1);
	}

	/// <summary>A rounded value as thousandths, which the probe mixes as an int.</summary>
	private static int Thousandths(double value) => (int)Math.Floor(value * 1000 + 0.5);

	public static int Rounds()
	{
		var sum = 0;
		double[] values = [0.5, 1.5, 2.5, -2.5, 0.125, 0.375, 1.005, 2.675, -0.0049, 123.4567, 0.285, -1e-9];
		foreach (var value in values)
		{
			sum = Mix(sum, Thousandths(Math.Round(value, 2)));
			sum = Mix(sum, Thousandths(Math.Round(value, MidpointRounding.AwayFromZero)));
			sum = Mix(sum, Thousandths(Math.Round(value, 2, MidpointRounding.AwayFromZero)));
			sum = Mix(sum, Thousandths(Math.Round(value, 1, MidpointRounding.ToEven)));
			sum = Mix(sum, Thousandths(Math.Round(value, 2, MidpointRounding.ToZero)));
			sum = Mix(sum, Thousandths(Math.Round(value, 2, MidpointRounding.ToNegativeInfinity)));
			sum = Mix(sum, Thousandths(Math.Round(value, 2, MidpointRounding.ToPositiveInfinity)));
		}

		sum = Mix(sum, Math.Round(1e17 + 2, 2, MidpointRounding.AwayFromZero) == 1e17 + 2 ? 1 : 0);
		sum = Mix(sum, 1.0 / Math.Round(-0.4, MidpointRounding.AwayFromZero) < 0 ? 1 : 0);
		sum = Mix(sum, double.IsNaN(Math.Round(double.NaN, 3, MidpointRounding.AwayFromZero)) ? 1 : 0);
		try
		{
			sum = Mix(sum, Thousandths(Math.Round(1.5, 16, MidpointRounding.ToEven)));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 79);
		}

		return sum;
	}

	public static int Bits()
	{
		var sum = 0;
		int[] values = [0, 1, 0xFF, 0x3, 0x55, -1, int.MinValue];
		foreach (var value in values)
		{
			sum = Mix(sum, BitOperations.PopCount(unchecked((uint)value) & 0xFF));
			sum = Mix(sum, BitOperations.PopCount(unchecked((uint)value)));
			sum = Mix(sum, Math.Min(value, 7));
			sum = Mix(sum, Math.Max(value, -7));
		}

		long[] longs = [long.MinValue, -1L, 0L, 9007199254740993L, long.MaxValue];
		foreach (var value in longs)
		{
			sum = Mix(sum, (int)(Math.Min(value, 9007199254740992L) % 1000L));
			sum = Mix(sum, (int)(Math.Max(value, -5L) % 1000L));
		}

		sum = Mix(sum, UIntBounds(0u));
		sum = Mix(sum, UIntBounds(7u));
		sum = Mix(sum, UIntBounds(0x7FFFFFFFu));
		sum = Mix(sum, UIntBounds(0x80000000u));
		sum = Mix(sum, UIntBounds(uint.MaxValue));

		var bits = 0x0FFFFFFFu;
		Shift(ref bits, 0xAu);
		sum = Mix(sum, (int)(bits % 1000u));
		ShiftTwice(ref bits, 0x5u);
		sum = Mix(sum, (int)(bits % 1000u));
		sum = Mix(sum, (int)(new Register().Shifted(0x3u) % 1000u));

		ushort wide = 60000;
		byte small = 200;
		short negative = -300;
		sum = Mix(sum, Math.Min(wide, (ushort)1000) + Math.Max(wide, (ushort)1000));
		sum = Mix(sum, Math.Min(small, (byte)7) + Math.Max(small, (byte)7));
		sum = Mix(sum, Math.Min(negative, (short)-2) + Math.Max(negative, (short)-2));

		double[] doubles = [0.0, -0.0, 2.0, 2.5, -3.0, 1e300, double.NaN, double.PositiveInfinity];
		foreach (var value in doubles)
		{
			sum = Mix(sum, double.IsInteger(value) ? 1 : 0);
			foreach (var other in doubles)
				sum = Mix(sum, value.Equals(other) ? 1 : 0);
		}

		return sum;
	}

	public static void Shift(ref uint bits, uint low) => bits = (bits << 4) | low;

	private static void ShiftTwice(ref uint bits, uint low)
	{
		Shift(ref bits, low);
		Shift(ref bits, low);
	}

	private static int UIntBounds(uint value) => Mix((int)(Math.Min(value, 0x10FFFFu) % 1000u), (int)(Math.Max(value, 0x80000001u) % 1000u));

	public static int Enums()
	{
		var sum = 0;
		Weight[] weights = [Weight.Thin, Weight.Normal, Weight.Bold, (Weight)500];
		foreach (var weight in weights)
		{
			sum = Mix(sum, weight.ToString());
			sum = Mix(sum, weight.GetHashCode());
		}

		GlyphFlag[] flags = [GlyphFlag.None, GlyphFlag.Start, GlyphFlag.End];
		foreach (var flag in flags)
		{
			sum = Mix(sum, flag.ToString());
			sum = Mix(sum, flag.GetHashCode());
		}

		return Mix(sum, Heaviest(weights).ToString());
	}

	private static Weight Heaviest(Weight[] weights)
	{
		var heaviest = weights[0];
		foreach (var weight in weights)
		{
			if (weight > heaviest)
				heaviest = weight;
		}

		return heaviest;
	}

	public static int Base64()
	{
		var sum = 0;
		string[] texts = ["", "QQ==", "QUI=", "QUJD", "iVBORw0KGgo=", " SGVs\nbG8= "];
		foreach (var text in texts)
		{
			var bytes = System.Convert.FromBase64String(text);
			sum = Mix(sum, bytes.Length);
			foreach (var b in bytes)
				sum = Mix(sum, b);
		}

		try
		{
			sum = Mix(sum, System.Convert.FromBase64String("QQ=A").Length);
		}
		catch
		{
			sum = Mix(sum, 80);
		}

		return sum;
	}

	public static int Probe()
	{
		var sum = Parses();
		sum = Mix(sum, Formats());
		sum = Mix(sum, Rounds());
		sum = Mix(sum, Bits());
		sum = Mix(sum, Enums());
		return Mix(sum, Base64());
	}
}
