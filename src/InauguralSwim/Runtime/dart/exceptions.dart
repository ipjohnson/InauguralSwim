// The feature exceptions of InauguralSwim's runtime: System.Collections.Generic.KeyNotFoundException,
// System.Text.DecoderFallbackException, System.Text.EncoderFallbackException, System.IO.InvalidDataException and
// System.Text.Json.JsonException, which Dart's own library has no exception of. ArgumentException,
// InvalidOperationException, IndexOutOfRangeException and FormatException are Dart's own.

/// The exception of a key a dictionary does not hold, which a catch of KeyNotFoundException catches.
class KeyNotFoundException implements Exception {
  KeyNotFoundException([this.message]);

  final String? message;

  @override
  String toString() => message == null ? 'KeyNotFoundException' : 'KeyNotFoundException: $message';
}

/// The exception of data that is not of the format a reader reads, which a catch of InvalidDataException catches.
class InvalidDataException implements Exception {
  InvalidDataException([this.message]);

  final String? message;

  @override
  String toString() => message == null ? 'InvalidDataException' : 'InvalidDataException: $message';
}

/// The exception of text that is not JSON, or of JSON past a reader's limits, which a catch of JsonException catches.
class JsonException implements Exception {
  JsonException([this.message]);

  final String? message;

  @override
  String toString() => message == null ? 'JsonException' : 'JsonException: $message';
}

/// The exception of bytes that are not UTF-8, which a catch of DecoderFallbackException or of ArgumentException catches.
class DecoderFallbackException extends ArgumentError {
  DecoderFallbackException([super.message]);
}

/// The exception of a lone surrogate that UTF-8 cannot write, which a catch of EncoderFallbackException or of
/// ArgumentException catches.
class EncoderFallbackException extends ArgumentError {
  EncoderFallbackException([super.message]);
}
