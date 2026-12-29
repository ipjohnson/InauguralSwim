// The feature text_or_chars of InauguralSwim's runtime: the reads of a span of chars that may be over a string or over
// an array of chars, which a body that takes either kind makes, and the copy of one to an array of chars.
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

	/** Copies a run of either kind to a run of an array of chars, within one array as memmove does. */
	public static void copyChars(Object source, int sourceOffset, char[] target, int targetOffset, int count) {
		if (source instanceof String) {
			((String) source).getChars(sourceOffset, sourceOffset + count, target, targetOffset);
		} else {
			System.arraycopy(source, sourceOffset, target, targetOffset, count);
		}
	}

	/** The string of a run of either kind: a substring, or a new string of the chars. */
	public static String textOf(Object span, int offset, int count) {
		return span instanceof String ? ((String) span).substring(offset, offset + count) : new String((char[]) span, offset, count);
	}

	private TextOrChars() {
	}
}
