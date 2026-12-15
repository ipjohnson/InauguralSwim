// The feature round_digits of InauguralSwim's tests: Math.Round of .NET to a number of digits.
package swim.runtime;

public final class RoundDigits {
	private static final double[] POWERS = {1e0, 1e1, 1e2, 1e3, 1e4, 1e5, 1e6, 1e7, 1e8, 1e9, 1e10, 1e11, 1e12, 1e13, 1e14, 1e15};

	private RoundDigits() {
	}

	/** Math.Round(value, digits) of .NET, for digits from 0 to 15. A value of 1e16 or more is its own rounding. */
	public static double round(double value, int digits) {
		if (!(Math.abs(value) < 1e16)) {
			return value;
		}
		double power = POWERS[digits];
		return Math.rint(value * power) / power;
	}
}
