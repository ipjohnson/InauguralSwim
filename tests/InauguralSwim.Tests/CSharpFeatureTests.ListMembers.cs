using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature list_members to the members of List&lt;T&gt; it replaces.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// Each member of the feature list_members gives what List&lt;T&gt;'s gives for random lists, indexes and counts, with
	/// the list after it, the elements its predicate was asked in their order, and the exception's type where .NET throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureListMembersGivesWhatListGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 500 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var values = new List<int>();
			for (var i = random.Next(8); i > 0; i--)
				values.Add(random.Next(-3, 4));
			var index = random.Next(-2, values.Count + 3);
			var count = random.Next(-2, values.Count + 3);
			var bound = random.Next(-3, 4);
			var cases = new (string Name, Func<List<int>, List<int>, string> Run)[]
			{
				("FindIndex", (list, asked) => list.FindIndex(v => Asked(asked, v) > bound).ToString(Invariant)),
				("FindLastIndex", (list, asked) => list.FindLastIndex(v => Asked(asked, v) > bound).ToString(Invariant)),
				("FindOr", (list, asked) => list.Find(v => Asked(asked, v) > bound).ToString(Invariant)),
				("FindLastOr", (list, asked) => list.FindLast(v => Asked(asked, v) > bound).ToString(Invariant)),
				("Remove", (list, _) => list.Remove(bound).ToString()),
				("RemoveAll", (list, asked) => list.RemoveAll(v => Asked(asked, v) > bound).ToString(Invariant)),
				("GetRange", (list, _) => string.Join(',', list.GetRange(index, count))),
				("RemoveRange", (list, _) => Run(() => list.RemoveRange(index, count))),
				("InsertRange", (list, _) => Run(() => list.InsertRange(index, [bound, bound + 1]))),
				("InsertRange itself", (list, _) => Run(() => list.InsertRange(index, list))),
				("Reverse", (list, _) => Run(() => list.Reverse(index, count))),
				("Capacity", (list, _) => (list.Capacity = count).ToString(Invariant)),
			};
			var features = new Func<List<int>, List<int>, string>[]
			{
				(list, asked) => ListMembers.FindIndex(list, v => Asked(asked, v) > bound).ToString(Invariant),
				(list, asked) => ListMembers.FindLastIndex(list, v => Asked(asked, v) > bound).ToString(Invariant),
				(list, asked) => ListMembers.FindOr(list, v => Asked(asked, v) > bound, 0).ToString(Invariant),
				(list, asked) => ListMembers.FindLastOr(list, v => Asked(asked, v) > bound, 0).ToString(Invariant),
				(list, _) => ListMembers.Remove(list, bound).ToString(),
				(list, asked) => ListMembers.RemoveAll(list, v => Asked(asked, v) > bound).ToString(Invariant),
				(list, _) => string.Join(',', ListMembers.GetRange(list, index, count)),
				(list, _) => Run(() => ListMembers.RemoveRange(list, index, count)),
				(list, _) => Run(() => ListMembers.InsertRange(list, index, [bound, bound + 1])),
				(list, _) => Run(() => ListMembers.InsertRange(list, index, list)),
				(list, _) => Run(() => ListMembers.Reverse(list, index, count)),
				(list, _) => ListMembers.SetCapacity(list, count).ToString(Invariant),
			};
			for (var i = 0; i < cases.Length; i++)
			{
				var want = Outcome(cases[i].Run, values);
				var got = Outcome(features[i], values);
				if (got != want)
					differ.Add($"Seed {seed}, {cases[i].Name} of [{string.Join(',', values)}] at {index}, {count}, {bound}: the feature gives {got}, and List gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>Find of the feature gives the first match, null where nothing matches, and asks each element once in order until it matches.</summary>
	[VerifyTest]
	public void TheFeatureListMembersFindsAsListFinds()
	{
		List<string?> names = ["ant", null, "bee", "bat"];
		var asked = new List<string?>();
		ListMembers.Find(names, name => { asked.Add(name); return name?[0] == 'b'; }).Should().Be(names.Find(name => name?[0] == 'b'));
		string.Join(',', asked).Should().Be("ant,,bee");
		ListMembers.Find(names, name => name is null).Should().BeNull();
		ListMembers.Find(names, name => name == "cow").Should().BeNull();
	}

	/// <summary>
	/// ForEach of the feature calls its action on each element in order and throws InvalidOperationException where the
	/// action adds or removes an element, after the call that did, as List.ForEach does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureListMembersCallsEachElementAsListForEachDoes()
	{
		string Run(Action<List<int>, Action<int>> forEach, Func<List<int>, int, bool> change)
		{
			List<int> list = [1, 2, 3];
			var asked = new List<int>();
			try
			{
				forEach(list, v =>
				{
					asked.Add(v);
					if (change(list, v))
						asked.Add(-v);
				});
			}
			catch (InvalidOperationException exception)
			{
				asked.Add(exception.GetType().Name.Length);
			}

			return $"[{string.Join(',', list)}] asked [{string.Join(',', asked)}]";
		}

		var changes = new Func<List<int>, int, bool>[]
		{
			(_, _) => false,
			(list, v) => { if (v == 2) list.Add(9); return v == 2; },
			(list, v) => { if (v == 1) list.RemoveAt(2); return v == 1; },
			(list, v) => { if (v == 3) list.Add(9); return v == 3; },
		};
		foreach (var change in changes)
			Run(ListMembers.ForEach, change).Should().Be(Run((list, action) => list.ForEach(action), change));
	}

	/// <summary>
	/// IndexOfDouble and RemoveDouble of the feature find a double as List&lt;double&gt;'s IndexOf, Contains and Remove do,
	/// NaN finding NaN and 0.0 finding -0.0, and ToArray of chars, bools and longs copies as List.ToArray does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureListMembersSearchesDoublesAndCopiesArraysAsListDoes()
	{
		double[] probes = [double.NaN, 0.0, -0.0, 1.5, 4, double.PositiveInfinity];
		foreach (var probe in probes)
		{
			List<double> values = [1.5, double.NaN, -0.0, 4, -0.0];
			List<double> copy = [.. values];
			ListMembers.IndexOfDouble(values, probe).Should().Be(values.IndexOf(probe), $"IndexOf {probe}");
			ListMembers.RemoveDouble(values, probe).Should().Be(copy.Remove(probe), $"Remove {probe}");
			string.Join(',', values.Select(Bits)).Should().Be(string.Join(',', copy.Select(Bits)), $"after Remove {probe}");
		}

		List<char> chars = ['a', 'b'];
		List<bool> flags = [true, false, true];
		List<long> longs = [long.MaxValue, -1];
		new string(ListMembers.ToCharArray(chars)).Should().Be(new string(chars.ToArray()));
		string.Join(',', ListMembers.ToBoolArray(flags)).Should().Be(string.Join(',', flags.ToArray()));
		string.Join(',', ListMembers.ToLongArray(longs)).Should().Be(string.Join(',', longs.ToArray()));
		ListMembers.ToCharArray(new List<char>()).Should().BeEmpty();
	}

	private static readonly System.Globalization.CultureInfo Invariant = System.Globalization.CultureInfo.InvariantCulture;

	private static int Asked(List<int> asked, int value)
	{
		asked.Add(value);
		return value;
	}

	/// <summary>What a call gives or the type of what it throws, the list after it, and what its predicate was asked.</summary>
	private static string Outcome(Func<List<int>, List<int>, string> call, List<int> values)
	{
		var list = new List<int>(values);
		var asked = new List<int>();
		string given;
		try
		{
			given = call(list, asked);
		}
		catch (ArgumentException exception)
		{
			given = exception.GetType().Name;
		}

		return $"{given} [{string.Join(',', list)}] asked [{string.Join(',', asked)}]";
	}

	private static string Run(Action call)
	{
		call();
		return "";
	}
}
