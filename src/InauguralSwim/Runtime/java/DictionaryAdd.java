// The feature dictionary_add of InauguralSwim's runtime: Dictionary<TKey, TValue>.Add.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class DictionaryAdd {
	private DictionaryAdd() {
	}

	/**
	 * Adds a key and its value, which throws IllegalArgumentException, the target's ArgumentException, when the map holds
	 * the key, as Add does.
	 */
	public static <K, V> void add(java.util.Map<K, V> map, K key, V value) {
		if (map.containsKey(key)) {
			throw new IllegalArgumentException("An item with the same key has already been added.");
		}
		map.put(key, value);
	}
}
