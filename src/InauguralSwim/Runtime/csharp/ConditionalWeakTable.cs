namespace InauguralSwim.Features;

/// <summary>
/// <c>ConditionalWeakTable&lt;TKey, TValue&gt;</c>, which compares its keys by reference: the dictionary of the feature
/// concurrent_dictionary made with the reference equality and the identity hash of the key type, which the transpiler gives,
/// because the subset compares a type parameter by reference nowhere. Its entries are not weak: a key and its value live
/// as long as the table does, where .NET drops an entry once nothing else holds its key. TryGetValue takes .NET's default of
/// the value type, which the transpiler gives.
/// </summary>
internal sealed class ConditionalWeakTable<TKey, TValue>
	where TKey : class
{
	private readonly ConcurrentDictionary<TKey, TValue> _entries;

	public ConditionalWeakTable(Func<TKey, TKey, bool> same, Func<TKey, int> identity) => _entries = new ConcurrentDictionary<TKey, TValue>(same, identity);

	public TValue GetValue(TKey key, Func<TKey, TValue> createValueCallback) => _entries.GetOrAdd(key, createValueCallback);

	public bool TryGetValue(TKey key, out TValue? value, TValue? absent) => _entries.TryGetValue(key, out value, absent);

	public void Add(TKey key, TValue value)
	{
		if (!_entries.TryAdd(key, value))
			throw new ArgumentException("An item with the same key has already been added.");
	}

	public bool TryAdd(TKey key, TValue value) => _entries.TryAdd(key, value);

	public void AddOrUpdate(TKey key, TValue value) => _entries[key] = value;

	public bool Remove(TKey key)
	{
		if (!_entries.ContainsKey(key))
			return false;
		TValue? held = _entries[key];
		return _entries.TryRemove(key, out held, held);
	}

	public void Clear() => _entries.Clear();
}
