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
members, and the pass that chose them is removed since 2026-12-31. With the pragmas, the executable that
`dart compile exe` built for `tests/stm/bench.sh` ended with a segmentation fault in STM's `FlowchartLexer`, on an Apple
silicon Mac with Dart 3.14.0. Issue [#236](https://github.com/ipjohnson/InauguralSwim/issues/236) gives 5 of 6 runs that
crashed with the pragmas and none of 6 without. The build that the cause was found in crashed in 6 of 7 runs. The
pragmas took about 24% off the lexer's time.

### Why the executable crashed

Dart's AOT compiler moves a read out of a loop where that is not safe. It writes `text.codeUnitAt(at)` as a check of the
bounds and a test of the string's class, and then one read for a string of one byte per char and another for a string
of two. The crash needs a loop with such a read, whose string and index do not change in the loop, and the same read
before the loop:

- The check in the loop repeats the one before it, so the compiler drops it.
- Nothing then holds the read of two bytes in the loop, and the compiler moves it before the loop, in front of the test
  of the class.
- On a string of one byte per char it reads at twice the index, which is past the end of the string when the index is
  in its second half. The program ends when no memory is mapped there, and otherwise the value is not used.

The faulting instruction in `matchInitial` is that read, in front of the loop over `_self`, `_blank`, `_parent` and
`_top`. This program crashes the same way in 6 of 6 runs on macOS arm64, and on Linux arm64 and x64, with no pragma that
inlines:

```dart
@pragma('vm:never-inline')
bool find(String text, int at, List<int> wanted) {
  if (text.codeUnitAt(at) == 5) return true;
  for (var i = 0; i < wanted.length; i++) {
    if (text.codeUnitAt(at) == wanted[i]) return true;
  }
  return false;
}

void main() {
  final wanted = [for (var i = 0; i < 8; i++) 1000 + i];
  for (var size = 1 << 16; size <= 1 << 26; size *= 2) {
    find('a' * size, size - 1, wanted);
  }
  find('a\u0400' * 8, 2, wanted);
}
```

It does not crash without the read before the loop, or with the char read once into a local before it.

### Why no rule keeps the pragmas

Inlining is not the defect. It puts a read into a caller's loop, and it shows the compiler that a loop changes neither
the string nor the index. A rule that marks no member that reads a string is not enough, because the second needs no
such member:

- Of the 213 pragmas on the lexer and four files that it calls, a smallest set that still crashes is on
  `FlowchartLexer.keywordOnText`, `CharSpan.sameOnTextText` and `CharIsAscii.isAsciiLetterOrDigit`. The last takes an
  int and reads no string, and with only the other two the lexer does not crash.
- A program that inlines by pragma only a method that changes two int fields crashed in 6 of 6 runs, and in none of 6
  without that pragma. Its loop calls the method and reads `text.codeUnitAt(at)` of two other fields.

Whether a member is safe to inline depends on each body that it ends up in, which only Dart's compiler sees.

Without the pragmas, STM's lexer does not crash over a flowchart of 60,000 edges, where it crashed in 6 of 6 runs with
them. Other sources still can. The C# of `find` above, with a `string` and an `int[]`, gives Dart that crashed in 6 of 6
runs when its caller did not inline it. Reading the char into a local before the loop avoids it.

### What was marked, and what it gained

The figures below are those of the pragmas when they were on. `dart compile exe` leaves many small members as calls that
.NET's JIT inlines. The pass marked each member of the sources and of the features of C# that was small:

- Its size was the count of the expressions and the statements of its lowered body, a block not counted.
- It was small up to 60, or up to 40 when it held a loop.
- A member that called itself took none, and neither did one with a `try` or a `stackalloc`, which is a `try` in Dart.
  Dart's compiler kept a call of a member with a `try` and the pragma on it.
- A constructor, a local function and the features written by hand took none. With the pragma on `charOf`, `charsOf`
  and `textOf` of `text_or_chars`, no part's time changed by more than the noise.

TypeScript and Java need no hint, because V8 and the JVM inline by the calls they see run.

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
