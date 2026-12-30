# What was measured, and what was not

- **The lowerings were picked on allocation**, measured by hand on Node 22 and Dart 3.14 before the transpiler was
  written. A span as three values allocated nothing. A span returned as an object allocated one per call, and as one
  number nothing. A typed array per `stackalloc` allocated and was the slowest form on Node by a wide margin, and the
  arena allocated nothing.
- **The TypeScript the transpiler writes allocates nothing per call**, measured on Node 22 once warm. 200,000 rounds
  of trimming, slicing, hashing, formatting on a `stackalloc` buffer, parsing and a sort of 64 items allocated 3,304
  bytes in all, on two runs in a row. That is under a byte per fifty rounds, so no call allocates.
- **Fills and copies allocate nothing in TypeScript**, measured on Node 22 once warm. A million rounds of `fill` and
  `arrayCopy` on typed arrays and arrays of objects, within one array and between two, ran without a scavenge.
- **The time of a returned slice in TypeScript** was measured on `FlowchartLexer` in three forms, for a member that only
  slices, and on `SvgWriter` in three, for a member that runs statements first, which
  [Spans](spans.md#a-span-that-a-method-returns) gives.
- **An operation of a bigint takes about 3.5 ns in TypeScript**, measured on Node 22 on an Apple M3 Pro on 2026-12-29,
  as the CPU time of a loop over 1,000 values less that of the loop alone, the garbage collector's time included. The
  values had 7 and 17 digits, and the two differ by less than 1 ns.

  | Operation | bigint | int |
  |---|---:|---:|
  | `+` | 3.4 ns | under 0.1 ns |
  | `*` | 3.5 ns | not measured |
  | `/` | 3.3 ns | 0.1 ns |
  | `%` | 2.8 to 3.3 ns | 0.2 ns |
  | `BigInt(i)` of an int | 2.6 ns | |
  | `l < 9007199254740992n` | 0.5 ns | |

  So the feature `number_format` writes a long within 2^53 from a number in TypeScript, as [Strings](strings.md) gives.
- **Not measured:** other times, which need a quiet machine and a budget per target. Allocation in Java. Dart compiled
  for the web, where an int is a double and `toSigned(32)` does not hold for a product. The cost of a tuple a method
  returns, of a copy that a with expression makes, of the copy of a struct that is not readonly, and of Java's boxed
  nullable values.
