// The feature text_or_chars of InauguralSwim's runtime: the reads of a span of chars that may be over a string or over
// an array of chars, which a body that takes either kind makes, and the copy of one to an array of chars.
import 'dart:typed_data';

/// The UTF-16 unit at an index of either kind.
int charOf(Object span, int index) => span is String ? span.codeUnitAt(index) : (span as Uint16List)[index];

/// The array itself, or the UTF-16 units of the string, which is the one copy a span over a string costs here.
Uint16List charsOf(Object span) => span is String ? Uint16List.fromList(span.codeUnits) : span as Uint16List;

/// Copies a run of either kind to a run of an array of chars, within one array as memmove does.
void copyChars(Object source, int sourceOffset, Uint16List target, int targetOffset, int count) {
  if (source is String) {
    for (var i = 0; i < count; i++) {
      target[targetOffset + i] = source.codeUnitAt(sourceOffset + i);
    }
  } else {
    target.setRange(targetOffset, targetOffset + count, source as Uint16List, sourceOffset);
  }
}

/// The string of a run of either kind: a substring, or a new string of the units.
String textOf(Object span, int offset, int count) =>
    span is String ? span.substring(offset, offset + count) : String.fromCharCodes(span as Uint16List, offset, offset + count);
