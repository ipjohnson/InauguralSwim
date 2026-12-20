using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the features set_members and dictionary_copy_to to the members of .NET they replace.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>SetEquals of the feature gives what HashSet&lt;int&gt;.SetEquals gives for random sets and lists with duplicates.</summary>
	[VerifyTest]
	public void TheFeatureSetMembersGivesWhatSetEqualsGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 500; seed++)
		{
			var random = new Random(seed);
			var set = new HashSet<int>();
			for (var i = random.Next(5); i > 0; i--)
				set.Add(random.Next(4));
			var other = new List<int>();
			for (var i = random.Next(7); i > 0; i--)
				other.Add(random.Next(4));
			var want = set.SetEquals(other);
			var got = SetMembers.SetEquals(set, new HashSet<int>(other));
			if (got != want)
				differ.Add($"Seed {seed}, {{{string.Join(',', set)}}} and [{string.Join(',', other)}]: the feature gives {got}, and SetEquals gives {want}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The check of the feature dictionary_copy_to throws where CopyTo of a dictionary's Keys throws, for arrays, indexes and
	/// counts at and around the edges, and lets every other copy run.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDictionaryCopyToThrowsWhereKeysCopyToThrows()
	{
		var differ = new List<string>();
		for (var count = 0; count < 4; count++)
		{
			var dictionary = new Dictionary<int, int>();
			for (var i = 0; i < count; i++)
				dictionary[i] = i;
			for (var length = 0; length < 5; length++)
			{
				for (var index = -1; index <= length + 1; index++)
				{
					var want = Outcome(() => Copied(() => dictionary.Keys.CopyTo(new int[length], index)));
					var got = Outcome(() => Copied(() => DictionaryCopyTo.Check(length, index, count)));
					if (got != want)
						differ.Add($"{count} keys into {length} at {index}: the feature gives {got}, and CopyTo gives {want}.");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	private static string Copied(Action copy)
	{
		copy();
		return "copied";
	}
}
