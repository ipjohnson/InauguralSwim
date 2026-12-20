namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features sorted_set and sorted_dictionary, the sorted lists that replace SortedSet&lt;T&gt; and
/// SortedDictionary&lt;TKey, TValue&gt;, to .NET's, with .NET's default comparer of the key type.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature sorted_set gives what SortedSet&lt;int&gt; gives for runs of random Add, Remove, Contains and Clear, with
	/// its Count and its elements in order after each, by At and by Items.
	/// </summary>
	[VerifyTest]
	public void TheFeatureSortedSetGivesWhatSortedSetGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new System.Collections.Generic.SortedSet<int>();
			var actual = new InauguralSwim.Features.SortedSet<int>(Comparer<int>.Default.Compare);
			for (var step = 0; step < 300 && differ.Count == 0; step++)
			{
				var value = random.Next(-50, 50);
				var (want, got) = random.Next(20) switch
				{
					< 10 => (expected.Add(value), actual.Add(value)),
					< 15 => (expected.Remove(value), actual.Remove(value)),
					< 19 => (expected.Contains(value), actual.Contains(value)),
					_ => (SortedClear(expected.Clear), SortedClear(actual.Clear)),
				};
				var held = new List<int>();
				for (var i = 0; i < actual.Count; i++)
					held.Add(actual.At(i));
				var wanted = $"{want} {expected.Count}: {string.Join(',', expected)} {string.Join(',', expected)}";
				var gotten = $"{got} {actual.Count}: {string.Join(',', held)} {string.Join(',', actual.Items)}";
				if (gotten != wanted)
					differ.Add($"Seed {seed}, step {step}: the feature gives {gotten}, and SortedSet gives {wanted}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature sorted_dictionary gives what SortedDictionary&lt;(int, int), int&gt; gives for runs of random writes and
	/// reads of the indexer, Add, TryAdd, ContainsKey, TryGetValue, Remove and Clear, with its Count, its pairs in order and its keys
	/// and its values by KeyItems and ValueItems after each, and throws KeyNotFoundException and ArgumentException where SortedDictionary does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureSortedDictionaryGivesWhatSortedDictionaryGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new System.Collections.Generic.SortedDictionary<(int, int), int>();
			var actual = new InauguralSwim.Features.SortedDictionary<(int, int), int>(Comparer<(int, int)>.Default.Compare);
			for (var step = 0; step < 300 && differ.Count == 0; step++)
			{
				var key = (random.Next(-4, 4), random.Next(-4, 4));
				var value = random.Next(1000);
				var (want, got) = random.Next(24) switch
				{
					< 6 => (SortedWrite(() => expected[key] = value), SortedWrite(() => actual[key] = value)),
					< 9 => (SortedRead(() => expected[key]), SortedRead(() => actual[key])),
					< 11 => (SortedWrite(() => expected.Add(key, value)), SortedWrite(() => actual.Add(key, value))),
					< 12 => (SortedRead(() => expected.TryAdd(key, value) ? 1 : 0), SortedRead(() => actual.TryAdd(key, value) ? 1 : 0)),
					< 15 => (SortedRead(() => expected.ContainsKey(key) ? 1 : 0), SortedRead(() => actual.ContainsKey(key) ? 1 : 0)),
					< 18 => (SortedRead(() => expected.TryGetValue(key, out var found) ? found : -found - 1), SortedRead(() => actual.TryGetValue(key, out var found, 0) ? found : -found - 1)),
					< 23 => (SortedRead(() => expected.Remove(key) ? 1 : 0), SortedRead(() => actual.Remove(key) ? 1 : 0)),
					_ => (SortedWrite(expected.Clear), SortedWrite(actual.Clear)),
				};
				var held = new List<string>();
				for (var i = 0; i < actual.Count; i++)
					held.Add($"{actual.KeyAt(i)}={actual.ValueAt(i)}");
				var wanted = $"{want} {expected.Count}: {string.Join(',', expected.Select(pair => $"{pair.Key}={pair.Value}"))} {string.Join(',', expected.Keys)} {string.Join(',', expected.Values)}";
				var gotten = $"{got} {actual.Count}: {string.Join(',', held)} {string.Join(',', actual.KeyItems)} {string.Join(',', actual.ValueItems)}";
				if (gotten != wanted)
					differ.Add($"Seed {seed}, step {step}: the feature gives {gotten}, and SortedDictionary gives {wanted}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static bool SortedClear(Action clear)
	{
		clear();
		return true;
	}

	private static string SortedWrite(Action write)
	{
		try
		{
			write();
			return "written";
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}

	private static string SortedRead(Func<int> read)
	{
		try
		{
			return read().ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		catch (KeyNotFoundException exception)
		{
			return exception.GetType().Name;
		}
	}
}
