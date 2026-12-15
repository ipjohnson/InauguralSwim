// The feature value_keys of InauguralSwim's runtime: Dictionary<TKey, TValue> and HashSet<T> of keys that .NET compares
// by value, a tuple, a record, a readonly struct, or an object of a class that overrides Equals and GetHashCode.
// TypeScript's own Map and Set compare an object by its reference.

/** An object of a record or a readonly struct, which compares its fields, or of a class that overrides Equals. */
interface Equatable {
	equals(other: unknown): boolean;
}

/**
 * A Map that compares its keys by value: each key is found by its hash among the keys it holds, and the Map holds the
 * key it found. So it enumerates in the order of insertion, as TypeScript's Map does.
 */
export class ValueMap<K, V> extends Map<K, V> {
	private readonly buckets = new Map<number, K[]>();

	constructor(entries?: Iterable<readonly [K, V]>) {
		super();
		if (entries !== undefined) {
			for (const [key, value] of entries) {
				this.set(key, value);
			}
		}
	}

	override get(key: K): V | undefined {
		const held = find(this.buckets, key);
		return held === undefined ? undefined : super.get(held);
	}

	override has(key: K): boolean {
		return find(this.buckets, key) !== undefined;
	}

	override set(key: K, value: V): this {
		const held = find(this.buckets, key);
		if (held === undefined) {
			hold(this.buckets, key);
			return super.set(key, value);
		}
		return super.set(held, value);
	}

	override delete(key: K): boolean {
		const held = release(this.buckets, key);
		return held !== undefined && super.delete(held);
	}

	override clear(): void {
		this.buckets.clear();
		super.clear();
	}
}

/** A Set that compares its elements by value, as {@link ValueMap} compares its keys. */
export class ValueSet<T> extends Set<T> {
	private readonly buckets = new Map<number, T[]>();

	constructor(items?: Iterable<T>) {
		super();
		if (items !== undefined) {
			for (const item of items) {
				this.add(item);
			}
		}
	}

	override has(item: T): boolean {
		return find(this.buckets, item) !== undefined;
	}

	override add(item: T): this {
		if (find(this.buckets, item) === undefined) {
			hold(this.buckets, item);
			super.add(item);
		}
		return this;
	}

	override delete(item: T): boolean {
		const held = release(this.buckets, item);
		return held !== undefined && super.delete(held);
	}

	override clear(): void {
		this.buckets.clear();
		super.clear();
	}
}

function find<K>(buckets: Map<number, K[]>, key: K): K | undefined {
	const bucket = buckets.get(keyHash(key));
	if (bucket !== undefined) {
		for (const held of bucket) {
			if (keyEquals(held, key)) {
				return held;
			}
		}
	}
	return undefined;
}

function hold<K>(buckets: Map<number, K[]>, key: K): void {
	const hash = keyHash(key);
	const bucket = buckets.get(hash);
	if (bucket === undefined) {
		buckets.set(hash, [key]);
	} else {
		bucket.push(key);
	}
}

function release<K>(buckets: Map<number, K[]>, key: K): K | undefined {
	const hash = keyHash(key);
	const bucket = buckets.get(hash);
	if (bucket === undefined) {
		return undefined;
	}
	const index = bucket.findIndex((held) => keyEquals(held, key));
	if (index < 0) {
		return undefined;
	}
	const held = bucket[index];
	bucket.splice(index, 1);
	if (bucket.length === 0) {
		buckets.delete(hash);
	}
	return held;
}

/** The hash of a key: a tuple, which is an array, hashes its elements. */
function keyHash(key: unknown): number {
	if (!Array.isArray(key)) {
		return valueHash(key);
	}
	let hash = 17;
	for (const element of key) {
		hash = (Math.imul(hash, 31) + valueHash(element)) | 0;
	}
	return hash;
}

/**
 * The hash of a value, which is the same for two values that {@link valueEquals} finds equal: a number by its value, so
 * -0 and 0 and every NaN alike, a string by its units, an object with hashCode by it, an object with equals by its
 * fields, as a record's equals compares them, and any other object as 0, because it is compared by its reference.
 */
function valueHash(value: unknown): number {
	switch (typeof value) {
		case 'number':
			return Number.isInteger(value) && value >= -2147483648 && value <= 2147483647 ? value | 0 : Number.isNaN(value) ? 1 : stringHash(String(value));
		case 'string':
			return stringHash(value);
		case 'boolean':
			return value ? 1 : 0;
		case 'bigint':
			return Number(BigInt.asIntN(32, value ^ (value >> 32n)));
		case 'object': {
			if (value === null) {
				return 0;
			}
			const object = value as { hashCode?: unknown; equals?: unknown };
			if (typeof object.hashCode === 'function') {
				return (object.hashCode as () => number).call(value) | 0;
			}
			if (typeof object.equals !== 'function') {
				return 0;
			}
			let hash = 19;
			for (const field of Object.values(value)) {
				hash = (Math.imul(hash, 31) + valueHash(field)) | 0;
			}
			return hash;
		}
		default:
			return 0;
	}
}

function stringHash(text: string): number {
	let hash = 23;
	for (let i = 0; i < text.length; i++) {
		hash = (Math.imul(hash, 31) + text.charCodeAt(i)) | 0;
	}
	return hash;
}

/** Whether two keys are equal: two tuples when their elements are. */
function keyEquals(a: unknown, b: unknown): boolean {
	if (!Array.isArray(a) || !Array.isArray(b)) {
		return valueEquals(a, b);
	}
	if (a.length !== b.length) {
		return false;
	}
	for (let i = 0; i < a.length; i++) {
		if (!valueEquals(a[i], b[i])) {
			return false;
		}
	}
	return true;
}

/**
 * Whether two values are equal as .NET's default comparer finds them: a number equals itself when both are NaN, and -0
 * equals 0. An object with equals is compared by it, and any other object by its reference.
 */
function valueEquals(a: unknown, b: unknown): boolean {
	if (a === b) {
		return true;
	}
	if (typeof a === 'number') {
		return typeof b === 'number' && Number.isNaN(a) && Number.isNaN(b);
	}
	if (typeof a !== 'object' || a === null || typeof b !== 'object' || b === null) {
		return false;
	}
	return typeof (a as Partial<Equatable>).equals === 'function' && (a as Equatable).equals(b);
}
