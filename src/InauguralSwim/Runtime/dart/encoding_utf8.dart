// The feature encoding_utf8 of InauguralSwim's runtime: GetString, GetBytes and GetByteCount of Encoding.UTF8 through
// dart:convert's utf8, which writes .NET's U+FFFD for each maximal part of an invalid sequence and .NET's EF BF BD for a
// lone surrogate. A loop writes the ASCII chars at the start of a run of any length, because utf8's encoder is a loop
// too and makes a list first, as docs/runtime.md gives.
import 'dart:convert';
import 'dart:typed_data';

const Utf8Decoder _decoder = Utf8Decoder(allowMalformed: true);
const Utf8Encoder _encoder = Utf8Encoder();

/// The text of a run of bytes, which throws for a run out of the array, as GetString(bytes, index, count) does.
String utf8Decode(Uint8List bytes, int offset, int count) {
  if (offset < 0 || count < 0) {
    throw ArgumentError('ArgumentOutOfRangeException');
  }
  if (offset > bytes.length - count) {
    throw ArgumentError('ArgumentOutOfRangeException: bytes');
  }
  final text = _decoder.convert(bytes, offset, offset + count);
  // Dart's decoder skips a byte order mark at the start, where .NET keeps it as U+FEFF.
  return count >= 3 && bytes[offset] == 0xEF && bytes[offset + 1] == 0xBB && bytes[offset + 2] == 0xBF ? '﻿$text' : text;
}

/// The bytes of a string.
Uint8List utf8Encode(String text) {
  final count = text.length;
  final bytes = Uint8List(count);
  for (var i = 0; i < count; i++) {
    final c = text.codeUnitAt(i);
    if (c >= 0x80) {
      return _encoder.convert(text);
    }
    bytes[i] = c;
  }
  return bytes;
}

/// The bytes of a run of a string at the start of a run of bytes, which throws, and writes nothing, when they do not fit.
int utf8EncodeInto(String text, int offset, int count, Uint8List bytes, int bytesOffset, int bytesCount) {
  // A unit is at most three bytes, so only a shorter run needs the count.
  if (bytesCount < count * 3 && utf8ByteCountOf(text, offset, count) > bytesCount) {
    throw ArgumentError('The output byte buffer is too small to contain the encoded data.');
  }
  for (var i = 0; i < count; i++) {
    final c = text.codeUnitAt(offset + i);
    if (c >= 0x80) {
      return i + _encodeRest(text, offset + i, offset + count, bytes, bytesOffset + i);
    }
    bytes[bytesOffset + i] = c;
  }
  return count;
}

/// utf8EncodeInto of a run of an array of chars.
int utf8EncodeCharsInto(Uint16List chars, int offset, int count, Uint8List bytes, int bytesOffset, int bytesCount) {
  if (bytesCount < count * 3 && utf8ByteCountOfChars(chars, offset, count) > bytesCount) {
    throw ArgumentError('The output byte buffer is too small to contain the encoded data.');
  }
  for (var i = 0; i < count; i++) {
    final c = chars[offset + i];
    if (c >= 0x80) {
      return i + _encodeRest(String.fromCharCodes(chars, offset + i, offset + count), 0, count - i, bytes, bytesOffset + i);
    }
    bytes[bytesOffset + i] = c;
  }
  return count;
}

int _encodeRest(String text, int start, int end, Uint8List bytes, int bytesOffset) {
  final encoded = _encoder.convert(text, start, end);
  bytes.setRange(bytesOffset, bytesOffset + encoded.length, encoded);
  return encoded.length;
}

/// The count of a string's bytes.
int utf8ByteCount(String text) => utf8ByteCountOf(text, 0, text.length);

/// The count of the bytes of a run of a string: a lone surrogate is the three bytes of U+FFFD.
int utf8ByteCountOf(String text, int offset, int count) {
  var bytes = count;
  final end = offset + count;
  for (var i = offset; i < end; i++) {
    final c = text.codeUnitAt(i);
    if (c < 0x80) {
      continue;
    }
    if (c < 0x800) {
      bytes += 1;
    } else if (c >= 0xD800 && c <= 0xDBFF && i + 1 < end && (text.codeUnitAt(i + 1) & 0xFC00) == 0xDC00) {
      bytes += 2;
      i++;
    } else {
      bytes += 2;
    }
  }
  return bytes;
}

/// utf8ByteCountOf of a run of an array of chars.
int utf8ByteCountOfChars(Uint16List chars, int offset, int count) {
  var bytes = count;
  final end = offset + count;
  for (var i = offset; i < end; i++) {
    final c = chars[i];
    if (c < 0x80) {
      continue;
    }
    if (c < 0x800) {
      bytes += 1;
    } else if (c >= 0xD800 && c <= 0xDBFF && i + 1 < end && (chars[i + 1] & 0xFC00) == 0xDC00) {
      bytes += 2;
      i++;
    } else {
      bytes += 2;
    }
  }
  return bytes;
}
