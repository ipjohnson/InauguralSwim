// The feature string_chars of InauguralSwim's runtime: a string as a span of its UTF-16 units.

/** The UTF-16 units of a string, which is the one copy a span over a string costs. */
export function chars(text: string): Uint16Array {
	const units = new Uint16Array(text.length);
	for (let i = 0; i < text.length; i++) {
		units[i] = text.charCodeAt(i);
	}
	return units;
}
