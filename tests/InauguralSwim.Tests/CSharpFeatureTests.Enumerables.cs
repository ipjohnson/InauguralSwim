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

	/// <summary>
	/// The feature array_sort sorts by a comparison as Array.Sort does, ties in .NET's order, for records and for ints,
	/// over random runs of each length up to 200, with few keys so that most elements tie.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArraySortSortsByAComparisonAsArraySortDoes()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 300 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var count = random.Next(0, 200);
			var spread = random.Next(1, 8);
			var expected = new (int Key, int Id)[count];
			for (var i = 0; i < count; i++)
				expected[i] = (random.Next(spread), i);
			var actual = ((int Key, int Id)[])expected.Clone();
			Comparison<(int Key, int Id)> byKey = (a, b) => a.Key - b.Key;
			Array.Sort(expected, byKey);
			ArraySort.Sort(actual.AsSpan(), byKey);
			if (!actual.SequenceEqual(expected))
				differ.Add($"Seed {seed}: Sort<T> by a comparison gives {string.Join(',', actual.Select(item => item.Id))}, and Array.Sort gives {string.Join(',', expected.Select(item => item.Id))}.");

			var keys = expected.Select(item => item.Key).ToArray();
			var wanted = Enumerable.Range(0, count).ToArray();
			var gotten = (int[])wanted.Clone();
			Comparison<int> byIndexKey = (a, b) => keys[a] - keys[b];
			Array.Sort(wanted, byIndexKey);
			ArraySort.Sort(gotten.AsSpan(), byIndexKey);
			if (!gotten.SequenceEqual(wanted))
				differ.Add($"Seed {seed}: Sort of ints by a comparison gives {string.Join(',', gotten)}, and Array.Sort gives {string.Join(',', wanted)}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(5)));
	}

	/// <summary>
	/// The feature array_sort sorts double and long keys with their int items as Array.Sort and MemoryExtensions.Sort do,
	/// with ties, NaNs, -0.0 and 0.0, sorts longs alone as Array.Sort does, and throws ArgumentException for items of
	/// another length where .NET does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArraySortSortsKeysWithTheirItemsAsArraySortDoes()
	{
		var differ = new List<string>();
		double[] values = [double.NaN, -0.0, 0.0, 1.5, -2, 3, 3, double.NegativeInfinity];
		for (var seed = 0; seed < 300 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var count = random.Next(0, 120);
			var doubles = new double[count];
			var longs = new long[count];
			for (var i = 0; i < count; i++)
			{
				doubles[i] = values[random.Next(values.Length)];
				longs[i] = random.Next(-3, 4);
			}

			var items = Enumerable.Range(0, count + 1).ToArray();
			var (doubleKeys, doubleItems) = ((double[])doubles.Clone(), (int[])items.Clone());
			Array.Sort(doubles, items);
			ArraySort.Sort(doubleKeys.AsSpan(), doubleItems.AsSpan(), false);
			if (!doubleItems.SequenceEqual(items) || !doubleKeys.Select(BitConverter.DoubleToInt64Bits).SequenceEqual(doubles.Select(BitConverter.DoubleToInt64Bits)))
				differ.Add($"Seed {seed}: Sort of double keys gives {string.Join(',', doubleItems)}, and Array.Sort gives {string.Join(',', items)}.");

			var longItems = Enumerable.Range(0, count).ToArray();
			var (longKeys, sortedItems) = ((long[])longs.Clone(), (int[])longItems.Clone());
			longs.AsSpan().Sort(longItems.AsSpan());
			ArraySort.Sort(longKeys.AsSpan(), sortedItems.AsSpan(), true);
			if (!sortedItems.SequenceEqual(longItems) || !longKeys.SequenceEqual(longs))
				differ.Add($"Seed {seed}: Sort of long keys gives {string.Join(',', sortedItems)}, and MemoryExtensions.Sort gives {string.Join(',', longItems)}.");

			var sortedLongs = (long[])longs.Clone();
			Array.Reverse(sortedLongs);
			var wantedLongs = (long[])sortedLongs.Clone();
			Array.Sort(wantedLongs);
			ArraySort.Sort(sortedLongs.AsSpan());
			if (!sortedLongs.SequenceEqual(wantedLongs))
				differ.Add($"Seed {seed}: Sort of longs gives {string.Join(',', sortedLongs)}, and Array.Sort gives {string.Join(',', wantedLongs)}.");
		}

		var shortItems = new int[1];
		new Action(() => ArraySort.Sort(new double[2].AsSpan(), shortItems.AsSpan(), false)).Should().Throw<ArgumentException>();
		new Action(() => ArraySort.Sort(new long[1].AsSpan(), new int[2].AsSpan(), true)).Should().Throw<ArgumentException>();
		differ.Should().BeEmpty(string.Join('\n', differ.Take(5)));
	}
}
