namespace InauguralSwim.Tests;

/// <summary>Holds the feature search_values, the set of chars that replaces SearchValues&lt;char&gt;, to .NET's.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>Sets of chars: empty, ASCII, past ASCII, across 127 and 128, repeated, and of a lone surrogate.</summary>
	private static readonly string[] SearchedSets =
	[
		"", "a", "0123456789", "aA", "\n\r\u2028\u2029", "\u007F\u0080", "\u00E9\u00C9z", "aaa", "\uD801", " \t", "\u0000\uFFFF",
	];

	/// <summary>
	/// The feature search_values gives SearchValues&lt;char&gt;'s Contains of each char of the Basic Multilingual Plane, and
	/// the results of MemoryExtensions' IndexOfAny, IndexOfAnyExcept, LastIndexOfAny, LastIndexOfAnyExcept, ContainsAny and
	/// ContainsAnyExcept of each text and each set.
	/// </summary>
	[VerifyTest]
	public void TheFeatureSearchValuesGivesTheResultsOfSearchValues()
	{
		var differ = new List<string>();

		void Check<T>(string name, string text, string set, T actual, T expected)
		{
			if (!EqualityComparer<T>.Default.Equals(actual, expected))
				differ.Add($"{name}(\"{text}\", \"{set}\") is {actual}, and SearchValues gives {expected}.");
		}

		foreach (var set in SearchedSets)
		{
			var expected = System.Buffers.SearchValues.Create(set);
			var actual = new InauguralSwim.Features.SearchValues(set);
			var ofText = InauguralSwim.Features.SearchValues.OfText(set);
			for (var c = 0; c < 0x10000; c++)
				Check("Contains", ((char)c).ToString(), set, actual.Contains((char)c), expected.Contains((char)c));
			foreach (var text in SpanTexts.Concat(SearchedSets).Append("x\n\u2028y0\u0080"))
			{
				var s = text.AsSpan();
				Check("IndexOfAny", text, set, InauguralSwim.Features.SearchValues.IndexOfAny(s, actual), s.IndexOfAny(expected));
				Check("IndexOfAny of OfText", text, set, InauguralSwim.Features.SearchValues.IndexOfAny(s, ofText), s.IndexOfAny(expected));
				Check("IndexOfAnyExcept", text, set, InauguralSwim.Features.SearchValues.IndexOfAnyExcept(s, actual), s.IndexOfAnyExcept(expected));
				Check("LastIndexOfAny", text, set, InauguralSwim.Features.SearchValues.LastIndexOfAny(s, actual), s.LastIndexOfAny(expected));
				Check("LastIndexOfAnyExcept", text, set, InauguralSwim.Features.SearchValues.LastIndexOfAnyExcept(s, actual), s.LastIndexOfAnyExcept(expected));
				Check("ContainsAny", text, set, InauguralSwim.Features.SearchValues.ContainsAny(s, actual), s.ContainsAny(expected));
				Check("ContainsAnyExcept", text, set, InauguralSwim.Features.SearchValues.ContainsAnyExcept(s, actual), s.ContainsAnyExcept(expected));
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}
}
