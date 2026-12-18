// The feature clock of InauguralSwim's runtime: the monotonic clock of TimeProvider.System.

// The tsconfig's lib has no DOM or Node types. Browsers, Node, Deno and Bun each give performance.
declare const performance: { now(): number };

/** The monotonic clock in whole microseconds, as a timestamp of TimeProvider of the frequency 1000000. */
export function clockTimestamp(): bigint {
	return BigInt(Math.round(performance.now() * 1000));
}
