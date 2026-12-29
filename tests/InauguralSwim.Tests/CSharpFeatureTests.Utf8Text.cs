using System.Text;
using AsciiFeature = InauguralSwim.Features.Ascii;
using RuneFeature = InauguralSwim.Features.Rune;
using Utf8 = InauguralSwim.Features.Utf8Encoding;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features utf8_encoding, ascii and rune to .NET's Encoding.UTF8 and UTF8Encoding, System.Text.Ascii and
/// System.Text.Rune.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>Chars at the edges of each length of UTF-8 and of the surrogates, which the texts of the tests are made of.</summary>
	private static readonly char[] EdgeChars =
	[
		'\0', 'a', 'Z', '\u007F', '\u0080', 'é', '߿', 'ࠀ', '€', '퟿', '\uD800', '\uDBFF', '\uDC00', '\uDFFF', '', '�', '￿',
	];

	/// <summary>
	/// The feature utf8_encoding gives the bytes and the counts Encoding.UTF8 gives for each char alone, each pair of the edge
	/// chars and random texts of them, and throws where it throws: for a destination too short, and for a lone surrogate of
	/// a UTF8Encoding made to throw. An encoding that replaces a lone surrogate converts through Encoding.UTF8, which each
	/// target writes with its own codec, as Samples/Utf8Malformed.cs holds to .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8EncodingEncodesWhatEncodingUtf8Encodes()
	{
		var differ = new List<string>();
		var (utf8, feature) = (Encoding.UTF8, Utf8.UTF8);
		var (strict, strictFeature) = (new UTF8Encoding(false, true), new Utf8(false, true));
		foreach (var text in Utf8Texts())
		{
			var shown = string.Join(' ', text.Select(c => ((int)c).ToString("X4", System.Globalization.CultureInfo.InvariantCulture)));
			CompareText(differ, $"GetBytes({shown})", () => System.Convert.ToHexString(utf8.GetBytes(text)), () => System.Convert.ToHexString(feature.GetBytes(text)));
			CompareText(differ, $"GetByteCount({shown})", () => utf8.GetByteCount(text), () => feature.GetByteCount(text));
			CompareText(differ, $"GetByteCount(span {shown})", () => utf8.GetByteCount(text.AsSpan(1)), () => feature.GetByteCount(text.AsSpan(1)));
			foreach (var room in new[] { 0, 3, 1000 })
			{
				CompareText(differ, $"GetBytes({shown}, {room})", () => IntoBytes(text, room, utf8.GetBytes), () => IntoBytes(text, room, feature.GetBytes));
				CompareText(differ, $"strict GetBytes({shown}, {room})", () => IntoBytes(text, room, strict.GetBytes), () => IntoBytes(text, room, strictFeature.GetBytes));
			}

			CompareText(differ, $"strict GetBytes({shown})", () => strict.GetBytes(text).Length, () => strictFeature.GetBytes(text).Length);
			CompareText(differ, $"strict GetByteCount({shown})", () => strict.GetByteCount(text), () => strictFeature.GetByteCount(text));
		}

		foreach (var count in new[] { int.MinValue, -1, 0, 1, 715827880, 715827881, 715827882, 715827883, int.MaxValue - 1, int.MaxValue })
		{
			CompareText(differ, $"GetMaxByteCount({count})", () => utf8.GetMaxByteCount(count), () => feature.GetMaxByteCount(count));
			CompareText(differ, $"GetMaxCharCount({count})", () => utf8.GetMaxCharCount(count), () => feature.GetMaxCharCount(count));
		}

		CompareText(differ, "UTF8.GetPreamble()", () => System.Convert.ToHexString(utf8.GetPreamble()), () => System.Convert.ToHexString(feature.GetPreamble()));
		CompareText(differ, "GetPreamble()", () => System.Convert.ToHexString(new UTF8Encoding().GetPreamble()), () => System.Convert.ToHexString(new Utf8().GetPreamble()));
		CompareText(differ, "GetPreamble(true)", () => System.Convert.ToHexString(new UTF8Encoding(true).GetPreamble()), () => System.Convert.ToHexString(new Utf8(true).GetPreamble()));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature utf8_encoding gives the text Encoding.UTF8 gives for every sequence of one and two bytes, every sequence
	/// of three from a lead of more than one byte, and random sequences, and a UTF8Encoding made to throw throws
	/// DecoderFallbackException where .NET's does. An encoding that replaces an invalid sequence converts through
	/// Encoding.UTF8, which each target writes with its own codec, as Samples/Utf8Malformed.cs holds to .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8EncodingDecodesWhatEncodingUtf8Decodes()
	{
		var differ = new List<string>();
		var (utf8, feature) = (Encoding.UTF8, Utf8.UTF8);
		var (strict, strictFeature) = (new UTF8Encoding(false, true), new Utf8(false, true));
		foreach (var bytes in Utf8Sequences())
		{
			var shown = System.Convert.ToHexString(bytes);
			CompareText(differ, $"GetString({shown})", () => Shown(utf8.GetString(bytes)), () => Shown(feature.GetString(bytes)));
			CompareText(differ, $"GetString(span {shown})", () => Shown(utf8.GetString(bytes.AsSpan(1))), () => Shown(feature.GetString(bytes.AsSpan(1))));
			CompareText(differ, $"strict GetString({shown})", () => Shown(strict.GetString(bytes)), () => Shown(strictFeature.GetString(bytes)));
			if (differ.Count > 20)
				break;
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// <c>Encoding.ASCII</c> of the feature utf8_encoding gives the bytes, the counts and the text Encoding.ASCII gives, with
	/// '?' for each char and each byte past 0x7F, and throws where it throws. <c>GetString</c> of a run of an array gives
	/// the text of Encoding.UTF8 and Encoding.ASCII, and throws for a run out of the array.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8EncodingGivesWhatEncodingAsciiGives()
	{
		var differ = new List<string>();
		var (ascii, feature, utf8) = (Encoding.ASCII, Utf8.ASCII, Utf8.UTF8);
		foreach (var text in Utf8Texts())
		{
			var shown = Shown(text);
			CompareText(differ, $"GetBytes({shown})", () => System.Convert.ToHexString(ascii.GetBytes(text)), () => System.Convert.ToHexString(feature.GetBytes(text)));
			CompareText(differ, $"GetByteCount({shown})", () => ascii.GetByteCount(text), () => feature.GetByteCount(text));
			foreach (var room in new[] { 0, 3, 1000 })
				CompareText(differ, $"GetBytes({shown}, {room})", () => IntoBytes(text, room, ascii.GetBytes), () => IntoBytes(text, room, feature.GetBytes));
		}

		foreach (var bytes in Utf8Sequences().Take(5000))
		{
			var shown = System.Convert.ToHexString(bytes);
			CompareText(differ, $"GetString({shown})", () => Shown(ascii.GetString(bytes)), () => Shown(feature.GetString(bytes)));
			CompareText(differ, $"GetString(span {shown})", () => Shown(ascii.GetString(bytes.AsSpan(1))), () => Shown(feature.GetString(bytes.AsSpan(1))));
			foreach (var (index, count) in new[] { (0, bytes.Length), (1, bytes.Length - 1), (0, 1), (-1, 1), (0, -1), (1, bytes.Length) })
			{
				CompareText(differ, $"GetString({shown}, {index}, {count})", () => Shown(ascii.GetString(bytes, index, count)), () => Shown(feature.GetStringOfRun(bytes, index, count)));
				CompareText(differ, $"UTF8 GetString({shown}, {index}, {count})", () => Shown(Encoding.UTF8.GetString(bytes, index, count)), () => Shown(utf8.GetStringOfRun(bytes, index, count)));
			}

			if (differ.Count > 20)
				break;
		}

		foreach (var count in new[] { int.MinValue, -1, 0, 1, int.MaxValue - 2, int.MaxValue - 1, int.MaxValue })
		{
			CompareText(differ, $"GetMaxByteCount({count})", () => ascii.GetMaxByteCount(count), () => feature.GetMaxByteCount(count));
			CompareText(differ, $"GetMaxCharCount({count})", () => ascii.GetMaxCharCount(count), () => feature.GetMaxCharCount(count));
		}

		CompareText(differ, "ASCII.GetPreamble()", () => System.Convert.ToHexString(ascii.GetPreamble()), () => System.Convert.ToHexString(feature.GetPreamble()));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature ascii gives what System.Text.Ascii gives for IsValid of chars, bytes, a char and a byte, FromUtf16 and
	/// ToUtf16 into destinations of each length, with their status and their count, and EqualsIgnoreCase of pairs of texts
	/// of letters of both cases, other ASCII and other chars.
	/// </summary>
	[VerifyTest]
	public void TheFeatureAsciiGivesWhatAsciiGives()
	{
		var differ = new List<string>();
		string[] texts = ["", "a", "svg-1", "AbZ@[`{", "café", "\u007F\u0080", "x\uD800", "é", "abcİ", "ABCK"];
		foreach (var text in texts)
		{
			var bytes = text.Select(c => unchecked((byte)c)).ToArray();
			CompareText(differ, $"IsValid({text})", () => Ascii.IsValid(text), () => AsciiFeature.IsValid(text));
			CompareText(differ, $"IsValid(bytes {text})", () => Ascii.IsValid(bytes), () => AsciiFeature.IsValid(bytes));
			for (var room = 0; room <= text.Length + 1; room++)
			{
				var (want, got) = (new byte[room], new byte[room]);
				var (wanted, gave) = (Ascii.FromUtf16(text, want, out var wantCount), AsciiFeature.FromUtf16(text, got, out var gotCount));
				CompareText(differ, $"FromUtf16({text}, {room})", () => $"{wanted} {wantCount} {System.Convert.ToHexString(want)}", () => $"{gave} {gotCount} {System.Convert.ToHexString(got)}");
				var (wantChars, gotChars) = (new char[room], new char[room]);
				(wanted, gave) = (Ascii.ToUtf16(bytes, wantChars, out wantCount), AsciiFeature.ToUtf16(bytes, gotChars, out gotCount));
				CompareText(differ, $"ToUtf16({text}, {room})", () => $"{wanted} {wantCount} {Shown(new string(wantChars))}", () => $"{gave} {gotCount} {Shown(new string(gotChars))}");
			}

			foreach (var other in texts.Concat(texts.Select(text => text.ToUpperInvariant())).Concat(texts.Select(text => text.ToLowerInvariant())))
				CompareText(differ, $"EqualsIgnoreCase({text}, {other})", () => Ascii.EqualsIgnoreCase(text, other), () => AsciiFeature.EqualsIgnoreCase(text, other));
		}

		for (var c = 0; c <= 0x100; c++)
		{
			var (ch, b) = ((char)c, unchecked((byte)c));
			CompareText(differ, $"IsValid(char {c})", () => Ascii.IsValid(ch), () => AsciiFeature.IsValid(ch));
			CompareText(differ, $"IsValid(byte {c})", () => Ascii.IsValid(b), () => AsciiFeature.IsValid(b));
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature rune gives what System.Text.Rune gives for IsValid and the constructor of an int, of a char and of a
	/// surrogate pair, each property, EncodeToUtf16 and EncodeToUtf8 into destinations of each length, ToString as
	/// ToUtf16String, CompareTo and the orders, ReplacementChar and default, and throws where Rune throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureRuneGivesWhatRuneGives()
	{
		var differ = new List<string>();
		int[] values = [int.MinValue, -1, 0, 0x41, 0x7F, 0x80, 0x7FF, 0x800, 0xD7FF, 0xD800, 0xDBFF, 0xDC00, 0xDFFF, 0xE000, 0xFFFD, 0xFFFF, 0x10000, 0x1F600, 0x10FFFF, 0x110000, int.MaxValue];
		foreach (var value in values)
		{
			CompareText(differ, $"IsValid({value})", () => Rune.IsValid(value), () => RuneFeature.IsValid(value));
			CompareText(differ, $"new Rune({value})", () => RuneText(new Rune(value)), () => RuneText(new RuneFeature(value)));
			if (!Rune.IsValid(value))
				continue;
			var (expected, actual) = (new Rune(value), new RuneFeature(value));
			for (var room = 0; room <= 4; room++)
			{
				var (wantChars, gotChars) = (new char[room], new char[room]);
				CompareText(differ, $"EncodeToUtf16({value}, {room})", () => $"{expected.EncodeToUtf16(wantChars)} {Shown(new string(wantChars))}", () => $"{actual.EncodeToUtf16(gotChars)} {Shown(new string(gotChars))}");
				var (want, got) = (new byte[room], new byte[room]);
				CompareText(differ, $"EncodeToUtf8({value}, {room})", () => $"{expected.EncodeToUtf8(want)} {System.Convert.ToHexString(want)}", () => $"{actual.EncodeToUtf8(got)} {System.Convert.ToHexString(got)}");
			}

			foreach (var other in values.Where(Rune.IsValid))
			{
				var (theirs, ours) = (new Rune(other), new RuneFeature(other));
				CompareText(
					differ,
					$"{value} against {other}",
					() => $"{expected.CompareTo(theirs)} {expected < theirs} {expected <= theirs} {expected > theirs} {expected >= theirs} {expected == theirs}",
					() => $"{actual.CompareTo(ours)} {RuneFeature.LessThan(actual, ours)} {RuneFeature.LessThanOrEqual(actual, ours)} {RuneFeature.GreaterThan(actual, ours)} {RuneFeature.GreaterThanOrEqual(actual, ours)} {actual.Equals(ours)}");
			}
		}

		foreach (var c in EdgeChars)
		{
			CompareText(differ, $"new Rune('{(int)c}')", () => RuneText(new Rune(c)), () => RuneText(new RuneFeature(c)));
			foreach (var low in EdgeChars)
				CompareText(differ, $"new Rune('{(int)c}', '{(int)low}')", () => RuneText(new Rune(c, low)), () => RuneText(new RuneFeature(c, low)));
		}

		CompareText(differ, "ReplacementChar", () => RuneText(Rune.ReplacementChar), () => RuneText(RuneFeature.ReplacementChar));
		CompareText(differ, "default", () => RuneText(default(Rune)), () => RuneText(RuneFeature.NewArray(1)[0]));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string RuneText(Rune rune) =>
		$"{rune.Value} {rune.IsAscii} {rune.IsBmp} {rune.Plane} {rune.Utf16SequenceLength} {rune.Utf8SequenceLength} {Shown(rune.ToString())}";

	private static string RuneText(RuneFeature rune) =>
		$"{rune.Value} {rune.IsAscii} {rune.IsBmp} {rune.Plane} {rune.Utf16SequenceLength} {rune.Utf8SequenceLength} {Shown(rune.ToUtf16String())}";

	/// <summary>Each char alone, each pair of the edge chars, and random texts of up to eight of them.</summary>
	private static IEnumerable<string> Utf8Texts()
	{
		for (var c = 0; c <= 0xFFFF; c++)
			yield return ((char)c).ToString();
		foreach (var first in EdgeChars)
		{
			foreach (var second in EdgeChars)
				yield return $"{first}{second}";
		}

		var random = new Random(7);
		for (var i = 0; i < 5000; i++)
			yield return new string([.. Enumerable.Range(0, random.Next(9)).Select(_ => EdgeChars[random.Next(EdgeChars.Length)])]);
	}

	/// <summary>
	/// Every sequence of one and two bytes, every sequence of three whose lead starts one of more than one byte, and random
	/// sequences of up to ten of the bytes at the edges of UTF-8's ranges.
	/// </summary>
	private static IEnumerable<byte[]> Utf8Sequences()
	{
		for (var a = 0; a < 256; a++)
		{
			yield return [(byte)a];
			for (var b = 0; b < 256; b++)
				yield return [(byte)a, (byte)b];
		}

		byte[] edges = [0x00, 0x41, 0x7F, 0x80, 0x8F, 0x90, 0x9F, 0xA0, 0xBF, 0xC0, 0xC1, 0xC2, 0xDF, 0xE0, 0xE1, 0xEC, 0xED, 0xEE, 0xEF, 0xF0, 0xF1, 0xF3, 0xF4, 0xF5, 0xFF];
		for (var lead = 0xC2; lead <= 0xF4; lead++)
		{
			foreach (var b in edges)
			{
				foreach (var c in edges)
				{
					yield return [(byte)lead, b, c];
					yield return [(byte)lead, b, c, 0x80];
				}
			}
		}

		var random = new Random(11);
		for (var i = 0; i < 20000; i++)
			yield return [.. Enumerable.Range(0, random.Next(1, 11)).Select(_ => edges[random.Next(edges.Length)])];
	}

	private static string IntoBytes(string text, int room, Func<ReadOnlySpan<char>, Span<byte>, int> write)
	{
		var bytes = new byte[room];
		var written = write(text, bytes);
		return $"{written} {System.Convert.ToHexString(bytes)}";
	}

	private static string Shown(string text) => string.Join(' ', text.Select(c => ((int)c).ToString("X4", System.Globalization.CultureInfo.InvariantCulture)));

	private static void CompareText<T>(List<string> differ, string call, Func<T> expected, Func<T> actual)
	{
		var (want, got) = (TextOutcome(expected), TextOutcome(actual));
		if (want != got)
			differ.Add($"{call}: the feature gives {got}, and .NET gives {want}.");
	}

	/// <summary>The value of a call, or the name of the exception it throws, a derived exception of .NET's by its own name.</summary>
	private static string TextOutcome<T>(Func<T> call)
	{
		try
		{
			return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}", call());
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}
}
