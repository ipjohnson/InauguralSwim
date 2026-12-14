// The native FixedText of the tests' samples, written by hand for InauguralSwim.

// .NET's F format rounds the exact value of the double, and a tie to even. toFixed rounds the exact value too, and a tie
// away from zero. A tie is a double whose value times 2^(digits + 1) is an odd integer, and one that toFixed ends with an
// odd digit is written from a value a quarter of the last place nearer zero. .NET writes the sign of -0, and toFixed
// does not.
export class FixedText {
	private readonly places: number;

	constructor(digits: number) {
		this.places = digits;
	}

	get digits(): number {
		return this.places;
	}

	format(value: number): string {
		let text = value.toFixed(this.places);
		const scaled = value * 2 ** (this.places + 1);
		if (Number.isInteger(scaled) && scaled % 2 !== 0 && text.charCodeAt(text.length - 1) % 2 !== 0) {
			text = (value - Math.sign(value) * 0.25 * 10 ** -this.places).toFixed(this.places);
		}
		return Object.is(value, -0) ? "-" + text : text;
	}
}
