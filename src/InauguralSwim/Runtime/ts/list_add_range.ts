// The feature list_add_range of InauguralSwim's runtime: List<T>.AddRange.

/**
 * Appends the elements of one list to another, the list itself included, as AddRange does. `push` of a spread would
 * pass each element as an argument, and a call takes a bounded number of arguments.
 */
export function listAddRange<T>(list: T[], items: readonly T[]): void {
	const count = items.length;
	for (let i = 0; i < count; i++) {
		list.push(items[i]!);
	}
}
