using InauguralSwim.Features;

namespace InauguralSwim.Tests;

public sealed partial class CSharpFeatureTests
{
	/// <summary>Texts of each case, of white space, of surrogate pairs that fold to each other, of U+017F and of none.</summary>
	private static readonly string[] SpanTexts =
	[
		"", "a", "A", "ab", "aB", "abcab", "ABCAB", "aaaa", "aa", "  ab \t", " x ", "--x--", "-", "x-y", "Straße", "STRASSE", "ſ", "s", "S",
		"\U00010400", "\U00010428", "x\U00010400y", "X\U00010428Y", "\uD801", "a\uDC00", "A\uDC00", "ı", "I", "i", "K", "k", "Éé", "éÉ",
	];

	/// <summary>
	/// The feature char_span gives MemoryExtensions' results of a span of chars and each value, ordinal and ignoring case,
	/// and the same runs of the span for each Trim.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSpanGivesTheResultsOfMemoryExtensions()
	{
		var differ = new List<string>();

		void Check<T>(string name, string span, string value, T actual, T expected)
		{
			if (!EqualityComparer<T>.Default.Equals(actual, expected))
				differ.Add($"{name}(\"{span}\", \"{value}\") is {actual}, and MemoryExtensions gives {expected}.");
		}

		const StringComparison Ignore = StringComparison.OrdinalIgnoreCase;
		foreach (var text in SpanTexts)
		{
			var s = text.AsSpan();
			foreach (var other in SpanTexts)
			{
				var v = other.AsSpan();
				Check("StartsWith", text, other, CharSpan.StartsWith(s, v), s.StartsWith(v));
				Check("StartsWithIgnoreCase", text, other, CharSpan.StartsWithIgnoreCase(s, v), s.StartsWith(v, Ignore));
				Check("EndsWith", text, other, CharSpan.EndsWith(s, v), s.EndsWith(v));
				Check("EndsWithIgnoreCase", text, other, CharSpan.EndsWithIgnoreCase(s, v), s.EndsWith(v, Ignore));
				Check("SequenceEqual", text, other, CharSpan.SequenceEqual(s, v), s.SequenceEqual(v));
				Check("SequenceEqualIgnoreCase", text, other, CharSpan.SequenceEqualIgnoreCase(s, v), s.Equals(v, Ignore));
				Check("IndexOf", text, other, CharSpan.IndexOf(s, v), s.IndexOf(v));
				Check("IndexOfIgnoreCase", text, other, CharSpan.IndexOfIgnoreCase(s, v), s.IndexOf(v, Ignore));
				Check("LastIndexOf", text, other, CharSpan.LastIndexOf(s, v), s.LastIndexOf(v));
				Check("LastIndexOfIgnoreCase", text, other, CharSpan.LastIndexOfIgnoreCase(s, v), s.LastIndexOf(v, Ignore));
				Check("Contains", text, other, CharSpan.Contains(s, v), s.Contains(v, StringComparison.Ordinal));
				Check("ContainsIgnoreCase", text, other, CharSpan.ContainsIgnoreCase(s, v), s.Contains(v, Ignore));
				Check("IndexOfAny", text, other, CharSpan.IndexOfAny(s, v), s.IndexOfAny(v));
				Check("IndexOfAnyExcept", text, other, CharSpan.IndexOfAnyExcept(s, v), s.IndexOfAnyExcept(v));
				Check("ContainsAny", text, other, CharSpan.ContainsAny(s, v), s.ContainsAny(v));
				Check("ContainsAnyExcept", text, other, CharSpan.ContainsAnyExcept(s, v), s.ContainsAnyExcept(v));
				Check("Count", text, other, CharSpan.Count(s, v), s.Count(v));
				Check("Trim", text, other, CharSpan.Trim(s, v).ToString(), s.Trim(v).ToString());
				Check("TrimStart", text, other, CharSpan.TrimStart(s, v).ToString(), s.TrimStart(v).ToString());
				Check("TrimEnd", text, other, CharSpan.TrimEnd(s, v).ToString(), s.TrimEnd(v).ToString());
			}

			Check("Trim", text, "", CharSpan.Trim(s).ToString(), s.Trim().ToString());
			Check("TrimStart", text, "", CharSpan.TrimStart(s).ToString(), s.TrimStart().ToString());
			Check("TrimEnd", text, "", CharSpan.TrimEnd(s).ToString(), s.TrimEnd().ToString());
			foreach (var c in "a-xA \uD801")
			{
				var value = c.ToString();
				Check("StartsWith", text, value, CharSpan.StartsWith(s, c), s.StartsWith(c));
				Check("EndsWith", text, value, CharSpan.EndsWith(s, c), s.EndsWith(c));
				Check("LastIndexOf", text, value, CharSpan.LastIndexOf(s, c), s.LastIndexOf(c));
				Check("Contains", text, value, CharSpan.Contains(s, c), s.Contains(c));
				Check("Count", text, value, CharSpan.Count(s, c), s.Count(c));
				Check("IndexOfAny", text, value, CharSpan.IndexOfAny(s, c, 'b'), s.IndexOfAny(c, 'b'));
				Check("IndexOfAny", text, value, CharSpan.IndexOfAny(s, c, 'b', '-'), s.IndexOfAny(c, 'b', '-'));
				Check("IndexOfAnyExcept", text, value, CharSpan.IndexOfAnyExcept(s, c), s.IndexOfAnyExcept(c));
				Check("IndexOfAnyExcept", text, value, CharSpan.IndexOfAnyExcept(s, c, 'a'), s.IndexOfAnyExcept(c, 'a'));
				Check("IndexOfAnyExcept", text, value, CharSpan.IndexOfAnyExcept(s, c, 'a', '-'), s.IndexOfAnyExcept(c, 'a', '-'));
				Check("ContainsAny", text, value, CharSpan.ContainsAny(s, c, 'b'), s.ContainsAny(c, 'b'));
				Check("ContainsAny", text, value, CharSpan.ContainsAny(s, c, 'b', '-'), s.ContainsAny(c, 'b', '-'));
				Check("ContainsAnyExcept", text, value, CharSpan.ContainsAnyExcept(s, c), s.ContainsAnyExcept(c));
				Check("ContainsAnyExcept", text, value, CharSpan.ContainsAnyExcept(s, c, 'a'), s.ContainsAnyExcept(c, 'a'));
				Check("ContainsAnyExcept", text, value, CharSpan.ContainsAnyExcept(s, c, 'a', '-'), s.ContainsAnyExcept(c, 'a', '-'));
				Check("Trim", text, value, CharSpan.Trim(s, c).ToString(), s.Trim(c).ToString());
				Check("TrimStart", text, value, CharSpan.TrimStart(s, c).ToString(), s.TrimStart(c).ToString());
				Check("TrimEnd", text, value, CharSpan.TrimEnd(s, c).ToString(), s.TrimEnd(c).ToString());
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// Ignoring case, char_span folds each char of the Basic Multilingual Plane as .NET's OrdinalIgnoreCase does: by
	/// char.ToUpperInvariant, except U+017F.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharSpanFoldsEachCharAsOrdinalIgnoreCase()
	{
		var differ = new List<string>();
		Span<char> x = stackalloc char[1];
		Span<char> y = stackalloc char[1];
		for (var c = 0; c < 0x10000; c++)
		{
			x[0] = (char)c;
			foreach (var other in new[] { char.ToUpperInvariant((char)c), char.ToLowerInvariant((char)c), 'S', 's' })
			{
				y[0] = other;
				if (CharSpan.SequenceEqualIgnoreCase(x, y) != ((ReadOnlySpan<char>)x).Equals(y, StringComparison.OrdinalIgnoreCase))
					differ.Add($"U+{c:X4} and U+{(int)other:X4} differ.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}
}
