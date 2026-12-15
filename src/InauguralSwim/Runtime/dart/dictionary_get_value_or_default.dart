// The feature dictionary_get_value_or_default of InauguralSwim's runtime: GetValueOrDefault of a dictionary.

/// The value of a key, or `absent` when the map has no such key, as GetValueOrDefault does.
V dictionaryGetValueOrDefault<K, V>(Map<K, V> map, K key, V absent) {
  final found = map[key];
  if (found == null && !map.containsKey(key)) {
    return absent;
  }
  return found as V;
}
