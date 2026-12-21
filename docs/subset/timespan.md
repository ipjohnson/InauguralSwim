# TimeSpan

`System.TimeSpan` is the readonly struct `TimeSpan` of the feature `time_span`, C# of the subset in
`src/InauguralSwim/Runtime/csharp/TimeSpan.cs`, a count of ticks in a long, which every target writes as `time_span.ts`,
`time_span.dart` and `TimeSpan.java` in its runtime, as `CSharpFeatureTests` holds it to .NET's `TimeSpan`. Each member
is the struct's member of its name and parameters. The subset declares no operator, so each operator is the struct's
static method named after the operator's name in .NET, as `Addition` of `op_Addition`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `TimeSpan`, `TimeSpan?` | `TimeSpan`, `TimeSpan \| null` | `TimeSpan`, `TimeSpan?` | `TimeSpan` |
| `TimeSpan.Zero`, `TimeSpan.MaxValue`, `TimeSpan.MinValue` | `TimeSpan.zero`, `TimeSpan.maxValue`, `TimeSpan.minValue` | the same | `TimeSpan.zero()`, `TimeSpan.maxValue()`, `TimeSpan.minValue()` |
| `TimeSpan.FromTicks(t)`, `FromSeconds(1.5)`, `FromMilliseconds(250)`, `FromHours(1)` | `TimeSpan.fromTicks(t)`, `fromSecondsDouble(1.5)`, `fromMillisecondsLong(250n)`, `fromHoursInt(1)` | the same, with `250` | `TimeSpan.fromTicks(t)`, `fromSeconds(1.5)`, `fromMilliseconds(250L)`, `fromHours(1)` |
| `t.Ticks`, `t.TotalSeconds`, `t.TotalMilliseconds` | `t.ticks`, `t.totalSeconds`, `t.totalMilliseconds` | the same | `t.ticks()`, `t.totalSeconds()`, `t.totalMilliseconds()` |
| `a + b`, `a - b`, `-a`, `a / 2`, `a += b` | `TimeSpan.addition(a, b)`, `TimeSpan.subtraction(a, b)`, `TimeSpan.unaryNegation(a)`, `TimeSpan.division(a, 2.0)`, `a = TimeSpan.addition(a, b)` | the same | the same |
| `a < b`, `a <= b`, `a > b`, `a >= b` | `TimeSpan.lessThan(a, b)` and so on | the same | the same |
| `a == b`, `a != b`, `a.Equals(b)`, `a.CompareTo(b)`, `a.Duration()` | `a.equals(b)`, `!(a.equals(b))`, `a.equals(b)`, `a.compareTo(b)`, `a.duration()` | `a == b`, `!(a == b)` and so on | `a.equals(b)` and so on |
| `default`, a field `TimeSpan _t;`, `TimeSpan t = default` of a parameter | `new TimeSpan()` | `TimeSpan()` | `new TimeSpan()` |
| `new TimeSpan[n]` | `TimeSpan.newArray(n)` | the same | the same |

- **A TimeSpan is a readonly struct of the sources**, as [Records and structs](records-and-structs.md) gives: one object,
  shared where .NET copies it, compared by its ticks, so it is a key of a dictionary or a set, a field of a record that
  the record compares, an element of a tuple, a list and an array, and a nullable value that is the object or null.
  **The cost** is an allocation for each TimeSpan made, `Zero`, `MaxValue` and `MinValue` included, which are getters so that the
  feature makes no state at load. A long is a bigint in TypeScript, as [Numbers](numbers.md) gives, so each tick count is
  one there too.
- **Each result and each exception is .NET's.** `FromSeconds`, `FromMilliseconds` and `FromHours` of a double truncate
  the ticks, throw `ArgumentException` for NaN and `OverflowException` past a long's ticks. Of an integer they throw
  `ArgumentOutOfRangeException` past it, which is thrown as `ArgumentException`. `/` of a double rounds the ticks to
  even with `Math.Round` and throws `ArgumentException` for NaN. `+`, `-`, unary `-`, `/` and `Duration` throw
  `OverflowException` where .NET's do, which the target's error of throw is, as
  [Exceptions](exceptions.md) gives. `TotalMilliseconds` is held to a long's milliseconds as .NET's is.
- **Its zero is a TimeSpan of no ticks**, which `default`, a field without a value, an auto-property without one, a
  parameter whose default is `default`, the out value of a `TryGetValue` that finds nothing and each element of
  `new TimeSpan[n]` hold, as .NET's zero. The struct has a constructor, so the zero is the constructor without
  parameters that [Records and structs](records-and-structs.md) gives it, and a `new TimeSpan[n]` is the feature's
  `NewArray`, which writes one zero to each element. Its constructor of ticks is `new TimeSpan().ofLong(t)` in
  TypeScript and `TimeSpan.ofLong(t)` in Dart, because the struct has two constructors.
- **The constants of TimeSpan**, as `TimeSpan.TicksPerSecond`, are folded by Roslyn and written as literals.
- **What stays refused.** With the rule `member`: a property or a field the struct does not declare, as `TotalDays`. With the rule `call`: a method it does not declare, as `Parse`, `ToString` or `FromMinutes`. With the rule
  `expression`: `*`, `/` of two TimeSpans, and a constructor of .NET, as `new TimeSpan(1, 0, 0)`. With the rule `nullable`: an
  operator other than `==` and `!=` of a nullable TimeSpan. On Dart compiled for the web, `MaxValue` and `MinValue` do not
  compile, as a long past 2^53 does not.

`tests/InauguralSwim.Tests/Samples/Durations.cs` makes TimeSpans from seconds, milliseconds, hours and ticks, reads
`Zero`, `MaxValue` and `MinValue`, adds,
subtracts, negates and compares them, reads their ticks and seconds, holds them nullable, in fields, lists, tuples,
arrays, records, record structs, a dictionary and a set, halves them, and throws from each overflow, and the probe `Durations.Probe`
gives .NET's results in every target.
