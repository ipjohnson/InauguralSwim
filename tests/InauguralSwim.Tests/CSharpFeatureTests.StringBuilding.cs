using System.Globalization;
using System.Text;
using InauguralSwim.Features;

namespace InauguralSwim.Tests;

public sealed partial class CSharpFeatureTests
{
	/// <summary>Texts of each length up to five, with repeats, marks and a surrogate pair, to search, cut and build.</summary>
	private static readonly string[] BuiltTexts = ["", "a", "ab", "a.b", "(x)(y)", "~a~a", "aaaa", "<b>\r\n", "\U00010428x"];

	/// <summary>The feature string_repeat gives new string(c, count), and ArgumentException for a negative count, as .NET does.</summary>
	[VerifyTest]
	public void TheFeatureStringRepeatGivesTheNewStringOfACharAndACount()
	{
		foreach (var c in new[] { '-', '\0', '\uD801' })
		{
			for (var count = 0; count < 6; count++)
				StringRepeat.Repeat(c, count).Should().Be(new string(c, count));
		}

		TextOrThrown(() => StringRepeat.Repeat('x', -1)).Should().Be(TextOrThrown(() => new string('x', -1)));
	}

	/// <summary>The feature string_search gives string.IndexOfAny of each text and each set of chars.</summary>
	[VerifyTest]
	public void TheFeatureStringSearchGivesIndexOfAny()
	{
		char[][] sets = [[], ['a'], ['.', '('], ['#', '<', '>'], ['\uDC28', 'x'], ['~', 'a', ')']];
		var differ = new List<string>();
		foreach (var text in BuiltTexts)
		{
			foreach (var set in sets)
			{
				if (StringSearch.IndexOfAny(text, set) != text.IndexOfAny(set))
					differ.Add($"IndexOfAny(\"{text}\", [{new string(set)}])");
			}
		}

		differ.Should().BeEmpty();
	}

	/// <summary>The feature string_remove gives string.Remove of each start and count, in and out of the text, and the text itself for a count of 0.</summary>
	[VerifyTest]
	public void TheFeatureStringRemoveGivesStringRemove()
	{
		var differ = new List<string>();
		foreach (var text in BuiltTexts)
		{
			for (var start = -1; start <= text.Length + 1; start++)
			{
				if (TextOrThrown(() => StringRemove.Remove(text, start)) != TextOrThrown(() => text.Remove(start)))
					differ.Add($"Remove(\"{text}\", {start})");
				for (var count = -1; count <= text.Length + 1; count++)
				{
					if (TextOrThrown(() => StringRemove.Remove(text, start, count)) != TextOrThrown(() => text.Remove(start, count)))
						differ.Add($"Remove(\"{text}\", {start}, {count})");
				}
			}
		}

		differ.Should().BeEmpty();
		ReferenceEquals(StringRemove.Remove("abc", 1, 0), "abc".Remove(1, 0)).Should().BeTrue();
	}

	/// <summary>
	/// The feature string_builder_members gives StringBuilder's Append of a run, ToString of a run and Remove of each start
	/// and count, AppendJoin of lists, and Replace of strings and chars, each with .NET's text and its ArgumentException.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringBuilderMembersGivesTheTextOfStringBuilder()
	{
		var differ = new List<string>();
		foreach (var text in BuiltTexts)
		{
			for (var start = -1; start <= text.Length + 1; start++)
			{
				for (var count = -1; count <= text.Length + 1; count++)
				{
					if (TextOrThrown(() => StringBuilderMembers.Append(new StringBuilder("<"), text, start, count).ToString())
						!= TextOrThrown(() => new StringBuilder("<").Append(text, start, count).ToString()))
						differ.Add($"Append(\"{text}\", {start}, {count})");
					if (TextOrThrown(() => StringBuilderMembers.Substring(new StringBuilder(text), start, count)) != TextOrThrown(() => new StringBuilder(text).ToString(start, count)))
						differ.Add($"ToString of \"{text}\", {start}, {count}");
					if (TextOrThrown(() => StringBuilderMembers.Remove(new StringBuilder(text), start, count).ToString()) != TextOrThrown(() => new StringBuilder(text).Remove(start, count).ToString()))
						differ.Add($"Remove of \"{text}\", {start}, {count}");
				}
			}

			foreach (var (old, value) in new (string, string?)[] { ("a", "z"), ("aa", "b"), ("<", "&lt;"), ("\r\n", "\n"), ("q", null), ("a", null), ("", "x") })
			{
				if (TextOrThrown(() => StringBuilderMembers.Replace(new StringBuilder(text), old, value).ToString()) != TextOrThrown(() => new StringBuilder(text).Replace(old, value).ToString()))
					differ.Add($"Replace of \"{text}\", \"{old}\", \"{value}\"");
			}

			foreach (var (from, to) in new[] { ('a', 'z'), ('\r', '\n'), ('q', 'r'), ('a', 'a') })
			{
				if (StringBuilderMembers.Replace(new StringBuilder(text), from, to).ToString() != new StringBuilder(text).Replace(from, to).ToString())
					differ.Add($"Replace of \"{text}\", '{from}', '{to}'");
			}
		}

		TextOrThrown(() => StringBuilderMembers.Append(new StringBuilder(), null, 0, 1).ToString()).Should().Be(TextOrThrown(() => new StringBuilder().Append((string?)null, 0, 1).ToString()));
		List<string?>[] lists = [[], ["a"], ["a", "b"], [null, "b", null], ["", ""]];
		foreach (var list in lists)
		{
			if (StringBuilderMembers.AppendJoin(new StringBuilder("x"), ',', list).ToString() != new StringBuilder("x").AppendJoin(',', list).ToString())
				differ.Add($"AppendJoin(',') of {list.Count}");
			if (StringBuilderMembers.AppendJoin(new StringBuilder("x"), ", ", list).ToString() != new StringBuilder("x").AppendJoin(", ", list).ToString())
				differ.Add($"AppendJoin(\", \") of {list.Count}");
			if (StringBuilderMembers.AppendJoin(new StringBuilder(), null, list).ToString() != new StringBuilder().AppendJoin((string?)null, list).ToString())
				differ.Add($"AppendJoin(null) of {list.Count}");
		}

		differ.Should().BeEmpty();
		var builder = new StringBuilder("ab");
		ReferenceEquals(StringBuilderMembers.Replace(builder, "a", "b"), builder).Should().BeTrue();
		ReferenceEquals(StringBuilderMembers.AppendJoin(builder, ',', []), builder).Should().BeTrue();
	}

	/// <summary>
	/// The feature invariant_case gives MemoryExtensions.ToLowerInvariant and ToUpperInvariant of a span into another, and
	/// -1 when the destination is shorter.
	/// </summary>
	[VerifyTest]
	public void TheFeatureInvariantCaseMapsASpanIntoAnother()
	{
		foreach (var text in BuiltTexts.Append("#A0\u00C9\U00010400").Append("ab\u00DF\u0130"))
		{
			foreach (var size in new[] { text.Length, text.Length + 2, Math.Max(0, text.Length - 1) })
			{
				var actual = new char[size];
				var expected = new char[size];
				InvariantCase.ToLowerInvariant(text, actual).Should().Be(text.AsSpan().ToLowerInvariant(expected));
				new string(actual).Should().Be(new string(expected));
				InvariantCase.ToUpperInvariant(text, actual).Should().Be(text.AsSpan().ToUpperInvariant(expected));
				new string(actual).Should().Be(new string(expected));
			}
		}
	}

	/// <summary>The feature string_join gives string.Join of a list of builders, of which one that is null is empty.</summary>
	[VerifyTest]
	public void TheFeatureStringJoinGivesStringJoinOfBuilders()
	{
		List<StringBuilder?>[] lists = [[], [new StringBuilder("a")], [new StringBuilder("a"), null, new StringBuilder()]];
		foreach (var list in lists)
			StringJoin.JoinBuilders('\n', list).Should().Be(string.Join('\n', list));
	}

	/// <summary>The feature number_format gives ToString("N0") of a long with the invariant culture, at each count of digits and at the bounds.</summary>
	[VerifyTest]
	public void TheFeatureNumberFormatGivesTheGroupedTextOfALong()
	{
		var differ = new List<long>();
		long[] values = [0, 1, -1, 999, 1000, -1000, 999_999, 1_000_000, 1234567, long.MaxValue, long.MinValue, long.MinValue + 1];
		var power = 1L;
		for (var digits = 0; digits < 18; digits++, power *= 10)
			values = [.. values, power, power - 1, -power, 1 - power];
		foreach (var value in values)
		{
			if (NumberFormat.ToGrouped(value) != value.ToString("N0", CultureInfo.InvariantCulture))
				differ.Add(value);
		}

		differ.Should().BeEmpty();
	}

	/// <summary>The text a call gives, or "ArgumentException" for any ArgumentException it throws, as the features throw that kind of each.</summary>
	private static string TextOrThrown(Func<string> call)
	{
		try
		{
			return call();
		}
		catch (ArgumentException)
		{
			return "ArgumentException";
		}
	}
}
