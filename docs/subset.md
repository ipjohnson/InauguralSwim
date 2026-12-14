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
  and each name of the runtime it uses from its feature's file. A file that uses no name of the runtime does not import
  the runtime. A Dart library imports what its parts write, dart:math, dart:typed_data and the runtime's features
  included. A Java file imports the class of each feature it uses and the types of other units, and a type of its own
  unit is in its package.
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

An escape hatch keeps a member in C# and writes something else in the targets. `[Bind(target, template)]` on a method or
a getter writes each call as the target's own expression, with its import, and the member's body runs on .NET only.
[escape-hatches.md](escape-hatches.md) gives each hatch and the rule `binding`.

`src/InauguralSwim/Runtime` is the part of each target beside the units, in features: the empty arrays, the copy of a run
of an array, the copy of a string's UTF-16 units, and the arena that `stackalloc` lowers to, which are written by hand,
and `Math.Clamp`, which is C# of the subset that each target transpiles. Each target writes the
features its units use in the folder `runtime` beside the units' folders, as `runtime/<feature>.ts`,
`runtime/<feature>.dart` and a class of the Java package `<package>.runtime`. [runtime.md](runtime.md) gives the
features and where each target writes them.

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
| `default` | `emptyU16`, `0`, `0` | the same | `ArrayEmpty.EMPTY_U16`, `0`, `0` |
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
| `Math.Clamp(i, lo, hi)`, `Math.Clamp(d, lo, hi)` | `MathClamp.clampIntIntInt`, `MathClamp.clampDoubleDoubleDouble` of the feature `math_clamp` | `i.clamp(lo, hi)`, `MathClamp.clampDoubleDoubleDouble` | `MathClamp.clamp` of the feature `math_clamp` |
| `double.PositiveInfinity`, `NegativeInfinity`, `NaN` | `Infinity`, `-Infinity`, `NaN` | `double.infinity`, `double.negativeInfinity`, `double.nan` | `Double.POSITIVE_INFINITY`, `Double.NEGATIVE_INFINITY`, `Double.NaN` |
| `double.IsNaN(d)` | `Number.isNaN(d)` | `d.isNaN` | `Double.isNaN(d)` |

- **Int arithmetic wraps to 32 bits only inside `unchecked`.** Outside it the C# does not overflow, and the output is
  plain arithmetic, which is what keeps TypeScript and Dart fast. A library builds with `CheckForOverflowUnderflow`
  outside Release, so an overflow outside `unchecked` throws in its tests. `++` and `--` are not wrapped and stay
  outside `unchecked`.
- **A cast from `double` to `int` is of a value in range.** Out of range and NaN differ between the targets.
- **`Math` is the seven functions whose results IEEE 754 fixes**: `Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` and
  `Sign`, of `int` and `double`, and `Clamp`, which only compares. Sine, cosine and powers differ between engines, so
  they come from transpiled code.
- **`Math.Clamp` of `int` and `double` is the feature `math_clamp` of C#**, `src/InauguralSwim/Runtime/csharp/MathClamp.cs`,
  which keeps .NET's results: a NaN value gives NaN, a NaN bound clamps nothing on its side, -0.0 stays -0.0 against a
  bound of 0.0, and a least past the most throws. Dart writes its own `clamp` of `int`, which throws `ArgumentError`
  there. Dart's `clamp` of `double` gives the most for NaN, throws for a NaN least and gives 0.0 for -0.0, so Dart
  writes the feature for `double`. The throw is the target's error of `throw`, as the table of statements gives it, and
  no target can catch it, so the probe does not reach it. `CSharpFeatureTests` holds the feature's throw to .NET's.
- **The seven, `Math.Clamp` and `double.IsNaN` are bindings of the built-in binding file**, `src/InauguralSwim/bindings.json`, which
  ships with the transpiler. The table above is its templates. They are written as any binding is, so a call is in
  brackets inside another expression only when its template is more than one term, as Java's `(int) Math.signum(d)`
  is. An author's binding file replaces the entry of an id, and binds other members of `Math`, as
  [escape-hatches.md](escape-hatches.md#binding-files) gives it.
- **`Math.Sign` is of a number that is not NaN.** .NET and Dart throw on NaN, TypeScript gives NaN and Java gives 0.
  TypeScript gives -0 for -0.0, which is 0 as an int.
- **A constant is folded** by Roslyn and written as a literal. An infinity and NaN have no literal, so each target
  writes its own name for them. A value of an enum is a constant, so it is folded too. A private constant is not
  written, because nothing reads it.

## Types, members and statements

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `sealed class`, `static class` | `export class` | `final class`, `abstract final class` | `final class` |
| `class`, `abstract class`, `interface` | as [Interfaces and inheritance](#interfaces-and-inheritance) gives them | the same | the same |
| `ref struct` | a class | a class | a class |
| `partial class` | one class | one class | one class |
| `enum E { A, B = 7 }` | a class of `static readonly` numbers | an `abstract final class` of `static const int` | a `final class` of `static final int` |
| a value of an enum type | `number` | `int` | `int` |
| several constructors | a method each: `new Foo().ofInt(1)` | a named constructor each: `Foo.ofInt(1)` | overloads: `new Foo(1)` |
| `: this(1)` | `this.ofInt(1);`, the first statement | the called body is `initOfInt`, which both constructors call | `this(1);` |
| `new(1)`, target-typed | as `new Foo(1)` | as `Foo(1)` | as `new Foo(1)` |
| `var f = new Foo(1) { X = 2 };`, `return new() { X = 2 };` | `let f = new Foo(1); f.x = 2;`, a local `t1_new` and `return t1_new;` | the same | the same |
| `int X { get; set; }`, `{ get; init; }`, `{ get; private set; }` | a field `x: number` | a field `int x` | a field `public int x` |
| `int X { get; }` | `readonly x: number`, or `x: number` in a type with several constructors | `late final int x` | `public int x` |
| a property with a getter and a setter with bodies | `get x()`, `set x(value)` | `get x`, `set x(int value)` | `x()`, `setX(int value)` |
| `f.X = 2` of such a property | `f.x = 2` | `f.x = 2` | `f.setX(2)` |
| `void M(int a, int b = 3)`, `M(1)`, `M(a: 1, b: 2)` | `m(1, 3)`, `m(1, 2)` | the same | the same |
| `bool TryGet(out int v)`, `TryGet(out var v)`, `v` | `v: Int32Array`, `let v = new Int32Array(1); tryGet(v)`, `v[0]` | `Int32List v`, `Int32List(1)`, `v[0]` | `int[] v`, `new int[1]`, `v[0]` |
| `out Foo f`, `out _` | `f: (Foo \| null)[]`, a new array of one element | `List<Foo?> f`, the same | `Foo[] f`, the same |
| `Scale(int)`, `Scale(double)` | `scaleInt`, `scaleDouble` | the same | overloads: `scale` |
| `Outer.Inner`, a nested type | `OuterInner`, a file of its own | the same | the same |
| `Foo?`, `string?` | `Foo \| null` | `Foo?` | `Foo` |
| `null`, `x == null`, `x is null`, `x is not null` | `null`, `x === null`, `x !== null` | `x == null`, `x != null` | `x == null`, `x != null` |
| a reference C# knows is not null | `x!` | `x!` | `x` |
| `Foo[]`, `new Foo[n]` | `(Foo \| null)[]`, `new Array<Foo \| null>(n).fill(null)` | `List<Foo?>`, `List<Foo?>.filled(n, null)` | `Foo[]`, `new Foo[n]` |
| `int[] a = [1, x];`, `new[] { 1, x }` | `new Int32Array([1, x])` | `Int32List.fromList([1, x])` | `new int[] {1, x}` |
| `Foo[] a = [f, g];` | `[f, g]` | `<Foo?>[f, g]` | `new Foo[] {f, g}` |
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
- **A method's overloads have a name each** in TypeScript and Dart, which have no overloads: the method's name and the
  name of each parameter's type, such as `scaleIntInt` for `Scale(int value, int by)`. An overload without parameters
  keeps the method's name, and an out parameter's word is `Out` and its type's, such as `OutInt`. When `ts` or `dart` is
  a target, the name of an overload is not another member's in the output, a method's or a field's, an auto-property's
  included, and the rule `overload` refuses it. Java keeps C#'s
  overloads, so when `java` is a target two overloads whose parameters are the same types in the output are refused,
  as `(int)` and `(Side)` are, and as `(int[])` and `(out int)` are. Java picks among the overloads as C# does for the
  types of the subset, because the output writes C#'s conversion of an int to a double. A name costs nothing.
- **A type with several constructors is made by name** in TypeScript and Dart, which have one constructor each. The name
  is `of` and the name of each parameter's type, such as `ofIntArrayInt` for `(int[] items, int count)`. TypeScript
  makes the object with its field initializers, then calls the constructor's method, which returns `this`, so a field
  that is `readonly` in C# is not in TypeScript. Java keeps C#'s overloads, so when `java` is a target two
  constructors whose parameters are the same types in the output are refused, as `(int)` and `(NodeKind)` are. When
  `ts` or `dart` is a target, a constructor's name is not a method's or a field's, an auto-property's included.
- **A constructor may call another with `: this(...)`**, whose arguments the output evaluates first, as C# does.
  Java writes `this(...)`, and TypeScript calls the other constructor's method. A Dart constructor cannot run another's
  body, so the body of a constructor that another calls is a method, `init` and the constructor's name, such as
  `initOfStringInt`, which both constructors call. That costs Dart one call per object. The object is made once and
  its field initializers run once in every target, as in C#. When `dart` is a target, that method's name is not
  another member's in the output, a method's or a field's. A static constructor is refused, and
  [Interfaces and inheritance](#interfaces-and-inheritance) gives `: base(...)`.
- **An auto-property is a field** in every target, named in camel case as a getter is, so `Balance` is `balance`. A
  property with `get` only is `readonly` where a readonly field is. One with `set` or `init` is a field that any code
  may write, because C# has checked who writes it. A static auto-property with a setter is global mutable state and is
  refused with the rule `static-state`. The field's name is not another member's in the output, as a field `balance`
  beside `Balance` would be, and the rule `member` refuses it. It costs nothing.
- **A property with a setter has a body in both accessors.** TypeScript and Dart write an accessor pair, and an
  assignment, a compound assignment and `++` of the property are written as C# has them. Java has no properties, so
  the setter is the method `set` and the property's name. An assignment to the property is then a statement of its own
  or a part of a `for` statement's header, because the method gives no value. When `java` is a target, a compound
  assignment or `++` of such a property, an assignment whose value is read, and a method whose name is the setter's
  are refused with the rule `property`. A getter and a setter are one call each, as in .NET.
- **An object initializer sets members after the constructor runs**, as C# does. The output makes the object into a
  local, then assigns each member with `=` in order, as statements. So the object is the value of a local's
  declaration, of an assignment statement or of a return, and an assignment and a return take a local of their own,
  `t1_new`. C# evaluates an assignment's target before the object, and the output makes the object first, so the
  target is a place no code can move: a local, a parameter, or a field or a property of `this` or of a type. Another
  target, as `items[Next()]` or `box.Inner`, is refused with the rule `initializer`. A nested object initializer, a
  collection initializer, and an object with an initializer anywhere else are refused with that rule too. It costs
  nothing.
- **`new(...)` takes its type from C#**, and is written as `new Foo(...)` is. An object of a class of the sources is
  made in any expression, an argument, a member's target and an instance field's initializer included. A static
  field's value still names no other type of its unit, as the rule `load` holds.
- **A named argument is written in the order of the parameters**, so the output, which has no names, evaluates the
  arguments in C#'s order. A named argument may skip an optional parameter. The value of each optional parameter that a
  call leaves out is written as a literal, as C# compiles it. A default is a constant: a number, a char, a bool, a
  string or null. Named arguments out of order are refused with the rule `call`, and a `params` parameter with the rule
  `member`. It costs nothing.
- **An out parameter is an array of one element**, which the callee writes and the caller reads at index 0. A local
  that a method passes as `out` is that array for its whole life, and `out var v` declares it before the statement
  that holds it: before a loop, for a loop's condition. `out _` passes a new array. The value is an int, a double, a
  char, a bool or an object of a class of the sources, and an out value of another type is refused with the rule
  `out`. An out argument is a local, an out parameter of the method or a discard, and `out var` in a lambda's
  expression, a field's initializer or a constructor's `: this(...)` is refused. **The cost** is one array of one
  element in every target each time such a local is declared and for each discard, where .NET passes a reference. A
  JIT may remove the array when it inlines the call, and that was not measured.
- **A nested type is a type of its own** in every target, named with the names of the types around it joined, as
  `AccountEntry` for `Account.Entry`, in a file of its own. It reads the private members of the types around it, so a
  type with nested types writes its private members as public. Its name is its own in all the units, as every type's
  is.
- **A reference that may be null is typed so in TypeScript and Dart.** Where C#'s flow analysis knows it is not null,
  both write `!`, because Dart does not promote a field after a null check. C# types a `var` local as one that may be
  null, so the output types it so only when a value that may be null is assigned to it. Java's references may all be
  null. `?.` and `??` are not emitted yet.
- **An array of objects holds null in every target until it is written**, as .NET's does. Its elements are typed as
  ones that may be null, so a read of `Foo[]` is asserted with `!`.
- **An array with elements is made in any expression**, of `int`, `double`, `char`, `bool` or a class of the sources.
  A static readonly field's array holds constants of `int`, `double`, `char` or `bool`, and each target makes it once,
  when the class is loaded. **The cost**: TypeScript and Dart make a list of the elements and copy it into the typed
  array, two allocations where .NET and Java make one. An array of objects is one allocation in every target. A spread
  of a collection expression is refused with the rule `expression`.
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
  made with `new T[n]` or with their elements.

## Interfaces and inheritance

A class of the sources may extend a class of the sources and implement interfaces of the sources, and an interface may
extend interfaces. Every target dispatches each instance method by its name, as C#'s virtual members are dispatched,
so the lowering is the target's own classes, interfaces and `super`. It costs nothing more than .NET's virtual call.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `interface IShape : IBase` | `export interface IShape extends IBase` | `abstract interface class IShape implements IBase` | `public interface IShape extends IBase` |
| `int Area();` of an interface, `abstract int Area();` | `area(): number;`, `abstract area(): number;` | `int area();` | `int area();`, `public abstract int area();` |
| `string Name { get; }`, `int Label { get; set; }` of an interface | `readonly name: string;`, `label: number;` | `String get name;`, `int get label;` and `set label(int value);` | `String name();`, `int label();` and `void setLabel(int value);` |
| `abstract class Shape : IShape` | `export abstract class Shape implements IShape` | `abstract base class Shape implements IShape` | `public abstract class Shape implements IShape` |
| `class Rect : Shape` | `export class Rect extends Shape` | `base class Rect extends Shape` | `public class Rect extends Shape` |
| `sealed class Square : Rect` | `export class Square extends Rect` | `final class Square extends Rect` | `public final class Square extends Rect` |
| `virtual`, `override` | a method, `override` | a method, `@override` | a method, `@Override` |
| `: base(a, b)` | `super(a, b);`, the first statement | `: super(a, b)`, the initializer list | `super(a, b);`, the first statement |
| `base.Area()`, `base.Label`, `base.Label = v` | `super.area()`, `super.label`, `super.label = v` | the same | `super.area()`, `super.label()`, `super.setLabel(v)` |
| `x is Circle`, `x is not Circle` | `x instanceof Circle`, `!(x instanceof Circle)` | `x is Circle`, `!(x is Circle)` | `x instanceof Circle`, `!(x instanceof Circle)` |
| `x as Circle` | `x instanceof Circle ? x : null` | `x is Circle ? x as Circle : null` | `x instanceof Circle ? (Circle) x : null` |
| `x is Circle c`, `x is not Circle c` | `let c: Circle \| null = null;` before the statement, `(c = x as Circle) !== null` or `=== null` | the same | the same |
| `(Circle)x` | `x as Circle` | `x as Circle` | `(Circle) x` |
| `(Shape)circle`, to a type it derives from | `circle` | the same | the same |

- **A constructor calls its base's as C# does.** One without `: base(...)` calls the base's constructor that C# picks,
  with the defaults of its optional parameters, so TypeScript writes `super()`. Dart writes no `super()` without
  arguments, which it calls itself. **The order differs** where C# runs a derived class's field initializers before the
  base's constructor: TypeScript and Java run them after it, and Dart before it, as C# does. So a constructor of a class
  that is not sealed calls no virtual, abstract or overriding member of `this`, whose override could read a field before
  its initializer ran, and the rule `member` refuses such a call. A method the constructor calls is not followed.
- **A member of a derived type does not take the name of its base's or its interfaces' members** in the output, unless
  it overrides or implements it, because every target looks a member up by its name. A field of a derived type would be
  its base's in TypeScript and Dart, a private member's included, and a method that hides another would override it.
  The rule `member` refuses them, `new` included. A method of the same name and other parameters is an overload.
- **An overload in a hierarchy is named for the hierarchy** in TypeScript and Dart: when the classes and interfaces
  joined by extending and implementing declare a method's name with more than one list of parameters, each of them names
  it by its parameters, so an override of `Fit(int)` is `fitInt` as the method it overrides is.
- **A property that overrides or implements another has bodies**, a getter over a field. An auto-property is a field,
  which Java's interface or base class does not call as its getter, so the rule `member` refuses a virtual or
  overriding auto-property and one that implements an interface's property. An override declares the accessors of the
  property it overrides, because a TypeScript class that declares one accessor of a pair has no other.
- **A type with several constructors neither extends a class of the sources nor is extended by one** when `ts` or
  `dart` is a target. They make such an object by one constructor and call another by name, which a base's or a derived
  type's constructor does not call, and the rule `overload` refuses it.
- **`as` and a pattern write their operand twice**, so it has no side effect. A pattern's local is declared before the
  statement that holds the test, as a local of `out var` is, so a pattern with a local is in a statement of a member's
  body and not in a lambda's expression or a field's initializer. A local the member never reads is not declared, and
  the test is `is`.
- **A cast is checked in Dart and Java and not in TypeScript.** `(Circle)x` of an object that is not a `Circle` throws in
  .NET, Dart and Java, and TypeScript goes on with the object. As with an index, .NET's tests hold it. A cast of null
  gives null in every target, because the output casts to a type that may be null where the operand may be.
- **TypeScript erases an interface**, so when `ts` is a target `x is I`, `x as I` and a pattern of an interface are
  refused with the rule `expression`. A cast to an interface writes nothing there.
- **A base class does not name a class that extends it** when `ts` is a target, directly or through the types it names,
  because TypeScript runs a module's imports before the module: the derived class's module would run while its base is
  not defined. The rule `load` refuses it. A type named in an interface or a delegate only is imported as a type and
  counts for nothing.
- **What stays refused**, with the rule `member`: a default body or a static member of an interface, `static abstract`
  included; an explicit interface implementation, because a type has one member of a name in the output; and an
  `abstract override`. With the rule `type`: a base class or an interface of .NET, such as `Exception` or
  `IComparable<T>`, a native one, a generic one of a type argument that Java boxes, as [Generics](#generics) gives,
  and an interface of a ref struct. A member that a call through its
  base or its interface reaches takes no `[TargetName]`, with the rule `target-name`, is not `[DotNetOnly]`, with the
  rule `dotnet-only`, and has no binding, with the rule `binding`. A pattern other than null, a type and a type with a
  local, such as a property pattern, is refused with the rule `expression`.

## Generics

A class, an interface, a method and a delegate of the sources may be generic. Every target has generics of its own, so a
type parameter is a type parameter in each, and the output writes each type argument that C# gives or infers.
`Func`, `Action`, `Predicate` and `Comparison` of .NET are each target's own function types.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `class Box<T> : IHolder<T>` | `export class Box<T> implements IHolder<T>` | `base class Box<T> implements IHolder<T>` | `public class Box<T> implements IHolder<T>` |
| `interface IHolder<T>` | `export interface IHolder<T>` | `abstract interface class IHolder<T>` | `public interface IHolder<T>` |
| `delegate R Mapper<T, R>(T value)` | `export type Mapper<T, R> = (value: T) => R;` | `typedef Mapper<T, R> = R Function(T value);` | `public interface Mapper<T, R> { R invoke(T value); }` |
| `T Pick<T>(T a, T b)` | `pick<T>(a: T, b: T): T` | `T pick<T>(T a, T b)` | `public <T> T pick(T a, T b)` |
| `where T : IShape` | `<T extends IShape>` | the same | the same |
| `where T : class`, `where T : notnull` | nothing | nothing | nothing |
| `new Box<int>(1)`, `Box<Shape>` | `new Box<number>(1)`, `Box<Shape>` | `Box<int>(1)`, `Box<Shape>` | `new Box<Integer>(1)`, `Box<Shape>` |
| `Generics.Pick(true, 1, 2)` | `Generics.pick<number>(true, 1, 2)` | `Generics.pick<int>(true, 1, 2)` | `Generics.<Integer>pick(true, 1, 2)` |
| `default` of a `T : class` | `null` | the same | the same |
| `Func<R>`, `Func<A, R>`, `Func<A, B, R>` | `() => R`, `(arg0: A) => R`, `(arg0: A, arg1: B) => R` | `R Function()`, `R Function(A)`, `R Function(A, B)` | `java.util.function.Supplier<R>`, `Function<A, R>`, `BiFunction<A, B, R>` |
| `Action`, `Action<A>`, `Action<A, B>` | `() => void` and so on | `void Function()` and so on | `Runnable`, `java.util.function.Consumer<A>`, `BiConsumer<A, B>` |
| `Predicate<T>`, `Comparison<T>` | `(arg0: T) => boolean`, `(arg0: T, arg1: T) => number` | `bool Function(T)`, `int Function(T, T)` | `java.util.function.Predicate<T>`, `java.util.Comparator<T>` |
| `f(x)` of a delegate of .NET | `f(x)` | `f(x)` | `f.get()`, `f.apply(x)`, `f.run()`, `f.accept(x)`, `f.test(x)` or `f.compare(a, b)` |
| a lambda of a generic delegate, `(a, b) => a - b` | `(a: number, b: number): number => a - b` | `(int a, int b) => a - b` | `(a, b) -> ((int) a) - ((int) b)` |

- **Java boxes int, double, char and bool as type arguments.** Java has no type argument of a primitive type, so
  `Box<int>` is `Box<Integer>`, `Func<int, int>` is `Function<Integer, Integer>`, a `char` is a `Character` and a
  `bool` a `Boolean`. A lambda of a generic delegate takes the boxes, so Java writes its parameters without types.
  **The cost** is Java's: each int outside -128 to 127, each double and each char above 127 that is stored, passed or
  returned where C# declares a type parameter is an allocation, and each read of one reads the box. Allocation in Java
  was not measured. TypeScript holds a number as it does elsewhere. Dart's VM may box an int where a type parameter is,
  which was not measured either.
- **An array of primitives stays unboxed.** `int[]`, `double[]`, `char[]` and `bool[]` are the arrays of
  [Types, members and statements](#types-members-and-statements) in generic code too, and an array is a type argument
  as it is, as `Box<int[]>` is `Box<int[]>` in Java.
- **Java reads a boxed value as its value.** Where C# reads an int, a double, a char or a bool from a type parameter's
  place, Java writes a cast, as `(int) box.value()`: what a generic method, a member of a generic type or a generic
  delegate gives, a field of a generic type, and a parameter of a lambda of a generic delegate. Java's `==` compares
  two boxes by their references, so without the cast `Pick(true, 1000, 5) == Pick(false, 5, 1000)` would be false there.
  The cast unboxes once, as Java's arithmetic on the box would. A value that no statement reads takes no cast.
- **Each type argument is written**, on each created object and each call of a generic method, as C# gives or infers
  it, so no target infers another. It costs nothing.
- **A constraint is `class`, `notnull` or one interface of the sources**, alone or with each other. The interface is the
  bound in every target. `class` and `notnull` write nothing. `class` lets `default` be null and `T?` hold null. Dart
  gives a type parameter one bound, so two interfaces are refused. `struct`, `unmanaged`, `new()`,
  `allows ref struct`, a class, a type parameter and an interface of .NET as a constraint are refused with the rule
  `type`.
- **A base class or an interface of the sources may be generic**, with type arguments that are not int, double, char,
  bool or an enum. Java would box those, and a member that implements or overrides one would take an `Integer` where C#
  takes an `int`. So `class ShapeBox : Box<Shape>` and `class Reader<T> : IReader<T>` are in the subset, and
  `class Ints : IHolder<int>` is refused with the rule `type`. An override of a member that a generic base declares with
  a type parameter keeps that member's name where TypeScript and Dart name overloads.
- **A generic type has no static member** but a constant, because C# has one for each type argument and the targets
  have one. The rule `member` refuses it. A type nested in a generic type is refused with the rule `type`, because the
  output writes it as a type of its own, outside the type parameters it reads.
- **`Func` and `Action` take at most two parameters**, as the interfaces of `java.util.function` do. A delegate of the
  sources takes more. A delegate of .NET other than the four is refused with the rule `type`.
- **Java erases type arguments**, so when `java` is a target two overloads whose parameters differ only by their type
  arguments, as `(Box<int>)` and `(Box<string>)`, or by a type parameter and its constraint, are refused with the rule
  `overload`.
- **What does not port is refused.** With the rule `expression`: `new T()`, because TypeScript and Java erase the type
  argument it would make; `default` of a type parameter that is not constrained to `class`, which is the zero of that
  erased type argument; `==` and `!=` of two values of a type parameter, which compare references in C# and a string's
  characters in TypeScript and Dart, so a value of a type parameter is compared with null only; a generic method as a
  delegate, where a lambda that calls it is in the subset; and a type test, `as` or a cast of a type parameter or of a
  generic type. With the rule `type`: `in` and `out` on a type parameter, and a conversion that C# makes by variance, as
  of `Func<Tin>` to `Func<Box>`, because Java's generics have no variance; an array of a type parameter or of a generic
  type, which Java cannot make; and a generic ref struct. With the rule `member`: a static member reached through a type
  parameter, as `T.Size()`.

## Allowed by the rule and not emitted yet

Each of these has a lowering to write here and to emit before code uses it. The transpiler refuses them until then.

- `readonly struct` and `readonly record struct`, as immutable classes with value equality.
- Pattern matching beyond the constants of a switch, `is null`, `is not null` and the type patterns of
  [Interfaces and inheritance](#interfaces-and-inheritance), and a switch over a string.
- String operators other than `==` and `!=`, interpolation and the formatting of numbers.
- `?.` and `??`.
- `List<T>` and `Dictionary<TKey, TValue>`.
- A lambda that captures a local or a parameter, which Java takes only when it does not change.
- An out value of a string, a struct or an array.
- A span of structs, static data as a span, and `long`, which Java has and TypeScript and Dart on the web do not.

## Refused

- A static field that changes, which is global mutable state.
- `MemoryMarshal`, `Unsafe`, pointers, and `ref` locals and returns.
- A `ref` parameter of a type that is not a ref struct, a `params` parameter and a static constructor, with the rule
  `member`.
- Reflection, `dynamic` and regex.
- A `Math` function outside the seven and `Clamp`. A binding file may bind one to each target's own, and a member with a binding
  may call one on .NET and the target's own in each target, as [escape-hatches.md](escape-hatches.md) gives it.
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
