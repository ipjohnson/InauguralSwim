// The feature list_spread of InauguralSwim's runtime: a list of the elements and spreads of a collection expression.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Makes a list of a collection expression's elements and spreads, as {@code [a, .. items]}, in one expression: each call
 * adds its value or copies its collection where Java evaluates it. A spread of an array of a primitive type adds each
 * element boxed, and the caller's element type is that box, so the cast to it is unchecked. A byte is added as an
 * Integer from 0 to 255, as C#'s byte holds.
 */
public final class ListSpread<T> {
	private final java.util.ArrayList<T> items = new java.util.ArrayList<>();

	public ListSpread<T> add(T item) {
		items.add(item);
		return this;
	}

	public ListSpread<T> addAll(java.util.Collection<? extends T> source) {
		items.addAll(source);
		return this;
	}

	public ListSpread<T> addAll(T[] source) {
		java.util.Collections.addAll(items, source);
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(int[] source) {
		for (int value : source) {
			items.add((T) (Object) value);
		}
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(byte[] source) {
		for (byte value : source) {
			items.add((T) (Object) (value & 0xFF));
		}
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(long[] source) {
		for (long value : source) {
			items.add((T) (Object) value);
		}
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(double[] source) {
		for (double value : source) {
			items.add((T) (Object) value);
		}
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(char[] source) {
		for (char value : source) {
			items.add((T) (Object) value);
		}
		return this;
	}

	@SuppressWarnings("unchecked")
	public ListSpread<T> addAll(boolean[] source) {
		for (boolean value : source) {
			items.add((T) (Object) value);
		}
		return this;
	}

	public java.util.ArrayList<T> toList() {
		return items;
	}
}
