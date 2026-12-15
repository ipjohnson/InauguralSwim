// The feature dictionary_add of InauguralSwim's runtime: Dictionary<TKey, TValue>.Add.

/// Adds a key and its value, which throws ArgumentError, the target's ArgumentException, when the map holds the key, as
/// Add does.
void dictionaryAdd<K, V>(Map<K, V> map, K key, V value) {
  if (map.containsKey(key)) {
    throw ArgumentError('An item with the same key has already been added.');
  }
  map[key] = value;
}
