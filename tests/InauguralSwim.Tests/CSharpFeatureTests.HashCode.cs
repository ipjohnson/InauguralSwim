using CharIsWhiteSpace = InauguralSwim.Features.CharIsWhiteSpace;
using HashCodeCombine = InauguralSwim.Features.HashCodeCombine;
using Hashing = InauguralSwim.Features.HashCode;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature hash_code, the struct that replaces System.HashCode, and IsNullOrWhiteSpace of the feature char_is_white_space.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature hash_code's Add of each value, then ToHashCode, gives what HashCodeCombine.Combine gives of the same
	/// values, for one to eight values, as .NET's HashCode gives its Combine. .NET's own takes a seed at random, so the
	/// relation is held for both and the feature's values are pinned, as every target gives them. A copy adds apart from
	/// the struct it copies.
	/// </summary>
	[VerifyTest]
	public void TheFeatureHashCodeGivesWhatHashCodeCombineGivesOfTheSameValues()
	{
		int[] values = [7, -1, int.MaxValue, 0, 42, int.MinValue, 3, 1 << 20];
		var feature = new Hashing();
		var dotNet = new HashCode();
		var featureCombined = new List<bool>();
		var dotNetCombined = new List<bool>();
		for (var count = 1; count <= values.Length; count++)
		{
			feature.Add(values[count - 1]);
			dotNet.Add(values[count - 1]);
			featureCombined.Add(feature.ToHashCode() == FeatureCombine(values[..count]));
			dotNetCombined.Add(dotNet.ToHashCode() == DotNetCombine(values[..count]));
		}

		featureCombined.Should().Equal(Enumerable.Repeat(true, values.Length));
		dotNetCombined.Should().Equal(Enumerable.Repeat(true, values.Length));
		var copy = feature;
		copy.Add(9);
		feature.ToHashCode().Should().Be(FeatureCombine(values));
		copy.ToHashCode().Should().NotBe(feature.ToHashCode());
		new Hashing().ToHashCode().Should().Be(new Hashing().ToHashCode());
		int[] pinned = [new Hashing().ToHashCode(), feature.ToHashCode(), copy.ToHashCode()];
		pinned.Should().Equal([46947589, -740690373, -1811349759]);
	}

	private static int FeatureCombine(int[] values) => values.Length switch
	{
		1 => HashCodeCombine.Combine(values[0]),
		2 => HashCodeCombine.Combine(values[0], values[1]),
		3 => HashCodeCombine.Combine(values[0], values[1], values[2]),
		4 => HashCodeCombine.Combine(values[0], values[1], values[2], values[3]),
		5 => HashCodeCombine.Combine(values[0], values[1], values[2], values[3], values[4]),
		6 => HashCodeCombine.Combine(values[0], values[1], values[2], values[3], values[4], values[5]),
		7 => HashCodeCombine.Combine(values[0], values[1], values[2], values[3], values[4], values[5], values[6]),
		_ => HashCodeCombine.Combine(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7]),
	};

	private static int DotNetCombine(int[] values) => values.Length switch
	{
		1 => HashCode.Combine(values[0]),
		2 => HashCode.Combine(values[0], values[1]),
		3 => HashCode.Combine(values[0], values[1], values[2]),
		4 => HashCode.Combine(values[0], values[1], values[2], values[3]),
		5 => HashCode.Combine(values[0], values[1], values[2], values[3], values[4]),
		6 => HashCode.Combine(values[0], values[1], values[2], values[3], values[4], values[5]),
		7 => HashCode.Combine(values[0], values[1], values[2], values[3], values[4], values[5], values[6]),
		_ => HashCode.Combine(values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7]),
	};

	/// <summary>
	/// The feature char_is_white_space gives string.IsNullOrWhiteSpace of null, of the empty string, of each UTF-16 unit
	/// alone and after a space, and of runs of white space with and without another char.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharIsWhiteSpaceGivesIsNullOrWhiteSpace()
	{
		var differ = new List<string>();
		void Compare(string? text)
		{
			if (CharIsWhiteSpace.IsNullOrWhiteSpace(text) != string.IsNullOrWhiteSpace(text))
				differ.Add($"\"{text}\" differs from string.IsNullOrWhiteSpace.");
		}

		Compare(null);
		Compare("");
		Compare(" \t\r\n\u00A0\u2028\u3000");
		Compare(" \t x \u00A0");
		Compare("\uFEFF");
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			Compare(((char)unit).ToString());
			Compare(" " + (char)unit);
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}
}
