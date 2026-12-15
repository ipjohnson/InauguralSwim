// The feature dictionary_get of InauguralSwim's runtime: the indexer of Dictionary<TKey, TValue>, which reads a key.
import 'exceptions.dart';

/// The value of a key, which throws KeyNotFoundException when the map has no such key, as the indexer of Dictionary does.
/// Dart's own `[]` gives null.
V dictionaryGet<K, V>(Map<K, V> map, K key) {
  final value = map[key];
  if (value == null && !map.containsKey(key)) {
    throw KeyNotFoundException('The given key was not present in the dictionary.');
  }
  return value as V;
}
