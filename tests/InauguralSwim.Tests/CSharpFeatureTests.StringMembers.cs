using System.Text;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

public sealed partial class CSharpFeatureTests
{
	/// <summary>Texts of separators, of white space at the ends and between, of runs to replace, and of none.</summary>
	private static readonly string[] SplitTexts =
	[
		"", " ", ",", "a", "a,b", ",a,,b,", " a , b ,, c ", "a b\tc\nd", "  x\u0085y  ", "aaa", "a<br/>b<br/><br/>", "<br/>", "--x--", "x-y-",
		"\"'x'\"", ";;", "abcabc",
	];

	/// <summary>
	/// The feature string_ignore_case gives string's results with StringComparison.OrdinalIgnoreCase, of the texts that
	/// the feature char_span is held to, with and without a start.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringIgnoreCaseGivesTheResultsOfString()
	{
		var differ = new List<string>();

		void Check<T>(string name, string text, string value, T actual, T expected)
		{
			if (!EqualityComparer<T>.Default.Equals(actual, expected))
				differ.Add($"{name}(\"{text}\", \"{value}\") is {actual}, and string gives {expected}.");
		}

		const StringComparison Ignore = StringComparison.OrdinalIgnoreCase;
		foreach (var text in SpanTexts)
		{
			foreach (var value in SpanTexts)
			{
				Check("EqualsIgnoreCase", text, value, StringIgnoreCase.EqualsIgnoreCase(text, value), string.Equals(text, value, Ignore));
				Check("StartsWithIgnoreCase", text, value, StringIgnoreCase.StartsWithIgnoreCase(text, value), text.StartsWith(value, Ignore));
				Check("EndsWithIgnoreCase", text, value, StringIgnoreCase.EndsWithIgnoreCase(text, value), text.EndsWith(value, Ignore));
				Check("IndexOfIgnoreCase", text, value, StringIgnoreCase.IndexOfIgnoreCase(text, value), text.IndexOf(value, Ignore));
				Check("ContainsIgnoreCase", text, value, StringIgnoreCase.ContainsIgnoreCase(text, value), text.Contains(value, Ignore));
				for (var start = 0; start <= text.Length; start++)
					Check($"IndexOfIgnoreCase from {start}", text, value, StringIgnoreCase.IndexOfIgnoreCase(text, value, start), text.IndexOf(value, start, Ignore));
			}

			Check("EqualsIgnoreCase", text, "null", StringIgnoreCase.EqualsIgnoreCase(text, null), string.Equals(text, null, Ignore));
			Check("EqualsIgnoreCase", "null", text, StringIgnoreCase.EqualsIgnoreCase(null, text), string.Equals(null, text, Ignore));
		}

		Check("EqualsIgnoreCase", "null", "null", StringIgnoreCase.EqualsIgnoreCase(null, null), string.Equals(null, null, Ignore));
		differ.Should().BeEmpty();
	}

	/// <summary>
	/// The feature string_split gives string.Split's parts of each text, of a char, of chars, of no chars and of a string,
	/// with each StringSplitOptions the subset takes.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringSplitGivesThePartsOfStringSplit()
	{
		var differ = new List<string>();

		void Check(string name, string text, string[] actual, string[] expected)
		{
			if (!actual.SequenceEqual(expected))
				differ.Add($"{name} of \"{text}\" is [{string.Join("|", actual)}], and string.Split gives [{string.Join("|", expected)}].");
		}

		StringSplitOptions[] everyOption = [StringSplitOptions.None, StringSplitOptions.RemoveEmptyEntries, StringSplitOptions.TrimEntries, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries];
		foreach (var text in SplitTexts)
		{
			Check("Split(',')", text, StringSplit.Split(text, ','), text.Split(','));
			foreach (var options in everyOption)
			{
				var remove = (options & StringSplitOptions.RemoveEmptyEntries) != 0;
				var trim = (options & StringSplitOptions.TrimEntries) != 0;
				Check($"Split(',', {options})", text, StringSplit.Split(text, ',', remove, trim), text.Split(',', options));
				Check($"Split(' ', {options})", text, StringSplit.Split(text, ' ', remove, trim), text.Split(' ', options));
				Check($"Split([' ', ',', '\\t'], {options})", text, StringSplit.Split(text, [' ', ',', '\t'], remove, trim), text.Split([' ', ',', '\t'], options));
				Check($"Split(null, {options})", text, StringSplit.Split(text, (char[]?)null, remove, trim), text.Split((char[]?)null, options));
				Check($"Split([], {options})", text, StringSplit.Split(text, Array.Empty<char>(), remove, trim), text.Split(Array.Empty<char>(), options));
				Check($"Split(\"<br/>\", {options})", text, StringSplit.SplitOnText(text, "<br/>", remove, trim), text.Split("<br/>", options));
				Check($"Split(\"aa\", {options})", text, StringSplit.SplitOnText(text, "aa", remove, trim), text.Split("aa", options));
				Check($"Split(\"\", {options})", text, StringSplit.SplitOnText(text, "", remove, trim), text.Split("", options));
				Check($"Split((string)null, {options})", text, StringSplit.SplitOnText(text, (string?)null, remove, trim), text.Split((string?)null, options));
			}
		}

		differ.Should().BeEmpty();
	}

	/// <summary>
	/// The feature string_trim gives string.Trim's, TrimStart's and TrimEnd's text of each text, without chars, with a char,
	/// with an array of chars, with null and with a span, which swim's references give string and the tests' do not, and gives the text itself when it trims nothing.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringTrimGivesTheTextOfStringTrim()
	{
		var differ = new List<string>();

		void Check(string name, string text, string actual, string expected)
		{
			if (actual != expected)
				differ.Add($"{name} of \"{text}\" is \"{actual}\", and string gives \"{expected}\".");
			else if (ReferenceEquals(expected, text) && !ReferenceEquals(actual, text))
				differ.Add($"{name} of \"{text}\" trims nothing and is a new string.");
		}

		char[] chars = ['-', '"', '\'', ' '];
		foreach (var text in SplitTexts.Concat(SpanTexts))
		{
			Check("Trim", text, StringTrim.Trim(text), text.Trim());
			Check("TrimStart", text, StringTrim.TrimStart(text), text.TrimStart());
			Check("TrimEnd", text, StringTrim.TrimEnd(text), text.TrimEnd());
			foreach (var c in "-x\" a")
			{
				Check($"Trim('{c}')", text, StringTrim.Trim(text, c), text.Trim(c));
				Check($"TrimStart('{c}')", text, StringTrim.TrimStart(text, c), text.TrimStart(c));
				Check($"TrimEnd('{c}')", text, StringTrim.TrimEnd(text, c), text.TrimEnd(c));
			}

			Check("Trim(chars)", text, StringTrim.Trim(text, chars), text.Trim(chars));
			Check("TrimStart(chars)", text, StringTrim.TrimStart(text, chars), text.TrimStart(chars));
			Check("TrimEnd(chars)", text, StringTrim.TrimEnd(text, chars), text.TrimEnd(chars));
			Check("Trim(null)", text, StringTrim.Trim(text, (char[]?)null), text.Trim((char[]?)null));
			Check("TrimStart(null)", text, StringTrim.TrimStart(text, (char[]?)null), text.TrimStart((char[]?)null));
			Check("TrimEnd(null)", text, StringTrim.TrimEnd(text, (char[]?)null), text.TrimEnd((char[]?)null));
			Check("Trim(span)", text, StringTrim.Trim(text, new ReadOnlySpan<char>(chars)), text.Trim(chars));
			Check("TrimStart(span)", text, StringTrim.TrimStart(text, new ReadOnlySpan<char>(chars)), text.TrimStart(chars));
			Check("TrimEnd(span)", text, StringTrim.TrimEnd(text, new ReadOnlySpan<char>(chars)), text.TrimEnd(chars));
			Check("Trim(empty span)", text, StringTrim.Trim(text, ReadOnlySpan<char>.Empty), text.Trim(Array.Empty<char>()));
		}

		differ.Should().BeEmpty();
	}

	/// <summary>The feature string_trim takes every UTF-16 unit that char.IsWhiteSpace takes, and no other, at either end.</summary>
	[VerifyTest]
	public void TheFeatureStringTrimTakesDotNetsWhiteSpace()
	{
		var differ = new List<int>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			var text = $"{(char)unit}x{(char)unit}";
			if (StringTrim.Trim(text) != text.Trim() || StringTrim.TrimStart(text, (char[]?)null) != text.TrimStart() || StringTrim.TrimEnd(text, []) != text.TrimEnd())
				differ.Add(unit);
		}

		differ.Should().BeEmpty();
	}

	/// <summary>The feature string_join gives string.Join's text of a list, with a separator and elements that are null.</summary>
	[VerifyTest]
	public void TheFeatureStringJoinGivesTheTextOfStringJoinOfAList()
	{
		List<string?>[] lists = [[], ["a"], ["a", "b"], [null, "b", null], ["", ""]];
		foreach (var list in lists)
		{
			StringJoin.Join(',', list).Should().Be(string.Join(',', list));
			StringJoin.Join("--", list).Should().Be(string.Join("--", list));
			StringJoin.Join((string?)null, list).Should().Be(string.Join((string?)null, list));
		}
	}

	/// <summary>
	/// The feature string_replace gives string.Replace's text of each text, of strings, of a new value that is null and of
	/// chars, the text itself when it replaces nothing, and ArgumentException for an empty old value.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringReplaceGivesTheTextOfStringReplace()
	{
		var differ = new List<string>();
		string[] olds = ["a", "aa", ",", "<br/>", "x-", "\r\n", "abcabc"];
		string?[] news = ["", "b", "bb", null, "aa"];
		foreach (var text in SplitTexts.Append("a\r\nb\rc"))
		{
			foreach (var old in olds)
			{
				foreach (var value in news)
				{
					var actual = StringReplace.Replace(text, old, value);
					var expected = text.Replace(old, value);
					if (actual != expected || (ReferenceEquals(expected, text) && !ReferenceEquals(actual, text)))
						differ.Add($"Replace(\"{text}\", \"{old}\", \"{value}\") is \"{actual}\", and string gives \"{expected}\".");
				}
			}

			foreach (var (from, to) in new[] { ('a', 'z'), ('-', '+'), (',', ','), ('q', 'r') })
			{
				var actual = StringReplace.Replace(text, from, to);
				var expected = text.Replace(from, to);
				if (actual != expected || (ReferenceEquals(expected, text) && !ReferenceEquals(actual, text)))
					differ.Add($"Replace(\"{text}\", '{from}', '{to}') is \"{actual}\", and string gives \"{expected}\".");
			}
		}

		differ.Should().BeEmpty();
		ThrowsArgumentException(() => StringReplace.Replace("abc", "", "x")).Should().BeTrue();
		ThrowsArgumentException(() => "abc".Replace("", "x")).Should().BeTrue();
	}

	/// <summary>The feature string_builder_append gives StringBuilder.Append's text of a char repeated, and throws an ArgumentException for a negative count, as .NET does.</summary>
	[VerifyTest]
	public void TheFeatureStringBuilderAppendRepeatsAsStringBuilderAppend()
	{
		foreach (var count in new[] { 0, 1, 3, 17 })
		{
			var builder = new StringBuilder("x");
			ReferenceEquals(StringBuilderAppend.Append(builder, '\n', count), builder).Should().BeTrue();
			builder.ToString().Should().Be(new StringBuilder("x").Append('\n', count).ToString());
		}

		ThrowsArgumentException(() => StringBuilderAppend.Append(new StringBuilder(), 'a', -1)).Should().BeTrue();
		ThrowsArgumentException(() => new StringBuilder().Append('a', -1)).Should().BeTrue();
	}

	private static bool ThrowsArgumentException(Action call)
	{
		try
		{
			call();
			return false;
		}
		catch (ArgumentException)
		{
			return true;
		}
	}
}
