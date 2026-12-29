// The feature encoding_utf8 of InauguralSwim's runtime: GetString, GetBytes and GetByteCount of Encoding.UTF8 through
// TextDecoder and TextEncoder, whose WHATWG codec writes .NET's U+FFFD for each maximal part of an invalid sequence and
// .NET's EF BF BD for a lone surrogate. A loop writes the ASCII chars at the start of a short run without a call of the
// codec. docs/runtime.md gives the times behind each threshold.
import { ArgumentException } from './exceptions.ts';
import { stringFromChars } from './string_from_chars.ts';

// The tsconfig's lib has no DOM or Node types. Browsers, Node, Deno and Bun each give TextDecoder and TextEncoder.
declare const TextDecoder: { new (label: string, options: { ignoreBOM: boolean }): { decode(input: Uint8Array): string } };
declare const TextEncoder: { new (): { encode(input: string): Uint8Array; encodeInto(input: string, into: Uint8Array): { read: number; written: number } } };

// ignoreBOM keeps a leading byte order mark as U+FEFF, as .NET's GetString does.
const decoder = /* @__PURE__ */ new TextDecoder('utf-8', { ignoreBOM: true });
const encoder = /* @__PURE__ */ new TextEncoder();

/** The longest run of a string that the loop writes into a run of bytes. */
const SHORT_TEXT = 24;

/** The longest run of an array of chars that the loop writes. The codec needs a string of it first. */
const SHORT_CHARS = 512;

/** The longest string whose bytes the loop makes. V8 allocates a longer Uint8Array outside its heap, which costs more. */
const SHORT_BYTES = 64;

/** The text of a run of bytes, which throws for a run out of the array, as GetString(bytes, index, count) does. */
export function utf8Decode(bytes: Uint8Array, offset: number, count: number): string {
	if (offset < 0 || count < 0) {
		throw new ArgumentException('ArgumentOutOfRangeException');
	}
	if (offset > bytes.length - count) {
		throw new ArgumentException('ArgumentOutOfRangeException: bytes');
	}
	return decoder.decode(offset === 0 && count === bytes.length ? bytes : bytes.subarray(offset, offset + count));
}

/** The bytes of a string. */
export function utf8Encode(text: string): Uint8Array {
	const count = text.length;
	if (count > SHORT_BYTES) {
		return encoder.encode(text);
	}
	const bytes = new Uint8Array(count);
	for (let i = 0; i < count; i++) {
		const c = text.charCodeAt(i);
		if (c >= 0x80) {
			return encoder.encode(text);
		}
		bytes[i] = c;
	}
	return bytes;
}

/** The bytes of a run of a string at the start of a run of bytes, which throws, and writes nothing, when they do not fit. */
export function utf8EncodeInto(text: string, offset: number, count: number, bytes: Uint8Array, bytesOffset: number, bytesCount: number): number {
	// A unit is at most three bytes, so only a shorter run needs the count.
	if (bytesCount < count * 3 && utf8ByteCountOf(text, offset, count) > bytesCount) {
		throw new ArgumentException('The output byte buffer is too small to contain the encoded data.');
	}
	let ascii = 0;
	if (count <= SHORT_TEXT) {
		for (; ascii < count; ascii++) {
			const c = text.charCodeAt(offset + ascii);
			if (c >= 0x80) {
				break;
			}
			bytes[bytesOffset + ascii] = c;
		}
		if (ascii === count) {
			return count;
		}
	}
	const start = offset + ascii;
	const part = start === 0 && count === text.length ? text : text.substring(start, offset + count);
	return ascii + encoder.encodeInto(part, bytes.subarray(bytesOffset + ascii, bytesOffset + bytesCount)).written;
}

/** utf8EncodeInto of a run of an array of chars. */
export function utf8EncodeCharsInto(chars: Uint16Array, offset: number, count: number, bytes: Uint8Array, bytesOffset: number, bytesCount: number): number {
	if (bytesCount < count * 3 && utf8ByteCountOfChars(chars, offset, count) > bytesCount) {
		throw new ArgumentException('The output byte buffer is too small to contain the encoded data.');
	}
	let ascii = 0;
	if (count <= SHORT_CHARS) {
		for (; ascii < count; ascii++) {
			const c = chars[offset + ascii];
			if (c >= 0x80) {
				break;
			}
			bytes[bytesOffset + ascii] = c;
		}
		if (ascii === count) {
			return count;
		}
	}
	const rest = stringFromChars(chars, offset + ascii, count - ascii);
	return ascii + encoder.encodeInto(rest, bytes.subarray(bytesOffset + ascii, bytesOffset + bytesCount)).written;
}

/** The count of a string's bytes. */
export function utf8ByteCount(text: string): number {
	return utf8ByteCountOf(text, 0, text.length);
}

/** The count of the bytes of a run of a string: a lone surrogate is the three bytes of U+FFFD. */
export function utf8ByteCountOf(text: string, offset: number, count: number): number {
	let bytes = count;
	for (let i = offset, end = offset + count; i < end; i++) {
		const c = text.charCodeAt(i);
		if (c < 0x80) {
			continue;
		}
		if (c < 0x800) {
			bytes += 1;
		} else if (c >= 0xd800 && c <= 0xdbff && i + 1 < end && (text.charCodeAt(i + 1) & 0xfc00) === 0xdc00) {
			bytes += 2;
			i++;
		} else {
			bytes += 2;
		}
	}
	return bytes;
}

/** utf8ByteCountOf of a run of an array of chars. */
export function utf8ByteCountOfChars(chars: Uint16Array, offset: number, count: number): number {
	let bytes = count;
	for (let i = offset, end = offset + count; i < end; i++) {
		const c = chars[i];
		if (c < 0x80) {
			continue;
		}
		if (c < 0x800) {
			bytes += 1;
		} else if (c >= 0xd800 && c <= 0xdbff && i + 1 < end && (chars[i + 1] & 0xfc00) === 0xdc00) {
			bytes += 2;
			i++;
		} else {
			bytes += 2;
		}
	}
	return bytes;
}
