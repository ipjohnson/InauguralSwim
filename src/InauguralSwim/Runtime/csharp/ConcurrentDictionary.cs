namespace InauguralSwim.Features;

/// <summary>
/// <c>ConcurrentDictionary&lt;TKey, TValue&gt;</c> as one thread sees it, which is how each target runs it: .NET's result of
/// each member for each order of calls, without .NET's locks. Made without a comparer, it holds the target's map, which the
/// transpiler makes where C# makes the dictionary, so its keys compare as a dictionary's of the subset do. Made with an
/// <c>IEqualityComparer&lt;T&gt;</c>, or with an equality and a hash, it holds the keys in buckets by their hash, which the
/// equality searches. It enumerates its keys in the order they were added, and .NET in the order of its buckets, which .NET
/// does not define. TryGetValue and TryRemove take .NET's default of the value type, which the transpiler gives.
/// </summary>
internal sealed class ConcurrentDictionary<TKey, TValue>
	where TKey : notnull
{
	private readonly Dictionary<TKey, TValue>? _map;
	private readonly Func<TKey, TKey, bool> _equals;
	private readonly Func<TKey, int> _hash;
	private readonly Dictionary<int, List<TKey>> _keys = [];
	private readonly Dictionary<int, List<TValue>> _values = [];
	private int _count;

	public ConcurrentDictionary(Dictionary<TKey, TValue> map)
	{
		_map = map;
		_equals = (x, y) => false;
		_hash = key => 0;
	}

	public ConcurrentDictionary(KeyComparer<TKey> comparer)
	{
		_map = null;
		_equals = (x, y) => comparer.Equals(x, y);
		_hash = key => comparer.GetHashCode(key);
	}

	public ConcurrentDictionary(Func<TKey, TKey, bool> equals, Func<TKey, int> hash)
	{
		_map = null;
		_equals = equals;
		_hash = hash;
	}

	public int Count => _map is null ? _count : _map!.Count;

	public bool IsEmpty => Count == 0;

	public TValue this[TKey key]
	{
		get
		{
			if (!ContainsKey(key))
				throw new KeyNotFoundException("The given key was not present in the dictionary.");
			return Get(key);
		}
		set => Put(key, value);
	}

	public bool ContainsKey(TKey key) => _map is null ? Slot(key) >= 0 : _map!.ContainsKey(key);

	public bool TryGetValue(TKey key, out TValue? value, TValue? absent)
	{
		if (!ContainsKey(key))
		{
			value = absent;
			return false;
		}

		value = Get(key);
		return true;
	}

	public bool TryAdd(TKey key, TValue value)
	{
		if (ContainsKey(key))
			return false;
		Put(key, value);
		return true;
	}

	public bool TryRemove(TKey key, out TValue? value, TValue? absent)
	{
		if (!ContainsKey(key))
		{
			value = absent;
			return false;
		}

		value = Get(key);
		Delete(key);
		return true;
	}

	public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory)
	{
		if (ContainsKey(key))
			return Get(key);
		var made = valueFactory(key);
		Put(key, made);
		return made;
	}

	public TValue GetOrAdd(TKey key, TValue value)
	{
		if (ContainsKey(key))
			return Get(key);
		Put(key, value);
		return value;
	}

	public TValue AddOrUpdate(TKey key, Func<TKey, TValue> addValueFactory, Func<TKey, TValue, TValue> updateValueFactory)
	{
		var made = ContainsKey(key) ? updateValueFactory(key, Get(key)) : addValueFactory(key);
		Put(key, made);
		return made;
	}

	public TValue AddOrUpdate(TKey key, TValue addValue, Func<TKey, TValue, TValue> updateValueFactory)
	{
		var made = ContainsKey(key) ? updateValueFactory(key, Get(key)) : addValue;
		Put(key, made);
		return made;
	}

	public void Clear()
	{
		if (_map is not null)
			_map!.Clear();
		_keys.Clear();
		_values.Clear();
		_count = 0;
	}

	/// <summary>A copy of the keys, which <c>foreach</c> reads, so the loop's body may add and remove keys, as .NET's enumerator lets it.</summary>
	public List<TKey> KeyItems()
	{
		if (_map is not null)
			return [.. _map!.Keys];
		var keys = new List<TKey>();
		foreach (var bucket in _keys.Values)
			keys.AddRange(bucket);
		return keys;
	}

	/// <summary>A copy of the values in the order of <see cref="KeyItems"/>.</summary>
	public List<TValue> ValueItems()
	{
		if (_map is not null)
			return [.. _map!.Values];
		var values = new List<TValue>();
		foreach (var bucket in _values.Values)
			values.AddRange(bucket);
		return values;
	}

	/// <summary>The value of a key the dictionary holds.</summary>
	private TValue Get(TKey key) => _map is null ? _values[_hash(key)][Slot(key)] : _map![key];

	private void Put(TKey key, TValue value)
	{
		if (_map is not null)
		{
			_map![key] = value;
			return;
		}

		var hash = _hash(key);
		var at = Slot(key);
		if (at >= 0)
		{
			_values[hash][at] = value;
			return;
		}

		if (!_keys.ContainsKey(hash))
		{
			_keys[hash] = [];
			_values[hash] = [];
		}

		_keys[hash].Add(key);
		_values[hash].Add(value);
		_count++;
	}

	/// <summary>Removes a key the dictionary holds.</summary>
	private void Delete(TKey key)
	{
		if (_map is not null)
		{
			_map!.Remove(key);
			return;
		}

		var hash = _hash(key);
		var at = Slot(key);
		_keys[hash].RemoveAt(at);
		_values[hash].RemoveAt(at);
		if (_keys[hash].Count == 0)
		{
			_keys.Remove(hash);
			_values.Remove(hash);
		}

		_count--;
	}

	/// <summary>The index of a key in the bucket of its hash, or -1 when no key of the bucket equals it.</summary>
	private int Slot(TKey key)
	{
		var hash = _hash(key);
		if (!_keys.ContainsKey(hash))
			return -1;
		var bucket = _keys[hash];
		for (var i = 0; i < bucket.Count; i++)
		{
			if (_equals(bucket[i], key))
				return i;
		}

		return -1;
	}
}
