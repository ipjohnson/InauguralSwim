using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Encoding.UTF8.GetBytes and new string of runs of each length around the thresholds of the features encoding_utf8 and
/// string_from_chars, up to which a loop runs in the place of the target's codec. A run is ASCII, or holds a char of two
/// or three bytes, a surrogate pair or a lone surrogate at its start, in its middle or at its end. It lies in a longer
/// text whose chars before and after it are the halves of a pair, which a run must not join.
/// </summary>
internal static class Utf8Lengths
{
	private const int Before = 2;

	// TypeScript's thresholds are 24, 64, 128 and 512, and it reads 8 or 4096 units at a time. Dart has none.
	private static int[] Lengths() =>
	[
		0, 1, 2, 3, 7, 8, 9, 15, 16, 17, 18, 23, 24, 25, 26, 31, 32, 33, 63, 64, 65, 66, 127, 128, 129, 130, 511, 512, 513, 514,
		4095, 4096, 4097,
	];

	private static string[] Inserts() => ["", "\u007F", "\u0080", "é", "߿", "ࠀ", "€", "\uFFFF", "😀", "\uD83D", "\uDE00", "\uDE00\uD83D"];

	public static int ProbeStringRuns()
	{
		var sum = 0;
		foreach (var length in Lengths())
		{
			foreach (var insert in Inserts())
			{
				for (var place = 0; place < 3; place++)
				{
					var text = new string(Wide(length, insert, place));
					var run = text.AsSpan(Before, length);
					var count = Encoding.UTF8.GetByteCount(run);
					var bytes = new byte[count + 5];
					sum = Mix(sum, Encoding.UTF8.GetBytes(run, bytes.AsSpan(3)));
					sum = Mix(sum, Checksum(bytes));

					var exact = new byte[count + 2];
					sum = Mix(sum, Encoding.UTF8.GetBytes(run, exact.AsSpan(1, count)));
					sum = Mix(sum, Checksum(exact));

					var whole = text.Substring(Before, length);
					sum = Mix(sum, Checksum(Encoding.UTF8.GetBytes(whole)));
					sum = Mix(sum, Encoding.UTF8.GetBytes(whole, bytes));
					sum = Mix(sum, Checksum(bytes));
				}
			}
		}

		return sum;
	}

	public static int ProbeCharRuns()
	{
		var sum = 0;
		foreach (var length in Lengths())
		{
			foreach (var insert in Inserts())
			{
				for (var place = 0; place < 3; place++)
				{
					var chars = Wide(length, insert, place);
					ReadOnlySpan<char> run = chars.AsSpan(Before, length);
					var count = Encoding.UTF8.GetByteCount(run);
					var bytes = new byte[count + 5];
					sum = Mix(sum, Encoding.UTF8.GetBytes(run, bytes.AsSpan(3)));
					sum = Mix(sum, Checksum(bytes));

					var exact = new byte[count + 2];
					sum = Mix(sum, Encoding.UTF8.GetBytes(run, exact.AsSpan(1, count)));
					sum = Mix(sum, Checksum(exact));
				}
			}
		}

		return sum;
	}

	public static int ProbeNewStrings()
	{
		var sum = 0;
		foreach (var length in Lengths())
		{
			foreach (var insert in Inserts())
			{
				for (var place = 0; place < 3; place++)
				{
					var chars = Wide(length, insert, place);
					var text = new string(chars.AsSpan(Before, length));
					sum = Mix(sum, text.Length);
					foreach (var c in text)
						sum = Mix(sum, c);
					sum = Mix(sum, new string(chars, Before, length) == text ? 1 : 2);
				}
			}
		}

		return sum;
	}

	/// <summary>.NET may write a part of the bytes before it throws, so no destination is read.</summary>
	public static int ProbeTooShortTargets()
	{
		var sum = 0;
		foreach (var length in Lengths())
		{
			foreach (var insert in Inserts())
			{
				for (var place = 0; place < 3; place++)
				{
					var chars = Wide(length, insert, place);
					var text = new string(chars);
					var count = Encoding.UTF8.GetByteCount(text.AsSpan(Before, length));
					for (var missing = 1; missing <= 3 && missing <= count; missing++)
					{
						sum = Mix(sum, IntoText(text, length, count - missing));
						sum = Mix(sum, IntoChars(chars, length, count - missing));
					}
				}
			}
		}

		return sum;
	}

	private static int IntoText(string text, int length, int room)
	{
		var bytes = new byte[room + 4];
		try
		{
			return Encoding.UTF8.GetBytes(text.AsSpan(Before, length), bytes.AsSpan(0, room));
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	private static int IntoChars(char[] chars, int length, int room)
	{
		var bytes = new byte[room + 4];
		ReadOnlySpan<char> run = chars.AsSpan(Before, length);
		try
		{
			return Encoding.UTF8.GetBytes(run, bytes.AsSpan(0, room));
		}
		catch (ArgumentException)
		{
			return -1;
		}
	}

	/// <summary>The run after a high surrogate and before a low one. What of the insert does not fit in the run is cut.</summary>
	private static char[] Wide(int length, string insert, int place)
	{
		var chars = new char[length + Before + 2];
		chars[0] = 'é';
		chars[1] = '\uD83D';
		for (var i = 0; i < length; i++)
			chars[Before + i] = (char)(' ' + (i * 7 % 95));
		chars[Before + length] = '\uDE00';
		chars[Before + length + 1] = 'z';

		var last = Math.Max(0, length - insert.Length);
		var at = place == 0 ? 0 : place == 1 ? last / 2 : last;
		for (var i = 0; i < insert.Length && at + i < length; i++)
			chars[Before + at + i] = insert[i];
		return chars;
	}

	private static int Checksum(byte[] bytes)
	{
		var sum = bytes.Length;
		foreach (var b in bytes)
			sum = Mix(sum, b);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
