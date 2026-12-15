// The feature dictionary_get of InauguralSwim's runtime: the indexer of Dictionary<TKey, TValue>, which reads a key.
import { KeyNotFoundException } from './exceptions.ts';

/** The value of a key, which throws KeyNotFoundException when the map has no such key, as the indexer of Dictionary does. */
export function dictionaryGet<K, V>(map: ReadonlyMap<K, V>, key: K): V {
	const value = map.get(key);
	if (value === undefined && !map.has(key)) {
		throw new KeyNotFoundException('The given key was not present in the dictionary.');
	}
	return value as V;
}
