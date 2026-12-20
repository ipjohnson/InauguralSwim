// The feature struct_value of InauguralSwim's runtime: the copy of a value of a type parameter that may hold a struct.

/**
 * A struct that is not readonly that a type parameter may hold. Each has a getter of `mark`, which tells it from another
 * object, as generic code does not know its type.
 */
export abstract class StructValue {
	static readonly mark: unique symbol = Symbol('StructValue');

	abstract copy(): StructValue;
}

/** A copy of a value of a type parameter, as C# copies a struct: of a struct its copy, and of anything else the value. */
export function copyValue<T>(value: T): T {
	return typeof value === 'object' && value !== null && StructValue.mark in value ? (value as unknown as StructValue).copy() as T : value;
}

/** Copies a run of one array into another, or within one array as memmove does, with a copy of each struct. */
export function copyValues<T>(source: T[], sourceOffset: number, target: T[], targetOffset: number, count: number): void {
	if (source === target && sourceOffset < targetOffset) {
		for (let i = count - 1; i >= 0; i--) {
			target[targetOffset + i] = copyValue(source[sourceOffset + i]);
		}
		return;
	}
	for (let i = 0; i < count; i++) {
		target[targetOffset + i] = copyValue(source[sourceOffset + i]);
	}
}
