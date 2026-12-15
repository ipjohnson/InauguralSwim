// The feature bit_converter of InauguralSwim's runtime: BitConverter.DoubleToInt64Bits and Int64BitsToDouble.

const bits = new DataView(new ArrayBuffer(8));

/** The bits of a double as a long, as DoubleToInt64Bits gives them. */
export function doubleToInt64Bits(value: number): bigint {
	bits.setFloat64(0, value);
	return bits.getBigInt64(0);
}

/** The double of a long's bits, as Int64BitsToDouble gives it. */
export function int64BitsToDouble(value: bigint): number {
	bits.setBigInt64(0, value);
	return bits.getFloat64(0);
}
