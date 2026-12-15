// The feature list_add_range of InauguralSwim's runtime: List<T>.AddRange.

/// Appends the elements of one list to another, the list itself included, as AddRange does. Dart's own `addAll` throws
/// when a list adds itself.
void listAddRange<T>(List<T> list, List<T> items) {
  final count = items.length;
  for (var i = 0; i < count; i++) {
    list.add(items[i]);
  }
}
