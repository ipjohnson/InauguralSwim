// The feature dictionary_try_get_value of InauguralSwim's runtime: Dictionary<TKey, TValue>.TryGetValue.

/**
 * The out argument that a call passes in place of a new array when the local it writes is a scratch cell, which the
 * caller reads right after the call.
 */
export const dictionaryValueCell: unknown[] = [null];

/**
 * Writes the value of a key to the out argument's array and gives true, or writes `absent`, .NET's default of the value's
 * type, and gives false when the map has no such key, as TryGetValue does.
 */
export function dictionaryTryGetValue<K, V>(map: ReadonlyMap<K, V>, key: K, value: { [index: number]: V | null }, absent: V | null): boolean {
	const found = map.get(key);
	if (found === undefined && !map.has(key)) {
		value[0] = absent;
		return false;
	}
	value[0] = found as V;
	return true;
}
