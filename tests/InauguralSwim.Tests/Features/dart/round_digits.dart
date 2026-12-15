// The feature round_digits of InauguralSwim's tests: Math.Round of .NET to a number of digits.

const List<double> _powers = [1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15];

/// Rounds to the nearest whole number, and to the even one at a half, as Math.Round of .NET does.
double _roundHalfEven(double value) {
	final floor = value.floorToDouble();
	final rest = value - floor;
	if (rest < 0.5) {
		return floor;
	}
	if (rest > 0.5) {
		return floor + 1;
	}
	return floor % 2 == 0 ? floor : floor + 1;
}

/// Math.Round(value, digits) of .NET, for digits from 0 to 15. A value of 1e16 or more is its own rounding.
double roundDigits(double value, int digits) {
	if (!(value.abs() < 1e16)) {
		return value;
	}
	final power = _powers[digits];
	return _roundHalfEven(value * power) / power;
}
