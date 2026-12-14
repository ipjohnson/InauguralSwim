// The native FixedText of the tests' samples, written by hand for InauguralSwim.
package example.swim.samples;

import java.math.BigDecimal;
import java.math.RoundingMode;

// .NET's F format rounds the exact value of the double, and a tie to even. A BigDecimal of a double is its exact value,
// which setScale rounds the same way. A BigDecimal has no negative zero, and .NET writes the sign of a negative value
// that rounds to zero.
public final class FixedText {
	private final int digits;

	public FixedText(int digits) {
		this.digits = digits;
	}

	public int digits() {
		return digits;
	}

	public String format(double value) {
		BigDecimal rounded = new BigDecimal(value).setScale(digits, RoundingMode.HALF_EVEN);
		String text = rounded.toPlainString();
		return rounded.signum() == 0 && Math.copySign(1.0, value) < 0 ? "-" + text : text;
	}
}
