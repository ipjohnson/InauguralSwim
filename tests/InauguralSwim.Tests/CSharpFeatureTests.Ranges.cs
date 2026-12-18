using IndexFeature = InauguralSwim.Features.Index;
using RangeFeature = InauguralSwim.Features.Range;

namespace InauguralSwim.Tests;

/// <summary>Holds the features index and range to System.Index and System.Range.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature index gives what System.Index gives for each value and side: Value, IsFromEnd, GetOffset of lengths
	/// around it and ToString as ToUtf16String, and throws where Index throws. Start, End and the zero are .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureIndexGivesWhatIndexGives()
	{
		var differ = new List<string>();
		foreach (var value in new[] { -1, 0, 1, 5, int.MaxValue })
		{
			foreach (var fromEnd in new[] { false, true })
			{
				CompareText(differ, $"new Index({value}, {fromEnd})", () => IndexText(new Index(value, fromEnd)), () => IndexText(new IndexFeature(value, fromEnd)));
				CompareText(differ, $"Index.From({value}, {fromEnd})", () => IndexText(fromEnd ? Index.FromEnd(value) : Index.FromStart(value)), () => IndexText(fromEnd ? IndexFeature.FromEnd(value) : IndexFeature.FromStart(value)));
			}
		}

		CompareText(differ, "Start", () => IndexText(Index.Start), () => IndexText(IndexFeature.Start));
		CompareText(differ, "End", () => IndexText(Index.End), () => IndexText(IndexFeature.End));
		CompareText(differ, "default", () => IndexText(default(Index)), () => IndexText(IndexFeature.NewArray(1)[0]));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature range gives what System.Range gives for ranges of each kind of index: Start, End and ToString as
	/// ToUtf16String, a string's run of it as text[range] and its memory as AsMemory(range), and throws where they throw.
	/// All, StartAt, EndAt and the zero are .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureRangeGivesWhatRangeGives()
	{
		var differ = new List<string>();
		(int Value, bool FromEnd)[] indexes = [(0, false), (1, false), (3, false), (6, false), (0, true), (1, true), (3, true), (6, true)];
		foreach (var text in new[] { "", "ab", "range" })
		{
			foreach (var (startValue, startFromEnd) in indexes)
			{
				foreach (var (endValue, endFromEnd) in indexes)
				{
					var range = new Range(new Index(startValue, startFromEnd), new Index(endValue, endFromEnd));
					var feature = new RangeFeature(new IndexFeature(startValue, startFromEnd), new IndexFeature(endValue, endFromEnd));
					CompareText(differ, $"{range}", () => RangeText(range), () => RangeText(feature));
					CompareText(differ, $"\"{text}\"[{range}]", () => text[range], () => feature.SliceOf(text));
					CompareText(differ, $"\"{text}\".AsMemory({range})", () => text.AsMemory(range).ToString(), () => feature.MemoryOf(text).ToUtf16String());
				}
			}
		}

		CompareText(differ, "All", () => RangeText(Range.All), () => RangeText(RangeFeature.All));
		CompareText(differ, "StartAt", () => RangeText(Range.StartAt(^2)), () => RangeText(RangeFeature.StartAt(new IndexFeature(2, true))));
		CompareText(differ, "EndAt", () => RangeText(Range.EndAt(3)), () => RangeText(RangeFeature.EndAt(new IndexFeature(3))));
		CompareText(differ, "default", () => RangeText(default(Range)), () => RangeText(RangeFeature.NewArray(1)[0]));
		CompareText(differ, "the zero", () => RangeText(default(Range)), () => RangeText(new RangeFeature()));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string IndexText(Index index) => $"{index.Value} {index.IsFromEnd} {index.GetOffset(0)} {index.GetOffset(4)} {index}";

	private static string IndexText(IndexFeature index) => $"{index.Value} {index.IsFromEnd} {index.GetOffset(0)} {index.GetOffset(4)} {index.ToUtf16String()}";

	private static string RangeText(Range range) => $"{IndexText(range.Start)} {IndexText(range.End)} {range}";

	private static string RangeText(RangeFeature range) => $"{IndexText(range.Start)} {IndexText(range.End)} {range.ToUtf16String()}";
}
