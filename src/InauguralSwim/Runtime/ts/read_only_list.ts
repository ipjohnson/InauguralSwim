// The feature read_only_list of InauguralSwim's runtime: ReadOnlyCollection<T> as the base of a class of the sources.

/** Whether a property key is an index of an array. */
function isIndex(key: string | symbol): key is string {
	return typeof key === "string" && /^(0|[1-9][0-9]*)$/.test(key);
}

/**
 * ReadOnlyCollection<T>, which a class of the sources extends: an array whose length and elements are those of the list it
 * wraps, which a Proxy reads, so it sees what the list gains after, as .NET's view does. Writing an element or the length
 * throws, as .NET's view throws NotSupportedException. The other properties are the object's own, as the fields of the
 * class that extends it.
 */
export class ReadOnlyList<T> extends Array<T> {
	constructor(items: T[]) {
		super();
		return new Proxy(this, {
			get: (target, key, receiver) => (key === "length" ? items.length : isIndex(key) ? items[Number(key)] : Reflect.get(target, key, receiver)),
			has: (target, key) => (isIndex(key) ? Number(key) < items.length : Reflect.has(target, key)),
			set: (target, key, value, receiver) => {
				if (key === "length" || isIndex(key)) {
					throw new TypeError("Collection is read-only.");
				}
				return Reflect.set(target, key, value, receiver);
			},
		});
	}
}

// A method of an array that makes a new one, as map and filter, makes an array and not the class that extends this one.
Object.defineProperty(ReadOnlyList, Symbol.species, { get: () => Array });
