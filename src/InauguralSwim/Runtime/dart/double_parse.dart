// The feature double_parse of InauguralSwim's runtime: double.Parse and double.TryParse with NumberStyles.Float, or with
// AllowThousands too, and the invariant culture.
import 'dart:typed_data';

/// The significant digits of a text that double.parse reads. A digit past them changes the result only as a nonzero digit
/// after them does, because a halfway point between two doubles has at most 768 significant digits.
const int _maxDigits = 800;

/// double.Parse of a string, which throws ArgumentNullException as ArgumentError, and FormatException, as .NET's does.
double doubleParse(String? s, bool thousands) {
  if (s == null) {
    throw ArgumentError('ArgumentNullException: s');
  }
  final value = _scan(s, thousands);
  if (value == null) {
    throw Exception('FormatException: The input string was not in a correct format.');
  }
  return value;
}

/// double.Parse of a run of UTF-16 units.
double doubleParseSpan(Uint16List units, int offset, int count, bool thousands) =>
    doubleParse(String.fromCharCodes(units, offset, offset + count), thousands);

/// double.TryParse of a string, which writes the value, or 0, to the out argument's list.
bool doubleTryParse(String? s, bool thousands, Float64List result) {
  final value = s == null ? null : _scan(s, thousands);
  result[0] = value ?? 0.0;
  return value != null;
}

/// double.TryParse of a run of UTF-16 units.
bool doubleTryParseSpan(Uint16List units, int offset, int count, bool thousands, Float64List result) =>
    doubleTryParse(String.fromCharCodes(units, offset, offset + count), thousands, result);

/// The value of a text as .NET reads it, or null when .NET's grammar does not take it: white space, one sign, digits with
/// one decimal point, an exponent, white space and then only '\0', or else Infinity, -Infinity or NaN. With `thousands`, a
/// ',' after a digit and before the point is skipped. The digits go to double.parse in a form it reads, which rounds them
/// once.
double? _scan(String text, bool thousands) {
  final end = text.length;
  var at = 0;
  while (at < end && _isWhite(text.codeUnitAt(at))) {
    at++;
  }
  var negative = false;
  if (at < end && (text.codeUnitAt(at) == 0x2d || text.codeUnitAt(at) == 0x2b)) {
    negative = text.codeUnitAt(at) == 0x2d;
    at++;
  }
  // The value is 0.digits times 10 to the scale, digits without leading zeros.
  final digits = StringBuffer();
  var count = 0;
  var sticky = false;
  var scale = 0;
  var any = false;
  var point = false;
  for (; at < end; at++) {
    final c = text.codeUnitAt(at);
    if (c >= 0x30 && c <= 0x39) {
      any = true;
      if (count == 0 && c == 0x30) {
        if (point) {
          scale--;
        }
        continue;
      }
      count++;
      if (!point) {
        scale++;
      }
      if (count <= _maxDigits) {
        digits.writeCharCode(c);
      } else if (c != 0x30) {
        sticky = true;
      }
    } else if (c == 0x2e && !point) {
      point = true;
    } else if (!(c == 0x2c && thousands && any && !point)) {
      break;
    }
  }
  if (!any) {
    return _symbol(text);
  }
  var exponent = 0;
  if (at < end && (text.codeUnitAt(at) == 0x65 || text.codeUnitAt(at) == 0x45)) {
    var next = at + 1;
    final sign = next < end ? text.codeUnitAt(next) : 0;
    if (sign == 0x2b || sign == 0x2d) {
      next++;
    }
    if (next < end && _isDigit(text.codeUnitAt(next))) {
      for (; next < end && _isDigit(text.codeUnitAt(next)); next++) {
        // No text is long enough for its digits to bring a larger exponent back into range.
        if (exponent < 10000000000) {
          exponent = exponent * 10 + text.codeUnitAt(next) - 0x30;
        }
      }
      if (sign == 0x2d) {
        exponent = -exponent;
      }
      at = next;
    }
  }
  while (at < end && _isWhite(text.codeUnitAt(at))) {
    at++;
  }
  while (at < end && text.codeUnitAt(at) == 0) {
    at++;
  }
  if (at < end) {
    return _symbol(text);
  }
  if (count == 0) {
    return negative ? -0.0 : 0.0;
  }
  // The value is at least 10 to the power - 1 and below 10 to the power.
  final power = scale + exponent;
  if (power > 309) {
    return negative ? double.negativeInfinity : double.infinity;
  }
  if (power < -324) {
    return negative ? -0.0 : 0.0;
  }
  if (sticky) {
    digits.write('1');
  }
  final kept = (count < _maxDigits ? count : _maxDigits) + (sticky ? 1 : 0);
  final value = double.parse('${digits}e${power - kept}');
  return negative ? -value : value;
}

/// Infinity, -Infinity or NaN in any case, with a sign, between any of Unicode's white space, which .NET reads where it
/// reads no number.
double? _symbol(String text) {
  var start = 0;
  var end = text.length;
  while (start < end && _isWhiteSpace(text.codeUnitAt(start))) {
    start++;
  }
  while (end > start && _isWhiteSpace(text.codeUnitAt(end - 1))) {
    end--;
  }
  final sign = start < end ? text.codeUnitAt(start) : 0;
  if (sign == 0x2b || sign == 0x2d) {
    start++;
  }
  if (_matches(text, start, end, 'infinity')) {
    return sign == 0x2d ? double.negativeInfinity : double.infinity;
  }
  return _matches(text, start, end, 'nan') ? double.nan : null;
}

/// Whether a run of a text is a word of lower-case ASCII letters, its letters in either case.
bool _matches(String text, int start, int end, String word) {
  if (end - start != word.length) {
    return false;
  }
  for (var i = 0; i < word.length; i++) {
    if ((text.codeUnitAt(start + i) | 0x20) != word.codeUnitAt(i)) {
      return false;
    }
  }
  return true;
}

bool _isDigit(int c) => c >= 0x30 && c <= 0x39;

/// The white space of .NET's number: tab, line feed, vertical tab, form feed, carriage return and space.
bool _isWhite(int c) => c == 0x20 || (c >= 0x09 && c <= 0x0d);

/// char.IsWhiteSpace, Unicode's White_Space, which .NET trims around a symbol.
bool _isWhiteSpace(int c) =>
    c == 0x20 ||
    (c >= 0x09 && c <= 0x0d) ||
    c == 0x85 ||
    c == 0xa0 ||
    c == 0x1680 ||
    (c >= 0x2000 && c <= 0x200a) ||
    c == 0x2028 ||
    c == 0x2029 ||
    c == 0x202f ||
    c == 0x205f ||
    c == 0x3000;
