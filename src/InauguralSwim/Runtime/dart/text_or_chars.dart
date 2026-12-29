// The feature text_or_chars of InauguralSwim's runtime: the reads of a span of chars that may be over a string or over
// an array of chars, which a body that takes either kind makes.
import 'dart:typed_data';

/// The UTF-16 unit at an index of either kind.
int charOf(Object span, int index) => span is String ? span.codeUnitAt(index) : (span as Uint16List)[index];

/// The array itself, or the UTF-16 units of the string, which is the one copy a span over a string costs here.
Uint16List charsOf(Object span) => span is String ? Uint16List.fromList(span.codeUnits) : span as Uint16List;

/// The string of a run of either kind: a substring, or a new string of the units.
String textOf(Object span, int offset, int count) =>
    span is String ? span.substring(offset, offset + count) : String.fromCharCodes(span as Uint16List, offset, offset + count);
