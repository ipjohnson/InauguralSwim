namespace InauguralSwim.Features;

/// <summary>
/// <c>SortedDictionary&lt;TKey, TValue&gt;</c> as .NET orders it: a list of the keys in the order of the comparison and a
/// list of their values at the same indexes, which a binary search finds a key in. The comparison is .NET's default
/// comparer of the key type, which the transpiler gives, because the subset has no comparer of a type parameter. A new key
/// and a removal move the pairs after the place they change, where .NET's red-black tree takes a logarithmic time.
/// TryGetValue takes .NET's default of the value type, which the transpiler gives, and which is null for a value of a
/// reference type.
/// </summary>
internal sealed class SortedDictionary<TKey, TValue>
{
	private readonly Comparison<TKey> _compare;
	private readonly List<TKey> _keys = [];
	private readonly List<TValue> _values = [];

	public SortedDictionary(Comparison<TKey> compare) => _compare = compare;

	public int Count => _keys.Count;

	public TValue this[TKey key]
	{
		get
		{
			var at = Find(key);
			if (at < 0)
				throw new KeyNotFoundException("The given key was not present in the dictionary.");
			return _values[at];
		}
		set
		{
			var at = Find(key);
			if (at >= 0)
			{
				_values[at] = value;
				return;
			}

			_keys.Insert(~at, key);
			_values.Insert(~at, value);
		}
	}

	public void Add(TKey key, TValue value)
	{
		var at = Find(key);
		if (at >= 0)
			throw new ArgumentException("An item with the same key has already been added.");
		_keys.Insert(~at, key);
		_values.Insert(~at, value);
	}

	/// <summary>Adds a key the dictionary does not hold, and gives whether it added it, as <c>CollectionExtensions.TryAdd</c> does.</summary>
	public bool TryAdd(TKey key, TValue value)
	{
		var at = Find(key);
		if (at >= 0)
			return false;
		_keys.Insert(~at, key);
		_values.Insert(~at, value);
		return true;
	}

	public bool ContainsKey(TKey key) => Find(key) >= 0;

	public bool TryGetValue(TKey key, out TValue? value, TValue? absent)
	{
		var at = Find(key);
		if (at < 0)
		{
			value = absent;
			return false;
		}

		value = _values[at];
		return true;
	}

	public bool Remove(TKey key)
	{
		var at = Find(key);
		if (at < 0)
			return false;
		_keys.RemoveAt(at);
		_values.RemoveAt(at);
		return true;
	}

	public void Clear()
	{
		_keys.Clear();
		_values.Clear();
	}

	/// <summary>The key at an index in the order of the comparison, which <c>foreach</c> reads.</summary>
	public TKey KeyAt(int index) => _keys[index];

	/// <summary>The value of the key at an index in the order of the comparison, which <c>foreach</c> reads.</summary>
	public TValue ValueAt(int index) => _values[index];

	/// <summary>The keys in their order, which a spread of <c>Keys</c> copies.</summary>
	public IReadOnlyList<TKey> KeyItems => _keys;

	/// <summary>The values in the order of their keys, which a spread of <c>Values</c> copies.</summary>
	public IReadOnlyList<TValue> ValueItems => _values;

	/// <summary>The index of a key, or the complement of the index it goes at.</summary>
	private int Find(TKey key)
	{
		var low = 0;
		var high = _keys.Count - 1;
		while (low <= high)
		{
			var middle = low + ((high - low) >> 1);
			var order = _compare(_keys[middle], key);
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
