// The feature text_or_chars of InauguralSwim's runtime: the reads of a span of chars that may be over a string or over
// an array of chars, which a body that takes either kind makes, and the copy of one to an array of chars.

/** The UTF-16 unit at an index of either kind. */
export function charOf(span: string | Uint16Array, index: number): number {
	return typeof span === "string" ? span.charCodeAt(index) : span[index];
}

/** The array itself, or the UTF-16 units of the string, which is the one copy a span over a string costs here. */
export function charsOf(span: string | Uint16Array): Uint16Array {
	if (typeof span !== "string") {
		return span;
	}
	const count = span.length;
	const units = new Uint16Array(count);
	for (let i = 0; i < count; i++) {
		units[i] = span.charCodeAt(i);
	}
	return units;
}

/** Copies a run of either kind to a run of an array of chars, within one array as memmove does. */
export function copyChars(source: string | Uint16Array, sourceOffset: number, target: Uint16Array, targetOffset: number, count: number): void {
	if (typeof source === "string") {
		for (let i = 0; i < count; i++) {
			target[targetOffset + i] = source.charCodeAt(sourceOffset + i);
		}
	} else if (source === target) {
		target.copyWithin(targetOffset, sourceOffset, sourceOffset + count);
	} else {
		for (let i = 0; i < count; i++) {
			target[targetOffset + i] = source[sourceOffset + i];
		}
	}
}

/** The string of a run of either kind: a substring, or a new string of the units, 4096 at a time. */
export function textOf(span: string | Uint16Array, offset: number, count: number): string {
	if (typeof span === "string") {
		return span.substring(offset, offset + count);
	}
	let text = "";
	for (let at = offset, end = offset + count; at < end; at += 4096) {
		text += String.fromCharCode.apply(null, span.subarray(at, Math.min(at + 4096, end)) as unknown as number[]);
	}
	return text;
}
