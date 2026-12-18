using InauguralSwim.Features;
using RuneFeature = InauguralSwim.Features.Rune;

namespace InauguralSwim.Tests;

public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The loop the transpiler writes for foreach over Split and SplitAny, of SplitEnd and SplitAnyEnd of the feature
	/// char_span, gives the parts that MemoryExtensions' Split and SplitAny give, for each text and each separator.
	/// </summary>
	[VerifyTest]
	public void TheSplitLoopsGiveThePartsOfSplitAndSplitAny()
	{
		var differ = new List<string>();
		string[] separators = ["", " ", ",", " \t", "ab", "\uD801"];
		foreach (var text in SpanTexts.Concat(["a,b,,c,", ",", " a  b\t", "a b\tc"]))
		{
			var s = text.AsSpan();
			foreach (var separator in separators)
			{
				var expected = new List<string>();
				foreach (var range in s.SplitAny(separator))
					expected.Add($"{range.Start.Value}..{range.End.Value}");
				var actual = Parts(s.Length, start => CharSpan.SplitAnyEnd(text, start, separator));
				if (!actual.SequenceEqual(expected))
					differ.Add($"SplitAny(\"{text}\", \"{separator}\") gives {string.Join(' ', actual)}, and MemoryExtensions gives {string.Join(' ', expected)}.");
				if (separator.Length != 1)
					continue;
				expected.Clear();
				foreach (var range in s.Split(separator[0]))
					expected.Add($"{range.Start.Value}..{range.End.Value}");
				actual = Parts(s.Length, start => CharSpan.SplitEnd(text, start, separator[0]));
				if (!actual.SequenceEqual(expected))
					differ.Add($"Split(\"{text}\", '{separator}') gives {string.Join(' ', actual)}, and MemoryExtensions gives {string.Join(' ', expected)}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The parts of the transpiled loop: each starts after the end of the one before, until a start passes the length.</summary>
	private static List<string> Parts(int length, Func<int, int> end)
	{
		var parts = new List<string>();
		for (int start = 0, stop = end(0); start <= length; start = stop + 1, stop = end(start))
			parts.Add($"{start}..{stop}");
		return parts;
	}

	/// <summary>
	/// EnumeratedAt of the feature rune, stepped by each rune's UTF-16 length, gives the runes of string.EnumerateRunes, with
	/// ReplacementChar for each surrogate that is not in a pair.
	/// </summary>
	[VerifyTest]
	public void EnumeratedAtGivesTheRunesOfEnumerateRunes()
	{
		var differ = new List<string>();
		foreach (var text in SpanTexts.Concat(["\uDC00\uD800", "\uD800𐀀", "a😀b\uD800c", "􏿿\uDBFF"]))
		{
			var expected = text.EnumerateRunes().Select(rune => rune.Value).ToList();
			var actual = new List<int>();
			for (var i = 0; i < text.Length;)
			{
				var rune = RuneFeature.EnumeratedAt(text, i);
				actual.Add(rune.Value);
				i += rune.Utf16SequenceLength;
			}

			if (!actual.SequenceEqual(expected))
				differ.Add($"EnumeratedAt of \"{text}\" gives {string.Join(',', actual)}, and EnumerateRunes gives {string.Join(',', expected)}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}
}
