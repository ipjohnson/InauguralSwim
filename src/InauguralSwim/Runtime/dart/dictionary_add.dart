// The feature dictionary_add of InauguralSwim's runtime: Dictionary<TKey, TValue>.Add and TryAdd.

/// Adds a key and its value, which throws ArgumentError, the target's ArgumentException, when the map holds the key, as
/// Add does.
void dictionaryAdd<K, V>(Map<K, V> map, K key, V value) {
  if (map.containsKey(key)) {
    throw ArgumentError('An item with the same key has already been added.');
  }
  map[key] = value;
}

/// Adds a key and its value and gives true, or gives false when the map holds the key, as TryAdd does.
bool dictionaryTryAdd<K, V>(Map<K, V> map, K key, V value) {
  if (map.containsKey(key)) {
    return false;
  }
  map[key] = value;
  return true;
}
