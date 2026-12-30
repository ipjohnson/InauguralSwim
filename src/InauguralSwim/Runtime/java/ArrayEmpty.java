// The feature array_empty of InauguralSwim's runtime: the empty array of each element type, which default of a span and [] of an array are.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class ArrayEmpty {
	public static final char[] EMPTY_U16 = new char[0];
	public static final int[] EMPTY_I32 = new int[0];
	public static final byte[] EMPTY_U8 = new byte[0];
	public static final double[] EMPTY_F64 = new double[0];
	public static final long[] EMPTY_I64 = new long[0];

	private ArrayEmpty() {
	}
}
