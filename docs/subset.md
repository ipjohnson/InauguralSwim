# The transpiled subset of C#

A library's C# is the one source of a TypeScript, a Dart and a Java package. `src/InauguralSwim` reads C# with
Roslyn and writes the three, as [swim.json](config.md) lists them. This document is the rule for what that C# may use, and it gives the lowering of each
construct. The owner set the direction on 2026-12-10: C# stays the source and keeps its speed, and `Span` and
`stackalloc` are in the subset.

`tests/InauguralSwim.Tests/Samples` holds span code in the shape of a parser and a sample of each construct. The
transpiler lowers all of them, and each target gives .NET's results.

## The rule

A construct is in the subset when this document gives its lowering to TypeScript, Dart and Java with its cost in each,
and the transpiler emits it.

- **A construct is not judged by whether the three languages can say it.** None of them has a span. All of them can
  run what a span lowers to.
- **C# is never written slower for a target.** What .NET's speed rests on stays in the source: spans, `stackalloc` and
  structs. Where a target cannot match .NET, the cost is the target's, and this document names it.
- **The transpiler is the ban list.** It refuses a construct it has no lowering for, with the file, the line and a
  rule, and then writes nothing. No second list has to agree with it. A construct that one target cannot write is
  refused only when that target is listed, as [adding-a-target.md](adding-a-target.md) says.
- **A construct is refused once.** What is done with a value whose type has no lowering, such as `cents.Count` of a
  `List<int>`, is refused with the rule `type` at its line, and one line holds one refusal of a type. A `var` local
  whose value is refused is not refused for its type too.
- **The sources compile as in their project.** The transpiler compiles them with the implicit usings of an SDK
  project: `System`, `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Threading`
  and `System.Threading.Tasks`.
- **The subset grows by a lowering.** A pull request that needs a construct adds its lowering here, its emitting to
  the three emitters, and a sample that every target runs.

`TranspileTests` holds this. The sources of the subset lower without a problem, each refusal names its line and rule,
and the output of each target equals .NET's.

## Units

A unit is what a target writes as one module, library or package, and it is the same in every language. Each lies
over the ones it uses, as .NET projects do.

- **A unit lists its folders in place.** The owner decided on 2026-12-10 that the transpiler enforces the subset where
  the code is. A unit is the folders it names in [swim.json](config.md), read where they are, and no code moves
  between projects to be transpiled. A project may hold folders outside its unit.
- **A unit takes types only from the units it uses**, and two units do not use each other. The transpiler refuses
  both with the rule `unit`.
- **A type's name is its own in all the units.** The output has no namespaces, so the transpiler refuses two types of
  one name with the rule `type`, even in two namespaces.
- **A unit is `<unit>.ts`, `<unit>.dart` and the Java package `<package>.<unit>`**, each under its target's out
  folder, or under `src`, `lib` and `src/main/java` of the package that swim.json names.
  `<package>` is the root package of swim.json, `swim` by default. What C# leaves `internal` is `public` in
  Java, where another unit is another package.
- **Each type is a file of its own in every target**, so a reviewer reads the output a type at a time, as the C#. A
  type `IntList` of `samples` is `samples/IntList.ts`, `samples/int_list.dart` and `swim/samples/IntList.java`.
  `<unit>.ts` exports each type from its file. `<unit>.dart` is the library
  that holds the imports, and each type is a `part` of it, so the types share its scope. A TypeScript file imports
  each type it names from that type's file, in its unit or in one its unit uses.
- **A file imports only what it writes**, as its tree is once its target's passes ran: each type it writes by name,
  and each name of the runtime it uses. A file that uses no name of the runtime does not import the runtime. A Dart
  library imports what its parts write, dart:math and dart:typed_data included. A Java file imports the runtime and
  the types of other units, and a type of its own unit is in its package.
- **A static field's value names no other type of its unit**, because TypeScript loads the files of a unit in the
  order of their imports. Two types of one unit may import each other, and one may not be loaded when the other's
  static fields are made. The transpiler refuses such a value with the rule `load`. A constant is folded, so it is
  not a reference.

A target that swim.json gives a `name` writes a package of its language, with a `package.json`, a `pubspec.yaml` or a
`pom.xml`. [config.md](config.md#the-packages) gives the files of each.

## What is not transpiled

A folder named `Platform` in a unit's folders is skipped, because `**/Platform/**` is the default of a unit's
`exclude` in swim.json. A unit's `exclude` leaves out other files too. An excluded file is not compiled, so transpiled
code cannot name its types.

The escape hatches of [escape-hatches.md](escape-hatches.md) keep a type or a member in the unit and out of the
lowering. A type marked `[Native]` is written by hand in each target's native folder, which swim.json names, and
transpiled code calls it. A type or a member marked `[DotNetOnly]` is in no target, and transpiled code that uses it is
refused with the rule `dotnet-only`. `[TargetName]` gives a type or a member another name in the output.

`src/InauguralSwim/Runtime` is the hand-written part of each target today: the empty arrays, the copy
of a string's UTF-16 units, and the arena that `stackalloc` lowers to. Each target writes it beside its files, as
`swim_runtime.ts`, `swim_runtime.dart` and the class `SwimRuntime` of the Java package `<package>.runtime`. In a Dart
package it is `lib/src/swim_runtime.dart`, beside the parts.

## Spans

A span is three values in the output: its array, its offset into the array and its length. No target allocates for
one. The elements are `char`, `int` or `double`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ReadOnlySpan<char> s`, `Span<char> s` | `s_a: Uint16Array`, `s_o`, `s_n` | `Uint16List s_a`, `s_o`, `s_n` | `char[] s_a`, `s_o`, `s_n` |
| `Span<int>`, `Span<double>` | `Int32Array`, `Float64Array` | `Int32List`, `Float64List` | `int[]`, `double[]` |
| `s[i]` | `s_a[s_o + i]` | the same | the same |
| `s.Length`, `s.IsEmpty` | `s_n`, `s_n === 0` | `s_n`, `s_n == 0` | the same |
| `s.Slice(a)`, `s[a..]` | `s_a`, `s_o + a`, `s_n - a` | the same | the same |
| `s.Slice(a, n)`, `s[a..b]` | `s_a`, `s_o + a`, `n` or `b - a` | the same | the same |
| an array as a span | the array, `0`, its length | the same | the same |
| `a.AsSpan(i)`, `a.AsSpan(i, n)` | `a`, `i`, `a.length - i` or `n` | the same | the same |
| `default` | `emptyU16`, `0`, `0` | the same | `SwimRuntime.EMPTY_U16`, `0`, `0` |
| `foreach (var c in s)` | a `for` over an index | the same | the same |

- **A span parameter is three parameters**, and a span field of a `ref struct` is three fields.
- **TypeScript writes no value it never reads**, as `tsc` with `noUnusedParameters` and `noUnusedLocals` asks. A
  parameter that a method's body never names, such as the length of a span it only indexes, is written `_s_n`. A local
  that the body never names is not declared, and its value is evaluated as a statement when it may do something.
- **The argument of a slice has no side effect**, because the output writes it twice.
- **The output does not check an index against the span's length.** An index past the span's end and inside its array
  reads the neighbour, where .NET throws. .NET's tests hold the bounds.

### A span that a method returns

A method or a getter that returns a span returns one number: the offset times 2^26, plus the length. It is a `number`
in TypeScript, an `int` in Dart and a `long` in Java, and nothing is allocated. The caller takes the array from what
it passed.

- **The returned span is a slice of one span parameter, or of one span field of `this`.** The transpiler finds which
  by following each `return`, and refuses a method that returns one of two.
- **A call that returns a span is the whole right side of a declaration, an assignment or a return.**
- **A length stays under 2^26 units and an offset under 2^27**, so the number stays under 2^53, which a double holds.

### A string as a span

`ReadOnlySpan<char> s = text;` copies the string's UTF-16 units once, with `chars(text)` or `toCharArray()`. This is
the one place a target allocates where .NET does not. It is written in a local's declaration, so the copy is seen.
A parser makes it once for its source.

### stackalloc

`Span<char> buffer = stackalloc char[11];` is the initializer of a span local, and it lives to the end of its block.

- **TypeScript and Dart** take a zeroed run from an arena of the runtime, `Stack` and `stack`, and give it back in a
  `finally`. A call allocates nothing. C# does not let such a span leave its method, which is what makes the arena
  safe. A run that does not fit starts a longer array, and the runs handed out before stay in the old one.
- **Java** writes `new char[n]`. The arena would be shared between threads there, and the JVM allocates a short-lived
  array cheaply.

### Fill, Clear and CopyTo

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s.Fill(v)`, `Array.Fill(a, v)`, `Array.Fill(a, v, i, n)` | `a.fill(v, o, o + n)` | `a.fillRange(o, o + n, v)` | `java.util.Arrays.fill(a, o, o + n, v)` |
| `s.Clear()`, `Array.Clear(a)`, `Array.Clear(a, i, n)` | the same, with `0`, `false` or `null` | the same | the same |
| `s.CopyTo(t)`, `a.CopyTo(b, i)`, `Array.Copy(a, b, n)`, `Array.Copy(a, i, b, j, n)` | `arrayCopy(a, o, b, p, n)` | `b.setRange(p, p + n, a, o)` | `System.arraycopy(a, o, b, p, n)` |

- **None of them allocates in TypeScript.** The runtime's `arrayCopy` copies within one array with `copyWithin` and
  between two with a loop, because `set` of a `subarray` makes a view. Allocation in Dart and Java was not measured.
- **A copy within one array is right where the runs overlap**, as .NET's is: `copyWithin`, `setRange` and
  `System.arraycopy` each copy as memmove does.
- **The output does not check that the target is long enough**, where .NET throws. As with an index, .NET's tests hold
  it.
- **A start or a length given to `Array.Fill`, `Array.Clear` or `Array.Copy` has no side effect**, because the output
  writes it twice, as a slice's argument.

## Numbers

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int` | `number` | `int` | `int` |
| `double` | `number` | `double` | `double` |
| `char` | `number`, a UTF-16 unit | `int` | `char` |
| `a / b` of ints | `Math.trunc(a / b)` | `a ~/ b` | `a / b` |
| `a % b` | `a % b` | `a.remainder(b)` | `a % b` |
| `unchecked(a + b)`, `unchecked(a * b)` | `(a + b) \| 0`, `Math.imul(a, b)` | `(a + b).toSigned(32)` | `a + b` |
| `(int)d` | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `(char)i` | `i & 0xFFFF` | `i & 0xFFFF` | `(char) i` |
| `Math.Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` | `Math.floor`, `Math.ceil` and so on | `floorToDouble`, `ceilToDouble`, `math.sqrt` and so on | `Math.floor`, `Math.ceil` and so on |
| `Math.Sign(i)`, `Math.Sign(d)` | `Math.sign` | `i.sign`, `d.sign.toInt()` | `Integer.signum(i)`, `(int) Math.signum(d)` |
| `double.PositiveInfinity`, `NegativeInfinity`, `NaN` | `Infinity`, `-Infinity`, `NaN` | `double.infinity`, `double.negativeInfinity`, `double.nan` | `Double.POSITIVE_INFINITY`, `Double.NEGATIVE_INFINITY`, `Double.NaN` |
| `double.IsNaN(d)` | `Number.isNaN(d)` | `d.isNaN` | `Double.isNaN(d)` |

- **Int arithmetic wraps to 32 bits only inside `unchecked`.** Outside it the C# does not overflow, and the output is
  plain arithmetic, which is what keeps TypeScript and Dart fast. A library builds with `CheckForOverflowUnderflow`
  outside Release, so an overflow outside `unchecked` throws in its tests. `++` and `--` are not wrapped and stay
  outside `unchecked`.
- **A cast from `double` to `int` is of a value in range.** Out of range and NaN differ between the targets.
- **`Math` is the seven functions whose results IEEE 754 fixes**: `Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` and
  `Sign`. Sine, cosine and powers differ between engines, so they come from transpiled code.
- **`Math.Sign` is of a number that is not NaN.** .NET and Dart throw on NaN, TypeScript gives NaN and Java gives 0.
  TypeScript gives -0 for -0.0, which is 0 as an int.
- **A constant is folded** by Roslyn and written as a literal. An infinity and NaN have no literal, so each target
  writes its own name for them. A value of an enum is a constant, so it is folded too. A private constant is not
  written, because nothing reads it.

## Types, members and statements

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `sealed class`, `static class` | `export class` | `final class`, `abstract final class` | `final class` |
| `ref struct` | a class | a class | a class |
| `partial class` | one class | one class | one class |
| `enum E { A, B = 7 }` | a class of `static readonly` numbers | an `abstract final class` of `static const int` | a `final class` of `static final int` |
| a value of an enum type | `number` | `int` | `int` |
| several constructors | a method each: `new Foo().ofInt(1)` | a named constructor each: `Foo.ofInt(1)` | overloads: `new Foo(1)` |
| `Foo?`, `string?` | `Foo \| null` | `Foo?` | `Foo` |
| `null`, `x == null`, `x is null`, `x is not null` | `null`, `x === null`, `x !== null` | `x == null`, `x != null` | `x == null`, `x != null` |
| a reference C# knows is not null | `x!` | `x!` | `x` |
| `Foo[]`, `new Foo[n]` | `(Foo \| null)[]`, `new Array<Foo \| null>(n).fill(null)` | `List<Foo?>`, `List<Foo?>.filled(n, null)` | `Foo[]`, `new Foo[n]` |
| `static readonly int[] T = [1, 2];` | `new Int32Array([1, 2])` | `Int32List.fromList([1, 2])` | `new int[] {1, 2}` |
| `a == b`, `a != b` of strings | `a === b`, `a !== b` | `a == b`, `a != b` | `java.util.Objects.equals(a, b)` and its negation |
| `delegate` | a function type | a `typedef` | a functional interface |
| a static method as a delegate | `Owner.method` | `Owner.method` | `Owner::method` |
| an instance method as a delegate, `x.M` | `x.m.bind(x)` | `x.m` | `x::m` |
| a lambda | an arrow function | a function literal | a lambda |
| `switch` | an `if` chain | an `if` chain | an `if` chain |
| a switch expression | conditionals | conditionals | conditionals |
| a getter with a body | `get name()` | `get name` | `name()` |
| a method `Name` | `name` | `name` | `name` |
| `[TargetName("other")]` on a type or a member | `other` | `other` | `other` |
| `throw new X("text")` | `throw new Error` | `throw StateError` | `throw new IllegalStateException` |

- **A `ref struct` is one object in the output**, where .NET has none. A copy of it would share that object, so the
  transpiler refuses a copy. Pass it by `ref`.
- **A partial type is one class in every target**, whose members follow the order of its files' paths. Its parts are in
  one unit. A partial method is refused.
- **An enum is of `int`**, and every target holds its values as ints. Its class names the values for code written by
  hand, and code written in C# reads them as folded constants. A cast between an enum and an int writes nothing.
- **A method has no overloads**, because TypeScript and Dart have none.
- **A type with several constructors is made by name** in TypeScript and Dart, which have one constructor each. The name
  is `of` and the name of each parameter's type, such as `ofIntArrayInt` for `(int[] items, int count)`. TypeScript
  makes the object with its field initializers, then calls the constructor's method, which returns `this`, so a field
  that is `readonly` in C# is not in TypeScript. Java keeps C#'s overloads, so when `java` is a target two
  constructors whose parameters are the same types in the output are refused, as `(int)` and `(NodeKind)` are. A
  constructor does not call another with `: this(...)`. When `ts` or `dart` is a target, a constructor's name is not a
  method's.
- **A reference that may be null is typed so in TypeScript and Dart.** Where C#'s flow analysis knows it is not null,
  both write `!`, because Dart does not promote a field after a null check. C# types a `var` local as one that may be
  null, so the output types it so only when a value that may be null is assigned to it. Java's references may all be
  null. `?.` and `??` are not emitted yet.
- **An array of objects holds null in every target until it is written**, as .NET's does. Its elements are typed as
  ones that may be null, so a read of `Foo[]` is asserted with `!`.
- **An array with elements is the initializer of a static readonly field**, and its elements are constants of `int`,
  `double`, `char` or `bool`. Each target makes it once, when the class is loaded.
- **String equality is ordinal**, as C#'s `==` is. Java calls `Objects.equals`, because its `==` compares references.
- **A delegate of an instance method reads its object once**, where C# makes the delegate. TypeScript writes the object
  twice, in `x.m.bind(x)`, so the object has no side effect.
- **A lambda captures `this` only.** Java's lambdas take no local that changes, so a lambda that reads a local or a
  parameter of the method around it is refused. Each target makes a new function each time a lambda runs, as .NET
  does for one that captures `this`. .NET caches a lambda that captures nothing and the targets do not, so code that
  makes one often holds it in a field.
- **A switch is over an `int`, a `char` or an enum.** A case is a constant, constants joined by `or`, or `default`,
  without `when`. The value is read once, into a local unless it is a name. The `break` that ends a section is dropped,
  and another `break` out of the switch is refused. A local of a section is used in that section only, because the
  output scopes it there. An `if` chain costs a comparison per case before the one that matches, where .NET may jump.
- **A switch expression ends with the arm `_`**, which the output takes when no other arm matches. Its value has no
  side effect, because each arm's test reads it again.
- **The statements are** locals, assignments, `if`, `while`, `do`, `for`, `foreach` over a span or an array, `switch`,
  `return`, `break`, `continue`, `throw`, blocks and `unchecked` blocks.
- **Arrays are `int[]`, `double[]`, `char[]` and `bool[]`, and arrays of the sources' classes**, of one dimension,
  made with `new T[n]`.

## Allowed by the rule and not emitted yet

Each of these has a lowering to write here and to emit before code uses it. The transpiler refuses them until then.

- `out` parameters.
- `readonly struct` and `readonly record struct`, as immutable classes with value equality.
- Pattern matching beyond the constants of a switch, `is null` and `is not null`, and a switch over a string.
- String operators other than `==` and `!=`, interpolation and the formatting of numbers.
- `?.` and `??`.
- `List<T>` and `Dictionary<TKey, TValue>`, generics, interfaces and inheritance.
- A lambda that captures a local or a parameter, which Java takes only when it does not change.
- Overloads of a method, by a name per signature, as constructors have.
- A span of structs, static data as a span, and `long`, which Java has and TypeScript and Dart on the web do not.

## Refused

- A static field that changes, which is global mutable state.
- `MemoryMarshal`, `Unsafe`, pointers, and `ref` locals and returns.
- Reflection, `dynamic` and regex.
- A `Math` function outside the seven.
- LINQ: the methods of `System.Linq` and query syntax. The owner decided on 2026-12-14: "we don't need to support linq
  it's out". The sources write loops. The transpiler refuses a call of a member of `System.Linq` and a query
  expression with the rule `linq`.

## What was measured, and what was not

- **The lowerings were picked on allocation**, measured by hand on Node 22 and Dart 3.14 before the transpiler was
  written. A span as three values allocated nothing. A span returned as an object allocated one per call, and as one
  number nothing. A typed array per `stackalloc` allocated and was the slowest form on Node by a wide margin, and the
  arena allocated nothing.
- **The TypeScript the transpiler writes allocates nothing per call**, measured on Node 22 once warm. 200,000 rounds
  of trimming, slicing, hashing, formatting on a `stackalloc` buffer, parsing and a sort of 64 items allocated 3,304
  bytes in all, on two runs in a row. That is under a byte per fifty rounds, so no call allocates.
- **Fills and copies allocate nothing in TypeScript**, measured on Node 22 once warm. A million rounds of `fill` and
  `arrayCopy` on typed arrays and arrays of objects, within one array and between two, ran without a scavenge.
- **Not measured:** times, which need a quiet machine and a budget per target. Allocation in Java. Dart compiled for
  the web, where an int is a double and `toSigned(32)` does not hold for a product.

## Running it

`swim build` writes each target that [swim.json](config.md) lists, with its runtime, under the target's out folder, and
prints the path of each file it wrote. `swim check` writes nothing. When the transpiler refuses a construct, both print
each problem as `file:line: rule: text` and exit with 1, and `swim build` writes nothing. From the repository,
`dotnet run --project src/InauguralSwim.Cli -- build --config <path>` runs it.

`TranspileTests` runs each target and skips one whose tools are missing: a `node` of 22.6 or later, the Dart SDK, and
a JDK on the path or in `JAVA_HOME`. Its units, its Java package `example.swim` and a package name in each target come
from `tests/InauguralSwim.Tests/swim.json`, whose out folders are under `.artifacts/transpile-tests`. It compiles the
Java with `javac -Xlint:all -Werror`. It also builds each package with its own tools, in
`.artifacts/transpile-tests/packages`: `npm install` and `npx tsc`, then a module that imports the built package by
its name; `dart pub get` and `dart analyze --fatal-infos`; and `mvn -q package`. These need npm and Maven too. With
the environment variable `INAUGURALSWIM_REQUIRE_TARGETS` set to `true`, a missing tool fails the test instead. CI sets
it.
