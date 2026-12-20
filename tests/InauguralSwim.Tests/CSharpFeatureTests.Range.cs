using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature index_range to System.Range, and the Split of char_span to MemoryExtensions.Split.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature index_range gives what System.Range gives for each bound from the start and from the end: its offset and
	/// length in each run, or the exception that GetOffsetAndLength throws, its text, and the exception of a negative
	/// bound. Its zero and an element of NewArray are .NET's default.
	/// </summary>
	[VerifyTest]
	public void TheFeatureIndexRangeGivesWhatRangeGives()
	{
		var differ = new List<string>();
		for (var start = -1; start <= 4; start++)
		{
			for (var end = -1; end <= 4; end++)
			{
				foreach (var startFromEnd in new[] { false, true })
				{
					foreach (var endFromEnd in new[] { false, true })
					{
						var (s, e, sf, ef) = (start, end, startFromEnd, endFromEnd);
						var call = $"{(sf ? "^" : "")}{s}..{(ef ? "^" : "")}{e}";
						CompareText(differ, call, () => new Range(new Index(s, sf), new Index(e, ef)).ToString(), () => new IndexRange(s, sf, e, ef).ToUtf16String());
						if (s < 0 || e < 0)
							continue;
						for (var length = 0; length <= 5; length++)
						{
							var n = length;
							CompareText(differ, $"{call} of {n}", () => new Range(new Index(s, sf), new Index(e, ef)).GetOffsetAndLength(n).ToString(), () => RangeRun(new IndexRange(s, sf, e, ef), n));
						}
					}
				}
			}
		}

		CompareText(differ, "default", () => default(Range).ToString(), () => default(IndexRange).ToUtf16String());
		CompareText(differ, "NewArray", () => default(Range).GetOffsetAndLength(3).ToString(), () => RangeRun(IndexRange.NewArray(1)[0], 3));
		CompareText(differ, "of()", () => default(Range).GetOffsetAndLength(0).ToString(), () => RangeRun(new IndexRange(), 0));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string RangeRun(IndexRange range, int length) => $"({range.Offset(length)}, {range.Count(length)})";

	/// <summary>
	/// The Split and SplitAny of char_span write the ranges that MemoryExtensions' write, and give their count, for each
	/// text of commas, semicolons, spaces and a letter up to five chars, each separator and each option, into each length
	/// of destination.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSpanSplitsAsMemoryExtensions()
	{
		var differ = new List<string>();
		var texts = Enumerable.Range(0, 6).SelectMany(length => Words([',', ';', ' ', 'a'], length)).ToList();
		foreach (var text in texts)
		{
			foreach (var length in new[] { 0, 1, 2, 3, 5 })
			{
				for (var options = 0; options < 4; options++)
				{
					var removeEmpty = (options & 1) != 0;
					var trim = (options & 2) != 0;
					var given = (StringSplitOptions)options;
					CompareSplit(differ, $"{Show(text)}.Split(',') into {length}, {given}", text, length,
						(s, d) => s.Split(d, ',', given), (s, d) => CharSpan.Split(s, d, ',', removeEmpty, trim));
					foreach (var separator in new[] { "", ",", ",,", ", ", "a;" })
					{
						CompareSplit(differ, $"{Show(text)}.Split({Show(separator)}) into {length}, {given}", text, length,
							(s, d) => s.Split(d, separator, given), (s, d) => CharSpan.Split(s, d, separator, removeEmpty, trim));
						CompareSplit(differ, $"{Show(text)}.SplitAny({Show(separator)}) into {length}, {given}", text, length,
							(s, d) => s.SplitAny(d, separator, given), (s, d) => CharSpan.SplitAny(s, d, separator, removeEmpty, trim));
					}
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// SplitEnd and SplitAnyEnd of char_span give the parts that foreach over the enumerators of Split and SplitAny gives,
	/// for each text of commas, semicolons, spaces and a letter up to six chars and each separator, an empty one included,
	/// when each part starts where the last ended plus the separator's length, or 1 for an empty run.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSpanEndsThePartsOfTheSplitEnumerators()
	{
		var differ = new List<string>();
		var texts = Enumerable.Range(0, 7).SelectMany(length => Words([',', ';', ' ', 'a'], length)).ToList();
		foreach (var text in texts)
		{
			CompareParts(differ, $"{Show(text)}.Split(',')", Parts(text.AsSpan().Split(',')), PartsOf(text, 1, start => CharSpan.SplitEnd(text, start, ',')));
			foreach (var separator in new[] { "", ",", ",,", ", ", "a;" })
			{
				CompareParts(differ, $"{Show(text)}.Split({Show(separator)})", Parts(text.AsSpan().Split(separator.AsSpan())),
					PartsOf(text, separator.Length == 0 ? 1 : separator.Length, start => CharSpan.SplitEnd(text, start, separator)));
				CompareParts(differ, $"{Show(text)}.SplitAny({Show(separator)})", Parts(text.AsSpan().SplitAny(separator.AsSpan())),
					PartsOf(text, 1, start => CharSpan.SplitAnyEnd(text, start, separator)));
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string Parts(MemoryExtensions.SpanSplitEnumerator<char> parts)
	{
		var shown = new List<string>();
		foreach (var part in parts)
			shown.Add(part.ToString());
		return string.Join(' ', shown);
	}

	private static string PartsOf(string text, int step, Func<int, int> end)
	{
		var shown = new List<string>();
		var last = 0;
		for (var start = 0; start <= text.Length; start = last + step)
		{
			last = end(start);
			shown.Add((start..last).ToString());
		}

		return string.Join(' ', shown);
	}

	private static void CompareParts(List<string> differ, string call, string expected, string actual)
	{
		if (expected != actual)
			differ.Add($"{call}: the feature gives [{actual}], and .NET gives [{expected}].");
	}

	private delegate int Splitting(ReadOnlySpan<char> source, Span<Range> destination);

	private static void CompareSplit(List<string> differ, string call, string text, int length, Splitting expected, Splitting actual)
	{
		var want = Enumerable.Repeat(9..9, length).ToArray();
		var got = Enumerable.Repeat(9..9, length).ToArray();
		var wanted = expected(text, want);
		var gotten = actual(text, got);
		if (wanted != gotten || !want.SequenceEqual(got))
			differ.Add($"{call}: the feature gives {gotten} [{string.Join(' ', got)}], and .NET gives {wanted} [{string.Join(' ', want)}].");
	}
}
