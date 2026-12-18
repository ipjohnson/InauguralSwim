// The feature ordered_dictionary of InauguralSwim's runtime: the members of OrderedDictionary<TKey, TValue> by index.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class OrderedDictionary {
	private OrderedDictionary() {
	}

	/** The index of a key in the order of insertion, or -1 when the map has no such key, as IndexOf does. */
	public static <K, V> int indexOf(java.util.Map<K, V> map, K key) {
		int index = 0;
		for (K held : map.keySet()) {
			if (java.util.Objects.equals(held, key)) {
				return index;
			}
			index++;
		}
		return -1;
	}

	/**
	 * The key and the value at an index in the order of insertion, as an object of the unit's class of the pair, which
	 * {@code pair} makes. It throws for an index outside the map, as GetAt does.
	 */
	public static <K, V, T> T getAt(java.util.Map<K, V> map, int index, java.util.function.BiFunction<K, V, T> pair) {
		if (index >= 0 && index < map.size()) {
			int at = 0;
			for (java.util.Map.Entry<K, V> entry : map.entrySet()) {
				if (at == index) {
					return pair.apply(entry.getKey(), entry.getValue());
				}
				at++;
			}
		}
		throw new IllegalArgumentException("The index is outside the dictionary.");
	}
}
