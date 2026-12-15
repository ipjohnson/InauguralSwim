// The feature array_copy of InauguralSwim's runtime: Array.Copy and CopyTo of a span.

/**
 * Copies a run of one array into another, or within one array as memmove does, and allocates nothing: `set` of a
 * `subarray` would allocate the view.
 */
export function arrayCopy<T extends Uint16Array | Int32Array | Float64Array | BigInt64Array | unknown[]>(
	source: T, sourceOffset: number, target: T, targetOffset: number, count: number): void {
	if (source === target) {
		target.copyWithin(targetOffset, sourceOffset, sourceOffset + count);
		return;
	}
	for (let i = 0; i < count; i++) {
		target[targetOffset + i] = source[sourceOffset + i];
	}
}
