// The feature captured_local of InauguralSwim's runtime: the holder of a local that a lambda captures and that changes.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Holds a local that a lambda or a local function captures and that changes, of a type Java makes no array of, such as a
 * list, a type parameter or a generic class. Java's lambdas capture only a local that does not change, so the holder is
 * the local, and each read and write of it is of {@link #value}.
 */
public final class CapturedLocal<T> {
	public T value;

	/** A holder of no value, for a local declared without one. */
	public CapturedLocal() {
	}

	public CapturedLocal(T value) {
		this.value = value;
	}
}
