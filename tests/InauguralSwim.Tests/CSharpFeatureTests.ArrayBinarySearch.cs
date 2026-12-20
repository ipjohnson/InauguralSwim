using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature array_binary_search to Array.BinarySearch and the feature list_members' FindLast to List&lt;T&gt;'s.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// BinarySearch of the feature gives Array.BinarySearch's index, or its complement, for random sorted arrays with runs
	/// of equal elements, every start and length, in and outside the array, and values below, among and above the elements,
	/// and the span of each run gives MemoryExtensions.BinarySearch's index in it.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayBinarySearchGivesTheIndexOfArrayBinarySearch()
	{
		var differ = new List<string>();

		void Check(string name, Func<int> feature, Func<int> net)
		{
			var actual = Outcome(feature);
			var expected = Outcome(net);
			if (actual != expected)
				differ.Add($"BinarySearch of {name} is {actual}, and Array.BinarySearch gives {expected}.");
		}

		for (var seed = 0; seed < 200 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var ints = new int[random.Next(9)];
			for (var i = 0; i < ints.Length; i++)
				ints[i] = random.Next(-4, 5);
			Array.Sort(ints);
			var shorts = ints.Select(value => (short)(value * 1000)).ToArray();
			var ushorts = ints.Select(value => (ushort)((value + 5) * 6000)).ToArray();

			// The output's arrays of short and ushort are of int, which the feature searches.
			var shortInts = shorts.Select(value => (int)value).ToArray();
			var ushortInts = ushorts.Select(value => (int)value).ToArray();
			var uints = ints.Select(value => (uint)(value + 5) * 0x1800_0000u).ToArray();
			var chars = ints.Select(value => (char)('m' + value)).ToArray();
			var texts = ints.Select(value => value == -4 ? null : new string('a', value + 4)).ToArray();
			var shown = string.Join(',', ints);
			for (var value = -5; value <= 5; value++)
			{
				var v = value;
				var text = v == -4 ? null : v == -5 ? "" : new string('a', v + 4);
				Check($"[{shown}] for {v}", () => ArrayBinarySearch.BinarySearch(ints, v), () => Array.BinarySearch(ints, v));
				Check($"shorts [{shown}] for {v}", () => ArrayBinarySearch.BinarySearch(shortInts, v * 1000), () => Array.BinarySearch(shorts, (short)(v * 1000)));
				Check($"ushorts [{shown}] for {v}", () => ArrayBinarySearch.BinarySearch(ushortInts, (v + 5) * 6000), () => Array.BinarySearch(ushorts, (ushort)((v + 5) * 6000)));
				Check($"uints [{shown}] for {v}", () => ArrayBinarySearch.BinarySearchUInt(uints, (uint)(v + 5) * 0x1800_0000u), () => Array.BinarySearch(uints, (uint)(v + 5) * 0x1800_0000u));
				Check($"chars [{shown}] for {v}", () => ArrayBinarySearch.BinarySearch(chars, (char)('m' + v)), () => Array.BinarySearch(chars, (char)('m' + v)));
				Check($"texts [{shown}] for {text}", () => ArrayBinarySearch.BinarySearch(texts, text), () => Array.BinarySearch(texts, text, StringComparer.Ordinal));
				for (var start = -1; start <= ints.Length + 1; start++)
				{
					for (var length = -1; length <= ints.Length + 1; length++)
					{
						var (s, n) = (start, length);
						Check($"[{shown}] from {s} for {n} for {v}", () => ArrayBinarySearch.BinarySearch(ints, s, n, v), () => Array.BinarySearch(ints, s, n, v));
						Check(
							$"ushorts [{shown}] from {s} for {n} for {v}",
							() => ArrayBinarySearch.BinarySearch(ushortInts, s, n, (v + 5) * 6000), () => Array.BinarySearch(ushorts, s, n, (ushort)((v + 5) * 6000)));
						Check(
							$"uints [{shown}] from {s} for {n} for {v}",
							() => ArrayBinarySearch.BinarySearchUInt(uints, s, n, (uint)(v + 5) * 0x1800_0000u), () => Array.BinarySearch(uints, s, n, (uint)(v + 5) * 0x1800_0000u));
						Check($"texts [{shown}] from {s} for {n} for {text}", () => ArrayBinarySearch.BinarySearch(texts, s, n, text), () => Array.BinarySearch(texts, s, n, text, StringComparer.Ordinal));
						if (s >= 0 && n >= 0 && s + n <= ints.Length)
						{
							Check(
								$"span of [{shown}] from {s} for {n} for {v}",
								() => ArrayBinarySearch.SearchSpan(new ReadOnlySpan<int>(ints, s, n), v), () => ints.AsSpan(s, n).BinarySearch(v));
							Check(
								$"span of chars [{shown}] from {s} for {n} for {v}",
								() => ArrayBinarySearch.SearchSpan(new ReadOnlySpan<char>(chars, s, n), (char)('m' + v)), () => chars.AsSpan(s, n).BinarySearch((char)('m' + v)));
						}
					}
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>FindLast of the feature gives the last match, null where nothing matches, and asks each element once from the last until it matches.</summary>
	[VerifyTest]
	public void TheFeatureListMembersFindsTheLastMatchAsListFindsIt()
	{
		List<string?> names = ["ant", null, "bee", "bat", "cow"];
		var asked = new List<string?>();
		ListMembers.FindLast(names, name => { asked.Add(name); return name?[0] == 'b'; }).Should().Be(names.FindLast(name => name?[0] == 'b'));
		string.Join(',', asked).Should().Be("cow,bat");
		ListMembers.FindLast(names, name => name is null).Should().BeNull();
		ListMembers.FindLast(names, name => name == "eel").Should().BeNull();
		ListMembers.FindLast([], (string? name) => true).Should().BeNull();
	}
}
