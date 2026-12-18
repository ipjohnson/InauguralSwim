// The feature ordered_dictionary of InauguralSwim's runtime: the members of OrderedDictionary<TKey, TValue> by index.

/// The index of a key in the order of insertion, or -1 when the map has no such key, as IndexOf does.
int orderedDictionaryIndexOf<K, V>(Map<K, V> map, K key) {
  var index = 0;
  for (final held in map.keys) {
    if (held == key) {
      return index;
    }
    index++;
  }
  return -1;
}

/// The key and the value at an index in the order of insertion, which throws for an index outside the map, as GetAt does.
(K, V) orderedDictionaryGetAt<K, V>(Map<K, V> map, int index) {
  if (index >= 0 && index < map.length) {
    var at = 0;
    for (final entry in map.entries) {
      if (at == index) {
        return (entry.key, entry.value);
      }
      at++;
    }
  }
  throw ArgumentError('The index is outside the dictionary.');
}
