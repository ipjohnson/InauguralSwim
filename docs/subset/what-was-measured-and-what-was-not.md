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

## Small members that Dart inlined

No target writes a hint to inline a member. Pull request #234 made Dart write `@pragma('vm:prefer-inline')` on small
members, and the pragmas are off since 2026-12-31, the day it merged. With them, the executable that `dart compile exe`
built for `tests/stm/bench.sh` ended with a segmentation fault in STM's `FlowchartLexer` in 5 of 6 runs, and without
them in none of 6, on an Apple silicon Mac with Dart 3.14.0. Issue
[#236](https://github.com/ipjohnson/InauguralSwim/issues/236) gives the crash, whose cause is not known. Without the
pragmas the lexer is back at the time before them, which the last table gives. The rule and the figures below are those
of the pragmas when they were on.

`dart compile exe` leaves many small members as calls that .NET's JIT inlines. The pass `MarkInlined`, which the
capability `InlineHints` of a target's profile selects, marks each member of the sources and of the features of C# that
is small, and Dart's emitter writes the pragma on it:

- Its size is the count of the expressions and the statements of its lowered body, a block not counted.
- It is small up to 60, or up to 40 when it holds a loop.
- The entry of a method with a body per kind of its spans is small by its size. The largest of the 173 entries of the
  build below is 57, so the rule does not name them.
- A member that calls itself takes none. The compiler stops at a depth of its own for two that call each other.
- A member with a `try` or a `stackalloc`, which is a `try` in Dart, takes none. Dart's compiler kept a call of such a
  member with the pragma on it.
- A constructor, a local function and the features written by hand take none. With the pragma on `charOf`, `charsOf`
  and `textOf` of `text_or_chars`, no part's time changed by more than the noise.

TypeScript and Java write no hint, because V8 and the JVM inline by the calls they see run.

The limits were chosen on the five parts of `tests/stm/bench.sh`. Each row is a build with other limits, and gives the
change of a part's time, the median of 11 rounds and then the fastest. The builds ran in turn, a process each.

| Up to, without a loop and with one | Members | Executable | FlowchartLexer | dagre layout | cose layout | JsNumber.Format | SvgWriter |
|---|---:|---:|---:|---:|---:|---:|---:|
| 25, none | 4,537 | +0.5% | -12%, -9% | -1%, 0% | 0%, +1% | 0%, +1% | -8%, -8% |
| 40, none | 5,352 | +0.7% | -15%, -13% | -2%, -1% | -1%, -2% | -1%, 0% | -10%, -12% |
| 60, none | 6,091 | +1.5% | -20%, -19% | -2%, -1% | +1%, +1% | -2%, -1% | -12%, -14% |
| 60, 40 | 6,945 | +2.5% | -24%, -22% | -2%, 0% | 0%, -2% | -1%, -3% | -11%, -14% |
| 60, 40, in a second run | 6,945 | +2.5% | -29%, -22% | -4%, +1% | -5%, -4% | -8%, -5% | -15%, -12% |
| 60, 60 | 7,422 | +3.4% | -27%, -23% | -9%, -6% | -6%, -5% | -4%, -7% | -19%, -16% |
| 80, 40 | 7,330 | +2.9% | -26%, -22% | -6%, -4% | -6%, -5% | -6%, -6% | -18%, -16% |
| 80, 80 | 8,169 | +4.4% | -27%, -22% | -7%, -1% | -6%, -1% | -9%, -5% | -20%, -15% |
| 120, 120 | 9,195 | +7.6% | -24%, -16% | -6%, -4% | -5%, -1% | -4%, -4% | -12%, -10% |

The first four rows are of one run, at a load average of 12 to 21, and the other five of a second one, at 16 to 28. The
lexer gains nothing past 60 and 40, and at 120 it loses a part of its gain. The two runs differ by more than the rows
of the second do for the other parts, so the smaller executable decided. A process timed each part 41 times and gave
the fastest.

Then `tests/stm/bench.sh` built the code before and after, and the two executables ran in turn. The executable grew from
6,684,144 to 6,848,304 bytes. Each pair is the time in ms before and after, of 15 rounds.

| Part | Median | Fastest |
|---|---:|---:|
| FlowchartLexer | 4.67, 3.54 | 3.41, 2.45 |
| dagre layout | 4.73, 4.17 | 3.40, 3.24 |
| cose layout | 6.32, 6.17 | 4.77, 4.83 |
| JsNumber.Format | 4.83, 5.50 | 4.28, 4.18 |
| SvgWriter | 3.82, 3.63 | 3.20, 2.91 |

The load average was 25 to 31, so only the lexer's change and SvgWriter's are settled. 11 rounds before these gave
JsNumber.Format 16% less by the median, where these give 14% more. All figures are of 2026-12-30 on an Apple M3 Pro
with 11 cores and Dart 3.14.0.
