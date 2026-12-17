// The feature exceptions of InauguralSwim's runtime: System.Text.DecoderFallbackException and
// System.Text.EncoderFallbackException, which Java's own library has no exception of. ArgumentException,
// InvalidOperationException, IndexOutOfRangeException and KeyNotFoundException are Java's own.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class Exceptions {
	private Exceptions() {
	}

	/** The exception of bytes that are not UTF-8, which a catch of DecoderFallbackException or of ArgumentException catches. */
	public static final class DecoderFallbackException extends IllegalArgumentException {
		private static final long serialVersionUID = 1L;

		public DecoderFallbackException(String message) {
			super(message);
		}
	}

	/** The exception of a lone surrogate that UTF-8 cannot write, which a catch of EncoderFallbackException or of ArgumentException catches. */
	public static final class EncoderFallbackException extends IllegalArgumentException {
		private static final long serialVersionUID = 1L;

		public EncoderFallbackException(String message) {
			super(message);
		}
	}
}
