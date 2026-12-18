// The feature dictionary_pairs of InauguralSwim's runtime: a dictionary as its KeyValuePairs.

/// The key and the value of each entry of a map, in its order, as records.
Iterable<(K, V)> dictionaryPairs<K, V>(Map<K, V> map) => map.entries.map((entry) => (entry.key, entry.value));
