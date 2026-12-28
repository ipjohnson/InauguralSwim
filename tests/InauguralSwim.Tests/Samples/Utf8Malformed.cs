using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Encoding.UTF8 through each target's own codec, the feature encoding_utf8: the malformed sequences of .NET's tests of
/// UTF8Encoding decoded with one U+FFFD for each maximal part, byte order marks kept as U+FEFF, and texts with lone high
/// and low surrogates encoded with EF BF BD, through Encoding.UTF8, an Encoding local and a new UTF8Encoding.
/// </summary>
internal static class Utf8Malformed
{
	private static byte[][] Sequences() =>
	[
		// Truncated sequences of two, three and four bytes, alone and before an ASCII byte.
		[0xC3], [0xC3, 0x41], [0xE2, 0x82], [0xE2, 0x82, 0x41], [0xE2], [0xF0, 0x9F, 0x98], [0xF0, 0x9F, 0x98, 0x41], [0xF0, 0x9F],
		[0xF1, 0x80, 0x80], [0xF4, 0x8F, 0xBF],

		// Overlong forms.
		[0xC0, 0x80], [0xC0, 0xAF], [0xC1, 0xBF], [0xE0, 0x80, 0xAF], [0xE0, 0x9F, 0xBF], [0xF0, 0x80, 0x80, 0xAF], [0xF0, 0x8F, 0xBF, 0xBF],

		// Surrogates encoded in UTF-8, alone, in a pair and truncated.
		[0xED, 0xA0, 0x80], [0xED, 0xBF, 0xBF], [0xED, 0xA0, 0x80, 0xED, 0xB0, 0x80], [0xED, 0xA0], [0x41, 0xED, 0xAF, 0x41], [0xE2, 0x82, 0xED, 0xA0, 0x80],

		// Past U+10FFFF, and the bytes F5 to FF.
		[0xF4, 0x90, 0x80, 0x80], [0xF5, 0x80, 0x80, 0x80], [0xF6], [0xF7, 0xBF], [0xF8, 0x88, 0x80, 0x80, 0x80], [0xFB], [0xFC, 0x84, 0x80, 0x80, 0x80, 0x80],
		[0xFD], [0xFE], [0xFF], [0xFE, 0xFF], [0xFF, 0xFE, 0x41],

		// Continuation bytes without a lead.
		[0x80], [0xBF, 0x41], [0x80, 0xBF, 0x80, 0xBF],

		// Valid edges among them: U+D7FF, U+E000, U+FFFD, U+10FFFF and a pair.
		[0xED, 0x9F, 0xBF], [0xEE, 0x80, 0x80], [0xEF, 0xBF, 0xBD], [0xF4, 0x8F, 0xBF, 0xBF], [0x41, 0xC3, 0xA9, 0xF0, 0x9F, 0x98, 0x80],
	];

	private static string[] Texts() =>
	[
		"\uD800", "\uDBFF", "\uDC00", "\uDFFF", "a\uD800b", "a\uDC00b", "\uDE00\uD83D", "\uD800𐀀", "\uDFFFA",
		"é€\uD800", "😀", "plain", "",
	];

	public static int ProbeMalformedDecodes()
	{
		var sum = 0;
		Encoding local = Encoding.UTF8;
		var made = new UTF8Encoding();
		foreach (var bytes in Sequences())
		{
			var text = Encoding.UTF8.GetString(bytes);
			sum = Mix(sum, text.Length);
			sum = Mix(sum, Text(text));
			sum = Mix(sum, Text(Encoding.UTF8.GetString(bytes.AsSpan(1))));
			sum = Mix(sum, Text(Encoding.UTF8.GetString(bytes, 0, bytes.Length - 1)));
			sum = Mix(sum, local.GetString(bytes) == text ? 1 : 2);
			sum = Mix(sum, made.GetString(bytes) == text ? 3 : 4);
			sum = Mix(sum, Text(Within(bytes)));
		}

		sum = Mix(sum, OutOfRange([0xC3], 1, 1) + OutOfRange([0xC3], -1, 0) + OutOfRange([0xC3], 0, -1));
		return sum;
	}

	public static int ProbeLoneSurrogateEncodes()
	{
		var sum = 0;
		Encoding local = Encoding.UTF8;
		var made = new UTF8Encoding(false);
		foreach (var text in Texts())
		{
			var bytes = Encoding.UTF8.GetBytes(text);
			sum = Mix(sum, bytes.Length);
			sum = Mix(sum, Checksum(bytes));
			sum = Mix(sum, Encoding.UTF8.GetByteCount(text));
			sum = Mix(sum, Encoding.UTF8.GetByteCount(text.AsSpan((text.Length + 1) / 2)));
			sum = Mix(sum, Checksum(local.GetBytes(text)));
			sum = Mix(sum, Checksum(made.GetBytes(text)));
			sum = Mix(sum, made.GetByteCount(text));

			var destination = new byte[bytes.Length + 4];
			var written = Encoding.UTF8.GetBytes(text.AsSpan(text.Length / 2), destination.AsSpan(2));
			sum = Mix(sum, written);
			sum = Mix(sum, Checksum(destination));

			var chars = text.ToCharArray();
			ReadOnlySpan<char> span = chars;
			sum = Mix(sum, Encoding.UTF8.GetByteCount(span));
			written = Encoding.UTF8.GetBytes(span, destination);
			sum = Mix(sum, written);
			sum = Mix(sum, Checksum(destination));
			sum = Mix(sum, local.GetBytes(span, destination.AsSpan(1)));
			sum = Mix(sum, TooShort(text, bytes.Length));
		}

		return sum;
	}

	public static int ProbeByteOrderMarks()
	{
		var sum = 0;
		byte[][] marked = [[0xEF, 0xBB, 0xBF], [0xEF, 0xBB, 0xBF, 0x41], [0xEF, 0xBB, 0xBF, 0xEF, 0xBB, 0xBF], [0x41, 0xEF, 0xBB, 0xBF], [0xEF, 0xBB], [0xEF, 0xBB, 0xBF, 0xC3]];
		foreach (var bytes in marked)
		{
			var text = Encoding.UTF8.GetString(bytes);
			sum = Mix(sum, text.Length);
			sum = Mix(sum, Text(text));
			sum = Mix(sum, Text(new UTF8Encoding(true).GetString(bytes)));
		}

		byte[] run = [0x41, 0xEF, 0xBB, 0xBF, 0x42];
		sum = Mix(sum, Text(Encoding.UTF8.GetString(run, 1, 4)));
		sum = Mix(sum, Text(Encoding.UTF8.GetString(run.AsSpan(1))));
		sum = Mix(sum, Checksum(Encoding.UTF8.GetBytes("﻿a")));
		return sum;
	}

	/// <summary>The text of the sequence in the middle of a longer array, decoded from its span.</summary>
	private static string Within(byte[] bytes)
	{
		var wide = new byte[bytes.Length + 4];
		wide[0] = 0xE2;
		wide[^1] = 0x82;
		bytes.CopyTo(wide, 2);
		return Encoding.UTF8.GetString(wide.AsSpan(2, bytes.Length));
	}

	/// <summary>A run out of the array throws ArgumentOutOfRangeException, which a catch of ArgumentException catches.</summary>
	private static int OutOfRange(byte[] bytes, int index, int count)
	{
		try
		{
			return Encoding.UTF8.GetString(bytes, index, count).Length;
		}
		catch (ArgumentException)
		{
			return 100;
		}
	}

	/// <summary>A destination one byte short throws ArgumentException. .NET may write a part of the bytes first, so the destination is not read.</summary>
	private static int TooShort(string text, int count)
	{
		if (count == 0)
			return 0;
		var destination = new byte[count + 1];
		try
		{
			Encoding.UTF8.GetBytes(text, destination.AsSpan(2));
			return 1;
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

	private static int Checksum(byte[] bytes)
	{
		var sum = 0;
		foreach (var b in bytes)
			sum = Mix(sum, b);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
