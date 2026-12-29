using System.Buffers;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// UTF-8, Ascii and Rune as STM's mockup type uses them, the features utf8_encoding, ascii and rune in every target: text
/// with a lone surrogate and astral chars encoded with Encoding.UTF8 and decoded again, invalid bytes decoded with U+FFFD
/// or thrown by a UTF8Encoding made to throw, ASCII copied into bytes, and code points read as runes.
/// </summary>
internal sealed class Utf8Text
{
	private const string Mixed = "aé€\U0001F600z\uD800!\uDC00";

	private Rune _last;

	public static int ProbeEncodes()
	{
		var sum = 0;
		string[] texts = [Mixed, "", "plain", "\uD83D", "\uDE00\uD83D", "\U0010FFFF߿ࠀ￿"];
		foreach (var text in texts)
		{
			var bytes = Encoding.UTF8.GetBytes(text);
			sum = Mix(sum, bytes.Length);
			sum = Mix(sum, Checksum(bytes));
			sum = Mix(sum, Encoding.UTF8.GetByteCount(text));
			sum = Mix(sum, Encoding.UTF8.GetByteCount(text.AsSpan(0, text.Length / 2)));
			sum = Mix(sum, Encoding.UTF8.GetMaxByteCount(text.Length));
			sum = Mix(sum, Encoding.UTF8.GetMaxCharCount(bytes.Length));

			// A lone surrogate comes back as U+FFFD, so the text round trips only without one.
			var back = Encoding.UTF8.GetString(bytes);
			sum = Mix(sum, back == text ? 1 : 2);
			sum = Mix(sum, Text(back));
		}

		sum = Mix(sum, IntoSpan(Mixed));
		sum = Mix(sum, IntoArray(Mixed));
		sum = Mix(sum, TooShort(Mixed));
		sum = Mix(sum, Encoding.UTF8.GetPreamble().Length);
		return Mix(sum, new UTF8Encoding(false).GetPreamble().Length);
	}

	/// <summary>GetMaxByteCount at the most chars whose bytes an int counts, one to each side of it and below 0, where it throws.</summary>
	public static int ProbeMaxByteCounts()
	{
		var sum = 0;
		int[] counts = [int.MinValue, -1, 0, 1, 715827880, 715827881, 715827882, int.MaxValue - 2, int.MaxValue - 1, int.MaxValue];
		foreach (var count in counts)
		{
			sum = Mix(sum, MaxByteCount(Encoding.UTF8, count));
			sum = Mix(sum, MaxByteCount(Encoding.ASCII, count));
		}

		return sum;
	}

	private static int MaxByteCount(Encoding encoding, int count)
	{
		try
		{
			return encoding.GetMaxByteCount(count);
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	public static int ProbeDecodes()
	{
		var sum = 0;
		byte[][] sequences =
		[
			[0x41, 0xC3, 0xA9, 0xE2, 0x82, 0xAC, 0xF0, 0x9F, 0x98, 0x80],
			[0xC3], [0xC3, 0x41], [0xE2, 0x82], [0xE2, 0x82, 0x41], [0xF0, 0x9F, 0x98], [0xF0, 0x9F, 0x98, 0x41],
			[0xED, 0xA0, 0x80], [0xC0, 0xAF], [0xE0, 0x80, 0xAF], [0xF4, 0x90, 0x80, 0x80], [0xF5, 0x80], [0xFF, 0xFE],
			[0x80, 0xBF, 0x41], [0xEF, 0xBF, 0xBD], [0xF4, 0x8F, 0xBF, 0xBF],
		];
		foreach (var bytes in sequences)
		{
			var text = Encoding.UTF8.GetString(bytes);
			sum = Mix(sum, text.Length);
			sum = Mix(sum, Text(text));
			sum = Mix(sum, Strict(bytes));
			sum = Mix(sum, Text(Encoding.UTF8.GetString(bytes.AsSpan(1))));
		}

		ReadOnlySpan<byte> all = sequences[0];
		sum = Mix(sum, Text(Encoding.UTF8.GetString(all[1..^4])));
		sum = Mix(sum, StrictEncode("ok"));
		sum = Mix(sum, StrictEncode("bad\uD800"));
		return Mix(sum, AsArgument([0xC3]));
	}

	public static int ProbeAscii()
	{
		var sum = 0;
		string[] texts = ["svg-1", "café", "", "\u007F", "\u0080", Mixed];
		foreach (var text in texts)
		{
			sum = Mix(sum, Ascii.IsValid(text) ? 1 : 2);
			sum = Mix(sum, Ascii.IsValid(Encoding.UTF8.GetBytes(text)) ? 3 : 4);
			var destination = new byte[4];
			var status = Ascii.FromUtf16(text, destination, out var written);
			sum = Mix(sum, (int)status);
			sum = Mix(sum, written);
			sum = Mix(sum, Checksum(destination));
			var chars = new char[3];
			sum = Mix(sum, Ascii.ToUtf16(destination, chars, out var copied) == OperationStatus.Done ? 5 : 6);
			sum = Mix(sum, copied);
		}

		sum = Mix(sum, Ascii.IsValid('a') ? 1 : 2);
		sum = Mix(sum, Ascii.IsValid('é') ? 1 : 2);
		sum = Mix(sum, Ascii.IsValid((byte)0x80) ? 1 : 2);
		sum = Mix(sum, Holes("<g id=\"#\"/><use href=\"##\"/>", "svg-7"));
		sum = Mix(sum, StartsWith("FlowChart TD", "flowchart") ? 1 : 2);
		sum = Mix(sum, StartsWith("flowé", "FLOWé") ? 1 : 2);
		return Mix(sum, StartsWith("flo", "flowchart") ? 1 : 2);
	}

	public static int ProbeRunes()
	{
		var sum = 0;
		int[] values = [0, 0x41, 0xE9, 0xD7FF, 0xD800, 0xDFFF, 0xE000, 0xFFFD, 0xFFFF, 0x10000, 0x1F600, 0x10FFFF, 0x110000, -1];
		var destination = new char[2];
		var bytes = new byte[4];
		var holder = new Utf8Text();
		foreach (var value in values)
		{
			var rune = value != 0 && Rune.IsValid(value) ? new Rune(value) : Rune.ReplacementChar;
			var written = rune.EncodeToUtf16(destination);
			sum = Mix(sum, written);
			sum = Mix(sum, destination[0] + (destination[1] * 7));
			sum = Mix(sum, rune.EncodeToUtf8(bytes));
			sum = Mix(sum, Checksum(bytes));
			sum = Mix(sum, rune.Value);
			sum = Mix(sum, (rune.IsAscii ? 1 : 0) + (rune.IsBmp ? 2 : 0) + (rune.Plane * 4));
			sum = Mix(sum, (rune.Utf16SequenceLength * 10) + rune.Utf8SequenceLength);
			sum = Mix(sum, rune == holder._last ? 1 : rune < holder._last ? 2 : 3);
			sum = Mix(sum, Math.Sign(rune.CompareTo(holder._last)));
			holder._last = rune;
		}

		sum = Mix(sum, Text(Escaped("x\\u00e9\\U0001F600\\x41")));
		sum = Mix(sum, Text(new Rune('é').ToString() + new Rune('\uD83D', '\uDE00').ToString()));
		sum = Mix(sum, Throws(0xD800) + Throws(0x110000) + Throws(0x41));
		var runes = new Rune[3];
		runes[1] = new Rune(0x1F600);
		sum = Mix(sum, runes[0].Value + runes[1].Utf16SequenceLength);
		Rune zero = default;
		return Mix(sum, zero == runes[2] ? 1 : 2);
	}

	/// <summary>GetBytes into a span of a pooled array, as STM's SvgWriter writes text.</summary>
	private static int IntoSpan(string text)
	{
		var pool = new byte[Encoding.UTF8.GetMaxByteCount(text.Length) + 2];
		Span<byte> span = pool.AsSpan(2);
		var written = Encoding.UTF8.GetBytes(text, span);
		return Mix(written, Checksum(span[..written]));
	}

	/// <summary>GetBytes into an array and GetString of its start, as STM's DirectiveReader reads JSON.</summary>
	private static int IntoArray(ReadOnlySpan<char> json)
	{
		var rented = new byte[Encoding.UTF8.GetMaxByteCount(json.Length)];
		var utf8 = rented.AsSpan(0, Encoding.UTF8.GetBytes(json, rented));
		return Mix(utf8.Length, Text(Encoding.UTF8.GetString(utf8)));
	}

	/// <summary>GetBytes into a destination too short throws ArgumentException.</summary>
	private static int TooShort(string text)
	{
		try
		{
			return Encoding.UTF8.GetBytes(text, new byte[3]);
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	/// <summary>The text of a UTF8Encoding that throws on invalid bytes, as STM's SvgValues reads an SVG, or -1 where it throws.</summary>
	private static int Strict(byte[] bytes)
	{
		string text;
		try
		{
			text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
		}
		catch (DecoderFallbackException)
		{
			return -1;
		}

		return Text(text);
	}

	private static int StrictEncode(string text)
	{
		UTF8Encoding strict = new(false, true);
		try
		{
			return strict.GetBytes(text).Length;
		}
		catch (EncoderFallbackException)
		{
			return -1;
		}
	}

	/// <summary>DecoderFallbackException is an ArgumentException, which a catch of ArgumentException catches.</summary>
	private static int AsArgument(byte[] bytes)
	{
		Encoding strict = new UTF8Encoding(false, true);
		try
		{
			return strict.GetString(bytes).Length;
		}
		catch (ArgumentException)
		{
			return -2;
		}
	}

	/// <summary>Markup whose each # is an id written with Ascii.FromUtf16, as STM's SvgWriter writes scoped markup.</summary>
	private static int Holes(string markup, string id)
	{
		if (!Ascii.IsValid(id))
			return 0;
		var destination = new byte[markup.Length * id.Length];
		var at = 0;
		foreach (var c in markup)
		{
			if (c == '#')
			{
				Ascii.FromUtf16(id, destination.AsSpan(at), out _);
				at += id.Length;
			}
			else
				destination[at++] = (byte)c;
		}

		return Mix(at, Checksum(destination.AsSpan(0, at)));
	}

	private static bool StartsWith(string text, string keyword) =>
		text.Length >= keyword.Length && Ascii.EqualsIgnoreCase(text.AsSpan(0, keyword.Length), keyword);

	/// <summary>The escapes \u, \U and \x of a YAML string as runes, as STM's YamlReader reads them.</summary>
	private static string Escaped(string text)
	{
		var builder = new StringBuilder();
		var i = 0;
		while (i < text.Length)
		{
			if (text[i] != '\\')
			{
				builder.Append(text[i]);
				i++;
				continue;
			}

			var escape = text[i + 1];
			var digits = escape == 'x' ? 2 : escape == 'u' ? 4 : 8;
			var code = 0;
			for (var k = 0; k < digits; k++)
				code = (code * 16) + Hex(text[i + 2 + k]);
			if (Rune.IsValid(code))
				builder.Append(new Rune(code).ToString());
			i += 2 + digits;
		}

		return builder.ToString();
	}

	private static int Hex(char c) => c <= '9' ? c - '0' : c <= 'F' ? c - 'A' + 10 : c - 'a' + 10;

	private static int Throws(int value)
	{
		try
		{
			return new Rune(value).Value;
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Checksum(ReadOnlySpan<byte> bytes)
	{
		var sum = bytes.Length;
		foreach (var b in bytes)
			sum = Mix(sum, b);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);
}
