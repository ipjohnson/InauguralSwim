// The feature dictionary_try_get_value of InauguralSwim's runtime: Dictionary<TKey, TValue>.TryGetValue.

/// Writes the value of a key to the out argument's list and gives true, or writes `absent`, .NET's default of the value's
/// type, and gives false when the map has no such key, as TryGetValue does.
bool dictionaryTryGetValue<K, V>(Map<K, V> map, K key, List<V?> value, V? absent) {
  final found = map[key];
  if (found == null && !map.containsKey(key)) {
    value[0] = absent;
    return false;
  }
  value[0] = found;
  return true;
}
