// The feature text_or_chars of InauguralSwim's runtime: the reads of a span of chars that may be over a string or over
// an array of chars, which a body that takes either kind makes.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class TextOrChars {
	/** The UTF-16 unit at an index of either kind. */
	public static char charOf(Object span, int index) {
		return span instanceof String ? ((String) span).charAt(index) : ((char[]) span)[index];
	}

	/** The array itself, or the UTF-16 units of the string, which is the one copy a span over a string costs here. */
	public static char[] charsOf(Object span) {
		return span instanceof String ? ((String) span).toCharArray() : (char[]) span;
	}

	/** The string of a run of either kind: a substring, or a new string of the chars. */
	public static String textOf(Object span, int offset, int count) {
		return span instanceof String ? ((String) span).substring(offset, offset + count) : new String((char[]) span, offset, count);
	}

	private TextOrChars() {
	}
}
