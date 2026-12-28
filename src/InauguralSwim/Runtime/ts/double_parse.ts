// The feature double_parse of InauguralSwim's runtime: double.Parse and double.TryParse with a NumberStyles of the white
// space, the leading sign, the decimal point, the thousands and the exponent, and the invariant culture.
import { ArgumentException, FormatException } from './exceptions.ts';
import { stringFromChars } from './string_from_chars.ts';

/**
 * The significant digits of a text that Number reads. A digit past them changes the result only as a nonzero digit after
 * them does, because a halfway point between two doubles has at most 768 significant digits.
 */
const MaxDigits = 800;

// The bits of NumberStyles that the feature reads.
const AllowLeadingWhite = 0x1;
const AllowTrailingWhite = 0x2;
const AllowLeadingSign = 0x4;
const AllowDecimalPoint = 0x20;
const AllowThousands = 0x40;
const AllowExponent = 0x80;

/** double.Parse of a string, which throws ArgumentNullException as ArgumentException, and FormatException, as .NET's does. */
export function doubleParse(s: string | null, styles: number): number {
	if (s === null) {
		throw new ArgumentException('ArgumentNullException: s');
	}
	const value = scan(s, styles);
	if (value === null) {
		throw new FormatException('The input string was not in a correct format.');
	}
	return value;
}

/** double.Parse of a run of UTF-16 units. */
export function doubleParseSpan(units: Uint16Array, offset: number, count: number, styles: number): number {
	return doubleParse(stringFromChars(units, offset, count), styles);
}

/**
 * The out argument that a call passes in place of a new array when the local it writes is a scratch cell, which the
 * caller reads right after the call.
 */
export const doubleParsedCell: number[] = [0];

/** double.TryParse of a string, which writes the value, or 0, to the out argument's array. */
export function doubleTryParse(s: string | null, styles: number, result: { [index: number]: number }): boolean {
	const value = s === null ? null : scan(s, styles);
	result[0] = value ?? 0;
	return value !== null;
}

/** double.TryParse of a run of UTF-16 units. */
export function doubleTryParseSpan(units: Uint16Array, offset: number, count: number, styles: number, result: { [index: number]: number }): boolean {
	return doubleTryParse(stringFromChars(units, offset, count), styles, result);
}

/**
 * The value of a text as .NET reads it with a style, or null when .NET's grammar does not take it: white space, one sign,
 * digits with one decimal point, an exponent, white space and then only '\0', each where the style allows it, or else
 * Infinity, -Infinity or NaN with any style. With AllowThousands, a ',' after a digit and before the point is skipped.
 * The digits go to Number in a form it reads, which rounds them once.
 */
function scan(text: string, styles: number): number | null {
	const end = text.length;
	let at = 0;
	while ((styles & AllowLeadingWhite) !== 0 && at < end && isWhite(text.charCodeAt(at))) {
		at++;
	}
	let negative = false;
	if ((styles & AllowLeadingSign) !== 0 && at < end && (text.charCodeAt(at) === 0x2d || text.charCodeAt(at) === 0x2b)) {
		negative = text.charCodeAt(at) === 0x2d;
		at++;
	}
	// The value is 0.digits times 10 to the scale, digits without leading zeros.
	let digits = '';
	let count = 0;
	let sticky = false;
	let scale = 0;
	let any = false;
	let point = false;
	for (; at < end; at++) {
		const c = text.charCodeAt(at);
		if (c >= 0x30 && c <= 0x39) {
			any = true;
			if (count === 0 && c === 0x30) {
				if (point) {
					scale--;
				}
				continue;
			}
			count++;
			if (!point) {
				scale++;
			}
			if (count <= MaxDigits) {
				digits += String.fromCharCode(c);
			} else if (c !== 0x30) {
				sticky = true;
			}
		} else if (c === 0x2e && !point && (styles & AllowDecimalPoint) !== 0) {
			point = true;
		} else if (!(c === 0x2c && (styles & AllowThousands) !== 0 && any && !point)) {
			break;
		}
	}
	if (!any) {
		return symbol(text);
	}
	let exponent = 0;
	if ((styles & AllowExponent) !== 0 && at < end && (text.charCodeAt(at) === 0x65 || text.charCodeAt(at) === 0x45)) {
		let next = at + 1;
		const sign = next < end ? text.charCodeAt(next) : 0;
		if (sign === 0x2b || sign === 0x2d) {
			next++;
		}
		if (next < end && isDigit(text.charCodeAt(next))) {
			for (; next < end && isDigit(text.charCodeAt(next)); next++) {
				// No text is long enough for its digits to bring a larger exponent back into range.
				if (exponent < 1e10) {
					exponent = exponent * 10 + text.charCodeAt(next) - 0x30;
				}
			}
			if (sign === 0x2d) {
				exponent = -exponent;
			}
			at = next;
		}
	}
	while ((styles & AllowTrailingWhite) !== 0 && at < end && isWhite(text.charCodeAt(at))) {
		at++;
	}
	while (at < end && text.charCodeAt(at) === 0) {
		at++;
	}
	if (at < end) {
		return symbol(text);
	}
	if (count === 0) {
		return negative ? -0 : 0;
	}
	// The value is at least 10 to the power - 1 and below 10 to the power.
	const power = scale + exponent;
	if (power > 309) {
		return negative ? -Infinity : Infinity;
	}
	if (power < -324) {
		return negative ? -0 : 0;
	}
	const value = Number(`${digits}${sticky ? '1' : ''}e${power - Math.min(count, MaxDigits) - (sticky ? 1 : 0)}`);
	return negative ? -value : value;
}

/** Infinity, -Infinity or NaN in any case, with a sign, between any of Unicode's white space, which .NET reads where it reads no number. */
function symbol(text: string): number | null {
	let start = 0;
	let end = text.length;
	while (start < end && isWhiteSpace(text.charCodeAt(start))) {
		start++;
	}
	while (end > start && isWhiteSpace(text.charCodeAt(end - 1))) {
		end--;
	}
	const sign = start < end ? text.charCodeAt(start) : 0;
	if (sign === 0x2b || sign === 0x2d) {
		start++;
	}
	if (matches(text, start, end, 'infinity')) {
		return sign === 0x2d ? -Infinity : Infinity;
	}
	return matches(text, start, end, 'nan') ? NaN : null;
}

/** Whether a run of a text is a word of lower-case ASCII letters, its letters in either case. */
function matches(text: string, start: number, end: number, word: string): boolean {
	if (end - start !== word.length) {
		return false;
	}
	for (let i = 0; i < word.length; i++) {
		if ((text.charCodeAt(start + i) | 0x20) !== word.charCodeAt(i)) {
			return false;
		}
	}
	return true;
}

function isDigit(c: number): boolean {
	return c >= 0x30 && c <= 0x39;
}

/** The white space of .NET's number: tab, line feed, vertical tab, form feed, carriage return and space. */
function isWhite(c: number): boolean {
	return c === 0x20 || (c >= 0x09 && c <= 0x0d);
}

/** char.IsWhiteSpace, Unicode's White_Space, which .NET trims around a symbol. */
function isWhiteSpace(c: number): boolean {
	return c === 0x20 || (c >= 0x09 && c <= 0x0d) || c === 0x85 || c === 0xa0 || c === 0x1680 || (c >= 0x2000 && c <= 0x200a)
		|| c === 0x2028 || c === 0x2029 || c === 0x202f || c === 0x205f || c === 0x3000;
}
