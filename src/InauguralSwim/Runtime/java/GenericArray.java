// The feature generic_array of InauguralSwim's runtime: an array of a type parameter or of a generic type.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Makes an array of a type parameter or of a generic type, such as an array of lists or the array of an out value of a
 * type parameter, which Java's {@code new} does not make. The array is of the erased class of its elements, so the cast
 * to the generic array is unchecked, and the caller's code holds only that type in it.
 */
public final class GenericArray {
	private GenericArray() {
	}

	/** A new array of {@code count} elements, each null. */
	@SuppressWarnings("unchecked")
	public static <T> T[] of(Class<?> element, int count) {
		return (T[]) java.lang.reflect.Array.newInstance(element, count);
	}

	/** A new array of the items, in their order. */
	public static <T> T[] of(Class<?> element, Object[] items) {
		T[] array = of(element, items.length);
		System.arraycopy(items, 0, array, 0, items.length);
		return array;
	}
}
