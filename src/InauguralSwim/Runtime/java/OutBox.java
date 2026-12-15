// The feature out_box of InauguralSwim's runtime: the array of one element of an out value of a generic type.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Makes an array of a generic type, such as the array of an out value of a list or of a type parameter, which Java's
 * {@code new} does not make. The array is of the erased class of its elements, so the cast to the generic array is
 * unchecked, and the caller's code holds only that type in it.
 */
public final class OutBox {
	private OutBox() {
	}

	@SuppressWarnings("unchecked")
	public static <T> T[] of(Class<?> element, int count) {
		return (T[]) java.lang.reflect.Array.newInstance(element, count);
	}
}
