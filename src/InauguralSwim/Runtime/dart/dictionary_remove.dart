// The feature dictionary_remove of InauguralSwim's runtime: Dictionary<TKey, TValue>.Remove.

/// Removes a key and gives whether the map held it, as Remove does. Dart's own `remove` gives the value, which may be null.
bool dictionaryRemove<K, V>(Map<K, V> map, K key) {
  if (!map.containsKey(key)) {
    return false;
  }
  map.remove(key);
  return true;
}
