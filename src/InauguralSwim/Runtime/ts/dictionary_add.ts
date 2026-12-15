// The feature dictionary_add of InauguralSwim's runtime: Dictionary<TKey, TValue>.Add and TryAdd.
import { ArgumentException } from './exceptions.ts';

/** Adds a key and its value, which throws ArgumentException when the map holds the key, as Add does. */
export function dictionaryAdd<K, V>(map: Map<K, V>, key: K, value: V): void {
	if (map.has(key)) {
		throw new ArgumentException('An item with the same key has already been added.');
	}
	map.set(key, value);
}

/** Adds a key and its value and gives true, or gives false when the map holds the key, as TryAdd does. */
export function dictionaryTryAdd<K, V>(map: Map<K, V>, key: K, value: V): boolean {
	if (map.has(key)) {
		return false;
	}
	map.set(key, value);
	return true;
}
