// The feature list_views of InauguralSwim's runtime: an array as a list, and a list as a list of a base type of its elements.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Views that C#'s conversions to a list type make without a copy. An array that C# converts to {@code IList<T>},
 * {@code IReadOnlyList<T>} or {@code IEnumerable<T>} is a list of the array's length whose elements are the array's, so a
 * write to either is seen by the other, and adding or removing an element throws, as .NET's does. A list that C#
 * converts by variance to a list of a base type of its elements is a read-only view of it. A null array or list gives
 * null, as C#'s conversion does.
 */
public final class ListViews {
	private ListViews() {
	}

	public static <T> java.util.List<T> of(T[] array) {
		return array == null ? null : java.util.Arrays.asList(array);
	}

	public static java.util.List<Integer> of(int[] array) {
		return array == null ? null : new Ints(array);
	}

	public static java.util.List<Integer> of(byte[] array) {
		return array == null ? null : new Bytes(array);
	}

	public static java.util.List<Long> of(long[] array) {
		return array == null ? null : new Longs(array);
	}

	public static java.util.List<Double> of(double[] array) {
		return array == null ? null : new Doubles(array);
	}

	public static java.util.List<Character> of(char[] array) {
		return array == null ? null : new Chars(array);
	}

	public static java.util.List<Boolean> of(boolean[] array) {
		return array == null ? null : new Bools(array);
	}

	public static <T> java.util.List<T> readOnly(java.util.List<? extends T> list) {
		return list == null ? null : java.util.Collections.unmodifiableList(list);
	}

	private static final class Ints extends java.util.AbstractList<Integer> implements java.util.RandomAccess {
		private final int[] array;

		Ints(int[] array) {
			this.array = array;
		}

		@Override
		public Integer get(int index) {
			return array[index];
		}

		@Override
		public Integer set(int index, Integer value) {
			int previous = array[index];
			array[index] = value;
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}

	/** An array of Java's signed bytes as a list of C#'s bytes, from 0 to 255. */
	private static final class Bytes extends java.util.AbstractList<Integer> implements java.util.RandomAccess {
		private final byte[] array;

		Bytes(byte[] array) {
			this.array = array;
		}

		@Override
		public Integer get(int index) {
			return array[index] & 0xFF;
		}

		@Override
		public Integer set(int index, Integer value) {
			int previous = array[index] & 0xFF;
			array[index] = (byte) value.intValue();
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}

	private static final class Longs extends java.util.AbstractList<Long> implements java.util.RandomAccess {
		private final long[] array;

		Longs(long[] array) {
			this.array = array;
		}

		@Override
		public Long get(int index) {
			return array[index];
		}

		@Override
		public Long set(int index, Long value) {
			long previous = array[index];
			array[index] = value;
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}

	private static final class Doubles extends java.util.AbstractList<Double> implements java.util.RandomAccess {
		private final double[] array;

		Doubles(double[] array) {
			this.array = array;
		}

		@Override
		public Double get(int index) {
			return array[index];
		}

		@Override
		public Double set(int index, Double value) {
			double previous = array[index];
			array[index] = value;
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}

	private static final class Chars extends java.util.AbstractList<Character> implements java.util.RandomAccess {
		private final char[] array;

		Chars(char[] array) {
			this.array = array;
		}

		@Override
		public Character get(int index) {
			return array[index];
		}

		@Override
		public Character set(int index, Character value) {
			char previous = array[index];
			array[index] = value;
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}

	private static final class Bools extends java.util.AbstractList<Boolean> implements java.util.RandomAccess {
		private final boolean[] array;

		Bools(boolean[] array) {
			this.array = array;
		}

		@Override
		public Boolean get(int index) {
			return array[index];
		}

		@Override
		public Boolean set(int index, Boolean value) {
			boolean previous = array[index];
			array[index] = value;
			return previous;
		}

		@Override
		public int size() {
			return array.length;
		}
	}
}
