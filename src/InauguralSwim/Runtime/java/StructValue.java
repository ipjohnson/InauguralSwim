// The feature struct_value of InauguralSwim's runtime: the copy of a value of a type parameter that may hold a struct.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * A struct that is not readonly that a type parameter may hold, which generic code tells from another object, as it does
 * not know its type.
 */
public interface StructValue {
	StructValue copy();

	/** A copy of a value of a type parameter, as C# copies a struct: of a struct its copy, and of anything else the value. */
	@SuppressWarnings("unchecked")
	static <T> T copyValue(T value) {
		return value instanceof StructValue struct ? (T) struct.copy() : value;
	}

	/** Copies a run of one array into another, or within one array as memmove does, with a copy of each struct. */
	static <T> void copyValues(T[] source, int sourceOffset, T[] target, int targetOffset, int count) {
		if (source == target && sourceOffset < targetOffset) {
			for (int i = count - 1; i >= 0; i--) {
				target[targetOffset + i] = copyValue(source[sourceOffset + i]);
			}
			return;
		}
		for (int i = 0; i < count; i++) {
			target[targetOffset + i] = copyValue(source[sourceOffset + i]);
		}
	}
}
