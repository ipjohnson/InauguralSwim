// The feature bit_converter of InauguralSwim's runtime: BitConverter.DoubleToInt64Bits and Int64BitsToDouble.
import 'dart:typed_data';

final ByteData _bits = ByteData(8);

/// The bits of a double as a long, as DoubleToInt64Bits gives them.
int doubleToInt64Bits(double value) {
  _bits.setFloat64(0, value);
  return _bits.getInt64(0);
}

/// The double of a long's bits, as Int64BitsToDouble gives it.
double int64BitsToDouble(int value) {
  _bits.setInt64(0, value);
  return _bits.getFloat64(0);
}
