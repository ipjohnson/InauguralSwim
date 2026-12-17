// The feature ordered_dictionary of InauguralSwim's runtime: the members of OrderedDictionary<TKey, TValue> by index.
import { ArgumentException } from './exceptions.ts';

/** The index of a key in the order of insertion, or -1 when the map has no such key, as IndexOf does. */
export function orderedDictionaryIndexOf<K, V>(map: ReadonlyMap<K, V>, key: K): number {
	let index = 0;
	for (const held of map.keys()) {
		if (held === key) {
			return index;
		}
		index++;
	}
	return -1;
}

/** The key and the value at an index in the order of insertion, which throws for an index outside the map, as GetAt does. */
export function orderedDictionaryGetAt<K, V>(map: ReadonlyMap<K, V>, index: number): [K, V] {
	if (index >= 0 && index < map.size) {
		let at = 0;
		for (const entry of map) {
			if (at === index) {
				return [entry[0], entry[1]];
			}
			at++;
		}
	}
	throw new ArgumentException('The index is outside the dictionary.');
}
