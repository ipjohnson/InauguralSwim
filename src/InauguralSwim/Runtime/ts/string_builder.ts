// The feature string_builder of InauguralSwim's runtime: System.Text.StringBuilder.

/** A builder of a string. Append of null appends nothing, as .NET's does, and the length is read without a copy. */
export class StringBuilder {
	private text: string = "";

	append(value: string | null): StringBuilder {
		if (value !== null) {
			this.text += value;
		}
		return this;
	}

	clear(): StringBuilder {
		this.text = "";
		return this;
	}

	charCodeAt(index: number): number {
		return this.text.charCodeAt(index);
	}

	get length(): number {
		return this.text.length;
	}

	toString(): string {
		return this.text;
	}
}
