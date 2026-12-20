// The feature read_only_map of InauguralSwim's runtime: ReadOnlyDictionary<TKey, TValue> as the base of a class of the
// sources.

import 'dart:collection';

/// ReadOnlyDictionary<TKey, TValue>, which a class of the sources extends: a map whose reads are those of the map it wraps,
/// so it sees what the map gains after, as .NET's view does. Writing a key throws, as .NET's view throws
/// NotSupportedException.
class ReadOnlyMap<K, V> extends MapBase<K, V> {
  final Map<K, V> _items;

  ReadOnlyMap(this._items);

  @override
  V? operator [](Object? key) => _items[key];

  @override
  void operator []=(K key, V value) => throw UnsupportedError('Collection is read-only.');

  @override
  bool containsKey(Object? key) => _items.containsKey(key);

  @override
  int get length => _items.length;

  @override
  Iterable<K> get keys => _items.keys;

  @override
  V? remove(Object? key) => throw UnsupportedError('Collection is read-only.');

  @override
  void clear() => throw UnsupportedError('Collection is read-only.');
}
