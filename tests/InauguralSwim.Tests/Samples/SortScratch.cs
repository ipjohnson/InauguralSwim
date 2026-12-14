using InauguralSwim.Tests.Helpers;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A sort that keeps its temp array between calls, as a layout engine's scratch does. The array starts at 16 and
/// doubles until it holds the items.
/// </summary>
internal sealed class SortScratch
{
	private int[] _sort = new int[16];

	public int SortLength => _sort.Length;

	public void Sort(Span<int> items, IntComparison compare)
	{
		if (_sort.Length < items.Length)
		{
			var length = _sort.Length;
			while (length < items.Length)
				length *= 2;
			_sort = new int[length];
		}

		StableSort.Sort(items, _sort, compare);
	}
}
