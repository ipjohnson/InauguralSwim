namespace InauguralSwim.Tests.Samples;

/// <summary>A kind held in a byte, as a lexer packs its tokens.</summary>
internal enum Shade : byte
{
	None,
	Light = 100,
	Dark = 250,
}

/// <summary>A token whose kind and value are bytes.</summary>
internal readonly record struct Packed(Shade Kind, int Start, byte Value = 0);

/// <summary>A byte field stepped and assigned with compound operators.</summary>
internal sealed class ByteCounter
{
	private byte _count;

	public byte Count => _count;

	public void Add(int amount) => _count = unchecked((byte)(_count + amount));

	public void Tick()
	{
		unchecked
		{
			_count++;
			_count += 100;
		}
	}
}

/// <summary>
/// Bytes: locals, fields, parameters, arrays and spans of them, casts and compound assignments that wrap to 0 to 255,
/// arithmetic, an enum of byte, a list and a dictionary of bytes, and a table of constant bytes.
/// </summary>
internal static class Bytes
{
	private const byte Initial = 7;

	private static ReadOnlySpan<byte> Table => [1, 0, 255, 128, 2, 0];

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>The little-endian unsigned 16-bit value at the index of a table of bytes.</summary>
	public static int U16(ReadOnlySpan<byte> table, int index) => table[2 * index] | (table[(2 * index) + 1] << 8);

	/// <summary>The sum of the bytes, wrapped to a byte.</summary>
	public static byte Checksum(ReadOnlySpan<byte> bytes)
	{
		byte sum = 0;
		foreach (var value in bytes)
			sum = unchecked((byte)(sum + value));
		return sum;
	}

	/// <summary>Writes the low byte of each char of the text to the span.</summary>
	public static void Ascii(string text, Span<byte> span)
	{
		for (var i = 0; i < text.Length; i++)
			span[i] = unchecked((byte)text[i]);
	}

	public static int Find(ReadOnlySpan<byte> bytes, byte wanted)
	{
		for (var i = 0; i < bytes.Length; i++)
		{
			if (bytes[i] == wanted)
				return i;
		}

		return -1;
	}

	public static byte[] Doubled(byte[] values)
	{
		var result = new byte[values.Length];
		for (var i = 0; i < values.Length; i++)
			result[i] = unchecked((byte)(values[i] * 2));
		return result;
	}

	/// <summary>Steps and compound assignments of byte locals and elements, which wrap.</summary>
	public static int Steps()
	{
		unchecked
		{
			byte small = 250;
			small += 10;
			var sum = Mix(0, small);
			--small;
			sum = Mix(sum, small);
			small -= 10;
			sum = Mix(sum, small);
			byte top = byte.MaxValue;
			++top;
			sum = Mix(sum, top);
			var flags = new byte[3];
			flags[0] = 255;
			++flags[0];
			flags[1] += 200;
			flags[1] += 100;
			flags[2] = Initial;
			flags[2] *= 40;
			flags[2] >>= 1;
			sum = Mix(sum, flags[0]);
			sum = Mix(sum, flags[1]);
			return Mix(sum, flags[2]);
		}
	}

	/// <summary>
	/// Casts to byte from an int, a negative int, a long, a uint, a char, an sbyte and a double in range, and to sbyte
	/// from a uint and a byte.
	/// </summary>
	public static int Casts(int big, long wide, uint word, char unit, sbyte signed, double real)
	{
		unchecked
		{
			var sum = Mix(0, (byte)big);
			sum = Mix(sum, (byte)-big);
			sum = Mix(sum, (byte)wide);
			sum = Mix(sum, (byte)word);
			sum = Mix(sum, (byte)unit);
			sum = Mix(sum, (byte)signed);
			sum = Mix(sum, (byte)Math.Clamp(real, 0, 255));
			sum = Mix(sum, (byte)Math.Clamp(-real, 0, 255));
			sum = Mix(sum, (sbyte)word);
			var low = (byte)big;
			return Mix(sum, (sbyte)low);
		}
	}

	/// <summary>Arithmetic of bytes, which C# computes as ints.</summary>
	public static int Arithmetic(byte a, byte b)
	{
		var sum = Mix(0, a + b);
		sum = Mix(sum, a * b);
		sum = Mix(sum, a / b);
		sum = Mix(sum, a % b);
		sum = Mix(sum, a - b);
		sum = Mix(sum, ~a);
		sum = Mix(sum, -a);
		sum = Mix(sum, a << 4);
		sum = Mix(sum, a >> 3);
		sum = Mix(sum, a & b);
		sum = Mix(sum, a ^ b);
		sum = Mix(sum, unchecked((byte)(a << 1)));
		sum = Mix(sum, a > b ? 1 : 0);
		long wide = a;
		double real = b;
		return Mix(sum, (int)(wide * 1000 + (long)real));
	}

	/// <summary>An enum of byte: its values, a cast from an int that wraps, and a record of bytes that holds one.</summary>
	public static int Shades(int number)
	{
		var shade = unchecked((Shade)number);
		var sum = Mix(0, (byte)shade);
		sum = Mix(sum, shade == Shade.Light ? 1 : 0);
		sum = Mix(sum, (int)Shade.Dark);
		var token = new Packed(Shade.Dark, 3, Initial);
		var plain = new Packed(Shade.None, 4);
		sum = Mix(sum, token.Value + plain.Value);
		sum = Mix(sum, (byte)token.Kind);
		var name = shade switch
		{
			Shade.None => 1,
			Shade.Light => 2,
			_ => 3,
		};
		sum = Mix(sum, name);
		return Mix(sum, ShadeSteps());
	}

	/// <summary>Steps and compound assignments of an enum of byte past 255 and below 0, which wrap as a byte's do.</summary>
	public static int ShadeSteps()
	{
		unchecked
		{
			var step = Shade.Dark;
			step += 10;
			var sum = Mix(0, (byte)step);
			step -= 6;
			sum = Mix(sum, (byte)step);
			++step;
			sum = Mix(sum, (byte)step);
			step++;
			sum = Mix(sum, (byte)step);
			--step;
			sum = Mix(sum, (byte)step);
			step = Shade.None;
			step--;
			sum = Mix(sum, (byte)step);
			step |= Shade.Light;
			return Mix(sum, (byte)step);
		}
	}

	/// <summary>Spans of bytes: a table of constants, a span written, sliced and searched, and an array as a span.</summary>
	public static int Spans()
	{
		var sum = Mix(0, Table.Length);
		sum = Mix(sum, U16(Table, 0));
		sum = Mix(sum, U16(Table, 1));
		sum = Mix(sum, U16(Table, 2));
		var buffer = new byte[6];
		Ascii("<svg/>", buffer);
		sum = Mix(sum, Find(buffer, (byte)'/'));
		sum = Mix(sum, Find(buffer.AsSpan(1, 3), (byte)'v'));
		Span<byte> rest = buffer;
		rest = rest[2..];
		sum = Mix(sum, rest[0]);
		sum = Mix(sum, Checksum(buffer));
		sum = Mix(sum, Checksum(Table));
		ReadOnlySpan<byte> made = [200, 100, 7];
		sum = Mix(sum, Checksum(made));
		sum = Mix(sum, Find("\u00e9<a"u8, (byte)'<'));
		ReadOnlySpan<byte> tag = "</svg>"u8;
		return Mix(sum, Checksum(tag) + tag.Length);
	}

	/// <summary>A list, a dictionary and an array of bytes, a byte field, and a byte's text.</summary>
	public static int Collections()
	{
		List<byte> list = [1, 2, 3];
		list.Add(Initial);
		var sum = 0;
		foreach (var value in list)
			sum = Mix(sum, value);
		var counts = new Dictionary<byte, int>();
		foreach (var value in Doubled([100, 200, 100, 7]))
			counts[value] = counts.GetValueOrDefault(value) + 1;
		sum = Mix(sum, counts.Count);
		sum = Mix(sum, counts[200]);
		sum = Mix(sum, counts[144]);
		var counter = new ByteCounter();
		counter.Add(250);
		counter.Tick();
		counter.Tick();
		sum = Mix(sum, counter.Count);
		byte last = 255;
		return Mix(sum, $"{last}:{counter.Count}".Length);
	}

	public static int Probe()
	{
		var sum = Steps();
		sum = Mix(sum, Casts(300, 0x1_0000_0181L, 0xFFFF_FF10u, '\u0141', -56, 254.75));
		sum = Mix(sum, Arithmetic(200, 7));
		sum = Mix(sum, Shades(356));
		sum = Mix(sum, Spans());
		return Mix(sum, Collections());
	}
}
