// The feature array_empty of InauguralSwim's runtime: the empty list of each element type, which default of a span and [] of an array are.
import 'dart:typed_data';

final Uint16List emptyU16 = Uint16List(0);
final Int32List emptyI32 = Int32List(0);
final Uint8List emptyU8 = Uint8List(0);
final Float64List emptyF64 = Float64List(0);

/// The empty list of longs. It is not const, because setRange, fillRange and sort of a const list throw, even of no element.
final List<int> emptyI64 = List<int>.filled(0, 0);
