// The feature double_parse of InauguralSwim's runtime: double.Parse and double.TryParse with a NumberStyles of the white
// space, the leading sign, the decimal point, the thousands and the exponent, and the invariant culture.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class DoubleParse {
	/**
	 * The significant digits of a text that Double.parseDouble reads. A digit past them changes the result only as a
	 * nonzero digit after them does, because a halfway point between two doubles has at most 768 significant digits.
	 */
	private static final int MAX_DIGITS = 800;

	// The bits of NumberStyles that the feature reads.
	private static final int ALLOW_LEADING_WHITE = 0x1;
	private static final int ALLOW_TRAILING_WHITE = 0x2;
	private static final int ALLOW_LEADING_SIGN = 0x4;
	private static final int ALLOW_DECIMAL_POINT = 0x20;
	private static final int ALLOW_THOUSANDS = 0x40;
	private static final int ALLOW_EXPONENT = 0x80;

	private DoubleParse() {
	}

	/** double.Parse of a string, which throws ArgumentNullException as IllegalArgumentException, and FormatException, as .NET's does. */
	public static double parse(String s, int styles) {
		if (s == null) {
			throw new IllegalArgumentException("ArgumentNullException: s");
		}
		double[] value = new double[1];
		if (!scan(s, styles, value)) {
			throw new Exceptions.FormatException("The input string was not in a correct format.");
		}
		return value[0];
	}

	/** double.Parse of a run of UTF-16 units. */
	public static double parse(char[] units, int offset, int count, int styles) {
		return parse(new String(units, offset, count), styles);
	}

	/** double.TryParse of a string, which writes the value, or 0, to the out argument's array. */
	public static boolean tryParse(String s, int styles, double[] result) {
		if (s != null && scan(s, styles, result)) {
			return true;
		}
		result[0] = 0.0;
		return false;
	}

	/** double.TryParse of a run of UTF-16 units. */
	public static boolean tryParse(char[] units, int offset, int count, int styles, double[] result) {
		return tryParse(new String(units, offset, count), styles, result);
	}

	/**
	 * Writes the value of a text as .NET reads it with a style and gives true, or gives false when .NET's grammar does not
	 * take it: white space, one sign, digits with one decimal point, an exponent, white space and then only '\0', each where
	 * the style allows it, or else Infinity, -Infinity or NaN with any style. With AllowThousands, a ',' after a digit and
	 * before the point is skipped. The digits go to Double.parseDouble in a form it reads, which rounds them once.
	 */
	private static boolean scan(String text, int styles, double[] result) {
		int end = text.length();
		int at = 0;
		while ((styles & ALLOW_LEADING_WHITE) != 0 && at < end && isWhite(text.charAt(at))) {
			at++;
		}
		boolean negative = false;
		if ((styles & ALLOW_LEADING_SIGN) != 0 && at < end && (text.charAt(at) == '-' || text.charAt(at) == '+')) {
			negative = text.charAt(at) == '-';
			at++;
		}
		// The value is 0.digits times 10 to the scale, digits without leading zeros.
		StringBuilder digits = new StringBuilder();
		int count = 0;
		boolean sticky = false;
		long scale = 0;
		boolean any = false;
		boolean point = false;
		for (; at < end; at++) {
			char c = text.charAt(at);
			if (c >= '0' && c <= '9') {
				any = true;
				if (count == 0 && c == '0') {
					if (point) {
						scale--;
					}
					continue;
				}
				count++;
				if (!point) {
					scale++;
				}
				if (count <= MAX_DIGITS) {
					digits.append(c);
				} else if (c != '0') {
					sticky = true;
				}
			} else if (c == '.' && !point && (styles & ALLOW_DECIMAL_POINT) != 0) {
				point = true;
			} else if (!(c == ',' && (styles & ALLOW_THOUSANDS) != 0 && any && !point)) {
				break;
			}
		}
		if (!any) {
			return symbol(text, result);
		}
		long exponent = 0;
		if ((styles & ALLOW_EXPONENT) != 0 && at < end && (text.charAt(at) == 'e' || text.charAt(at) == 'E')) {
			int next = at + 1;
			char sign = next < end ? text.charAt(next) : '\0';
			if (sign == '+' || sign == '-') {
				next++;
			}
			if (next < end && isDigit(text.charAt(next))) {
				for (; next < end && isDigit(text.charAt(next)); next++) {
					// No text is long enough for its digits to bring a larger exponent back into range.
					if (exponent < 10_000_000_000L) {
						exponent = exponent * 10 + (text.charAt(next) - '0');
					}
				}
				if (sign == '-') {
					exponent = -exponent;
				}
				at = next;
			}
		}
		while ((styles & ALLOW_TRAILING_WHITE) != 0 && at < end && isWhite(text.charAt(at))) {
			at++;
		}
		while (at < end && text.charAt(at) == '\0') {
			at++;
		}
		if (at < end) {
			return symbol(text, result);
		}
		if (count == 0) {
			result[0] = negative ? -0.0 : 0.0;
			return true;
		}
		// The value is at least 10 to the power - 1 and below 10 to the power.
		long power = scale + exponent;
		if (power > 309) {
			result[0] = negative ? Double.NEGATIVE_INFINITY : Double.POSITIVE_INFINITY;
			return true;
		}
		if (power < -324) {
			result[0] = negative ? -0.0 : 0.0;
			return true;
		}
		if (sticky) {
			digits.append('1');
		}
		long kept = digits.length();
		double value = Double.parseDouble(digits.append('e').append(power - kept).toString());
		result[0] = negative ? -value : value;
		return true;
	}

	/**
	 * Writes Infinity, -Infinity or NaN in any case, with a sign, between any of Unicode's white space, which .NET reads
	 * where it reads no number, and gives true, or gives false.
	 */
	private static boolean symbol(String text, double[] result) {
		int start = 0;
		int end = text.length();
		while (start < end && isWhiteSpace(text.charAt(start))) {
			start++;
		}
		while (end > start && isWhiteSpace(text.charAt(end - 1))) {
			end--;
		}
		char sign = start < end ? text.charAt(start) : '\0';
		if (sign == '+' || sign == '-') {
			start++;
		}
		if (matches(text, start, end, "infinity")) {
			result[0] = sign == '-' ? Double.NEGATIVE_INFINITY : Double.POSITIVE_INFINITY;
			return true;
		}
		if (matches(text, start, end, "nan")) {
			result[0] = Double.NaN;
			return true;
		}
		return false;
	}

	/** Whether a run of a text is a word of lower-case ASCII letters, its letters in either case. */
	private static boolean matches(String text, int start, int end, String word) {
		if (end - start != word.length()) {
			return false;
		}
		for (int i = 0; i < word.length(); i++) {
			if ((text.charAt(start + i) | 0x20) != word.charAt(i)) {
				return false;
			}
		}
		return true;
	}

	private static boolean isDigit(char c) {
		return c >= '0' && c <= '9';
	}

	/** The white space of .NET's number: tab, line feed, vertical tab, form feed, carriage return and space. */
	private static boolean isWhite(char c) {
		return c == ' ' || (c >= '\t' && c <= '\r');
	}

	/** char.IsWhiteSpace, Unicode's White_Space, which .NET trims around a symbol. */
	private static boolean isWhiteSpace(char c) {
		return c == ' ' || (c >= '\t' && c <= '\r') || c == '\u0085' || c == '\u00A0' || c == '\u1680' || (c >= '\u2000' && c <= '\u200A')
			|| c == '\u2028' || c == '\u2029' || c == '\u202F' || c == '\u205F' || c == '\u3000';
	}
}
