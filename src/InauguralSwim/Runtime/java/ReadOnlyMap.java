// The feature read_only_map of InauguralSwim's runtime: ReadOnlyDictionary<TKey, TValue> as the base of a class of the
// sources.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * ReadOnlyDictionary<TKey, TValue>, which a class of the sources extends: a LinkedHashMap, which is Java's type of a
 * dictionary, whose reads are those of the map it wraps, so it sees what the map gains after, as .NET's view does. Its
 * own entries stay empty. Writing a key throws, as .NET's view throws NotSupportedException.
 */
public class ReadOnlyMap<K, V> extends java.util.LinkedHashMap<K, V> {
	private static final long serialVersionUID = 1L;

	private final transient java.util.Map<K, V> items;

	public ReadOnlyMap(java.util.Map<K, V> items) {
		this.items = items;
	}

	@Override
	public V get(Object key) {
		return items.get(key);
	}

	@Override
	public V getOrDefault(Object key, V defaultValue) {
		return items.getOrDefault(key, defaultValue);
	}

	@Override
	public boolean containsKey(Object key) {
		return items.containsKey(key);
	}

	@Override
	public boolean containsValue(Object value) {
		return items.containsValue(value);
	}

	@Override
	public int size() {
		return items.size();
	}

	@Override
	public boolean isEmpty() {
		return items.isEmpty();
	}

	@Override
	public java.util.Set<K> keySet() {
		return java.util.Collections.unmodifiableSet(items.keySet());
	}

	@Override
	public java.util.Collection<V> values() {
		return java.util.Collections.unmodifiableCollection(items.values());
	}

	@Override
	public java.util.Set<java.util.Map.Entry<K, V>> entrySet() {
		return java.util.Collections.unmodifiableMap(items).entrySet();
	}

	@Override
	public void forEach(java.util.function.BiConsumer<? super K, ? super V> action) {
		items.forEach(action);
	}

	@Override
	public V put(K key, V value) {
		throw new UnsupportedOperationException("Collection is read-only.");
	}

	@Override
	public void putAll(java.util.Map<? extends K, ? extends V> map) {
		throw new UnsupportedOperationException("Collection is read-only.");
	}

	@Override
	public V remove(Object key) {
		throw new UnsupportedOperationException("Collection is read-only.");
	}

	@Override
	public void clear() {
		throw new UnsupportedOperationException("Collection is read-only.");
	}
}
