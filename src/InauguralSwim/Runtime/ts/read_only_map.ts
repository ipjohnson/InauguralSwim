// The feature read_only_map of InauguralSwim's runtime: ReadOnlyDictionary<TKey, TValue> as the base of a class of the
// sources.

/**
 * ReadOnlyDictionary<TKey, TValue>, which a class of the sources extends: a Map whose reads are those of the map it wraps,
 * so it sees what the map gains after, as .NET's view does. Writing a key throws, as .NET's view throws
 * NotSupportedException.
 */
export class ReadOnlyMap<K, V> extends Map<K, V> {
	readonly #items: Map<K, V>;

	constructor(items: Map<K, V>) {
		super();
		this.#items = items;
	}

	override get(key: K): V | undefined {
		return this.#items.get(key);
	}

	override has(key: K): boolean {
		return this.#items.has(key);
	}

	override set(_key: K, _value: V): this {
		throw new TypeError("Collection is read-only.");
	}

	override delete(_key: K): boolean {
		throw new TypeError("Collection is read-only.");
	}

	override clear(): void {
		throw new TypeError("Collection is read-only.");
	}

	override keys() {
		return this.#items.keys();
	}

	override values() {
		return this.#items.values();
	}

	override entries() {
		return this.#items.entries();
	}

	override [Symbol.iterator]() {
		return this.#items[Symbol.iterator]();
	}

	override forEach(callback: (value: V, key: K, map: Map<K, V>) => void, thisArg?: unknown): void {
		this.#items.forEach((value, key) => callback.call(thisArg, value, key, this));
	}

	/** The count of the wrapped map, which a getter of the prototype gives, because Map declares size as a property. */
	static {
		Object.defineProperty(ReadOnlyMap.prototype, "size", {
			get(this: ReadOnlyMap<unknown, unknown>) {
				return this.#items.size;
			},
		});
	}
}
