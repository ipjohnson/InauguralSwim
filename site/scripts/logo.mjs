// Reads the black-and-white logo of docs/images and writes the site's images from it: the logo with its ink as alpha,
// the mark above the word "InauguralSwim" cropped to a square, and the icons of the mark on white. Node has no image
// library, so this decodes and encodes the 8-bit PNGs it needs with zlib.
import { crc32, deflateSync, inflateSync } from 'node:zlib'

const signature = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a])
const channels = { 0: 1, 2: 3, 4: 2, 6: 4 }

/** The ink of each pixel of a PNG, 0 for white or transparent and 255 for opaque black. */
export function readInk(png, name) {
	if (!png.subarray(0, 8).equals(signature)) throw new Error(`${name} is not a PNG.`)
	let at = 8
	let header
	const data = []
	while (at < png.length) {
		const length = png.readUInt32BE(at)
		const type = png.toString('latin1', at + 4, at + 8)
		const body = png.subarray(at + 8, at + 8 + length)
		if (type === 'IHDR') header = body
		else if (type === 'IDAT') data.push(body)
		at += 12 + length
	}
	const width = header.readUInt32BE(0)
	const height = header.readUInt32BE(4)
	const depth = header[8]
	const colour = header[9]
	const bpp = channels[colour]
	if (depth !== 8 || bpp === undefined || header[12] !== 0) {
		throw new Error(`${name} must be an 8-bit PNG of grey or RGB, with or without alpha, and not interlaced.`)
	}
	const raw = inflateSync(Buffer.concat(data))
	const stride = width * bpp
	const pixels = Buffer.alloc(stride * height)
	for (let y = 0; y < height; y++) {
		const filter = raw[y * (stride + 1)]
		const line = raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1))
		for (let x = 0; x < stride; x++) {
			const left = x >= bpp ? pixels[y * stride + x - bpp] : 0
			const up = y > 0 ? pixels[(y - 1) * stride + x] : 0
			const corner = x >= bpp && y > 0 ? pixels[(y - 1) * stride + x - bpp] : 0
			let predicted = 0
			if (filter === 1) predicted = left
			else if (filter === 2) predicted = up
			else if (filter === 3) predicted = (left + up) >> 1
			else if (filter === 4) {
				const p = left + up - corner
				const pa = Math.abs(p - left)
				const pb = Math.abs(p - up)
				const pc = Math.abs(p - corner)
				predicted = pa <= pb && pa <= pc ? left : pb <= pc ? up : corner
			}
			pixels[y * stride + x] = (line[x] + predicted) & 0xff
		}
	}
	const ink = new Float32Array(width * height)
	for (let i = 0; i < width * height; i++) {
		const p = pixels.subarray(i * bpp, (i + 1) * bpp)
		const grey = bpp >= 3 ? 0.2126 * p[0] + 0.7152 * p[1] + 0.0722 * p[2] : p[0]
		const alpha = bpp === 2 ? p[1] : bpp === 4 ? p[3] : 255
		// The logo's white has noise a few levels deep, which would show as a faint box on a coloured background.
		ink[i] = Math.min(255, Math.max(0, ((255 - grey - 16) * 255) / (255 - 32))) * (alpha / 255)
	}
	return { width, height, ink }
}

/** A PNG of RGBA pixels. */
export function writePng(width, height, rgba) {
	const chunk = (type, body) => {
		const length = Buffer.alloc(4)
		length.writeUInt32BE(body.length)
		const named = Buffer.concat([Buffer.from(type, 'latin1'), body])
		const check = Buffer.alloc(4)
		check.writeUInt32BE(crc32(named))
		return Buffer.concat([length, named, check])
	}
	const header = Buffer.alloc(13)
	header.writeUInt32BE(width, 0)
	header.writeUInt32BE(height, 4)
	header[8] = 8
	header[9] = 6
	const raw = Buffer.alloc((width * 4 + 1) * height)
	for (let y = 0; y < height; y++) {
		Buffer.from(rgba.buffer, rgba.byteOffset + y * width * 4, width * 4).copy(raw, y * (width * 4 + 1) + 1)
	}
	return Buffer.concat([signature, chunk('IHDR', header), chunk('IDAT', deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))])
}

/** RGBA pixels of black ink over a background, white or transparent. */
function paint(ink, background) {
	const rgba = new Uint8Array(ink.length * 4)
	for (let i = 0; i < ink.length; i++) {
		const value = Math.round(Math.min(255, Math.max(0, ink[i])))
		if (background === 'white') rgba.set([255 - value, 255 - value, 255 - value, 255], i * 4)
		else rgba.set([0, 0, 0, value], i * 4)
	}
	return rgba
}

/** The rows and columns of the mark: the dark rows from the top to the first blank band, which the word follows. */
function markBounds({ width, height, ink }) {
	const dark = (x, y) => ink[y * width + x] > 128
	const rowDark = (y) => Array.from({ length: width }, (_, x) => x).some((x) => dark(x, y))
	let top = 0
	while (top < height && !rowDark(top)) top++
	let bottom = top
	while (bottom < height && rowDark(bottom)) bottom++
	if (top === height || bottom === height) throw new Error('The logo has no blank band between its mark and its word.')
	let left = width
	let right = 0
	for (let y = top; y < bottom; y++) {
		for (let x = 0; x < width; x++) {
			if (dark(x, y)) {
				left = Math.min(left, x)
				right = Math.max(right, x + 1)
			}
		}
	}
	return { left, top, right, bottom }
}

/**
 * The ink of a square of the source of side `side` at (`left`, `top`), averaged down to `size` pixels a side. Ink
 * outside `bounds` is left out, so the word below the mark does not show in the square.
 */
function square(source, bounds, left, top, side, size) {
	const ink = new Float32Array(size * size)
	const scale = side / size
	for (let oy = 0; oy < size; oy++) {
		for (let ox = 0; ox < size; ox++) {
			let sum = 0
			const x0 = left + ox * scale
			const y0 = top + oy * scale
			for (let y = Math.floor(y0); y < Math.ceil(y0 + scale); y++) {
				const wy = Math.min(y + 1, y0 + scale) - Math.max(y, y0)
				for (let x = Math.floor(x0); x < Math.ceil(x0 + scale); x++) {
					const wx = Math.min(x + 1, x0 + scale) - Math.max(x, x0)
					const inside = x >= bounds.left && y >= bounds.top && x < bounds.right && y < bounds.bottom
					sum += inside ? wx * wy * source.ink[y * source.width + x] : 0
				}
			}
			ink[oy * size + ox] = sum / (scale * scale)
		}
	}
	return ink
}

/** The site's images from the logo's PNG, by file name. */
export function logoImages(png, name) {
	const source = readInk(png, name)
	const bounds = markBounds(source)
	const { left, top, right, bottom } = bounds
	const margin = Math.round(Math.max(right - left, bottom - top) * 0.06)
	const side = Math.max(right - left, bottom - top) + 2 * margin
	const squareLeft = Math.round((left + right - side) / 2)
	const squareTop = Math.round((top + bottom - side) / 2)
	const mark = (size, background) => writePng(size, size, paint(square(source, bounds, squareLeft, squareTop, side, size), background))
	return {
		'logo.png': writePng(source.width, source.height, paint(source.ink, 'transparent')),
		'mark.png': mark(128, 'transparent'),
		'favicon.png': mark(64, 'white'),
		'apple-touch-icon.png': mark(180, 'white'),
	}
}
