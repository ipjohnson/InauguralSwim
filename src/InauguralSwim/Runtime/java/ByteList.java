// The feature byte_list of InauguralSwim's runtime: a list's array of bytes.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * A new array of Java's signed bytes of a list of C#'s bytes, which {@code List<byte>.ToArray()} and a collection
 * expression of bytes with a spread make. Each element keeps its low 8 bits, and a read of the array masks it back to
 * 0 to 255.
 */
public final class ByteList {
	private ByteList() {
	}

	public static byte[] toArray(java.util.List<Integer> list) {
		byte[] array = new byte[list.size()];
		for (int i = 0; i < array.length; i++) {
			array[i] = (byte) list.get(i).intValue();
		}
		return array;
	}
}
