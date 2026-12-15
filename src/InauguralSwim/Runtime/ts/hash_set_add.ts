// The feature hash_set_add of InauguralSwim's runtime: HashSet<T>.Add.

/** Adds an element and gives whether the set did not hold it, as Add does. TypeScript's own add gives the set. */
export function hashSetAdd<T>(set: Set<T>, item: T): boolean {
	if (set.has(item)) {
		return false;
	}
	set.add(item);
	return true;
}
