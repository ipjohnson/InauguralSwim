// The feature dictionary_get of InauguralSwim's runtime: the indexer of Dictionary<TKey, TValue>, which reads a key.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class DictionaryGet {
	private DictionaryGet() {
	}

	/**
	 * The value of a key, which throws NoSuchElementException, the target's KeyNotFoundException, when the map has no such
	 * key, as the indexer of Dictionary does. Java's own get gives null.
	 */
	public static <K, V> V get(java.util.Map<K, V> map, K key) {
		V value = map.get(key);
		if (value == null && !map.containsKey(key)) {
			throw new java.util.NoSuchElementException("The given key was not present in the dictionary.");
		}
		return value;
	}
}
