namespace InauguralSwim.Tests.Helpers;

/// <summary>
/// A feed of ints whose member moves a field before it slices. Classes of the unit samples extend it and have such members
/// of their own.
/// </summary>
public class SliceFeed(int[] items)
{
	protected readonly int[] Items = items;
	protected int At;

	public ReadOnlySpan<int> Next(int count)
	{
		At += count;
		return Items.AsSpan(At - count, count);
	}

	/// <summary>The sum of two slices, of which the second moves the field again.</summary>
	public int Twice()
	{
		var first = Next(1);
		var second = Next(2);
		return first[0] * 100 + second[0] * 10 + second[1];
	}
}
