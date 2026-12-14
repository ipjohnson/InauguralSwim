// The feature string_from_chars of InauguralSwim's runtime: new string of a span of chars.

/**
 * The string of a run of UTF-16 units, a lone surrogate included, as new string(span) makes it. It reads 4096 units at
 * a time, because a call takes a bounded number of arguments.
 */
export function stringFromChars(units: Uint16Array, offset: number, count: number): string {
	let text = "";
	for (let at = offset, end = offset + count; at < end; at += 4096) {
		text += String.fromCharCode.apply(null, units.subarray(at, Math.min(at + 4096, end)) as unknown as number[]);
	}
	return text;
}
