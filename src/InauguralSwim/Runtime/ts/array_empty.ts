// The feature array_empty of InauguralSwim's runtime: the empty array of each element type, which default of a span and [] of an array are.

export const emptyU16 = /* @__PURE__ */ new Uint16Array(0);
export const emptyI32 = /* @__PURE__ */ new Int32Array(0);
export const emptyU8 = /* @__PURE__ */ new Uint8Array(0);
export const emptyF64 = /* @__PURE__ */ new Float64Array(0);
export const emptyI64 = /* @__PURE__ */ new BigInt64Array(0);

/** The empty array of bools, strings or objects. It is frozen, so a write to it throws, as .NET's does past an array's end. */
export const emptyList: never[] = /* @__PURE__ */ Object.freeze([]) as never[];
