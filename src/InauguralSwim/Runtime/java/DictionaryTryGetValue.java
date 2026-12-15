// The feature dictionary_try_get_value of InauguralSwim's runtime: Dictionary<TKey, TValue>.TryGetValue.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * Writes the value of a key to the out argument's array and gives true, or writes .NET's default of the value's type and
 * gives false when the map has no such key, as TryGetValue does. An out value is an array of one element, of each
 * primitive or of objects, so each has its overload.
 */
public final class DictionaryTryGetValue {
	private DictionaryTryGetValue() {
	}

	public static <K> boolean tryGetValue(java.util.Map<K, Integer> map, K key, int[] value) {
		Integer found = map.get(key);
		value[0] = found == null ? 0 : found;
		return found != null;
	}

	public static <K> boolean tryGetValue(java.util.Map<K, Double> map, K key, double[] value) {
		Double found = map.get(key);
		value[0] = found == null ? 0.0 : found;
		return found != null;
	}

	public static <K> boolean tryGetValue(java.util.Map<K, Character> map, K key, char[] value) {
		Character found = map.get(key);
		value[0] = found == null ? '\0' : found;
		return found != null;
	}

	public static <K> boolean tryGetValue(java.util.Map<K, Boolean> map, K key, boolean[] value) {
		Boolean found = map.get(key);
		value[0] = found != null && found;
		return found != null;
	}

	public static <K, V> boolean tryGetValue(java.util.Map<K, V> map, K key, V[] value) {
		V found = map.get(key);
		value[0] = found;
		return found != null || map.containsKey(key);
	}
}
