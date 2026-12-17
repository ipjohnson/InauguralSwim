using System.Buffers.Binary;

namespace InauguralSwim.Tests.Samples;

/// <summary>A big-endian table of a font file, read as OpenType's reader reads it.</summary>
internal readonly ref struct BigEndianTable
{
	private readonly ReadOnlySpan<byte> _data;

	public BigEndianTable(ReadOnlySpan<byte> data)
	{
		_data = data;
	}

	public int U16(int offset) => BinaryPrimitives.ReadUInt16BigEndian(_data[offset..]);

	public int S16(int offset) => BinaryPrimitives.ReadInt16BigEndian(_data[offset..]);

	public uint U32(int offset) => BinaryPrimitives.ReadUInt32BigEndian(_data[offset..]);
}

/// <summary>A pair of a glyph and its kerning, as a kerning table holds them.</summary>
internal readonly record struct Kern(ushort Second, short Value);

/// <summary>A short field and a ushort field stepped and compound-assigned.</summary>
internal sealed class ShortCounter
{
	private short _signed = short.MaxValue - 1;
	private ushort _unsigned = ushort.MaxValue - 1;

	public int Signed => _signed;

	public int Unsigned => _unsigned;

	public void Tick()
	{
		unchecked
		{
			_signed++;
			_signed += 2;
			++_unsigned;
			_unsigned += 3;
		}
	}
}

/// <summary>
/// Shorts and ushorts: read from bytes with BinaryPrimitives in both byte orders, cast and stepped with a wrap to 16 bits,
/// held in arrays, spans, lists, a tuple, a record and a dictionary, compared and written as text.
/// </summary>
internal static class Shorts
{
	private const short Low = -300;
	private const ushort High = 60000;

	private static ReadOnlySpan<byte> Font => [0x00, 0x01, 0xFF, 0x38, 0x80, 0x00, 0x7F, 0xFF, 0xDE, 0xAD, 0xBE, 0xEF, 0x12];

	private static ReadOnlySpan<ushort> Glyphs => [3, 65535, 40000, 0];

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>Each read of BinaryPrimitives at each offset of the bytes, little-endian and big-endian.</summary>
	public static int Reads()
	{
		var sum = 0;
		var bytes = Font.ToArray();
		for (var at = 0; at + 4 <= Font.Length; at++)
		{
			sum = Mix(sum, BinaryPrimitives.ReadInt16LittleEndian(Font[at..]));
			sum = Mix(sum, BinaryPrimitives.ReadInt16BigEndian(bytes.AsSpan(at)));
			sum = Mix(sum, BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at, 2)));
			sum = Mix(sum, BinaryPrimitives.ReadUInt16BigEndian(Font.Slice(at)));
			sum = Mix(sum, (int)(BinaryPrimitives.ReadUInt32LittleEndian(Font[at..]) % 1000003));
			var big = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan()[at..]);
			sum = Mix(sum, (int)(big >> 16));
			sum = Mix(sum, unchecked((int)big));
		}

		var table = new BigEndianTable(Font);
		sum = Mix(sum, table.U16(2) + table.S16(2) + table.S16(4) + table.U16(4));
		sum = Mix(sum, (int)(table.U32(8) & 0xFFFFFF));
		try
		{
			sum = Mix(sum, table.U16(12));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 77);
		}

		try
		{
			sum = Mix(sum, (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(10)));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 78);
		}

		return sum;
	}

	/// <summary>Casts to short and to ushort that wrap, from an int, a long, a uint, a char, a double and each other.</summary>
	public static int Casts(int big, long wide, uint word, char unit, double real)
	{
		unchecked
		{
			var sum = Mix(0, (short)big);
			sum = Mix(sum, (short)-big);
			sum = Mix(sum, (ushort)big);
			sum = Mix(sum, (ushort)-big);
			sum = Mix(sum, (short)wide);
			sum = Mix(sum, (ushort)wide);
			sum = Mix(sum, (short)word);
			sum = Mix(sum, (ushort)word);
			sum = Mix(sum, (short)unit);
			sum = Mix(sum, (ushort)unit);
			sum = Mix(sum, (short)real);
			sum = Mix(sum, (ushort)(real * 40));
			var signed = (short)big;
			var unsigned = (ushort)signed;
			sum = Mix(sum, unsigned);
			sum = Mix(sum, (short)unsigned);
			sum = Mix(sum, (sbyte)signed);
			sum = Mix(sum, (byte)unsigned);
			sum = Mix(sum, (char)signed);
			sum = Mix(sum, (short)(byte)big);
			sum = Mix(sum, (int)(uint)signed);
			ushort fromChar = unit;
			long longer = signed;
			double real16 = unsigned;
			uint word16 = unsigned;
			sum = Mix(sum, fromChar);
			sum = Mix(sum, (int)(longer * 3));
			sum = Mix(sum, (int)(real16 / 2));
			return Mix(sum, (int)(word16 % 1000));
		}
	}

	/// <summary>Steps and compound assignments of short and ushort locals and elements past their bounds.</summary>
	public static int Steps(short delta = -3)
	{
		unchecked
		{
			short small = short.MinValue;
			small--;
			var sum = Mix(0, small);
			small += delta;
			sum = Mix(sum, small);
			ushort top = ushort.MaxValue;
			++top;
			sum = Mix(sum, top);
			top -= 2;
			sum = Mix(sum, top);
			var values = new short[3];
			values[0] = short.MaxValue;
			++values[0];
			values[1] = Low;
			values[1] *= 200;
			values[2] -= 1;
			var seconds = new ushort[2];
			seconds[0] = High;
			seconds[0] += High;
			seconds[1]--;
			seconds[1] >>= 4;
			foreach (var value in values)
				sum = Mix(sum, value);
			foreach (var second in seconds)
				sum = Mix(sum, second);
			var counter = new ShortCounter();
			counter.Tick();
			counter.Tick();
			sum = Mix(sum, counter.Signed);
			return Mix(sum, counter.Unsigned);
		}
	}

	/// <summary>Arithmetic of shorts and ushorts, which C# computes as ints, and their CompareTo.</summary>
	public static int Arithmetic(short a, ushort b)
	{
		var sum = Mix(0, a + b);
		sum = Mix(sum, a * b);
		sum = Mix(sum, b / a);
		sum = Mix(sum, ~a);
		sum = Mix(sum, -b);
		sum = Mix(sum, b << 3);
		sum = Mix(sum, a >> 2);
		sum = Mix(sum, a.CompareTo(Low));
		sum = Mix(sum, Low.CompareTo(a));
		sum = Mix(sum, b.CompareTo(High));
		sum = Mix(sum, High.CompareTo(b) * 2);
		return Mix(sum, a < b ? 1 : 0);
	}

	/// <summary>
	/// The pairs of a kerning table: a list of tuples of a ushort and a short sorted by the ushort, spread into arrays, a
	/// record of them, a span of each array, a table of constant ushorts, a dictionary and the text of each.
	/// </summary>
	public static int Collections()
	{
		var table = new BigEndianTable(Font);
		var pairs = new List<(ushort Second, short Value)>(3);
		for (var p = 0; p < 3; p++)
			pairs.Add(((ushort)table.U16(4 * p), unchecked((short)(table.S16((4 * p) + 2) * 3))));
		pairs.Sort((a, b) => a.Second.CompareTo(b.Second));
		var seconds = new List<ushort>();
		var values = new List<short>();
		foreach (var (second, value) in pairs)
		{
			seconds.Add(second);
			values.Add(value);
		}

		ushort[] secondArray = [.. seconds];
		short[] valueArray = [];
		valueArray = [.. values];
		var sum = 0;
		for (var i = 0; i < secondArray.Length; i++)
			sum = Mix(sum, secondArray[i] + valueArray[i]);
		var kern = new Kern(secondArray[0], valueArray[0]);
		sum = Mix(sum, kern == new Kern(secondArray[0], valueArray[0]) ? kern.Second : kern.Value);
		ReadOnlySpan<short> span = valueArray;
		sum = Mix(sum, span[1..][0]);
		foreach (var glyph in Glyphs)
			sum = Mix(sum, glyph);
		var counts = new Dictionary<ushort, int>();
		foreach (var second in secondArray)
			counts[second] = counts.GetValueOrDefault(second) + 1;
		sum = Mix(sum, counts.Count);
		return Mix(sum, $"{secondArray[1]}:{valueArray[2]}:{Low}".Length);
	}

	public static int Probe()
	{
		var sum = Reads();
		sum = Mix(sum, Casts(100000, 0x1_0000_8001L, 0xFFFF_7F10u, 'ꯍ', 1234.75));
		sum = Mix(sum, Steps());
		sum = Mix(sum, Arithmetic(-1234, 54321));
		return Mix(sum, Collections());
	}
}
