namespace InauguralSwim.Features;

/// <summary>
/// <c>SortedSet&lt;T&gt;</c> as .NET orders it: a list of the elements in the order of the comparison, which a binary search
/// finds an element in. The comparison is .NET's default comparer of the element type, which the transpiler gives, because
/// the subset has no comparer of a type parameter. Add and Remove move the elements after the place they change, where .NET's
/// red-black tree takes a logarithmic time.
/// </summary>
internal sealed class SortedSet<T>
{
	private readonly Comparison<T> _compare;
	private readonly List<T> _items = [];

	public SortedSet(Comparison<T> compare) => _compare = compare;

	public int Count => _items.Count;

	public bool Add(T item)
	{
		var at = Find(item);
		if (at >= 0)
			return false;
		_items.Insert(~at, item);
		return true;
	}

	public bool Remove(T item)
	{
		var at = Find(item);
		if (at < 0)
			return false;
		_items.RemoveAt(at);
		return true;
	}

	public bool Contains(T item) => Find(item) >= 0;

	public void Clear() => _items.Clear();

	/// <summary>The element at an index in the order of the comparison, which <c>foreach</c> reads.</summary>
	public T At(int index) => _items[index];

	/// <summary>The elements in the order of the comparison, which a spread copies.</summary>
	public IReadOnlyList<T> Items => _items;

	/// <summary>The index of an element, or the complement of the index it goes at.</summary>
	private int Find(T item)
	{
		var low = 0;
		var high = _items.Count - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var order = _compare(_items[middle], item);
			if (order == 0)
				return middle;
			if (order < 0)
				low = middle + 1;
			else
				high = middle - 1;
		}

		return ~low;
	}
}
