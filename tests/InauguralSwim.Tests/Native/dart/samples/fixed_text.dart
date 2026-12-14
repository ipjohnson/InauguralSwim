// The native FixedText of the tests' samples, written by hand for InauguralSwim.
import 'dart:math' as math;

// .NET's F format rounds the exact value of the double, and a tie to even. toStringAsFixed rounds the exact value too,
// and a tie away from zero. A tie is a double whose value times 2^(digits + 1) is an odd integer, and one that
// toStringAsFixed ends with an odd digit is written from a value a quarter of the last place nearer zero.
class FixedText {
  FixedText(this.digits);

  final int digits;

  String format(double value) {
    var text = value.toStringAsFixed(digits);
    final scaled = value * (1 << (digits + 1));
    if (scaled == scaled.truncateToDouble() && scaled.remainder(2) != 0 && text.codeUnitAt(text.length - 1).isOdd) {
      text = (value - value.sign * 0.25 / math.pow(10, digits)).toStringAsFixed(digits);
    }
    return text;
  }
}
