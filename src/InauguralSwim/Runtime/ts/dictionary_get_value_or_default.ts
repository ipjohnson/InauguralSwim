// The feature dictionary_get_value_or_default of InauguralSwim's runtime: GetValueOrDefault of a dictionary.

/** The value of a key, or `absent` when the map has no such key, as GetValueOrDefault does. */
export function dictionaryGetValueOrDefault<K, V>(map: ReadonlyMap<K, V>, key: K, absent: V): V {
	const found = map.get(key);
	if (found === undefined && !map.has(key)) {
		return absent;
	}
	return found as V;
}

/** The value of a key, or null when the map has no such key, as GetValueOrDefault of a value that may be null does. */
export function dictionaryGetOrNull<K, V>(map: ReadonlyMap<K, V>, key: K): V | null {
	const found = map.get(key);
	return found === undefined && !map.has(key) ? null : (found as V);
}
