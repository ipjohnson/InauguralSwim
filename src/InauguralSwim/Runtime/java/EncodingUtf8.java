// The feature encoding_utf8 of InauguralSwim's runtime: GetString, GetBytes and GetByteCount of Encoding.UTF8 through
// Java's UTF_8 charset, with .NET's U+FFFD for each maximal part of an invalid sequence and .NET's EF BF BD for a lone
// surrogate.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

import java.nio.ByteBuffer;
import java.nio.CharBuffer;
import java.nio.charset.CharacterCodingException;
import java.nio.charset.CodingErrorAction;
import java.nio.charset.StandardCharsets;

public final class EncodingUtf8 {
	private static final byte[] REPLACEMENT = { (byte) 0xEF, (byte) 0xBF, (byte) 0xBD };

	private EncodingUtf8() {
	}

	/** The text of a run of bytes, which throws for a run out of the array, as GetString(bytes, index, count) does. */
	public static String decode(byte[] bytes, int offset, int count) {
		if (offset < 0 || count < 0) {
			throw new IllegalArgumentException("ArgumentOutOfRangeException");
		}
		if (offset > bytes.length - count) {
			throw new IllegalArgumentException("ArgumentOutOfRangeException: bytes");
		}
		String text = new String(bytes, offset, count, StandardCharsets.UTF_8);
		if (text.indexOf('�') < 0) {
			return text;
		}
		// Java reads ED A0 to ED BF, the start of a surrogate's bytes, and what follows as one U+FFFD, where .NET writes
		// one for ED and one for each byte after it. So the run is split after each such ED, which ends no valid sequence.
		StringBuilder fixed = null;
		int from = offset;
		int end = offset + count;
		for (int i = offset; i < end - 1; i++) {
			if (bytes[i] == (byte) 0xED && (bytes[i + 1] & 0xE0) == 0xA0) {
				if (fixed == null) {
					fixed = new StringBuilder(count);
				}
				fixed.append(new String(bytes, from, i - from, StandardCharsets.UTF_8)).append('�');
				from = i + 1;
			}
		}
		return fixed == null ? text : fixed.append(new String(bytes, from, end - from, StandardCharsets.UTF_8)).toString();
	}

	/** The bytes of a string. */
	public static byte[] encode(String text) {
		for (int i = 0, n = text.length(); i < n; i++) {
			char c = text.charAt(i);
			if (Character.isSurrogate(c)) {
				if (Character.isHighSurrogate(c) && i + 1 < n && Character.isLowSurrogate(text.charAt(i + 1))) {
					i++;
				} else {
					return encodeReplacing(text);
				}
			}
		}
		return text.getBytes(StandardCharsets.UTF_8);
	}

	/** The bytes of a run of a string at the start of a run of bytes, which throws, and writes nothing, when they do not fit. */
	public static int encodeInto(String text, int offset, int count, byte[] bytes, int bytesOffset, int bytesCount) {
		byte[] encoded = encode(offset == 0 && count == text.length() ? text : text.substring(offset, offset + count));
		if (encoded.length > bytesCount) {
			throw new IllegalArgumentException("The output byte buffer is too small to contain the encoded data.");
		}
		System.arraycopy(encoded, 0, bytes, bytesOffset, encoded.length);
		return encoded.length;
	}

	/** encodeInto of a run of an array of chars. */
	public static int encodeInto(char[] chars, int offset, int count, byte[] bytes, int bytesOffset, int bytesCount) {
		return encodeInto(new String(chars, offset, count), 0, count, bytes, bytesOffset, bytesCount);
	}

	/** The count of a string's bytes. */
	public static int byteCount(String text) {
		return byteCount(text, 0, text.length());
	}

	/** The count of the bytes of a run of a string: a lone surrogate is the three bytes of U+FFFD. */
	public static int byteCount(String text, int offset, int count) {
		int bytes = count;
		for (int i = offset, end = offset + count; i < end; i++) {
			char c = text.charAt(i);
			if (c < 0x80) {
				continue;
			}
			if (c < 0x800) {
				bytes += 1;
			} else if (Character.isHighSurrogate(c) && i + 1 < end && Character.isLowSurrogate(text.charAt(i + 1))) {
				bytes += 2;
				i++;
			} else {
				bytes += 2;
			}
		}
		return bytes;
	}

	/** byteCount of a run of an array of chars. */
	public static int byteCount(char[] chars, int offset, int count) {
		int bytes = count;
		for (int i = offset, end = offset + count; i < end; i++) {
			char c = chars[i];
			if (c < 0x80) {
				continue;
			}
			if (c < 0x800) {
				bytes += 1;
			} else if (Character.isHighSurrogate(c) && i + 1 < end && Character.isLowSurrogate(chars[i + 1])) {
				bytes += 2;
				i++;
			} else {
				bytes += 2;
			}
		}
		return bytes;
	}

	/** The bytes of a text with a lone surrogate, which String.getBytes would write as ?. */
	private static byte[] encodeReplacing(String text) {
		try {
			ByteBuffer encoded = StandardCharsets.UTF_8.newEncoder()
				.onMalformedInput(CodingErrorAction.REPLACE)
				.onUnmappableCharacter(CodingErrorAction.REPLACE)
				.replaceWith(REPLACEMENT)
				.encode(CharBuffer.wrap(text));
			byte[] bytes = new byte[encoded.remaining()];
			encoded.get(bytes);
			return bytes;
		} catch (CharacterCodingException e) {
			throw new IllegalStateException(e);
		}
	}
}
