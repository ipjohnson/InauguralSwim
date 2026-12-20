using CharSpan = InauguralSwim.Features.CharSpan;
using IndexFeature = InauguralSwim.Features.Index;
using RangeFeature = InauguralSwim.Features.Range;

namespace InauguralSwim.Tests;

/// <summary>Holds the slice of a span by a Range of the feature range, and the Split of char_span, to .NET.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// OffsetIn and LengthIn of the feature range, which slice a span by a Range value, give the offset and the length that
	/// GetOffsetAndLength gives for each bound from the start and from the end in each run, or the exception it throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureRangeGivesTheOffsetAndLengthOfGetOffsetAndLength()
	{
		var differ = new List<string>();
		for (var start = 0; start <= 4; start++)
		{
			for (var end = 0; end <= 4; end++)
			{
				foreach (var startFromEnd in new[] { false, true })
				{
					foreach (var endFromEnd in new[] { false, true })
					{
						var (s, e, sf, ef) = (start, end, startFromEnd, endFromEnd);
						var call = $"{(sf ? "^" : "")}{s}..{(ef ? "^" : "")}{e}";
						for (var length = 0; length <= 5; length++)
						{
							var n = length;
							CompareText(differ, $"{call} of {n}", () => new Range(new Index(s, sf), new Index(e, ef)).GetOffsetAndLength(n).ToString(),
								() => RangeRun(new RangeFeature(new IndexFeature(s, sf), new IndexFeature(e, ef)), n));
						}
					}
				}
			}
		}

		CompareText(differ, "default", () => default(Range).GetOffsetAndLength(3).ToString(), () => RangeRun(RangeFeature.NewArray(1)[0], 3));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string RangeRun(RangeFeature range, int length) => $"({range.OffsetIn(length)}, {range.LengthIn(length)})";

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
