// The feature string_from_chars of InauguralSwim's runtime: new string of a span of chars.

// The tsconfig's lib has no DOM or Node types. Browsers, Node, Deno and Bun each give TextDecoder.
declare const TextDecoder: { new (label: string, options: { ignoreBOM: boolean }): { decode(input: Uint8Array): string } };

const utf16 = /* @__PURE__ */ new TextDecoder('utf-16le', { ignoreBOM: true });

/** Whether a Uint16Array holds each unit's low byte first, as TextDecoder's utf-16le reads it. */
function isLittleEndian(): boolean {
	return new Uint8Array(new Uint16Array([1]).buffer)[0] === 1;
}

const littleEndian = /* @__PURE__ */ isLittleEndian();

/**
 * The string of a run of UTF-16 units, a lone surrogate included, as new string(span) makes it. TextDecoder reads the run
 * in one call, but it writes U+FFFD for a lone surrogate, so a run with one is read 4096 units at a time, because a call
 * takes a bounded number of arguments.
 */
export function stringFromChars(units: Uint16Array, offset: number, count: number): string {
	const end = offset + count;
	for (let i = offset; i < end; i++) {
		const c = units[i];
		if (c >= 0xd800 && c <= 0xdfff) {
			if (c <= 0xdbff && i + 1 < end && (units[i + 1] & 0xfc00) === 0xdc00) {
				i++;
			} else {
				return fromCharCodes(units, offset, end);
			}
		}
	}
	return littleEndian ? utf16.decode(new Uint8Array(units.buffer, units.byteOffset + offset * 2, count * 2)) : fromCharCodes(units, offset, end);
}

function fromCharCodes(units: Uint16Array, offset: number, end: number): string {
	let text = "";
	for (let at = offset; at < end; at += 4096) {
		text += String.fromCharCode.apply(null, units.subarray(at, Math.min(at + 4096, end)) as unknown as number[]);
	}
	return text;
}
