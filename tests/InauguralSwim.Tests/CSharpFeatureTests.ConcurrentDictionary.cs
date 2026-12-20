using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features concurrent_dictionary and conditional_weak_table to .NET's ConcurrentDictionary&lt;TKey, TValue&gt;
/// and ConditionalWeakTable&lt;TKey, TValue&gt;.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature concurrent_dictionary gives what ConcurrentDictionary gives for runs of random calls of each member it
	/// declares, over a map and over a comparer, with its Count and its pairs after each, compared in the order of their keys,
	/// because .NET does not define the order of its pairs, and throws KeyNotFoundException where .NET does.
	/// </summary>
	[VerifyTest]
	[Row(false)]
	[Row(true)]
	public void TheFeatureConcurrentDictionaryGivesWhatConcurrentDictionaryGives(bool compared)
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = compared ? new ConcurrentDictionary<int, int>(new ModuloComparer()) : new ConcurrentDictionary<int, int>();
			var actual = compared
				? new InauguralSwim.Features.ConcurrentDictionary<int, int>(new ModuloComparer())
				: new InauguralSwim.Features.ConcurrentDictionary<int, int>(new Dictionary<int, int>());
			for (var step = 0; step < 300 && differ.Count == 0; step++)
			{
				var key = random.Next(40);
				var value = random.Next(1000);
				var (want, got) = random.Next(13) switch
				{
					0 => (KeyedRead(() => expected[key]), KeyedRead(() => actual[key])),
					1 => (KeyedRead(() => { expected[key] = value; return 0; }), KeyedRead(() => { actual[key] = value; return 0; })),
					2 => (KeyedRead(() => expected.TryGetValue(key, out var held) ? held : -held - 1), KeyedRead(() => actual.TryGetValue(key, out var held, 0) ? held : -held - 1)),
					3 => (KeyedRead(() => expected.TryAdd(key, value) ? 1 : 0), KeyedRead(() => actual.TryAdd(key, value) ? 1 : 0)),
					4 => (KeyedRead(() => expected.TryRemove(key, out var held) ? held : -held - 1), KeyedRead(() => actual.TryRemove(key, out var held, 0) ? held : -held - 1)),
					5 => (KeyedRead(() => expected.GetOrAdd(key, made => made * 3 + value)), KeyedRead(() => actual.GetOrAdd(key, made => made * 3 + value))),
					6 => (KeyedRead(() => expected.GetOrAdd(key, value)), KeyedRead(() => actual.GetOrAdd(key, value))),
					7 => (KeyedRead(() => expected.AddOrUpdate(key, made => made + value, (made, old) => old - made)), KeyedRead(() => actual.AddOrUpdate(key, made => made + value, (made, old) => old - made))),
					8 => (KeyedRead(() => expected.AddOrUpdate(key, value, (made, old) => old * 2 + made)), KeyedRead(() => actual.AddOrUpdate(key, value, (made, old) => old * 2 + made))),
					9 => (KeyedRead(() => expected.ContainsKey(key) ? 1 : 0), KeyedRead(() => actual.ContainsKey(key) ? 1 : 0)),
					10 => (KeyedRead(() => expected.IsEmpty ? 1 : 0), KeyedRead(() => actual.IsEmpty ? 1 : 0)),
					11 => (KeyedRead(() => { expected.Clear(); return 0; }), KeyedRead(() => { actual.Clear(); return 0; })),
					_ => (KeyedRead(() => expected.GetOrAdd(key, made => throw new InvalidOperationException())), KeyedRead(() => actual.GetOrAdd(key, made => throw new InvalidOperationException()))),
				};
				want += $" {expected.Count}: {string.Join(',', expected.OrderBy(pair => pair.Key).Select(pair => $"{pair.Key}={pair.Value}"))}";
				got += $" {actual.Count}: {string.Join(',', actual.KeyItems().Zip(actual.ValueItems()).OrderBy(pair => pair.First).Select(pair => $"{pair.First}={pair.Second}"))}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and ConcurrentDictionary gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// KeyItems and ValueItems of the feature concurrent_dictionary are copies in one order, so a loop over them may remove
	/// every key, as a loop over .NET's ConcurrentDictionary may.
	/// </summary>
	[VerifyTest]
	public void TheFeatureConcurrentDictionaryCopiesItsPairsForALoop()
	{
		var dictionary = new InauguralSwim.Features.ConcurrentDictionary<string, int>(new Dictionary<string, int>());
		dictionary["a"] = 1;
		dictionary["b"] = 2;
		dictionary["c"] = 3;
		var keys = dictionary.KeyItems();
		var values = dictionary.ValueItems();
		foreach (var key in keys)
			dictionary.TryRemove(key, out _, 0);

		dictionary.Count.Should().Be(0);
		string.Join(',', keys.Zip(values).Select(pair => $"{pair.First}={pair.Second}")).Should().Be("a=1,b=2,c=3");
	}

	/// <summary>
	/// The feature conditional_weak_table gives what ConditionalWeakTable gives for GetValue, TryGetValue, Add, TryAdd,
	/// AddOrUpdate, Remove and Clear of keys that are equal by value, which both tell apart by reference, and Add of a key it
	/// holds throws ArgumentException in both.
	/// </summary>
	[VerifyTest]
	public void TheFeatureConditionalWeakTableGivesWhatConditionalWeakTableGives()
	{
		var keys = Enumerable.Range(0, 6).Select(i => new SameKey(i % 2)).ToArray();
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new ConditionalWeakTable<SameKey, string>();
			var actual = new InauguralSwim.Features.ConditionalWeakTable<SameKey, string>(ReferenceEquals, RuntimeHelpers.GetHashCode);
			for (var step = 0; step < 100 && differ.Count == 0; step++)
			{
				var key = keys[random.Next(keys.Length)];
				var value = $"v{random.Next(100)}";
				var (want, got) = random.Next(7) switch
				{
					0 => (TableRead(() => expected.GetValue(key, made => value)), TableRead(() => actual.GetValue(key, made => value))),
					1 => (TableRead(() => expected.TryGetValue(key, out var held) ? held : "none"), TableRead(() => actual.TryGetValue(key, out var held, null) ? held! : "none")),
					2 => (TableRead(() => { expected.Add(key, value); return ""; }), TableRead(() => { actual.Add(key, value); return ""; })),
					3 => (TableRead(() => expected.TryAdd(key, value) ? "added" : "held"), TableRead(() => actual.TryAdd(key, value) ? "added" : "held")),
					4 => (TableRead(() => { expected.AddOrUpdate(key, value); return ""; }), TableRead(() => { actual.AddOrUpdate(key, value); return ""; })),
					5 => (TableRead(() => expected.Remove(key) ? "removed" : "none"), TableRead(() => actual.Remove(key) ? "removed" : "none")),
					_ => (TableRead(() => { expected.Clear(); return ""; }), TableRead(() => { actual.Clear(); return ""; })),
				};
				want += " " + string.Join(',', keys.Select(each => expected.TryGetValue(each, out var held) ? held : "-"));
				got += " " + string.Join(',', keys.Select(each => actual.TryGetValue(each, out var held, null) ? held! : "-"));
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and ConditionalWeakTable gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string KeyedRead(Func<int> call)
	{
		try
		{
			return call().ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		catch (Exception exception) when (exception is KeyNotFoundException or InvalidOperationException)
		{
			return exception.GetType().Name;
		}
	}

	private static string TableRead(Func<string> call)
	{
		try
		{
			return call();
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}

	/// <summary>Keys equal by their remainder of 7, which both comparers hash into one bucket of each remainder.</summary>
	private sealed class ModuloComparer : IEqualityComparer<int>, InauguralSwim.Features.KeyComparer<int>
	{
		public bool Equals(int x, int y) => x % 7 == y % 7;

		public int GetHashCode(int obj) => obj % 7;
	}

	/// <summary>A key equal to another of its value, which a table still tells apart by reference.</summary>
	private sealed class SameKey(int value)
	{
		public int Value { get; } = value;

		public override bool Equals(object? obj) => obj is SameKey other && other.Value == Value;

		public override int GetHashCode() => Value;
	}
}
