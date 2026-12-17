// The feature dictionary_pairs of InauguralSwim's runtime: a dictionary as its KeyValuePairs.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

public final class DictionaryPairs {
	private DictionaryPairs() {
	}

	/** The key and the value of each entry of a map, in its order, as objects of the unit's class of the pair, which {@code pair} makes. */
	public static <K, V, T> java.util.ArrayList<T> pairs(java.util.Map<K, V> map, java.util.function.BiFunction<K, V, T> pair) {
		java.util.ArrayList<T> pairs = new java.util.ArrayList<>(map.size());
		for (java.util.Map.Entry<K, V> entry : map.entrySet()) {
			pairs.add(pair.apply(entry.getKey(), entry.getValue()));
		}
		return pairs;
	}
}
