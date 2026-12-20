// The feature identity_hash of InauguralSwim's runtime: RuntimeHelpers.GetHashCode.

const hashes = new WeakMap<object, number>();
let next = 0;

/**
 * The hash of an object's identity, which is the same for each call on one object, as RuntimeHelpers.GetHashCode gives.
 * TypeScript has none of its own, so each object takes the next number on its first call. Null is 0, as in .NET, and a
 * value that is not an object, which C# would have boxed, is 0 too.
 */
export function identityHash(value: unknown): number {
	if ((typeof value !== 'object' && typeof value !== 'function') || value === null) {
		return 0;
	}
	let hash = hashes.get(value);
	if (hash === undefined) {
		next = (next + 1) | 0;
		hash = next;
		hashes.set(value, hash);
	}
	return hash;
}
