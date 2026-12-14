// The feature string_chars of InauguralSwim's runtime: a string as a span of its UTF-16 units.
import 'dart:typed_data';

/// The UTF-16 units of a string, which is the one copy a span over a string costs.
Uint16List chars(String text) => Uint16List.fromList(text.codeUnits);
