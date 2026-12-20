// The feature float_round of InauguralSwim's runtime: a double rounded to the nearest float, as C#'s cast to float is.
import 'dart:typed_data';

final Float32List _float = Float32List(1);

double floatRound(double value) {
  _float[0] = value;
  return _float[0];
}
