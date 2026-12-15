// The feature exceptions of InauguralSwim's runtime: System.Collections.Generic.KeyNotFoundException, which Dart's own
// library has no exception of. ArgumentException, InvalidOperationException and IndexOutOfRangeException are Dart's own.

/// The exception of a key a dictionary does not hold, which a catch of KeyNotFoundException catches.
class KeyNotFoundException implements Exception {
  KeyNotFoundException([this.message]);

  final String? message;

  @override
  String toString() => message == null ? 'KeyNotFoundException' : 'KeyNotFoundException: $message';
}
