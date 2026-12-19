// The feature exceptions of InauguralSwim's runtime: System.Text.DecoderFallbackException,
// System.Text.EncoderFallbackException, System.FormatException, System.IO.InvalidDataException and
// System.Text.Json.JsonException, which Java's own library has no exception of. ArgumentException,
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

	/** The exception of a text that is not of the format a parse reads, which a catch of FormatException catches. */
	public static final class FormatException extends RuntimeException {
		private static final long serialVersionUID = 1L;

		public FormatException(String message) {
			super(message);
		}
	}

	/** The exception of data that is not of the format a reader reads, which a catch of InvalidDataException catches. */
	public static final class InvalidDataException extends RuntimeException {
		private static final long serialVersionUID = 1L;

		public InvalidDataException(String message) {
			super(message);
		}
	}

	/** The exception of text that is not JSON, or of JSON past a reader's limits, which a catch of JsonException catches. */
	public static final class JsonException extends RuntimeException {
		private static final long serialVersionUID = 1L;

		public JsonException(String message) {
			super(message);
		}
	}
}
