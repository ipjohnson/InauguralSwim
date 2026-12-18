using System.Globalization;
using System.IO;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>A value of a config, compared by its kind and its text through IEquatable of itself and the override of Equals.</summary>
internal sealed class ConfigEntry : IEquatable<ConfigEntry>
{
	public ConfigEntry(Suit kind, string text)
	{
		Kind = kind;
		Text = text;
	}

	public Suit Kind { get; }

	public string Text { get; }

	public bool Equals(ConfigEntry? other) => other is not null && Kind == other.Kind && string.Equals(Text, other.Text, StringComparison.Ordinal);

	public override bool Equals(object? obj) => obj is ConfigEntry other && Equals(other);

	public override int GetHashCode() => HashCode.Combine(Kind, Text);
}

/// <summary>A table of a font file that throws InvalidDataException past its end, as a font reader does.</summary>
internal sealed class FontTable
{
	private readonly byte[] _data;

	public FontTable(string tag, byte[] data)
	{
		ArgumentException.ThrowIfNullOrEmpty(tag);
		Tag = tag;
		_data = data;
	}

	public string Tag { get; }

	public int Byte(int offset) => offset < _data.Length ? _data[offset] : throw Invalid($"ends at byte {_data.Length}");

	private InvalidDataException Invalid(string problem) => new($"The font's {Tag} table {problem}.");
}

/// <summary>
/// HashCode as a value that Add hashes into, passed by ref and copied, IEquatable of a class of the sources, and the
/// exceptions FormatException, InvalidDataException and DecoderFallbackException thrown and caught, with the ThrowIf
/// methods of ArgumentException and ArgumentOutOfRangeException.
/// </summary>
internal static class Checked
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Bit(bool value, int at) => value ? 1 << at : 0;

	/// <summary>
	/// HashCode's Add of each kind of value Combine takes, with StringComparer.Ordinal for a string, gives what Combine gives
	/// of the same values, through a ref parameter too, and a copy adds apart from the struct it copies. .NET's own HashCode
	/// takes a seed at random, so the probe compares hashes and does not give them.
	/// </summary>
	public static int ProbeHashCodes()
	{
		var hash = new HashCode();
		hash.Add(7);
		hash.Add('c');
		hash.Add(Suit.Spades);
		hash.Add(true);
		hash.Add(3u);
		var sum = Bit(hash.ToHashCode() == HashCode.Combine(7, 'c', Suit.Spades, true, 3u), 0);

		var texts = new HashCode();
		texts.Add("ab", StringComparer.Ordinal);
		texts.Add((string?)null, StringComparer.Ordinal);
		texts.Add("");
		texts.Add(-0.0);
		texts.Add(double.NaN);
		texts.Add(1L << 40);
		sum += Bit(texts.ToHashCode() == HashCode.Combine("ab", (string?)null, "", 0.0, -double.NaN, 1L << 40), 1);

		var filled = new HashCode();
		Fill(ref filled, [1, 2, 3, 4, 5, 6, 7, 8, 9]);
		var same = new HashCode();
		Fill(ref same, [1, 2, 3, 4, 5, 6, 7, 8, 9]);
		sum += Bit(filled.ToHashCode() == same.ToHashCode(), 2);
		sum += Bit(filled.ToHashCode() != HashCode.Combine(9, 1, 2, 3, 4, 5, 6, 7), 3);

		var copy = hash;
		copy.Add(8);
		sum += Bit(hash.ToHashCode() == HashCode.Combine(7, 'c', Suit.Spades, true, 3u), 4);
		sum += Bit(copy.ToHashCode() == HashCode.Combine(7, 'c', Suit.Spades, true, 3u, 8), 5);

		HashCode none = default;
		sum += Bit(none.ToHashCode() == new HashCode().ToHashCode(), 6);
		var entry = new HashCode();
		entry.Add(new ConfigEntry(Suit.Hearts, "x"));
		sum += Bit(entry.ToHashCode() == HashCode.Combine(new ConfigEntry(Suit.Hearts, "x")), 7);
		return sum;
	}

	private static void Fill(ref HashCode hash, int[] values)
	{
		hash.Add(values.Length);
		foreach (var value in values)
			hash.Add(value);
	}

	/// <summary>Equals of IEquatable, the override of Equals, == of two objects, and a set of them, which Equals finds.</summary>
	public static int ProbeEquatables()
	{
		var first = new ConfigEntry(Suit.Clubs, "a");
		var again = new ConfigEntry(Suit.Clubs, "a");
		var other = new ConfigEntry(Suit.Clubs, "b");
		ConfigEntry? none = null;
		var sum = Bit(first.Equals(again), 0);
		sum += Bit(first.Equals(other), 1);
		sum += Bit(first.Equals(none), 2);
		sum += Bit(first == again, 3);
		sum += Bit(first.GetHashCode() == again.GetHashCode(), 4);
		sum += Bit(Same(first, again), 5);
		return sum;
	}

	private static bool Same(ConfigEntry a, ConfigEntry b) => a.Equals(b) && b.Equals(a);

	/// <summary>
	/// FormatException thrown with a message of its own and by int.Parse and double.Parse, InvalidDataException thrown
	/// from a method that makes it and thrown again with another message, DecoderFallbackException of strict UTF-8, and
	/// each ThrowIf of ArgumentException and ArgumentOutOfRangeException, each caught by its own clause.
	/// </summary>
	public static int ProbeExceptions()
	{
		var sum = 0;
		for (var which = 0; which < 6; which++)
			sum = Mix(sum, Format(which));
		var table = new FontTable("kern", [1, 2, 3]);
		sum = Mix(sum, Read(table, 1));
		sum = Mix(sum, Read(table, 5));
		sum = Mix(sum, Reread(table, 7));
		sum = Mix(sum, Decode([0x61, 0xFF]));
		sum = Mix(sum, Decode([0x61, 0x62]));
		for (var which = 0; which < 13; which++)
			sum = Mix(sum, Argument(which, Text(which), which + 1));
		return sum;
	}

	private static int Format(int which)
	{
		try
		{
			switch (which)
			{
				case 0:
					throw new FormatException($"Unsupported color format: \"{which}\"");
				case 1:
					return int.Parse("12x", CultureInfo.InvariantCulture);
				case 2:
					return (int)double.Parse("1.5.5", CultureInfo.InvariantCulture);
				case 3:
					throw new InvalidDataException("not a font");
				case 4:
					throw new FormatException();
				default:
					return int.Parse("42", CultureInfo.InvariantCulture);
			}
		}
		catch (ArgumentException)
		{
			return 1;
		}
		catch (FormatException)
		{
			return 2;
		}
		catch (InvalidDataException)
		{
			return 3;
		}
	}

	private static int Read(FontTable table, int offset)
	{
		try
		{
			return table.Byte(offset);
		}
		catch (InvalidDataException)
		{
			return -1;
		}
	}

	private static int Reread(FontTable table, int offset)
	{
		try
		{
			try
			{
				return table.Byte(offset);
			}
			catch (InvalidDataException exception)
			{
				throw new InvalidDataException($"Font file 1 of {table.Tag} cannot be read: {exception.Message}", exception);
			}
		}
		catch (FormatException)
		{
			return -2;
		}
		catch (InvalidDataException)
		{
			return -3;
		}
	}

	private static int Decode(byte[] bytes)
	{
		try
		{
			return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes).Length;
		}
		catch (DecoderFallbackException)
		{
			return -4;
		}
	}

	private static string? Text(int which) => which == 0 ? null : which == 1 ? "" : which == 2 ? " \t\u00A0" : " x ";

	private static int Argument(int which, string? text, int next)
	{
		long bytes = which - 9;
		var items = new List<int>();
		try
		{
			switch (which)
			{
				case 0:
					ArgumentException.ThrowIfNullOrEmpty(text);
					break;
				case 1:
					ArgumentException.ThrowIfNullOrEmpty(text, nameof(text));
					break;
				case 2:
					ArgumentException.ThrowIfNullOrWhiteSpace(text);
					break;
				case 3:
					ArgumentOutOfRangeException.ThrowIfZero(items.Count);
					break;
				case 4:
					ArgumentOutOfRangeException.ThrowIfNegative(which - 5);
					break;
				case 5:
					ArgumentOutOfRangeException.ThrowIfNegativeOrZero(which - 5);
					break;
				case 6:
					ArgumentOutOfRangeException.ThrowIfGreaterThan(which, 5);
					break;
				case 7:
					ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(which, 7);
					break;
				case 8:
					ArgumentOutOfRangeException.ThrowIfLessThan(which, 9);
					break;
				case 9:
					ArgumentOutOfRangeException.ThrowIfNegative(bytes, nameof(bytes));
					ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(bytes, 0);
					break;
				case 10:
					ArgumentOutOfRangeException.ThrowIfEqual(next, 11);
					break;
				case 11:
					ArgumentOutOfRangeException.ThrowIfNotEqual(next, 11);
					break;
				default:
					ArgumentException.ThrowIfNullOrEmpty(text);
					ArgumentException.ThrowIfNullOrWhiteSpace(text);
					ArgumentOutOfRangeException.ThrowIfNegative(bytes);
					ArgumentOutOfRangeException.ThrowIfGreaterThan(bytes, 3L);
					return 100 + which;
			}

			return which;
		}
		catch (ArgumentException)
		{
			return -which;
		}
	}
}
