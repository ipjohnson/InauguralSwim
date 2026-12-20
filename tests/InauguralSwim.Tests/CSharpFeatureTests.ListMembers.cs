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
