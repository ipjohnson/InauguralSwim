// The feature list_reverse of InauguralSwim's runtime: List<T>.Reverse.

/// Reverses a list in place, as Reverse does. Dart's own `reversed` is a view, which a copy would allocate.
void listReverse<T>(List<T> list) {
  for (var i = 0, j = list.length - 1; i < j; i++, j--) {
    final kept = list[i];
    list[i] = list[j];
    list[j] = kept;
  }
}
