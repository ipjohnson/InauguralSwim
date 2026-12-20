// The feature read_only_list of InauguralSwim's runtime: ReadOnlyCollection<T> as the base of a class of the sources.

import 'dart:collection';

/// ReadOnlyCollection<T>, which a class of the sources extends: a list whose length and elements are those of the list it
/// wraps, so it sees what the list gains after, as .NET's view does. Writing an element or the length throws, as .NET's
/// view throws NotSupportedException.
class ReadOnlyList<T> extends ListBase<T> {
  final List<T> _items;

  ReadOnlyList(this._items);

  @override
  int get length => _items.length;

  @override
  set length(int value) => throw UnsupportedError('Collection is read-only.');

  @override
  T operator [](int index) => _items[index];

  @override
  void operator []=(int index, T value) => throw UnsupportedError('Collection is read-only.');
}
