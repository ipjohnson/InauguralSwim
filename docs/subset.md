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
  `Queue<int>`, is refused with the rule `type` at its line, and one line holds one refusal of a type. A `var` local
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
- **A unit compiles on its own**, as a project does, over the units it uses and with their internal members, as
  [config.md](config.md#units) gives. A type of a unit it does not use is not seen, and the rule `csharp` refuses it.
- **A unit takes types only from the units it uses**, and two units do not use each other. The transpiler refuses
  a type of a unit that it reaches only through another, and a cycle, with the rule `unit`.
- **A type's name is its own within its unit.** The output has no namespaces, so the transpiler refuses two types of
  one name in a unit with the rule `type`, even in two namespaces, and a type named as the class of a feature of C#
  that the units use. Two units may each declare a type of one name, because each unit is a module, a library and a
  package of its own.
- **A type of another unit is written qualified where its unit sees two types of its name**: when the unit declares a
  type of the name, or another unit it uses does. TypeScript imports it under an alias of its unit's name, `$` and its
  name, as `import { PathData as layout$PathData } from '../layout/PathData.ts';`. Dart imports its unit's library with
  the prefix of its unit's name and `$`, as `import 'layout.dart' as layout$;`, and writes `layout$.PathData`. Java
  writes its full name, `swim.layout.PathData`, and does not import it. No name of C# holds `$`, so no local hides the
  alias or the prefix. A type of a name that the unit sees once is written by its name. Where a method's overloads or
  a tuple's class are named by their types, as [Types, members and statements](#types-members-and-statements) and
  [Tuples](#tuples) give, such a type's word is its unit's name and its own, as `LayoutPathData`. A tuple's class is
  named in the unit that holds it.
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
  static fields are made. The transpiler refuses such a value with the rule `load`, once for each type of its unit it
  names, at the first mention. A constant is folded, so it is not a reference.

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
of an array, the copy of a string's UTF-16 units, a string of a run of chars, the arena that `stackalloc` lowers to,
TypeScript's `StringBuilder`, the exceptions of TypeScript and Dart, the helpers of lists, dictionaries and sets, and
`double.Parse` and `double.TryParse`, which are written by hand, and `Math.Clamp`, `Math.Round`, `Math.Truncate`,
`Math.ScaleB`, `Math.FusedMultiplyAdd`, `CompareTo`, the ASCII tests of a char, `string.CompareOrdinal`, `Trim`, `Split`,
`string.Join`, `int.Parse`, `int.TryParse`, `uint.Parse`, `uint.TryParse`, `TryFormat` and `ToString` of a format of
an integer, `BitOperations.PopCount`, `double.IsInteger`, `double.Equals`, `Convert.FromBase64String`, `Array.Sort`,
`Array.IndexOf`, `Array.BinarySearch`, the reads of `BinaryPrimitives` and the members of `List<T>` of `list_members`, which are C# of the subset that each
target transpiles. Each target writes the
features its units use in the folder `runtime` beside the units' folders, as `runtime/<feature>.ts`,
`runtime/<feature>.dart` and a class of the Java package `<package>.runtime`. [runtime.md](runtime.md) gives the
features and where each target writes them.

## Spans

A span is three values in the output: its array, its offset into the array and its length. No target allocates for
one. Its element is `char`, `int`, `sbyte`, `byte`, `short`, `ushort`, `double`, `long`, `bool`, `string`, a class, an
interface or a struct of the sources, a nullable struct of the sources, a tuple, a type parameter, a list, a dictionary or
a set, or another type that the subset lowers and that is not a number or a nullable one, as `ReadOnlyMemory<char>`. Its
array is the array the target writes for that element, as [Types, members and statements](#types-members-and-statements)
gives arrays, and an element that has no array of its own there, as a tuple or a type parameter, is held as an array of
its type is. A span of a nullable struct is the array of the struct, whose elements may be null already.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ReadOnlySpan<char> s`, `Span<char> s` | `s_a: Uint16Array`, `s_o`, `s_n` | `Uint16List s_a`, `s_o`, `s_n` | `char[] s_a`, `s_o`, `s_n` |
| `Span<int>`, `Span<double>` | `Int32Array`, `Float64Array` | `Int32List`, `Float64List` | `int[]`, `double[]` |
| `Span<byte>`, `Span<sbyte>`, `Span<short>`, `Span<ushort>` | `Int32Array` | `Int32List` | `int[]` |
| `Span<long>` | `BigInt64Array` | `List<int>` | `long[]` |
| `Span<bool>`, `Span<string>`, `Span<Foo>` of a class, an interface or a struct | `boolean[]`, `(string \| null)[]`, `(Foo \| null)[]` | `List<bool>`, `List<String?>`, `List<Foo?>` | `boolean[]`, `String[]`, `Foo[]` |
| `Span<(string Word, int Kind)>`, `Span<T>`, `Span<List<int>>` | `([string, number] \| null)[]`, `(T \| null)[]`, `(number[] \| null)[]` | `List<(String, int)?>`, `List<T?>`, `List<List<int>?>` | `SamplesTupleStringInt[]`, `T[]`, `java.util.List<Integer>[]` |
| `s[i]` | `s_a[s_o + i]` | the same | the same |
| `s.Length`, `s.IsEmpty` | `s_n`, `s_n === 0` | `s_n`, `s_n == 0` | the same |
| `s.Slice(a)`, `s[a..]` | `s_a`, `s_o + a`, `s_n - a` | the same | the same |
| `s.Slice(a, n)`, `s[a..b]` | `s_a`, `s_o + a`, `n` or `b - a` | the same | the same |
| an array as a span | the array, `0`, its length | the same | the same |
| `Sum(Make())`, an array that is not a name | `let t1_a = make();` before the statement, then `t1_a`, `0`, `t1_a.length` | the same | the same |
| `a.AsSpan(i)`, `a.AsSpan(i, n)` of an array | `a`, `i`, `a.length - i` or `n` | the same | the same |
| `end < 0 ? s : s[..end]` | `s_a`, `s_o`, `(end < 0) ? s_n : end` | the same | the same |
| `c ? Rest(s) : s` | `let t4_a; let t5_o; let t6_n; if (c) { let t1_p = rest(s_a, s_o, s_n); ... } else { ... }` before the statement, then `t4_a`, `t5_o`, `t6_n` | the same | `char[] t4_a; int t5_o; int t6_n; if (c) { ... }`, then the same |
| `k switch { 0 => s, _ => s[1..] }` | `s_a`, `(k === 0) ? s_o : s_o + 1`, `(k === 0) ? s_n : s_n - 1` | the same, with `==` | the same, with `==` |
| `k switch { 0 => Rest(s), _ => s }` | `let t4_a; let t5_o; let t6_n; if (k === 0) { ... } else { ... }` before the statement, then `t4_a`, `t5_o`, `t6_n` | the same | the same, as above |
| `(ReadOnlySpan<char>)s[..n]`, a cast of a span, an array or a string to a span | the span of the operand | the same | the same |
| `Count(text)`, `text.AsSpan(i, n)` of a string | `chars(text)`, `0`, `text.length`, sliced as above | the same | `text.toCharArray()`, `0`, `text.length()` |
| `default` | `emptyU16`, `0`, `0` | the same | `ArrayEmpty.EMPTY_U16`, `0`, `0` |
| `default` of a span of `long` | `emptyI64` | `const <int>[]` | `ArrayEmpty.EMPTY_I64` |
| `default` of a span of `bool`, `string` or `Foo` | `emptyList` | `const <bool>[]`, `const <String?>[]`, `const <Foo?>[]` | `new boolean[0]`, `new String[0]`, `new Foo[0]` |
| `default` of a span of a tuple or of `T` | `emptyList` | `List<(String, int)?>.empty()`, `List<T?>.empty()` | `new SamplesTupleStringInt[0]`, `GenericArray.<T>of(Object.class, 0)` |
| `ReadOnlySpan<int>.Empty` | as `default` | the same | the same |
| `foreach (var c in s)` | a `for` over an index | the same | the same |
| `Span<int> s = [a, b];`, `(ReadOnlySpan<int>)[a, b]`, `Count([a, b])` | `new Int32Array([a, b])`, `0`, `2` | `Int32List.fromList([a, b])`, `0`, `2` | `new int[] {a, b}`, `0`, `2` |
| `ReadOnlySpan<int> s = [.. values, 100];` | `let t1_a = Int32Array.from([...values, 100]);` before the statement, then `t1_a`, `0`, `t1_a.length` | the array of the spread as [Lists](#lists) gives it, the same | the same |
| `Count("abc")` of a constant string | `chars("abc")`, `0`, `3` | the same | `"abc".toCharArray()`, `0`, `3` |
| `Write("<a"u8)` | `new Int32Array([60, 97])`, `0`, `2` | `Int32List.fromList([60, 97])`, `0`, `2` | `new int[] {60, 97}`, `0`, `2` |
| `ReadOnlySpan<char> s;` | `s_a = emptyU16`, `0`, `0` | the same | `ArrayEmpty.EMPTY_U16`, `0`, `0` |

- **A collection expression of a span is a new array of its elements**, as C# makes a new run of them. Its length is
  the number of elements, so the output writes the array once. One with a spread is the array that a collection
  expression of the span's element type with the spread makes, read into a local before its statement under the rule of
  an array that is not a name, because its length is the array's. Where no local can be read before the statement, as in
  a loop's condition, it is refused with the rule `span`.
- **A UTF-8 string literal, `"<a"u8`, is a new array of its UTF-8 bytes**, which the transpiler encodes, as a collection
  expression of those bytes is. **The cost:** the output makes the array each time the literal is evaluated, where .NET
  reads it from the assembly's data. That was not measured.
- **A span local without an initializer is the empty span** until it is assigned, which C# does before any read.
- **A span parameter is three parameters**, and a span field of a `ref struct` is three fields.
- **A span is assigned in a statement of its own, or as the body of a member that returns nothing**, as
  `private Lexer(ReadOnlySpan<char> source) => _source = source;`. The new offset and length are read into locals
  before the three parts are written, because the value may be a slice of the target. An assignment inside another
  expression is refused with the rule `span`.
- **A span field's initializer is an assignment in each constructor of its `ref struct` that calls no other**, as
  `private readonly ReadOnlySpan<char> _text = text;` of a primary constructor's parameter, where the initializers of a
  struct with constructors run. C# gives a struct with a field initializer a constructor.
- **TypeScript writes no value it never reads**, as `tsc` with `noUnusedParameters` and `noUnusedLocals` asks. A
  parameter that a method's body never names, such as the length of a span it only indexes, is written `_s_n`. A local
  that the body never names is not declared, and its value is evaluated as a statement when it may do something.
- **The argument of a slice with a side effect is read into a local before its statement**, as
  `int t1_s = write(buffer_a, buffer_o, buffer_n, 42);` for `buffer[..Write(buffer, 42)]`, because the output writes it
  twice. That is where a binding's values are read, as below for an array that is not a name. Elsewhere it is refused
  with the rule `span`.
- **An array that becomes a span and is not a name is read into a local before its statement**, because the output
  writes it twice. That is where a binding's values are read, as [Strings](#strings) gives: the statement evaluates
  the array once, and what it evaluates before the array has no side effect. On the right of `&&` or `||` and in a
  branch of `?:`, the operator is written as statements before its statement, as that section gives, so the array is
  made only when C# makes it. Elsewhere, as in a loop's condition, it is refused with the rule `span`.
- **A span of a conditional is a conditional of each part.** Where neither branch reads values into locals before the
  statement, each of the array, the offset and the length is a conditional of the test, and a part that both branches
  share, as the array of `s` and `s[..end]`, is written once. A test with a side effect is read into a bool local before
  the statement, because each part writes it. Where a branch reads values into locals, as a call that returns a span
  does, three locals are declared before the statement and an `if` assigns them from the branch C# takes, after that
  branch's own locals. Where neither can be read before the statement, as in a loop's condition, such a test or branch
  is refused with the rule `span`. `stackalloc` in a branch is a new array, as
  [stackalloc](#stackalloc) gives. A method may return a conditional of slices of the one span it returns a slice of.
- **A span of a switch expression is a span of each arm**, as a conditional's is of each branch. Where no arm reads
  values into locals and no `when` has a side effect, each part is a conditional of the arms' tests, and a part that the
  arms share is written once. Otherwise three locals are declared before the statement, and an `if` chain of the arms'
  tests assigns them from the arm C# takes, after that arm's own locals. Where neither can be read before the
  statement, as in a loop's condition, the switch expression is refused with the rule `span`. Its value has no side
  effect and it ends with `_`, as any switch expression does.
- **A cast to a span is the span of its operand**, of a span, an array or a string, as `(ReadOnlySpan<char>)buffer[..n]`.
- **An element of a span of objects is typed as one that may be null**, as an element of an array of objects is, and a
  read is asserted with `!`. A read of a span of a nullable struct is not asserted. `foreach` over a span of tuples,
  `foreach (var keyword in keywords)`, reads each element into a local and declares a local of each of its elements, as
  `foreach` over a list of tuples does. `default` of such a span is an empty array that no write may change: frozen in
  TypeScript and const in Dart. Java makes a new empty array, because it has no array of a class to share.
- **A span of a struct holds the objects of the array**, as an array of a struct does. An element of a struct that is
  not readonly is copied where C# copies it, as [Records and structs](#records-and-structs) gives.
- **The output does not check an index against the span's length.** An index past the span's end and inside its array
  reads the neighbour, where .NET throws. .NET's tests hold the bounds.

### A span that a method returns

A method, a local function, a getter or an indexer that returns a span returns one number: the offset times 2^26, plus
the length. It is a `number` in TypeScript, an `int` in Dart and a `long` in Java, and nothing is allocated. The caller
takes the array from what it passed.

- **The returned span is a slice of one span parameter, of one span field of `this`, or of one array field of `this`**,
  as `public Span<int> Low => _values.AsSpan(_size, _size);`. The transpiler finds which by following each `return`,
  and refuses a method that returns one of two. The caller reads the array field after the call, so a method that
  assigns the field a new array first, as one that grows it, returns a slice of the new one. A slice of what a member of
  `this` returns, as `this[i][1..]`, is a slice of that member's span. A field of another object, as
  `_list.AsSpan()` of a field `_list`, is refused with the rule `span-return`.
- **A local function returns a slice of one of its span parameters**, as
  `static ReadOnlySpan<char> Number(ReadOnlySpan<char> s, int at) => s[at..End(s, at)];`. The caller takes the array
  from its argument. One that returns a slice of a field is refused with the rule `span-return`, because Java writes the
  local function as a method of the class, and a static one reads no field of `this`.
- **An indexer that returns a span is a getter of its indexes**, `getItem(i)`, which returns the number, as
  `public ReadOnlySpan<char> this[int i] => _chars.AsSpan(_starts[i], _lengths[i]);`. It has no setter, or it is refused
  with the rule `member`.
- **A call that returns a span is the whole right side of a declaration, an assignment or a return, or a statement.**
  Anywhere else, as `Rest(text).Length` or an argument `Count(Rest(text))`, the output reads it into locals before
  its statement: `let t1_p = rest(text_a, text_o, text_n);`, its array, `t1_o` and `t1_n`. It is read there under the
  rule of an array that is not a name, which also takes it on the right of `&&` or `||`, in a branch of `?:`, on the
  right of a `??=` statement, in an arm of a switch expression, in a hole of an interpolated string after holes without a
  side effect, and after an argument or an object that is `AsSpan` or `Trim` of a name or a call that returns a span, as
  `new Parser(text.AsSpan(), tokens.AsSpan())` and `text.TrimStart().StartsWith(Header(), ...)`.
- **An element of a span that a call returns, where no local can be read before the statement**, as in a loop's condition
  or step, `t.Lim[i]`, is the field's array at the call's offset plus the index: `t._values[Math.floor(t.lim / 2^26) + i]`.
  The output reads the field before the call, so the call returns a slice of a field of `this`, it is a getter or a
  method that assigns nothing and calls nothing but `AsSpan` and `Slice`, and its object has no side effect. Elsewhere,
  and for `^n`, the call is refused with the rule `span-return`.
- **A length stays under 2^26 units and an offset under 2^27**, so the number stays under 2^53, which a double holds.

### Static data as a span

`private static ReadOnlySpan<double> Table => [0.5, -0.25];` is the C# idiom for a table of constants in the assembly.
A static property that returns a `ReadOnlySpan` of ints, bytes, shorts, ushorts, longs, doubles, chars or bools, whose body is a collection
expression of constants, is a static readonly array of its name in the output, which each target makes once, when the
class is loaded, as a static readonly field's array. `private static ReadOnlySpan<char> Stops => " -";` of a constant
string is the array of its chars, `chars(" -")` or `" -".toCharArray()`. `Table[i]`, `Table.Length` and `foreach` read the array, so a
read of the table may be anywhere a span may be. Another static property that returns a span is a getter, as above,
and a method that returns a slice of such a table is refused with the rule `span-return`.

### A string as a span

A string becomes a span by a copy of its UTF-16 units, `chars(text)` or `toCharArray()`. This is the one place a
target allocates where .NET does not. `ReadOnlySpan<char> s = text;` makes the copy once in a local's declaration, and
a parser makes it once for its source.

- **A string is a span anywhere a span is**: an argument, `AsSpan()`, `AsSpan(i)` and `AsSpan(i, n)`, a slice and the
  receiver of a call of `MemoryExtensions`. A constant, a name or a field is copied where the span is, and its length is
  the string's. Another string, as `Count(Make())`, is copied into a local before its statement, under the rule of an
  array that is not a name, and elsewhere it is refused with the rule `span`.
- **A string that may be null is the empty span**, as in .NET: the copy is of `text ?? ""`.
- **`AsSpan()` of a type of the sources is its own method**, which returns a span as [a span that a method
  returns](#a-span-that-a-method-returns) gives.

### ReadOnlyMemory of chars

`ReadOnlyMemory<char>` is the readonly struct `CharMemory` of the feature `char_memory`, C# of the subset, which every
target transpiles. A field or a collection holds it past its statement, where a span cannot be. It holds a copy of the
run's chars, because the output's span of chars is an array, and its length.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `text.AsMemory()`, `text.AsMemory(i)`, `text.AsMemory(i, n)` | `new CharMemory().ofString(text)`, `ofStringInt`, `ofStringIntInt` | `CharMemory.ofString(text)` and the same | `new CharMemory(text)` and the same |
| `m.Length`, `m.IsEmpty`, `m.ToString()`, `ReadOnlyMemory<char>.Empty` | `m.length`, `m.isEmpty`, `m.toUtf16String()`, `CharMemory.empty` | the same | `m.length()`, `m.isEmpty()`, `m.toUtf16String()`, `CharMemory.empty()` |
| `m.Span` | the getter that returns the packed span, with the array `m.Chars` | the same | the same |
| `default` | `new CharMemory().of()`, the constructor without parameters, whose array is empty | `CharMemory.of()` | `new CharMemory()` |

- **Each constructor is `AsMemory` of a string and throws where it throws**, and a string that is null is the empty
  memory, as in .NET. `CSharpFeatureTests` holds each member to .NET's.
- **`AsMemory` takes an int start and length in order and without names**, and another call, as one of an `Index` or a
  `Range`, is refused with the rule `call`. `AsMemory` of an array makes a `Memory<T>`, which is refused with the rule `type`, and so is any other
  `Memory<T>` or `ReadOnlyMemory<T>`.
- **The cost:** `AsMemory` copies the run's chars, where .NET shares the string.

`Samples/SpanElements.cs` holds spans of tuples, of a type parameter, of a nullable struct and of lists in parameters,
`params`, locals assigned later and fields that constructors set, stackalloc of longs and tuples and in a branch, a
spread into a span, `ReadOnlySpan<int>.Empty`, and memories of chars in a list and in a span, and its probe
`SpanElements.Probe` holds every target to .NET's result.

### MemoryExtensions of a span of chars

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s.StartsWith(v)`, `s.EndsWith(v)`, of a span or a char | `CharSpan.startsWithCharSpanCharSpan(a, o, n, b, p, m)` of the feature `char_span`, C# | the same | `CharSpan.startsWith(a, o, n, b, p, m)` |
| `s.SequenceEqual(v)`, `s.Equals(v, StringComparison.Ordinal)` | `CharSpan.sequenceEqual(...)` | the same | the same |
| `s.Equals(v, StringComparison.OrdinalIgnoreCase)` | `CharSpan.sequenceEqualIgnoreCase(a, o, n, b, p, m)` | the same | the same |
| `s.StartsWith(v, StringComparison.OrdinalIgnoreCase)`, `s.EndsWith(v, ...)` | `CharSpan.startsWithIgnoreCase(a, o, n, b, p, m)`, `CharSpan.endsWithIgnoreCase(...)` | the same | the same |
| `s.IndexOf(v, StringComparison.OrdinalIgnoreCase)`, `s.LastIndexOf(v, ...)`, `s.Contains(v, ...)` | `CharSpan.indexOfIgnoreCase(a, o, n, b, p, m)`, `CharSpan.lastIndexOfIgnoreCase(...)`, `CharSpan.containsIgnoreCase(...)` | the same | the same |
| `s.IndexOf(v)` of a span, `s.LastIndexOf(v)`, `s.Contains(v)` of a span or a char, `s.Count(v)` | `CharSpan.indexOfCharSpanCharSpan(...)` | the same | `CharSpan.indexOf(...)` |
| `s.IndexOfAny(...)`, `s.IndexOfAnyExcept(...)`, `s.ContainsAny(...)`, `s.ContainsAnyExcept(...)` of one to three chars or a span | `CharSpan.indexOfAnyCharSpanCharChar(a, o, n, x, y)` | the same | `CharSpan.indexOfAny(a, o, n, x, y)` |
| `s.LastIndexOfAny(...)` of one to three chars or a span | `CharSpan.lastIndexOfAnyCharSpanCharChar(a, o, n, x, y)` | the same | `CharSpan.lastIndexOfAny(a, o, n, x, y)` |
| `s.IndexOfAnyInRange(lo, hi)`, `IndexOfAnyExceptInRange`, `LastIndexOfAnyInRange`, `LastIndexOfAnyExceptInRange`, `ContainsAnyInRange`, `ContainsAnyExceptInRange` | `CharSpan.indexOfAnyInRange(a, o, n, lo, hi)` | the same | the same |
| `s.IsWhiteSpace()` | `CharSpan.isWhiteSpace(a, o, n)` | the same | the same |
| `s.Reverse();` of a `Span<char>` | `CharSpan.reverse(a, o, n);` | the same | the same |
| `s.TryWrite(CultureInfo.InvariantCulture, $"L_{x}", out var w)`, `s.TryWrite($"L_{x}", out var w)` | `CharSpan.tryWrite(a, o, n, `` `L_${x}` ``, w)` | `CharSpan.tryWrite(a, o, n, "L_${x}", w)` | `CharSpan.tryWrite(a, o, n, "L_" + x, w)` |
| `s.Overlaps(t, out var d)`, `s.Overlaps(t)` | `CharSpan.overlapsCharArrayIntIntCharArrayIntIntOutInt(a, o, n, b, p, m, d)` | the same | `CharSpan.overlaps(a, o, n, b, p, m, d)` |
| `var t = s.Trim();`, `TrimStart`, `TrimEnd`, of white space, a char or a span of chars | `let t1_p = CharSpan.trimCharSpan(a, o, n);` before the statement, then `a`, `t1_o`, `t1_n` | the same | `long t1_p = CharSpan.trim(a, o, n);`, then the same |

- **Each member calls the method of the feature `char_span` of its name**, of the same parameters, and `Equals` calls
  `SequenceEqual`. A span of another element and an `IEqualityComparer` have no lowering, and are refused with the
  rule `call`. A `SearchValues<char>` calls the feature `search_values`, as [SearchValues of
  chars](#searchvalues-of-chars) gives. `IndexOf` of one char calls `span_index_of`, as
  [Sort, IndexOf, Resize, Clone and Empty](#sort-indexof-resize-clone-and-empty) gives.
- **A `StringComparison` is `Ordinal` or `OrdinalIgnoreCase`.** `OrdinalIgnoreCase` calls the method whose name ends
  with `IgnoreCase`, which compares each char by `char.ToUpperInvariant`, except U+017F, which .NET keeps, and a
  surrogate pair by its code point's upper case. Another comparison is refused with the rule `culture`.
- **`Trim` returns a slice of its span** as a method of the sources does, so the call is read into locals before its
  statement. Where it cannot be, as in a loop's condition, it is refused with the rule `span-return`. A span that is a copy
  of a string is read into a local first, so the trimmed span and its slice view one copy. `Trim` of no chars trims
  white space, as in .NET.
- **An empty value is found at the start by `IndexOf` and at the end by `LastIndexOf`**, and `Count` of it is 0, as in
  .NET.
- **A range is tested as .NET tests it**, by the 16-bit difference of a char from the low against the high's, so a
  range whose high is below its low wraps past U+FFFF. `IsWhiteSpace` of an empty span is true.
- **`TryWrite` writes the text of its interpolated string**, which is made as [Strings](#strings) makes one, so a hole
  is a string, a char, an int, a bool or a span of chars. Its `IFormatProvider` is `CultureInfo.InvariantCulture`, and
  another is refused with the rule `culture`. When the text fits, it is copied to the start of the span, and the out
  value is its length. When it does not, the call gives false and 0 and writes nothing, where .NET may leave the part
  that fitted in the span. .NET does not promise that part, so a caller reads the span only after a true.
- **`Overlaps` compares the two spans' arrays by reference** and their runs, and gives where the second starts from the
  start of the first, as .NET does. A string as a span is a copy that the output makes where the span is, which
  overlaps no other span, so a span that is a string, `AsSpan` of one or a slice of one is refused with the rule `span`.
  Two span locals made from one string are two copies in the output, which do not overlap where .NET's do.
- **`AsMemory` of an array is refused with the rule `type`.** It makes a `Memory<T>`, which a field or a collection
  holds past its statement, and the output's span is the array, offset and length of a local, a parameter or a field of
  a ref struct. The sources hold the array with the offset and the length. `AsMemory` of a string is
  [ReadOnlyMemory of chars](#readonlymemory-of-chars).

`Samples/SpanSearch.cs` passes strings as spans and calls each row, and its probe `SpanSearch.Probe` holds every target
to .NET's result. `Samples/SpanReturns.cs` calls the rows of ranges, `LastIndexOfAny`, `IsWhiteSpace`, `Reverse`,
`TryWrite` and `Overlaps`, and its probe `SpanReturns.Probe` holds every target to .NET's result. `CSharpFeatureTests`
holds `char_span` to `MemoryExtensions` on .NET.

### SearchValues of chars

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `SearchValues<char>` | `SearchValues` of the feature `search_values`, C# | the same | the same |
| `SearchValues.Create("0123456789")`, `SearchValues.Create(['\n', '\r'])` | `new SearchValues(chars("0123456789"), 0, 10)` | `SearchValues(chars("0123456789"), 0, 10)` | `new SearchValues("0123456789".toCharArray(), 0, 10)` |
| `SearchValues.Create(Escaped("&<"))`, of a string with a side effect | `SearchValues.ofText(Escaped("&<"))` | the same | the same |
| `values.Contains(c)` | `values.contains(c)` | the same | the same |
| `s.IndexOfAny(values)`, `s.IndexOfAnyExcept(values)`, `s.LastIndexOfAny(values)`, `s.LastIndexOfAnyExcept(values)`, `s.ContainsAny(values)`, `s.ContainsAnyExcept(values)` | `SearchValues.indexOfAny(a, o, n, values)` | the same | the same |

- **`SearchValues.Create` copies the chars of its span** into a table of the 128 ASCII chars and a list of the others,
  which `Contains` reads. A set of chars to search for is short, so the list is searched in order. It is made where C#
  makes it, as a static readonly field's value is made once. A string with a side effect, as a call's, is passed whole
  to the feature's `OfText`, which makes the set of its chars, so a static field's value may be such a call, where its
  chars cannot be read into a local first.
- **Each member of `MemoryExtensions` calls the static method of the feature of its name**, of the span and the set,
  and gives .NET's index or bool.
- **A `SearchValues` of another element, as of bytes or strings, has no lowering**, and is refused with the rule `type`,
  and `SearchValues.Create` of another value with the rule `call`.

`Samples/SpanChoices.cs` searches spans with `SearchValues`, one of them made of a call's string in a static field, and slices them in conditionals, and its probe
`SpanChoices.Probe` holds every target to .NET's result. `CSharpFeatureTests` holds `search_values` to
`SearchValues<char>` on .NET.

### stackalloc

`Span<char> buffer = stackalloc char[11];` is the initializer of a span local, and it lives to the end of its block.
Its element is `char`, `int` or `double` for the arena below. It gives one length and no initializer, and one with an
initializer is refused with the rule `span`.

- **Another stackalloc is a new array of zeroed elements**, read into a local before its statement under the rule of an
  array that is not a name: one of another element, as `stackalloc long[4]` or `stackalloc (double, double)[n]`, and one
  that is not the whole initializer of a span local, as `n <= 8 ? stackalloc char[8] : new char[n]` or an argument
  `new Lexer(text, stackalloc int[8])`. `let t1_a: BigInt64Array = new BigInt64Array(4);`, `List<int>.filled(4, 0)` and
  `new long[4]`. An element of a struct is its zero, as `new S[n]` makes it, and an element of a tuple is null until it is
  written, as an element of a new array of tuples is. Where no local can be read before the statement, as in a loop's
  condition, it is refused with the rule `span`. **The cost:** the output allocates where .NET takes the stack.

- **TypeScript and Dart** take a zeroed run from an arena of the runtime, `stackArena` and `stack`, and give it back in a
  `finally`. A call allocates nothing. C# does not let such a span leave its method, which is what makes the arena
  safe. A run that does not fit starts a longer array, and the runs handed out before stay in the old one.
- **Java** writes `new char[n]`. The arena would be shared between threads there, and the JVM allocates a short-lived
  array cheaply.

### Fill, Clear and CopyTo

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s.Fill(v)`, `Array.Fill(a, v)`, `Array.Fill(a, v, i, n)` | `a.fill(v, o, o + n)` | `a.fillRange(o, o + n, v)` | `java.util.Arrays.fill(a, o, o + n, v)` |
| `s.Clear()`, `Array.Clear(a)`, `Array.Clear(a, i, n)` | the same, with `0`, `0n`, `false` or `null` | the same, with `0`, `false` or `null` | the same, with `0`, `0L`, `false` or `null` |
| `s.CopyTo(t)`, `a.CopyTo(b, i)`, `Array.Copy(a, b, n)`, `Array.Copy(a, i, b, j, n)` | `arrayCopy(a, o, b, p, n)` | `b.setRange(p, p + n, a, o)` | `System.arraycopy(a, o, b, p, n)` |
| `s.TryCopyTo(t)` of int, double or char | `SpanTryCopyTo.tryCopyToCharSpanCharSpan(a, o, n, b, p, m)` of the feature `span_try_copy_to`, C# | the same | `SpanTryCopyTo.tryCopyTo(a, o, n, b, p, m)` |

- **None of them allocates in TypeScript.** The runtime's `arrayCopy` copies within one array with `copyWithin` and
  between two with a loop, because `set` of a `subarray` makes a view. Allocation in Dart and Java was not measured.
- **A copy within one array is right where the runs overlap**, as .NET's is: `copyWithin`, `setRange` and
  `System.arraycopy` each copy as memmove does.
- **`TryCopyTo` copies the whole source or nothing**, and gives whether it copied, as .NET does. The feature
  `span_try_copy_to` compares the lengths and copies as `CopyTo` does, so it allocates nothing either.
- **`CopyTo` and `Copy` do not check that the target is long enough**, where .NET throws. As with an index, .NET's tests hold
  it.
- **A start or a length given to `Array.Fill`, `Array.Clear` or `Array.Copy` has no side effect**, because the output
  writes it twice, as a slice's argument.

### BinaryPrimitives

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `BinaryPrimitives.ReadInt16LittleEndian(s)`, `ReadInt16BigEndian(s)` | `BinaryPrimitives.readInt16LittleEndian(a, o, n)` of the feature `binary_primitives`, C# | the same | the same |
| `BinaryPrimitives.ReadUInt16LittleEndian(s)`, `ReadUInt16BigEndian(s)` | `BinaryPrimitives.readUInt16LittleEndian(a, o, n)` | the same | the same |
| `BinaryPrimitives.ReadUInt32LittleEndian(s)`, `ReadUInt32BigEndian(s)` | `BinaryPrimitives.readUInt32LittleEndian(a, o, n)` | the same | the same |

- **A read of `BinaryPrimitives` is a call of the feature `binary_primitives`** with the span of bytes, a slice, an
  array as a span or a table of constant bytes, as any span is passed. It reads the first two or four bytes, in the byte
  order of its name, and gives a short, a ushort or a uint as [Numbers](#numbers) holds them. A span shorter than the
  value throws `ArgumentOutOfRangeException`, which is thrown as `ArgumentException`, as .NET's does. Its other members,
  the reads of other types, the writes and `ReverseEndianness`, are refused with the rule `call`. `CSharpFeatureTests`
  holds each read to .NET's at each offset of random bytes and of the edges of each value. **The cost** is a call and
  the shifts of two or four bytes, where .NET reads them at once. That was not measured.

`Samples/Shorts.cs` reads each of these at each offset of a table of constant bytes, of an array, of a slice and of a
span field of a ref struct, and catches the throw of a span too short. Its probe `Shorts.Probe` gives .NET's results in
every target.

### Sort, IndexOf, Resize, Clone and Empty

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Array.Sort(a)`, `Array.Sort(a, i, n)`, `s.Sort()` of int or double | `ArraySort.sortIntSpan(a, o, n)` of the feature `array_sort`, C# | the same | `ArraySort.sort(a, o, n)` |
| `Array.IndexOf(a, v)`, `Array.IndexOf(a, v, i)`, `Array.IndexOf(a, v, i, n)` | `ArrayIndexOf.indexOfIntArrayInt(a, v)` of the feature `array_index_of`, C# | the same | `ArrayIndexOf.indexOf(a, v)` |
| `Array.BinarySearch(a, v)`, `Array.BinarySearch(a, i, n, v)`, `Array.BinarySearch(names, name, StringComparer.Ordinal)` | `ArrayBinarySearch.binarySearchIntArrayInt(a, v)` of the feature `array_binary_search`, C# | the same | `ArrayBinarySearch.binarySearch(a, v)` |
| `s.IndexOf(v)` of a span of int, byte, sbyte, short, ushort, double, char or string | `SpanIndexOf.indexOfCharSpanChar(a, o, n, v)` of the feature `span_index_of`, C# | the same | `SpanIndexOf.indexOf(a, o, n, v)` |
| `s.Contains(v)` of a span of the same elements except char | `SpanIndexOf.indexOfStringSpanString(a, o, n, v) >= 0` | the same | `SpanIndexOf.indexOf(a, o, n, v) >= 0` |
| `s.StartsWith(t)`, `s.EndsWith(t)`, `s.SequenceEqual(t)` of spans of int, byte, sbyte, short or ushort | `SpanSequence.startsWith(a, o, n, b, p, m)` of the feature `span_sequence`, C# | the same | the same |
| `Array.Resize(ref a, n)` | `if (a.length !== n) { let t = new Int32Array(n); arrayCopy(a, 0, t, 0, ...); a = t; }` | the same, with `setRange` | the same, with `System.arraycopy` |
| `(int[])a.Clone()` | `a.slice()` | `a.sublist(0)` | `a.clone()` |
| `s.ToArray()` of a span | `a.slice(o, o + n)` | `a.sublist(o, o + n)` | `java.util.Arrays.copyOfRange(a, o, o + n)` |
| `Array.Empty<int>()`, `Array.Empty<Foo>()` | `emptyI32`, `new Array<Foo \| null>(0).fill(null)` | `emptyI32`, `List<Foo?>.filled(0, null)` | `ArrayEmpty.EMPTY_I32`, `new Foo[0]` |

- **`Sort` gives .NET's order**, because the feature `array_sort` is a port of .NET's introsort, which is not stable.
  Of doubles, .NET moves each NaN to the front first, and where -0.0 and 0.0 fall is its introsort's, which no target's
  own sort gives. It sorts ints and doubles by their order. A comparer, a `Comparison`, a second array of items and an
  array of another type are refused with the rule `call`. `CSharpFeatureTests` holds it to .NET's order bit for bit.
- **`IndexOf` finds an int, a double, a char or a string** by its type's `Equals`, so NaN finds NaN and 0.0 finds -0.0.
  `IndexOf` of a span is `MemoryExtensions.IndexOf` of one value, which gives the index in the span, and finds an int,
  a double, a char or a string the same way. `Contains` of a span is whether that index is 0 or more. A span of byte,
  sbyte, short or ushort is an array of ints in every target, so it calls the method of ints. A span of chars to find in
  a span of chars, and `Contains` of a char, call `char_span`, as
  [MemoryExtensions of a span of chars](#memoryextensions-of-a-span-of-chars) gives, and of another element they have
  no lowering and are refused with the rule `call`.
- **`StartsWith`, `EndsWith` and `SequenceEqual` of spans of int, byte, sbyte, short or ushort** call the feature
  `span_sequence`, which compares each element by its value, as .NET does. Of chars they call `char_span`. A span of
  another element and a comparer are refused with the rule `call`.
  A start or a count outside the array throws `ArgumentOutOfRangeException` as .NET's does. An array of another type is
  refused with the rule `call`, because .NET calls an object's `Equals`.
- **`BinarySearch` gives .NET's index**, because the feature `array_binary_search` halves the range in .NET's steps:
  the index of an element equal to the value, which of a run of equal elements is the one .NET finds, or the bitwise
  complement of the index of the first element greater than it. It searches an array of `int`, `short`, `ushort`
  or `char` by their order, whole or a run of it, and an array of strings with `StringComparer.Ordinal`, which
  orders null first. A start or a length below 0 throws `ArgumentOutOfRangeException`, and a run past the end
  `ArgumentException`, as .NET's do. Strings without a comparer are ordered by the current culture, so they are refused
  with the rule `call`, as are another comparer, an array of another type and `BinarySearch` of a list or a span.
  `CSharpFeatureTests` holds it to .NET's index for random sorted arrays and every run.
- **`Resize` is a statement of its own, of a local, a parameter, or a field of this, of a type, of a local or of a
  parameter**, which the output reads more than once. It throws `ArgumentOutOfRangeException` for a negative size, makes a new array of null when C#'s
  flow says the array may be null, and makes a new array and copies the first elements only when the length differs, so
  an array of the size stays the same object, as in .NET. A size that is not a name is read into a local first.
- **`Clone` of an array is the operand of a cast to the array's own type**, as `(int[])a.Clone()`, and copies the
  elements once. Another use is refused with the rule `call`.
- **`ToArray` of a span is a new array of its run**, of the array the target writes for its element, as .NET's is.
  `ToArray` of a span of a struct that is not readonly is refused with the rule `struct-copy`, because the new array
  would share each struct with the span's array.
- **`Array.Empty` of an int, a double or a char is the runtime's one empty array**, so two of them are one object, as
  in .NET. Of another type it is a new array of no elements.

`Samples/FrameworkCalls.cs` calls each row of these tables but `ToArray`, and the members of `Math`, `double`, `char`
and `string.CompareOrdinal` above. The probe `TranspileProbe.ProbeCalls` holds every target to .NET's bits of each.
`Samples/ByteBuffers.cs` calls `ToArray` of a span of bytes and of a slice, and its probe `ByteBuffers.Probe` gives
.NET's results in every target.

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
| `Math.Min(a, b)`, `Math.Max(a, b)` of a short, a ushort, a byte, an sbyte or a uint | `Math.min(a, b)`, `Math.max(a, b)` | `math.min(a, b)`, `math.max(a, b)` | `Math.min(a, b)` of a short to an sbyte, and `MathMinMax.min` of the feature `math_min_max`, C#, of a uint |
| `Math.Min(a, b)`, `Math.Max(a, b)` of longs | `MathMinMax.minLongLong` of the feature `math_min_max`, C# | `math.min(a, b)` | `Math.min(a, b)` |
| `Math.Sign(i)`, `Math.Sign(d)` | `Math.sign` | `i.sign`, `d.sign.toInt()` | `Integer.signum(i)`, `(int) Math.signum(d)` |
| `Math.Clamp(i, lo, hi)`, `Math.Clamp(d, lo, hi)` | `MathClamp.clampIntIntInt`, `MathClamp.clampDoubleDoubleDouble` of the feature `math_clamp` | `i.clamp(lo, hi)`, `MathClamp.clampDoubleDoubleDouble` | `MathClamp.clamp` of the feature `math_clamp` |
| `double.PositiveInfinity`, `NegativeInfinity`, `NaN` | `Infinity`, `-Infinity`, `NaN` | `double.infinity`, `double.negativeInfinity`, `double.nan` | `Double.POSITIVE_INFINITY`, `Double.NEGATIVE_INFINITY`, `Double.NaN` |
| `double.IsNaN(d)` | `Number.isNaN(d)` | `d.isNaN` | `Double.isNaN(d)` |
| `double.IsFinite(d)`, `IsInfinity(d)` | `Number.isFinite(d)`, `Math.abs(d) === Infinity` | `d.isFinite`, `d.isInfinite` | `Double.isFinite(d)`, `Double.isInfinite(d)` |
| `double.IsPositiveInfinity(d)`, `IsNegativeInfinity(d)` | `d === Infinity`, `d === -Infinity` | `d == double.infinity`, `d == double.negativeInfinity` | `d == Double.POSITIVE_INFINITY`, `d == Double.NEGATIVE_INFINITY` |
| `Math.Round(d)` | `MathRound.round` of the feature `math_round`, C# | the same | `Math.rint(d)` |
| `Math.Round(d, n)`, `Math.Round(d, mode)`, `Math.Round(d, n, mode)` | `MathRound` of the feature `math_round`, C#: `Round(d, n)`, `RoundIn(d, 0, 1)` and `RoundIn(d, n, 1)` of `MidpointRounding.AwayFromZero`, whose value is 1 | the same | the same |
| `BitOperations.PopCount(u)` | `BitCount.PopCount` of the feature `bit_count`, C# | the same | the same |
| `double.IsInteger(d)`, `d.Equals(e)` | `DoubleTests.IsInteger(d)`, `DoubleTests.Equals(d, e)` of the feature `double_tests`, C# | the same | the same |
| `Math.Truncate(d)` | `Math.trunc(d)` | `d.truncateToDouble()` | `MathTruncate.truncate` of the feature `math_truncate`, C# |
| `Math.ScaleB(d, n)` | `MathScaleB.scaleB` of the feature `math_scale_b`, C# | the same | `Math.scalb(d, n)` |
| `Math.FusedMultiplyAdd(x, y, z)` | `MathFusedMultiplyAdd.fusedMultiplyAdd` of the feature `math_fused_multiply_add`, C# | the same | `Math.fma(x, y, z)` |
| `i.CompareTo(j)` of ints | `NumberCompare.compareToIntInt` of the feature `number_compare`, C# | `i.compareTo(j)` | `Integer.compare(i, j)` |
| `d.CompareTo(e)` of doubles | `NumberCompare.compareToDoubleDouble` of the feature `number_compare`, C# | the same | `NumberCompare.compareTo` |
| `s.CompareTo(t)` of shorts or of ushorts | `s - t` | the same | the same |
| `char.IsAscii(c)`, `IsAsciiDigit(c)`, `IsAsciiHexDigit(c)`, `IsAsciiLetter(c)`, `IsAsciiLetterLower(c)`, `IsAsciiLetterUpper(c)`, `IsAsciiLetterOrDigit(c)` | `CharIsAscii` of the feature `char_is_ascii`, C# | the same | the same |
| `char.IsWhiteSpace(c)` | `CharIsWhiteSpace` of the feature `char_is_white_space`, C# | the same | the same |
| `char.IsLetter(c)`, `IsLetterOrDigit(c)`, `IsLower(c)`, `IsControl(c)`, `IsPunctuation(c)`, `IsSymbol(c)` | `CharCategory` of the feature `char_category`, C# | the same | the same |
| `char.GetUnicodeCategory(c)`, `CharUnicodeInfo.GetUnicodeCategory(c)`, `CharUnicodeInfo.GetUnicodeCategory(codePoint)` | `CharCategory.getUnicodeCategoryChar`, `getUnicodeCategoryInt` of the feature `char_category`, an int | the same | `CharCategory.getUnicodeCategory`, an int |
| `char.IsSurrogate(c)`, `IsHighSurrogate(c)`, `IsLowSurrogate(c)`, `ConvertToUtf32(high, low)`, `ConvertFromUtf32(codePoint)` | `CharSurrogate` of the feature `char_surrogate`, C# | the same | the same |
| `BitConverter.DoubleToInt64Bits(d)`, `Int64BitsToDouble(l)` | `doubleToInt64Bits(d)`, `int64BitsToDouble(l)` of the feature `bit_converter` | the same | `Double.doubleToRawLongBits(d)`, `Double.longBitsToDouble(l)` |
| `long`, `5L` | `bigint`, `5n` | `int`, `5` | `long`, `5L` |
| `uint`, `5u` | `number`, `5` | `int`, `5` | `int` of the same bits, `5` |
| `unchecked(a * b)` of longs | `BigInt.asIntN(64, a * b)` | `a * b` | `a * b` |
| `a << n`, `a >> n` of a long | `BigInt.asIntN(64, a << BigInt(n & 63))`, `a >> BigInt(n & 63)` | `a << (n & 63)`, `a >> (n & 63)` | `a << n`, `a >> n` |
| `a / b`, `a % b` of longs | `a / b`, `a % b` | `a ~/ b`, `a.remainder(b)` | `a / b`, `a % b` |
| `unchecked(a * b)`, `unchecked(a + b)` of uints | `Math.imul(a, b) >>> 0`, `(a + b) >>> 0` | `(a * b).toUnsigned(32)` | `a * b`, `a + b` |
| `a & b`, `a << n`, `a >> n`, `~a` of uints | `(a & b) >>> 0`, `(a << n) >>> 0`, `a >>> n`, `~a >>> 0` | `a & b`, `(a << (n & 31)).toUnsigned(32)`, `a >> (n & 31)`, `(~a).toUnsigned(32)` | `a & b`, `a << n`, `a >>> n`, `~a` |
| `a / b`, `a % b`, `a < b` of uints | `Math.trunc(a / b)`, `a % b`, `a < b` | `a ~/ b`, `a.remainder(b)`, `a < b` | `Integer.divideUnsigned(a, b)`, `Integer.remainderUnsigned(a, b)`, `Integer.compareUnsigned(a, b) < 0` |
| an int as a long, `(int)l` | `BigInt(i)`, `Number(BigInt.asIntN(32, l))` | `i`, `l.toSigned(32)` | `(long) i`, `(int) l` |
| a uint as a long, `(uint)i`, `(int)u` | `BigInt(u)`, `i >>> 0`, `u \| 0` | `u`, `i.toUnsigned(32)`, `u.toSigned(32)` | `Integer.toUnsignedLong(u)`, `i`, `u` |
| `sbyte`, `new sbyte[n]` | `number`, `new Int32Array(n)` | `int`, `Int32List(n)` | `int`, `new int[n]` |
| `(sbyte)i`, `(sbyte)l`, `(sbyte)u` | `i << 24 >> 24` | `i.toSigned(8)` | `(int) (byte) i` |
| `s++`, `s += i` of an sbyte | `s = (s + 1) << 24 >> 24` | `s = (s + 1).toSigned(8)` | `s = (int) (byte) (s + 1)` |
| `byte`, `new byte[n]` | `number`, `new Int32Array(n)` | `int`, `Int32List(n)` | `int`, `new int[n]` |
| `(byte)i`, `(byte)l`, `(byte)u`, `(byte)c` | `i & 0xFF` | `i & 0xFF` | `i & 0xFF` |
| `(byte)d` of a double from 0 to 255 | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `b++`, `b += i` of a byte | `b = (b + 1) & 0xFF` | the same | the same |
| `e++`, `e += i` of an enum of byte | `e = (e + 1) & 0xFF` | the same | the same |
| `short`, `ushort`, `new short[n]`, `new ushort[n]` | `number`, `new Int32Array(n)` | `int`, `Int32List(n)` | `int`, `new int[n]` |
| `(short)i`, `(short)l`, `(short)u`, `(short)c` | `i << 16 >> 16` | `i.toSigned(16)` | `(int) (short) i` |
| `(ushort)i`, `(ushort)l`, `(ushort)u`, `(ushort)c` | `i & 0xFFFF` | the same | the same |
| `(short)d`, `(ushort)d` of a double in range | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `(short)b`, `(ushort)b`, `(int)s` of a value the type holds | `b` | the same | the same |
| `s++`, `s += i` of a short, `u++`, `u += i` of a ushort | `s = (s + 1) << 16 >> 16`, `u = (u + 1) & 0xFFFF` | `s = (s + 1).toSigned(16)`, `u = (u + 1) & 0xFFFF` | `s = (int) (short) (s + 1)`, `u = (u + 1) & 0xFFFF` |
| a long as a double, `(long)d` | `Number(l)`, `BigInt(Math.trunc(d))` | `l.toDouble()`, `d.toInt()` | `(double) l`, `(long) d` |

- **Int arithmetic wraps to 32 bits only inside `unchecked`.** Outside it the C# does not overflow, and the output is
  plain arithmetic, which is what keeps TypeScript and Dart fast. A library builds with `CheckForOverflowUnderflow`
  outside Release, so an overflow outside `unchecked` throws in its tests. `++` and `--` are not wrapped and stay
  outside `unchecked`.
- **An `sbyte` is an int that every conversion to sbyte wraps to 8 bits**, as C# does outside `checked`: a cast from an
  int, a char, a uint or a long, `++`, `--` and a compound assignment. An `sbyte[]` is an array of ints. Every value an
  sbyte holds is in -128 to 127, so a value read of one needs nothing more. `++` and `--` of an sbyte are an assignment
  of the wrapped value, so a postfix one whose value is read, a cast from a double, and a target with a side effect are
  refused with the rule `expression`. A checked cast throws in .NET where the targets wrap, as int arithmetic outside
  `unchecked` does not overflow. **The cost** is a shift pair or a call of `toSigned` at each conversion, and an
  `sbyte[]` takes four bytes for each element, where .NET takes one.
- **A `byte` is an int that every conversion to byte wraps to 0 to 255** with `& 0xFF`, as an sbyte is wrapped: a cast
  from an int, a char, a uint or a long, `++`, `--` and a compound assignment, of a local, a field or an element. A
  `byte[]` and a span of bytes are an array of ints, so a read of an element needs nothing more, and Java's own signed
  `byte` is not used. Arithmetic of bytes is int arithmetic, as C# computes it. A default value of a byte parameter and
  a constant of byte are folded. A byte is a key of a dictionary and a part of a string, as an int is. The rules of an
  sbyte's steps above hold for a byte. A cast from a double is of a value in range, as a cast from a double to an int
  is, and truncates it without a wrap. **The cost** is an `& 0xFF` at each conversion, and a `byte[]` takes
  four bytes for each element, where .NET takes one. That was not measured.
- **A `short` and a `ushort` are ints that every conversion to them wraps to 16 bits**, a short with a shift pair, a
  call of `toSigned(16)` or Java's `(short)`, and a ushort with `& 0xFFFF`, as a byte is wrapped: a cast from an int, a
  char, a uint or a long, `++`, `--` and a compound assignment, of a local, a field or an element. A cast from a type
  whose values the cast's type holds, as a byte to a short, writes nothing. Their arrays, spans, lists, tuples, keys,
  parts of a string, constants and default values are an int's, and the rules of a byte's steps and casts from a double
  above hold for them. Java's own `short` is not used. `CompareTo` of two shorts or two ushorts is their difference, as
  .NET gives it, and not -1, 0 or 1. **The cost** is a wrap at each conversion, and an array takes four bytes for each
  element, where .NET takes two. That was not measured.
- **A cast from `double` to `int` is of a value in range.** Out of range and NaN differ between the targets.
- **`Math` is the functions whose results IEEE 754 fixes**: `Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` and
  `Sign`, of `int` and `double`, `Min` and `Max` of the other integers but `ulong`, which only compare, `Clamp`, and
  `Round`, `Truncate`, `ScaleB` and `FusedMultiplyAdd` of `double`, each rounded once. `Sin`, `Cos`, `Tan`, `Asin`,
  `Acos`, `Atan`, `Atan2`, their hyperbolic forms, `Exp`, `Log`, `Log2`, `Log10`, `Pow` and `Cbrt` give results that
  differ between engines. They are refused with the rule `call` and a text that points to a port of the function
  written in the subset, as SplashTheMusical's `JsMath` is. An author who takes each engine's bits binds one in a binding file.
- **`Math.Round` of a double rounds a tie to even** and keeps the sign of a zero, as .NET does. TypeScript's
  `Math.round` and Dart's `roundToDouble` round a tie away from even, so they write the feature `math_round` of C#. Java's
  `Math.rint` is .NET's.
- **`Math.Round` with a number of digits or a `MidpointRounding` is .NET's**: a value under 10^16 is multiplied by
  10^digits, rounded in the mode and divided again, each step rounded once, and `AwayFromZero` truncates the sum of the
  value and the double below 0.5 of its sign, as .NET computes it. So `Math.Round(2.675, 2, MidpointRounding.AwayFromZero)`
  is 2.67, as in .NET, because the product is below 267.5. A count of digits outside 0 to 15 throws
  `ArgumentOutOfRangeException`, which a catch of `ArgumentException` catches. Every target writes the feature
  `math_round`, Java too. The mode is a constant, and a mode that is not is refused with the rule `call`, as
  `Math.Round` of a decimal is. `CSharpFeatureTests` holds the feature to .NET's bits for each count of digits and each
  mode.
- **`BitOperations.PopCount` of a uint, `double.IsInteger` and `Equals` of two doubles are features of C#**, bindings of
  the built-in binding file. A double equals another as `==` gives, and NaN equals NaN, as .NET's `Equals` gives.
  TypeScript's `Object.is` and Java's `Double.equals` tell -0.0 from 0.0, so they are not used.
- **`Math.Truncate` is each target's own**, and Java, which has none, writes the feature `math_truncate`.
- **`Math.ScaleB` multiplies by 2^n and rounds once**, also below the least normal double. The feature `math_scale_b` is a
  port of musl's `scalbn`, which .NET's is, and Java's `Math.scalb` is specified to give the same.
- **`Math.FusedMultiplyAdd` rounds x times y plus z once.** Java has `Math.fma`. TypeScript and Dart have none, so the
  feature `math_fused_multiply_add` computes the sum exactly in longs, after musl's `fma`, and rounds it once.
  **The cost:** a call does about fifty operations on longs, which are bigints in TypeScript, as a long costs there. It
  was not timed. `CSharpFeatureTests` holds it to .NET's bits over 500,000 triples.
- **`CompareTo` of an int or a double gives -1, 0 or 1**, as .NET does. Of a double it orders NaN first, equal to NaN,
  and -0.0 equal to 0.0, where Java's and Dart's compares of doubles put NaN last and -0.0 before 0.0, so every target
  writes the feature `number_compare`. Of an int, Dart's and Java's own give -1, 0 or 1.
- **`double.IsFinite`, `IsInfinity`, `IsPositiveInfinity` and `IsNegativeInfinity` are each target's own.** The
  ASCII tests of a char are the feature `char_is_ascii` in every target, whose own tests take a string or more than
  ASCII.
- **`Math.Clamp` of `int` and `double` is the feature `math_clamp` of C#**, `src/InauguralSwim/Runtime/csharp/MathClamp.cs`,
  which keeps .NET's results: a NaN value gives NaN, a NaN bound clamps nothing on its side, -0.0 stays -0.0 against a
  bound of 0.0, and a least past the most throws. Dart writes its own `clamp` of `int`, which throws `ArgumentError`
  there. Dart's `clamp` of `double` gives the most for NaN, throws for a NaN least and gives 0.0 for -0.0, so Dart
  writes the feature for `double`. The throw is `ArgumentException` as [Exceptions](#exceptions) gives it, Dart's
  `ArgumentError` included, so a catch of `ArgumentException` catches it in every target, as the probe holds.
  `CSharpFeatureTests` holds the feature's throw to .NET's.
- **These members of `Math`, `double` and `char`, and `CompareTo`, are bindings of the built-in binding file**,
  `src/InauguralSwim/bindings.json`, which ships with the transpiler. The table above is its templates. They are written as any binding is, so a call is in
  brackets inside another expression only when its template is more than one term, as Java's `(int) Math.signum(d)`
  is. An author's binding file replaces the entry of an id, and binds other members of `Math`, as
  [escape-hatches.md](escape-hatches.md#binding-files) gives it.
- **`char.IsWhiteSpace` is .NET's**, the chars of Unicode's White_Space, which no target's own test is: TypeScript's
  and Dart's take U+FEFF, and Java's `Character.isWhitespace` leaves U+00A0 and takes U+001C to U+001F. So every target
  writes the feature `char_is_white_space`. `CSharpFeatureTests` holds it to .NET's for each UTF-16 unit.
- **The tests of a char's Unicode category are .NET's**, by a table of the category of each code point of .NET 10's
  `CharUnicodeInfo`, which follows Unicode 16.0. `IsLetter` is a category of letter, `IsLetterOrDigit` one of letter
  or `DecimalDigitNumber`, `IsLower` `LowercaseLetter`, `IsControl` `Control`, `IsPunctuation` one of punctuation and
  `IsSymbol` one of symbol, as .NET gives them for every UTF-16 unit. No target's own test is .NET's: Java's
  `Character.getType` follows the Unicode of its JDK and has other numbers, and TypeScript's `\p{L}` follows the
  Unicode of the engine's ICU, so every target writes the feature `char_category`. A `UnicodeCategory` is an int, as
  any enum is, and its values are folded, so `switch`, `is` and `==` of one are of ints.
  `CharUnicodeInfo.GetUnicodeCategory` of an int that is not a code point throws `ArgumentOutOfRangeException`, which
  is thrown as `ArgumentException`. `tools/GenerateCharCategories.cs` writes the table,
  `src/InauguralSwim/Runtime/csharp/CharCategory.Table.cs`, from the .NET it runs on, and `CSharpFeatureTests` holds the
  feature to .NET for every UTF-16 unit and every code point. **The cost:** the table is a string of 4,605 UTF-16
  units, each a run of one category, written as about 26 KB of escapes in each target's file. The class reads it once
  when it is loaded into an array of 4,605 ints and one of 256 for Latin-1. A char of Latin-1 is one read of an array,
  and another char or code point is a binary search of 13 steps. That was not timed. A later .NET whose Unicode adds letters gives
  them where the table, written from .NET 10, does not, until the generator is run again.
- **The surrogate tests and conversions of a char are .NET's**, the feature `char_surrogate`. `ConvertToUtf32` of a
  unit that is not a high surrogate, or of one that is not a low surrogate, and `ConvertFromUtf32` of a surrogate or of
  an int that is not a code point throw `ArgumentOutOfRangeException` with .NET's parameter names, which is thrown as
  `ArgumentException`. TypeScript's `String.fromCodePoint` and Dart's `String.fromCharCode` take a surrogate, so no
  target's own is used.
- **`BitConverter` gives a double's bits as a long and back**, as .NET does, without making a NaN canonical. TypeScript
  and Dart write them through one `DataView` and one `ByteData` of 8 bytes, which the feature `bit_converter` makes
  when it is loaded, and Java writes its own. **The cost** is a write and a read of 8 bytes in TypeScript and Dart,
  and the long is a bigint in TypeScript. That was not measured. The bits of `double.NaN` are .NET's constant, a NaN
  with its sign set, where each target's own NaN has it clear, so code that tests the bits of a NaN it did not make from
  bits differs. Dart on the web has no 64-bit int, and the feature does not run there.
- **`Math.Sign` is of a number that is not NaN.** .NET and Dart throw on NaN, TypeScript gives NaN and Java gives 0.
  TypeScript gives -0 for -0.0, which is 0 as an int.
- **A long is a bigint in TypeScript**, whose arithmetic is exact. A sum that C# does not overflow needs no wrapping,
  and a result that C# wraps, inside `unchecked` or by a left shift, is cut back with `BigInt.asIntN(64, ...)`. A bigint
  and a number do not mix, so an int is widened with `BigInt` wherever C# widens it, and a shift's count is a bigint.
  **The cost:** V8 may allocate a bigint for an operation whose value passes what it holds inline. That was not
  measured. The probe's sum of cubes passes 2^53 and gives .NET's results.
- **Dart writes a long as its int**, which has 64 bits on the VM and in ahead-of-time compilation and wraps as C#'s long
  does, so it costs nothing there. **On the web** Dart's int is a double. A long past 2^53 loses its low bits there, a
  literal past 2^53 does not compile, and the bit operators work on 32 bits. A library whose longs pass 2^53 does not
  run in Dart on the web. That was not measured.
- **Java's long is C#'s**, and it costs nothing.
- **A uint is a number from 0 to 2^32 in TypeScript and Dart.** A result that C# wraps, and a bit operator, which gives
  a signed int in TypeScript, are cut back with `>>> 0` and `toUnsigned(32)`. Java holds a uint as an int of the same
  bits, so addition, subtraction, multiplication and the bit operators are its own. Its division, remainder, order and
  widening are Java's unsigned methods, a call each, which the JIT inlines. A uint stays under 2^32, so Dart on the web
  holds it exactly.
- **A shift's count is masked as C# masks it**, to 6 bits for a long and 5 for a uint, where a target does not mask it:
  TypeScript's bigint and Dart.
- **`ulong`, `float`, `decimal`, `nint` and `nuint` are refused** with the rule `type`, and so is a `long?`.
- **An array of longs is a `BigInt64Array` in TypeScript, a `List<int>` in Dart and a `long[]` in Java.** Dart has
  `Int64List`, which Dart on the web does not have, so it holds longs in a list of its int. **The cost** in Dart is a
  list of boxed ints where the VM may not unbox them. That was not measured.
- **A constant is folded** by Roslyn and written as a literal. `long.MinValue` is `(-9223372036854775807 - 1)` in Dart,
  which has no literal for it. An infinity and NaN have no literal, so each target
  writes its own name for them. A value of an enum is a constant, so it is folded too. A private constant is not
  written, because nothing reads it.

`Samples/Bytes.cs` steps and compound-assigns byte locals, fields and elements past 255 and below 0, casts an int, a
negative int, a long, a uint, a char, an sbyte and a double to byte and a byte to sbyte, computes with bytes as ints,
steps an enum of byte past 255 and below 0, holds one in a record with a default byte, and reads a table of constant
bytes, an array of bytes as a span, a slice and a UTF-8 string literal, with a list and a dictionary of bytes. The probe
`Bytes.Probe` gives .NET's results in every target.

`Samples/Shorts.cs` casts an int, a negative int, a long, a uint, a char and a double to short and to ushort, each to
the other and to sbyte, byte, char and uint, and widens them to a long, a double and a uint. It steps and
compound-assigns short and ushort locals, fields and elements past their bounds, computes with them as ints and
compares them with `CompareTo`. It holds them in arrays, a span, a table of constant ushorts, lists, a list of tuples
sorted by `CompareTo` and spread into arrays, a record struct and a dictionary, and writes them in a string. The probe
`Shorts.Probe` gives .NET's results in every target.

`Samples/NumberMembers.cs` parses ints and uints of strings and of spans with `None`, `Integer`, `AllowLeadingSign`,
`HexNumber`, `AllowHexSpecifier` and a conditional of two styles, into an out uint too, and catches an overflow. It
formats ints, uints and longs into spans long enough and too short, ints with `x2`, `X8`, `D5` and `x`, and a
double with `TryFormat` and `"R"`, as SplashTheMusical's `JsNumber` does. It rounds ties and near ties with digits and
each `MidpointRounding`, and takes `Math.Min` and `Math.Max` of ints, longs, uints, shorts, ushorts and bytes and
`BitOperations.PopCount` of uints. It passes a uint by ref as a local, a field and a ref parameter. It tests doubles with `double.IsInteger` and
`Equals`, writes the text of longs and uints and the text and hash of enums of int and byte, and decodes base64. The
probe `NumberMembers.Probe` gives .NET's results in every target.

`Samples/CharClasses.cs` classifies the chars of Latin, Greek, Cyrillic, Arabic, Devanagari, CJK, Hangul and Thai text,
controls, marks, format chars, punctuation, symbols, surrogate pairs, lone surrogates, private use and unassigned chars
with each test of a char above, and reads their categories by char and by code point in a `switch`, an `is` of `or`
patterns and `==`. It reads code points from surrogate pairs with `ConvertToUtf32`, writes them back with
`ConvertFromUtf32`, and catches the exceptions of a surrogate, of ints that are not code points and of pairs that are
not surrogates. The probes `CharClasses.ProbeCharTests` and `CharClasses.ProbeCodePoints` give .NET's results in every
target.

## Strings

A string is a string in every target, of UTF-16 units, so an index and a length are .NET's. Its members are bindings of
the built-in binding file, `src/InauguralSwim/bindings.json`, and the table below is its templates. A member marked C#
is a feature of C# of [runtime.md](runtime.md), which that target transpiles. Every comparison and search is ordinal.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `a + b`, `$"{a}:{b}"`, `s += x` | a template literal: `` `${a}:${b}` `` | an interpolated string: `"${a}:${b}"` | `a + ":" + b` |
| a char in a string | `${String.fromCharCode(c)}` | `${String.fromCharCode(c)}` | `c` |
| a bool in a string | `${b ? "True" : "False"}` | the same | `(b ? "True" : "False")` |
| a string that may be null in a string | `${s ?? ""}` | the same | `java.util.Objects.toString(s, "")` |
| `i.ToString()`, `i.ToString(CultureInfo.InvariantCulture)` | `String(i)` | `i.toString()` | `Integer.toString(i)` |
| `l.ToString()`, `u.ToString()` of a long and a uint, with or without `CultureInfo.InvariantCulture` | `String(l)` | `l.toString()` | `Long.toString(l)`, `Integer.toUnsignedString(u)` |
| a double in a string, `d.ToString()`, `d.ToString(CultureInfo.InvariantCulture)`, `d.ToString("R", CultureInfo.InvariantCulture)`, `d.ToString("G")` | `DoubleToString.format(d)` of the feature `double_to_string`, C# | the same | the same |
| `d.TryFormat(span, out n)`, `d.TryFormat(span, out n, "R", CultureInfo.InvariantCulture)` | `DoubleToString.tryFormat(d, span_a, span_o, span_n, n)` of the feature `double_to_string`, C# | the same | the same |
| `c.ToString()` | `String.fromCharCode(c)` | the same | `String.valueOf(c)` |
| `int.Parse(s)`, `int.TryParse(s, out v)`, with or without `CultureInfo.InvariantCulture` | `IntParse` of the feature `int_parse`, C# | the same | the same |
| `int.Parse(s, style, CultureInfo.InvariantCulture)`, `int.TryParse(span, style, CultureInfo.InvariantCulture, out v)` and the other overloads of a string or a span of chars, with or without a style, and those of `uint` | `IntParse.Parse(s, bits)`, `IntParse.TryParse(span, bits, v)`, `IntParse.ParseUInt` and `IntParse.TryParseUInt` of the feature `int_parse`, C#, with the bits of a constant `NumberStyles` | the same | the same |
| `i.TryFormat(span, out n, default, CultureInfo.InvariantCulture)` of an int, a uint or a long | `NumberFormat.TryFormat(i, span, n)` of the feature `number_format`, C#, and `NumberFormat.TryFormatUInt` of a uint, which Java holds as an int | the same | the same |
| `i.ToString("x2", CultureInfo.InvariantCulture)`, `i.ToString("D5")` of an int | `NumberFormat.ToHex(i, 2, false)`, `NumberFormat.ToDecimal(i, 5)` of the feature `number_format`, C# | the same | the same |
| `e.ToString()`, `e.GetHashCode()` of an enum of the sources | `e === 100 ? "Thin" : e === 400 ? "Normal" : NumberFormat.ToDecimal(e, 0)`, `e` | the same, with `==` | the same, with `==` |
| `Convert.FromBase64String(s)` | `Base64.FromBase64String(s)` of the feature `base64`, C# | the same | the same |
| `double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)`, `double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)`, of a string or a span of chars, without a style or with `AllowThousands` too | `doubleParse(s, false)`, `doubleTryParse(s, false, v)`, and `doubleParseSpan(s_a, s_o, s_n, false)` of a span, of the feature `double_parse` | the same | `DoubleParse.parse(s, false)`, `DoubleParse.tryParse(s, false, v)` |
| `s.Substring(i)`, `s.Substring(i, n)` | `s.substring(i)`, `s.substring(i, i + n)` | the same | the same |
| `s.IndexOf(c)`, `s.IndexOf(c, i)`, `s.IndexOf(c, StringComparison.Ordinal)` | `s.indexOf(String.fromCharCode(c), i)` | the same | `s.indexOf(c, i)` |
| `s.IndexOf(t, StringComparison.Ordinal)`, `s.IndexOf(t, i, StringComparison.Ordinal)` | `s.indexOf(t, i)` | the same | the same |
| `s.StartsWith(t, StringComparison.Ordinal)`, `s.EndsWith(...)` | `s.startsWith(t)`, `s.endsWith(t)` | the same | the same |
| `s.StartsWith(c)`, `s.EndsWith(c)` | `s.startsWith(String.fromCharCode(c))` | the same | `s.startsWith(String.valueOf(c))` |
| `s.Contains(t)`, `s.Contains(t, StringComparison.Ordinal)`, `s.Contains(c)`, `s.Contains(c, StringComparison.Ordinal)` | `s.includes(t)` | `s.contains(t)` | `s.contains(t)`, `s.indexOf(c) >= 0` |
| `s.Equals(t, StringComparison.OrdinalIgnoreCase)`, `string.Equals(a, b, ...)`, and `StartsWith`, `EndsWith`, `IndexOf(t)`, `IndexOf(t, i)` and `Contains(t)` with it | `StringIgnoreCase` of the feature `string_ignore_case`, C# | the same | the same |
| `s.Trim()`, `s.Trim(c)`, `s.Trim(c1, c2)`, `s.Trim([c1, c2])`, `s.Trim(chars)`, and `TrimStart` and `TrimEnd` of each | `StringTrim` of the feature `string_trim`, C# | the same | the same |
| `s.Split(c)` | `s.split(String.fromCharCode(c))` | the same | `StringSplit` of the feature `string_split`, C# |
| `s.Split(c, options)`, `s.Split([c1, c2], options)`, `s.Split((char[]?)null, options)`, `s.Split(t, options)` | `StringSplit` of the feature `string_split`, C#, with whether the options remove empty parts and trim them | the same | the same |
| `string.Join(t, parts)`, `string.Join(c, parts)`, of an array or a list | `StringJoin` of the feature `string_join`, C# | the same | the same |
| `s.Replace(a, b)`, `s.Replace(a, b, StringComparison.Ordinal)`, `s.Replace(c, d)` | `StringReplace` of the feature `string_replace`, C# | the same | the same |
| `string.CompareOrdinal(a, b)` | `StringCompareOrdinal` of the feature `string_compare_ordinal`, C# | the same | the same |
| `s.ToUpperInvariant()`, `s.ToLowerInvariant()`, `char.ToUpperInvariant(c)`, `char.ToLowerInvariant(c)` | `InvariantCase` of the feature `invariant_case`, C# | the same | the same |
| `string.IsNullOrEmpty(s)` | `!s` | `(s ?? "").isEmpty` | `java.util.Objects.requireNonNullElse(s, "").isEmpty()` |
| `string.IsNullOrWhiteSpace(s)` | `CharIsWhiteSpace.isNullOrWhiteSpace(s)` of the feature `char_is_white_space`, C# | the same | the same |
| `string.Equals(a, b)`, `string.Equals(a, b, StringComparison.Ordinal)` | `a === b` | `a == b` | `java.util.Objects.equals(a, b)` |
| `s.Equals(t, StringComparison.Ordinal)` | `s === t` | `s == t` | `s.equals(t)` |
| `string.Empty` | `""` | `""` | `""` |
| `string.Create(CultureInfo.InvariantCulture, $"...")` | the interpolated string | the same | the same |
| `StringComparer.Ordinal.GetHashCode(s)` | `HashCodeCombine` of the feature `hash_code_combine`, C# | the same | the same |
| `string.Concat(a, b)`, `string.Concat(s.AsSpan(0, i), " ", s.AsSpan(j))` | `` `${a ?? ""}${b ?? ""}` ``, `` `${s.substring(0, 0 + i)} ${s.substring(j)}` `` | an interpolated string, the same | `a + b`, `s.substring(0, 0 + i) + " " + s.substring(j)` |
| `new string(span)`, `new string(chars)`, `new string(chars, i, n)`, `span.ToString()` | `stringFromChars(a, o, n)` of the feature `string_from_chars` | `String.fromCharCodes(a, o, o + n)` | `new String(a, o, n)` |
| `s[i..j]`, `s[..j]`, `s[i..]`, `s[1..^1]` | `s.substring(i, j)`, `s.substring(0, j)`, `s.substring(i, s.length)`, `s.substring(1, s.length - 1)` | the same | `s.substring(i, j)` and so on, with `s.length()` |
| `new StringBuilder()`, `new StringBuilder(capacity)` | `new StringBuilder()` of the feature `string_builder` | `StringBuffer()` | `new StringBuilder()` |
| `b.Append(s)`, `b.Append(c)`, `b.Append(i)` | `b.append(s)` | `(b..write(s ?? ""))`, `(b..writeCharCode(c))`, `(b..write(i))` | `b.append(java.util.Objects.toString(s, ""))`, `b.append(c)`, `b.append(i)` |
| `b.Append(span)` | `b.append(text)` of the span's text, as `b.Append(s)` | the same | the same |
| `b.Append(c, n)` | `StringBuilderAppend` of the feature `string_builder_append`, C# | the same | the same |
| `b.Append(other)` of a `StringBuilder` | `b.append(other?.toString() ?? null)` | `(b..write(other ?? ""))` | `b.append(java.util.Objects.<CharSequence>requireNonNullElse(other, ""))` |
| `b.Clear()` | `b.clear()` | `(b..clear())` | `b.delete(0, Integer.MAX_VALUE)` |
| `b[i]`, `b[^1]` | `b.charCodeAt(i)`, `b.charCodeAt(b.length - 1)` | `b.toString().codeUnitAt(i)` | `b.charAt(i)` |
| `b.Length`, `b.ToString()` | `b.length`, `b.toString()` | the same | `b.length()`, `b.toString()` |
| `string[]`, `new string[n]` | `(string \| null)[]`, `new Array<string \| null>(n).fill(null)` | `List<String?>`, `List<String?>.filled(n, null)` | `String[]`, `new String[n]` |
| `switch (s)`, `s switch { "a" => ... }` | an `if` chain of `===` | an `if` chain of `==` | an `if` chain of `java.util.Objects.equals` |
| `a?.b` | `a === null ? null : a!.b` | `a == null ? null : a!.b` | `(a == null) ? null : a.b` |
| `a?[i]` of an array, a list, a string or an indexer of the sources, `d?[k]` of a dictionary | `a === null ? null : a![i]`, `a![a!.length - 1]` of `a?[^1]`, `a!.charCodeAt(i)`, `a!.getItem(i)`, `dictionaryGet(d!, k)` | `a == null ? null : a![i]`, the same | `(a == null) ? null : a[i]`, `a.get(i)` of a list, `a.charAt(i)`, `a.getItem(i)`, `DictionaryGet.get(d, k)` |
| `a?[i]?.b ?? c`, `a?.b?.c ?? d` | `a === null ? c : a![i] === null ? c : a![i]!.b` | the same, with `==` | the same, with `==` |
| `a ?? b` | `a ?? b` | `a ?? b` | as [Nullable values](#nullable-values) gives it |

- **A part of a string is a string, a char, an int, a bool, a double or a span of chars**, of `+`, `+=` and an
  interpolation. A char is its UTF-16 unit, a bool is `True` or `False` as .NET writes it, a double is its text as the
  next item gives it, a span of chars is a new string of its units, as its `ToString` gives, and a string that is null is
  empty. `1 + 2 + s` adds before it
  joins, as C# does. A hole of an interpolation has no alignment and no format. An enum's text is the name of its value,
  which the targets do not keep, so an enum in a string is refused with the rule `expression`, and so is an object.
  `StringBuilder.Append($"...")` takes the string the interpolation makes. **The cost**: each target joins as its own
  strings do, and Java adds `""` in front when the first part is a char or an int, so it is not added as a number.
- **A double's text is .NET's in the invariant culture**: `ToString()`, with `CultureInfo.InvariantCulture`, with the
  format `"R"`, `"G"` or an empty one, a double in a string, and `TryFormat` into a span of chars. .NET Core 3.0 and
  later write the shortest digits that read back as the double, and of those the closest to it. The text has no
  exponent when the decimal point falls from 3 zeros before the first digit to the 17th digit or the last digit,
  whichever is further, as `0.0001`, `10000000000000000` and `99999999999999980`, and is `1E-05`, `1E+17` and
  `1.2345678901234568E+19` otherwise. A zero is `0` or `-0`, and the others are `NaN`, `Infinity` and `-Infinity`.
  The feature `double_to_string`, C#, takes the shortest digits from the target's own text, `String(d)` in TypeScript,
  `d.toString()` in Dart and `Double.toString(d)` in Java, which each write them in a layout of their own, such as
  `1e+21`, `1e+21` and `1.0E21`, and writes .NET's layout from them. Java writes the shortest digits from JDK 19 on,
  and of a subnormal it may write two digits where one reads back, as `4.9E-324` of `double.Epsilon`. The feature
  then takes the one digit that reads back, as .NET does, which it checks with `double_parse`. `TryFormat` writes
  nothing and gives false and 0 when the span is too short, as .NET's does. `ToString()` and a double in a string read
  the current culture in .NET, which writes `∞` for an infinity in many cultures and `,` as the decimal separator in
  some, and the output writes the invariant culture's text. Another format, as `"F2"` or `"0.##"`, and a format of a hole, as `{d:R}`, are refused with the rule
  `format`, a culture other than the invariant one with the rule `culture`, and `TryFormat` into a span of UTF-8 bytes
  and `StringBuilder.Append(d)` with the rule `call`. A `float` and a `decimal` in a string are refused with the rule
  `format`. **The cost** of a text is the target's own text of the double, a scan of it and an array of 32 chars, and
  the parse of one digit for a subnormal of two.
- **An int's text is its invariant text**: `-` and the digits 0 to 9. .NET writes the current culture's negative sign
  for `ToString()` and in a string, which is `-` in the invariant culture and in most cultures.
- **`int.Parse` and `int.TryParse` are .NET's with `NumberStyles.Integer` and the invariant culture**: white space of
  .NET's at either end, one sign, the digits 0 to 9, and trailing `'\0'`. Every target's own parse differs: Java's
  takes other digits, Dart's takes `0x`, white space of its own and 64 bits, and TypeScript's stops at the first char that
  is not a digit. `int.Parse` throws where .NET throws: `ArgumentException` for null, and the target's error of `throw`
  for a text it does not parse, which only a catch of every exception catches, as [Exceptions](#exceptions) gives.
- **`int.Parse`, `int.TryParse`, `uint.Parse` and `uint.TryParse` of a style and of a span are .NET's** with the
  invariant culture. The style is a constant of `AllowLeadingWhite`, `AllowTrailingWhite` and `AllowLeadingSign`, as
  `None` and `Integer` are, or of the white space and `AllowHexSpecifier`, as `HexNumber` is, and the feature
  `int_parse` reads the text as .NET does for those bits. A conditional of two such constants, as
  `hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None`, is a conditional of their bits. The feature reads the
  white space of .NET where the style allows it, one sign where it allows it, the digits, or at most 8 hexadecimal
  digits after leading zeros, which are the bits of an int, and trailing `'\0'`. A uint takes `-0` and overflows for any other negative value, as .NET's does. Another style, as
  `AllowThousands`, `Float` or `AllowParentheses`, a style that is not a constant, and a span of UTF-8 bytes are
  refused with the rule `call`, and a culture other than the invariant one with the rule `culture`. **The cost** of a
  string with a style, or of a uint, is the copy of its chars that the feature's span makes. A span of a string is that
  copy too. `CSharpFeatureTests` holds the feature to .NET for each style and each text of up to four chars of an
  alphabet of signs, digits, letters and white space.
- **`TryFormat` of an int, a uint or a long writes its invariant text** into a span of chars and gives true and the
  count of chars, or writes nothing and gives false and 0 when the span is too short, as .NET does. Its format is
  `default` or empty, and its provider is `CultureInfo.InvariantCulture`, `default` or left out. A format is refused
  with the rule `format`, and a span of UTF-8 bytes with the rule `call`. `TryFormat` of a double is the feature
  `double_to_string`, as the table above gives.
- **`ToString` of an int takes the format `D` or `X`**, in either case, with a count of digits up to 99, and null or an
  empty format, as .NET writes them with the invariant culture: `D` pads the digits after the sign with zeros, and `X`
  writes the hexadecimal digits of the value's bits, so -1 is `ffffffff`. Another format, as `N0` or `F2`, and a format
  that is not a constant are refused with the rule `format`.
- **`ToString()` and `GetHashCode()` of an enum of the sources are .NET's** for an enum of int, byte or ushort. Its hash
  is its value. Its text is the name of its value, a conditional of each name in the order the enum declares them, and
  the digits of a value without a name. The value is read once, into a local before the statement when it is not a
  name. An enum with `[Flags]`, whose text joins the names of its set flags, an enum with two names of one value, which
  .NET may give either of, and an enum of another type are refused with the rule `call`. An enum in a string is still
  refused with the rule `expression`. **The cost** is a comparison for each name before the one that matches.
- **`Convert.FromBase64String` is .NET's**: the feature `base64` skips space, tab, carriage return and line feed
  anywhere, reads groups of four chars of the base64 alphabet, the last of which may end with one or two `'='`, and
  throws `FormatException` for any other text and `ArgumentNullException` for null. The result is a `byte[]`, as
  [Numbers](#numbers) gives. `CSharpFeatureTests` holds it to .NET for each text of up to six chars of an alphabet of
  letters, digits, padding, white space and others.
- **`double.Parse` and `double.TryParse` are .NET's with `NumberStyles.Float` and the invariant culture**, as .NET 10
  reads a text: white space of .NET's at either end, one sign, the digits 0 to 9 with one decimal point, an exponent of
  `e` or `E` with one sign, and trailing `'\0'`. Where that does not read a number, .NET reads `Infinity`, `-Infinity`
  and `NaN` in either case of each ASCII letter, `+` before any of them and `-` before `NaN`, between any of Unicode's
  White_Space and without `'\0'`. A value that rounds past the greatest double is an infinity, and one of at most half
  of the least is a zero of its sign. An overload without a style takes `NumberStyles.Float | NumberStyles.AllowThousands`, which skips
  `,` after a digit and before the point, and so does that style given. Another style is refused with the rule `call`,
  and an overload without a culture with the rule `culture`. `double.Parse` throws where .NET throws, as `int.Parse`
  does, and `double.TryParse` writes 0 for a text it does not parse. Each target's own parser takes another grammar, as
  measured on Node 22, Dart 3.14 and JDK 21: TypeScript's `Number` takes `0x10`, Unicode's white space and an empty
  text as 0, Dart's `double.parse` takes Unicode's white space, and Java's `Double.parseDouble` takes `0x1p4`, a
  trailing `d` or `f` and every char up to space as white space. None takes `infinity` in lower case.
- **The value is the correctly rounded double.** The feature `double_parse`, which each target writes by hand, reads
  .NET's grammar itself and gives the significant digits with an exponent, as `12345e-7`, to the target's own parser,
  which rounds them once. It gives at most 800 significant digits and a nonzero digit after them for any it drops, which
  rounds as the digits it drops do, because a halfway point between two doubles has at most 768 significant digits.
  Java specifies `Double.parseDouble` to round correctly. ECMAScript lets `Number` round a text of more than 20
  significant digits otherwise, and Dart's documentation of `double.parse` does not say how it rounds. V8 and the Dart VM round
  correctly, and the probe holds them to .NET's bits. `NaN` is the target's own NaN, whose bits differ from .NET's, as
  [Numbers](#numbers) gives for `BitConverter`. A span of chars is its array, its offset and its length, as
  [Spans](#spans) gives, and a span that is a string or `AsSpan` of a string is that string or its `Substring`.
  **The cost:** a parse reads its text twice, once in the feature and once in the target's parser, and makes a string
  of the significant digits. A span that is not a string's is copied into a string first, and Java's `double.Parse`
  makes the array of one element it reads the value from. That was not measured.
- **A culture other than the invariant one and a comparison other than the ordinal ones are refused with the rule
  `culture`.** Where a member of .NET takes a `StringComparison`, the call passes `StringComparison.Ordinal`, or
  `OrdinalIgnoreCase` to a member of `string` below, and where it takes an `IFormatProvider`,
  `CultureInfo.InvariantCulture`. The output leaves both out. An overload that reads the
  current culture, as `StartsWith(string)` and `IndexOf(string)` do, is refused with a text that names the ordinal one.
  `ToUpper`, `ToLower`, `CompareTo` and `string.Compare` have no binding and are refused with the rule `call`.
- **`string.Concat` joins two to four strings or spans of chars** as `+` joins them, so a string that is null is empty.
  A span that is a string, or `AsSpan` of a string with a start and a length, is that string or its `Substring`, so
  nothing is copied into chars, and the string is not null. Another span of chars is `new string(span)`. `Concat` of
  objects, of an array or of more than four parts is refused with the rule `call`.
- **`OrdinalIgnoreCase` compares as the feature char_span does for spans**: a char by `char.ToUpperInvariant`, except
  U+017F, which .NET keeps, and a surrogate pair by its code point's upper case, so `"\U00010428"` equals
  `"\U00010400"`. `Equals`, `StartsWith`, `EndsWith`, `IndexOf` of a string, from the start or from an index, and
  `Contains` of a string call the method of the feature `string_ignore_case` of their name and `IgnoreCase`, which
  `CSharpFeatureTests` holds to .NET's. Two strings that are null are equal, and null equals no string. A member that
  the feature has no method for, as `LastIndexOf` and `IndexOf` of a char with `OrdinalIgnoreCase`, is refused with the
  rule `call`. **The cost:** each char that differs is mapped by the table of the feature `invariant_case`, and a
  surrogate pair makes two strings of two chars. That was not timed.
- **`Split` of one char with `StringSplitOptions.None`** keeps every empty part, as .NET does. Java's own split takes a
  regular expression and drops the empty parts at the end, so Java writes the feature `string_split`.
- **`Split` with `RemoveEmptyEntries`, `TrimEntries` or both, or of chars or of a string,** calls the feature
  `string_split` in every target. `TrimEntries` trims each part of .NET's white space, and `RemoveEmptyEntries` then
  leaves out each part that is empty. Chars that are null or none, as `Split((char[]?)null, options)`, split on .NET's
  white space, and a string that is null or empty is no separator. The options are a constant. An overload with a count,
  and options that are not a constant, are refused with the rule `call`.
- **`Trim` takes .NET's white space**, the chars of Unicode's White_Space, which no target's own trim takes: TypeScript's
  and Dart's take U+FEFF, TypeScript's leaves U+0085, and Java's takes each char up to U+0020. So every target writes the
  feature `string_trim`. `Trim`, `TrimStart` and `TrimEnd` of a char or of chars take those chars, and of chars that
  are null or none, .NET's white space. `text.Trim(' ', '\t')` and `text.Trim([' ', '\t'])` call .NET's overload of a
  span of chars, which the feature takes as the span's array, offset and length. A text that loses no char is itself,
  as in .NET.
- **`string.CompareOrdinal` gives .NET's number**, not only its sign: null before every string, the difference of the
  first UTF-16 units that differ, and otherwise the difference of the lengths. .NET compares the units in pairs, reading
  0 past the shorter string's end, so `""` against `"\0a"` gives -97, and the feature does the same.
- **`ToUpperInvariant` and `ToLowerInvariant` map by a table of Unicode 17.0.0**, the simple case mappings of its
  UnicodeData.txt, which the feature `invariant_case` holds. U+0131 stays itself in upper case and U+0130 in lower case,
  as in .NET. A string's mapping maps a surrogate pair as its code point, as U+10428 to U+10400, and keeps a lone
  surrogate. A char's mapping maps one UTF-16 unit. Each target's own `toUpperCase` is a full mapping, which turns U+00DF
  into `SS` and may change a string's length, so every target writes the feature. .NET takes its mappings from the
  machine's ICU, so its results follow that ICU's Unicode version. ICU 74 of Ubuntu 24.04 follows Unicode 15.1, and .NET
  there leaves unchanged the letters of the case pairs that Unicode 16.0 and 17.0 added, 110 mappings such as U+A7CB to
  U+0264 and Garay's letters, which the feature maps. The ICU of macOS 27 follows Unicode 17.0, and .NET there gives
  each mapping of the table. `CSharpFeatureTests` holds the feature to .NET for every UTF-16 unit and every
  supplementary code point, and takes .NET's unchanged letter only for those pairs. **The cost:** the two tables are 388
  runs of four ints, about 6 KB, made once when the class is loaded. A char of ASCII maps by one test, and another char
  by a binary search of about 8 steps. A string's mapping makes an array of its length, and a new string when a unit
  changes. That was not timed.
- **`string.Join` writes a separator or an element that is null as empty**, which TypeScript's, Dart's and Java's own
  joins do not all do, so every target writes the feature `string_join`. Its array or its list of strings is passed
  whole. Elements given one by one, and a list of another type, are refused with the rule `call`.
- **`Replace` replaces each run of the old value that does not overlap one before it**, from the start, and a new value
  that is null is empty, as in .NET. An empty old value throws `ArgumentException`. TypeScript's `replace` of a string
  replaces the first run only and writes null as `null`, and Java's `replaceAll` takes a regular expression, so every
  target writes the feature `string_replace`. `Replace` with `StringComparison.Ordinal` is the same. With
  `OrdinalIgnoreCase` it is refused with the rule `call`, and with another comparison with the rule `culture`.
- **`string.Empty` is `""`.**
- **`string.Create(CultureInfo.InvariantCulture, $"...")` is its interpolated string**, whose holes are those of any
  interpolation, so a hole with a format, as `{r:x2}`, is refused with the rule `format`. **`string.Create` of a
  `SpanAction` is refused by design with the rule `call`**: its lambda writes the chars through a span it is given,
  which no target has a form of. A string is built with a `StringBuilder`, `new string` of an array of chars, or an
  interpolation.
- **`StringComparer.Ordinal.GetHashCode(s)` is the hash of `s`'s UTF-16 units of the feature `hash_code_combine`**,
  which `HashCode.Combine` gives a string. .NET seeds a string's hash at random in each process, so no program depends
  on its value. The hash of another comparer, as `StringComparer.OrdinalIgnoreCase`, is refused with the rule `call`.
- **A template that writes a value twice reads it into a local first**, as [escape-hatches.md](escape-hatches.md) gives:
  `s.Substring(i, n)` writes `i` twice, so an `i` that is not a name is a local of its own, and in a loop's condition
  it is refused with the rule `binding`.
- **The output does not check an index or a length**, where .NET throws: `Substring` past the end and `IndexOf` from
  past the end. TypeScript clamps them, Dart and Java throw. .NET's tests hold them.
- **An array of strings holds null until it is written**, as an array of objects does, and a read is asserted with `!`
  where C# knows it is not null. `Split` gives Dart a `List<String>`, which a `List<String?>` holds. `foreach` over an
  array that is not a name, as `text.Split(',')`, reads it into a local once.
- **`StringBuilder` is the target's own**, `StringBuffer` and `StringBuilder`, and in TypeScript the class of the
  feature `string_builder` over a string, which appends with `+=`. `Append` of null, a string or a builder, appends nothing. An `Append` gives the
  builder, so calls chain: Dart writes a cascade. `Length` is read and not assigned, and an assignment to it is refused
  with the rule `binding`. `Append` of a span of chars appends the span's text: a string or `AsSpan` of a string is that
  string or its `Substring`, and another span is `new string(span)`. `Append(c, n)` appends `c` `n` times with the
  feature `string_builder_append`, which throws `ArgumentException` for a negative `n` in every target, where Dart's
  own repeat is empty. `Clear` empties the builder and gives it. `b[i]` reads a char, and `b[^1]` reads `Length`, so `b`
  has no side effect. An element of a builder that is written is refused with the rule `binding`. `new
  StringBuilder(capacity)` is a new builder, and the output does not keep the capacity or check that it is not
  negative. **`Capacity` is refused by design with the rule `member`**, because it is .NET's allocation, which no target
  has. **The cost:** Dart's `StringBuffer` has no index, so Dart's `b[i]` makes the builder's string, of its whole
  length, at each read. That was not timed.
- **`new string` of chars copies the run once**, as .NET does. TypeScript reads it 4096 units at a time with
  `String.fromCharCode`, and a lone surrogate stays as it is in every target.
- **A switch over a string compares ordinally**, and a case may be `null`.
- **`a?.b` is `a == null ? null : a.b`** in every target, so `a` is written twice and has no side effect, and the
  transpiler refuses one that may with the rule `expression`. `?.` reads a field, a property, a method's value or the
  `Length` of a string or an array. A `?.` that gives a struct, as `text?.Length`, is the left of `??`, and then the two
  are one conditional, `text == null ? 0 : text.length`. So is a `?.` whose member C# knows is not null, as
  `text?.Trim() ?? ""`. A `?.` that calls a method that returns nothing is a statement of its own, `if (a != null)
  a.M();`.
- **`a?[i]` is `a == null ? null : a[i]`**, with the element access that `a[i]` has: an element of an array or a list,
  a char of a string, the value of a dictionary's key, which throws for a missing key as `d[k]` does, and a call of the
  getter of an indexer of the sources, of one index or more. An index from the end, `a?[^1]`, reads the length of `a`.
  `a?[i]` follows the rules of `?.`: `a` has no side effect, and an `a?[i]` that gives a struct, as an int or a char, is
  the left of `??`. A range in `?[]` of an array or a string is a new array or string, as `a[i..j]` is, and of a list
  or another collection is refused with the rule `expression`.
- **A chain of `?.` and `?[]` on the left of `??` is one conditional for each link**, as `a?[i]?.b ?? c` is `a == null ?
  c : a[i] == null ? c : a[i].b`, when the last member gives a struct or C# knows it is not null. The output writes `c`
  once for each link, so it has no side effect, and one that may is refused with the rule `expression`. The links
  before the last are written again in each test, so their indexes have no side effect either.
- **`a ?? b` and `a ??= b` of a string or an object are written as [Nullable values](#nullable-values) gives them.**
- **Dart's analyzer is told to ignore** `unnecessary_null_comparison`, `dead_null_aware_expression` and
  `invalid_null_aware_operator` in every file, because a test or a `??` that C# writes of a value it knows is not null is
  dead code in Dart. It ignores `equal_elements_in_set` too, because a set's collection expression may repeat an
  element, which the set holds once, as in C#.

`tests/InauguralSwim.Tests/Samples/CsvText.cs` builds, searches, splits, joins and parses text with every other row above,
and the probe `TranspileProbe.ProbeTexts` gives .NET's results in every target.
`Samples/Casing.cs` upper-cases and lower-cases strings and chars of ASCII, Latin-1, Greek, the Turkish i, a surrogate
pair and a lone surrogate, and the probe `TranspileProbe.ProbeCasings` gives .NET's results in every target. `Samples/ParsedDoubles.cs`
parses doubles from strings and spans with each overload of `double.Parse` and `double.TryParse`, over texts of each
part of the grammar: past 17 significant digits, at and around the halfway points between two doubles, past 800
digits, subnormal, overflowing, symbols and every malformed form. The probes `TranspileProbe.ProbeParsedNumbers`,
`TranspileProbe.ProbeParsedDigits`, `TranspileProbe.ProbeParsedExtremes`, `TranspileProbe.ProbeParsedSymbols`,
`TranspileProbe.ProbeParsedMalformed`, `TranspileProbe.ProbeParsedGrouped` and `TranspileProbe.ProbeParsedHalves` give
.NET's results for them in every target, and `TranspileProbe.ProbeParsedWhiteSpace` for each UTF-16 unit before and
after a number and around `NaN`.
`Samples/StringMembers.cs` compares strings with `Ordinal` and `OrdinalIgnoreCase` over cases, a surrogate pair, U+017F,
the dotless i and null, hashes them with `StringComparer.Ordinal`, makes strings with `string.Empty` and
`string.Create`, splits them with each option and separator, trims chars from them, joins lists, replaces runs and
chars, and appends slices, repeats and spans to a `StringBuilder` that it reads by index and clears. The probes
`StringMembers.ProbeStringComparisons`, `ProbeStringCreates`, `ProbeStringSplits`, `ProbeStringTrims`,
`ProbeStringJoins`, `ProbeStringReplaces` and `ProbeStringBuilders` give .NET's results in every target.
`Samples/DoubleText.cs` writes the text of doubles at each bound of the layout without an exponent, of powers of ten,
of subnormals, of integers above 2^53, of zeros of each sign, of NaN and of the infinities, in each form above, and its
probes `DoubleText.ProbeDoubleTextBounds`, `DoubleText.ProbeDoubleTextPowers`, `DoubleText.ProbeDoubleTextSubnormals`,
`DoubleText.ProbeDoubleTextIntegers` and `DoubleText.ProbeDoubleTextForms` give .NET's results in every target.
`Samples/ConditionalIndexes.cs` reads `?[]` of arrays, lists, strings, dictionaries and indexers of the sources of one
and two indexes, of null and of values: alone, from the end, as an argument, on the left of `??`, and in chains with
`?.`, another `?[]` and an index. The probe `ConditionalIndexes.Probe` gives .NET's results in every target.

## Types, members and statements

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `sealed class`, `static class` | `export class` | `final class`, `abstract final class` | `final class` |
| `class`, `abstract class`, `interface` | as [Interfaces and inheritance](#interfaces-and-inheritance) gives them | the same | the same |
| `ref struct`, `struct` | a class with `copy`, as [Records and structs](#records-and-structs) gives it | the same | the same |
| `record`, `record struct`, `readonly struct` | a class with `equals` and `copy` | a class with `==`, `hashCode` and `copy` | a class with `equals`, `hashCode` and `copy` |
| `partial class` | one class | one class | one class |
| `enum E { A, B = 7 }` | a class of `static readonly` numbers | an `abstract final class` of `static const int` | a `final class` of `static final int` |
| a value of an enum type | `number` | `int` | `int` |
| several constructors | a method each: `new Foo().ofInt(1)` | a named constructor each: `Foo.ofInt(1)` | overloads: `new Foo(1)` |
| `: this(1)` | `this.ofInt(1);`, the first statement | the called body is `initOfInt`, which both constructors call | `this(1);` |
| `new(1)`, target-typed | as `new Foo(1)` | as `Foo(1)` | as `new Foo(1)` |
| `var f = new Foo(1) { X = 2 };`, `return new() { X = 2 };`, `Use(new Foo { X = 2 })` | `let f = new Foo(1); f.x = 2;`, a local `t1_new` and `return t1_new;`, `let t1_new = new Foo(); t1_new.x = 2; use(t1_new);` | the same | the same |
| `int X { get; set; }`, `{ get; init; }`, `{ get; private set; }` | a field `x: number` | a field `int x` | a field `public int x` |
| `int X { get; }` | `readonly x: number`, or `x: number` in a type with several constructors | `late final int x` | `public int x` |
| a property with a getter and a setter with bodies | `get x()`, `set x(value)` | `get x`, `set x(int value)` | `x()`, `setX(int value)` |
| `f.X = 2` of such a property | `f.x = 2` | `f.x = 2` | `f.setX(2)` |
| `int this[string k] { get => ...; set => ...; }` | `getItem(k: string): number`, `setItem(k: string, value: number): void` | `int getItem(String k)`, `void setItem(String k, int value)` | `int getItem(String k)`, `void setItem(String k, int value)` |
| `c[k]`, `c[k] = v;`, `c[k] += v;`, `c[k]++;`, `c[i, j]` | `c.getItem(k)`, `c.setItem(k, v);`, `c.setItem(k, c.getItem(k) + v);`, the same with `1`, `c.getItem(i, j)` | the same | the same |
| `void M(int a, int b = 3)`, `M(1)`, `M(a: 1, b: 2)` | `m(1, 3)`, `m(1, 2)` | the same | the same |
| `int Sum(params int[] v)`, `Sum()`, `Sum(4)`, `Sum(1, 2)`, `Sum(given)` | `sum(new Int32Array([]))`, `sum(new Int32Array([4]))`, `sum(new Int32Array([1, 2]))`, `sum(given)` | `sum(Int32List.fromList([]))`, the same with `[4]` and `[1, 2]`, `sum(given)` | `sum(new int[] {})`, `sum(new int[] {4})`, `sum(new int[] {1, 2})`, `sum(given)` |
| `Sizes(params ReadOnlySpan<Tag?> t)`, `Sizes(a, null)` | `sizes([a, null], 0, 2)` | `sizes(<Tag?>[a, null], 0, 2)` | `sizes(new Tag[] {a, null}, 0, 2)` |
| `Count(params IEnumerable<string> w)`, `Count("a", "b")` | `count(["a", "b"])` | `count(<String>["a", "b"])` | `count(new java.util.ArrayList<String>(java.util.Arrays.<String>asList("a", "b")))` |
| `bool TryGet(out int v)`, `TryGet(out var v)`, `v` | `v: Int32Array`, `let v = new Int32Array(1); tryGet(v)`, `v[0]` | `Int32List v`, `Int32List(1)`, `v[0]` | `int[] v`, `new int[1]`, `v[0]` |
| `out Foo f`, `out _` | `f: (Foo \| null)[]`, a new array of one element | `List<Foo?> f`, the same | `Foo[] f`, the same |
| `out string s`, `out long n`, `out Extent e` of a readonly struct | `s: (string \| null)[]`, `n: BigInt64Array`, `e: (Extent \| null)[]` | `List<String?> s`, `List<int> n`, `List<Extent?> e` | `String[] s`, `long[] n`, `Extent[] e` |
| `out List<int> l`, `out int[] a`, `out T v` | `l: (number[] \| null)[]`, `a: (Int32Array \| null)[]`, `v: (T \| null)[]` | `List<List<int>?> l`, `List<Int32List?> a`, `List<T?> v` | `java.util.List<Integer>[] l`, `int[][] a`, `T[] v` |
| a new array of `out List<int> l` and of `out T v` | `new Array<number[] \| null>(1).fill(null)`, `new Array<T \| null>(1).fill(null)` | `List<List<int>?>.filled(1, null)`, `List<T?>.filled(1, null)` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, 1)` of the feature `generic_array`, `GenericArray.<T>of(Object.class, 1)` |
| `out Side? s` of an enum, `out bool? w`, `out Rect? r` of a struct | `s: (number \| null)[]`, `w: (boolean \| null)[]`, `r: (Rect \| null)[]`, each `new Array<…>(1).fill(null)` | `List<int?> s`, `List<bool?> w`, `List<Rect?> r`, each `List<…>.filled(1, null)` | `Integer[] s`, `Boolean[] w`, `Rect[] r` |
| `bool TryGet(out ReadOnlySpan<char> v)`, `TryGet(out var v)`, `v.Length` | `v_a: (Uint16Array \| null)[], v_o: Int32Array, v_n: Int32Array`, `tryGet(v_a, v_o, v_n)`, `v_n[0]`, with the array `v_a[0]!` | `List<Uint16List?> v_a, Int32List v_o, Int32List v_n`, the same | `char[][] v_a, int[] v_o, int[] v_n`, the same, with the array `v_a[0]` |
| `void Bump(ref int at)`, `Bump(ref at)`, `at++` in `Bump` | `at: Int32Array`, `let at = new Int32Array(1); at[0] = 0; bump(at)`, `at[0]++` | `Int32List at`, the same with `Int32List(1)` | `int[] at`, the same with `new int[1]` |
| `ref Foo f`, `ref string s` | `f: (Foo \| null)[]`, `s: (string \| null)[]` | `List<Foo?> f`, `List<String?> s` | `Foo[] f`, `String[] s` |
| `ref Spot s` of a struct that is not readonly | `s: Spot` | `Spot s` | `Spot s` |
| `in int v`, `in Extent e`, `ref readonly Spot s` | `v: number`, `e: Extent`, `s: Spot` | `int v`, `Extent e`, `Spot s` | `int v`, `Extent e`, `Spot s` |
| `slot.TryGet(out var n)` of an `out T` with `T` an int | `let n: (number)[] = new Array<number>(1).fill(0)` | `List<int> n = List<int>.filled(1, 0)` | `Integer[] n = new Integer[1]`, read as `(int) n[0]` |
| `Scale(int)`, `Scale(double)` | `scaleInt`, `scaleDouble` | the same | overloads: `scale` |
| `Outer.Inner`, a nested type | `OuterInner`, a file of its own | the same | the same |
| `Foo?`, `string?` | `Foo \| null` | `Foo?` | `Foo` |
| `null`, `x == null`, `x is null`, `x is not null` | `null`, `x === null`, `x !== null` | `x == null`, `x != null` | `x == null`, `x != null` |
| a reference C# knows is not null | `x!` | `x!` | `x` |
| `Foo[]`, `new Foo[n]` | `(Foo \| null)[]`, `new Array<Foo \| null>(n).fill(null)` | `List<Foo?>`, `List<Foo?>.filled(n, null)` | `Foo[]`, `new Foo[n]` |
| `long[]`, `new long[n]`, `long[] a = [1, x];` | `BigInt64Array`, `new BigInt64Array(n)`, `new BigInt64Array([1n, x])` | `List<int>`, `List<int>.filled(n, 0)`, `List<int>.of([1, x], growable: false)` | `long[]`, `new long[n]`, `new long[] {1L, x}` |
| `int[] a = [1, x];`, `new[] { 1, x }` | `new Int32Array([1, x])` | `Int32List.fromList([1, x])` | `new int[] {1, x}` |
| `Foo[] a = [f, g];` | `[f, g]` | `<Foo?>[f, g]` | `new Foo[] {f, g}` |
| `a == b`, `a != b` of strings | `a === b`, `a !== b` | `a == b`, `a != b` | `java.util.Objects.equals(a, b)` and its negation |
| `a & b`, `a \| b`, `a ^ b` of bools | `a ? b : (b && false)`, `a ? (b \|\| true) : b`, `a !== b`, and `a && b`, `a \|\| b` of a `b` that may be skipped | `a & b`, `a \| b`, `a ^ b` | `a & b`, `a \| b`, `a ^ b` |
| `a &= b`, `a \|= b`, `a ^= b` of bools | `a = a ? b : (b && false)`, `a = a ? (b \|\| true) : b`, `a = a !== b` | `a &= b`, `a \|= b`, `a ^= b` | `a &= b`, `a \|= b`, `a ^= b` |
| `delegate` | a function type | a `typedef` | a functional interface |
| a static method as a delegate | `Owner.method` | `Owner.method` | `Owner::method` |
| an instance method as a delegate, `x.M` | `x.m.bind(x)` | `x.m` | `x::m` |
| a local function or a static method with a binding as a delegate, `l.Sort(ByLength)`, `l.Sort(string.CompareOrdinal)` | `(t1_v: string, t2_v: string): number => byLength(t1_v, t2_v)` | `(String t1_v, String t2_v) => byLength(t1_v, t2_v)` | `(String t1_v, String t2_v) -> Owner.member_byLength(t1_v, t2_v)` |
| a lambda | an arrow function | a function literal | a lambda |
| a local function | an arrow function in a constant | a local function | a private method of the class |
| `switch` | an `if` chain | an `if` chain | an `if` chain |
| a switch expression | conditionals | conditionals | conditionals |
| `_ = Take(x);`, `_ = box.Size;` of an auto-property, `_ = f ? A() : B();` | `take(x);`, `box.size;`, `if (f) { a(); } else { b(); }` | the same | `take(x);`, `int t1_discard = box.size;`, the same `if` |
| a getter with a body | `get name()` | `get name` | `name()` |
| a method `Name` | `name` | `name` | `name` |
| a method or a property whose camel case name Java or Dart reserves, such as `Throws` or `Return` | `throws_` | `throws_` | `throws_` |
| `[TargetName("other")]` on a type or a member | `other` | `other` | `other` |
| `throw`, `try`, `catch`, `finally`, `using` | as [Exceptions](#exceptions) gives them | the same | the same |
| `object.ReferenceEquals(a, b)` | `a === b` | `identical(a, b)` | `a == b` |

- **`&`, `|` and `^` of bools evaluate both sides, the left first, and give a bool**, and so do `&=`, `|=` and `^=`.
  Dart and Java have them. TypeScript's give a number, and tsc refuses them on bools, so `BoolOperatorsAsLogical`
  writes them with `&&`, `||`, `!==` and a conditional, which evaluates `b` once on either branch. A `b` that may be
  skipped does nothing but give its value and cannot throw: a local, a parameter, a constant, a field of `this`, a
  static field, or `!`, a comparison or another operator of those other than `/` and `%`. A compound assignment is
  written in full, so its target is read twice. When `ts` is a target, a target whose object or index is not a local, a
  parameter, `this`, a field or a constant, such as `Make().Done |= b` or `a[Next()] &= b`, is refused with the rule
  `expression`. A compound assignment of a property with a setter is refused for Java as
  [Types, members and statements](#types-members-and-statements) gives it, and an element of a list as
  [Lists](#lists) gives it.
- **`object.ReferenceEquals` compares objects of classes, interfaces, delegates and arrays**, and null. Dart writes
  `identical`, because its `==` of a record compares the fields. A string, a value and a type parameter are refused with
  the rule `call`, because no target keeps the identity of a string or a value as .NET does.
- **A `ref struct` is one object in the output**, where .NET has none. It is a struct that is not readonly, which the
  output copies where C# copies it, as [Records and structs](#records-and-structs) gives. Pass it by `ref` to copy
  nothing.
- **A partial type is one class in every target**, whose members follow the order of its files' paths. Its parts are in
  one unit, because each unit compiles on its own, as a project does. A partial method is refused.
- **An enum is of `int` or `byte`**, and every target holds its values as ints. A cast of an int to an enum of byte
  wraps to 0 to 255, as a cast to byte does, and so do `++`, `--` and a compound assignment of an enum of byte, under
  the rules of a byte's. Its class names the values for code written by
  hand, and code written in C# reads them as folded constants. A cast between an enum and an int writes nothing.
- **A method's overloads have a name each** in TypeScript and Dart, which have no overloads: the method's name and the
  name of each parameter's type, such as `scaleIntInt` for `Scale(int value, int by)`. An overload without parameters
  keeps the method's name, and an out parameter's word is `Out` and its type's, such as `OutInt`, and a ref parameter's
  that is an array of one element is `Ref` and its type's, such as `RefInt`. When `ts` or `dart` is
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
- **An indexer is two methods**, `getItem` of its indexes and, when it has a `set` accessor, `setItem` of its indexes
  and the value, in every target, since TypeScript and Java have no indexer of their own. An element of it is a call of
  the one, and an assignment to it a call of the other, which gives no value, so the assignment is a statement of its
  own. A compound assignment and a step call both, so the object and the indexes have no side effect. Each accessor has a
  body. An indexer of a struct that is not readonly is called on a copy where C# copies the struct, as its other members
  are, unless its getter is readonly. An indexer that gives a span has no setter, and returns the span as [a span that a
  method returns](#a-span-that-a-method-returns) gives. An abstract, virtual or override indexer, one that takes a span
  or a ref, and one that gives a span and has a setter are refused with the rule `member`, and an element of one with
  `^n` or a range, as before.
- **An indexer that gives a ref, as `readonly ref T this[int i] => ref _items[i];`, is read only.** Its `getItem`
  returns the element's value, which is what a read of the element gives in C#. Its element is not a struct that is
  not readonly, which C# changes in place through the ref, or it is refused with the rule `member`. An assignment, a
  step or a compound assignment of its element is refused with the rule `expression`, as of an indexer without a
  setter, and so are `ref s[i]` and an argument passed by `ref`, `out` or `in`. `??=` of an
  element and an assignment whose value is read are refused with the rule `expression`, and a type with another member
  named `getItem` or `setItem` in the output with the rule `member`. A native type's indexer is refused with the rule
  `native`. It costs a call, as .NET's indexer is.
- **An object initializer sets members after the constructor runs**, as C# does. The output makes the object into a
  local, then assigns each member with `=` in order, as statements. An assignment, a return and any other expression
  take a local of their own, `t1_new`, made before the statement, which then reads the local. C# evaluates an
  assignment's target before the object, and the output makes the object first, so the target is a place no code can
  move: a local, a parameter, a field or a property of `this` or of a type, or an element of a local or a parameter at
  a local, a parameter or a constant that the object's creation does not assign, as `items[i]`. Another target, as
  `items[Next()]` or `box.Inner`, is refused with the rule `initializer`. Inside another expression, the statement
  evaluates the object once and nothing with a side effect before it, as a binding's values held in locals do in
  [escape-hatches.md](escape-hatches.md#each-value-once-and-in-cs-order). An object on the right of `&&` or `||` is
  made inside the `if` that writes the operator as statements, as that section gives. An object on the right of `??`,
  after a call in the same expression, or in a loop's condition is refused with that rule. An element of a collection
  expression or of a collection initializer is such an object when the elements before it have no side effect. A
  nested object initializer is refused with it too. It costs nothing.
- **A conditional whose branch is an object with an initializer or a with expression** is a local declared before the
  statement, `Waypoint t1_c;`, which an `if` assigns from the branch C# takes, and which the statement then reads. The
  branch's object is made inside the `if`. It is lowered where an object with an initializer is read into a local
  before its statement, and refused with the rule `initializer` elsewhere.
- **`new(...)` takes its type from C#**, and is written as `new Foo(...)` is. An object of a class of the sources is
  made in any expression, an argument, a member's target and an instance field's initializer included. A static
  field's value still names no other type of its unit, as the rule `load` holds.
- **A named argument is written in the order of the parameters**, so the output, which has no names, evaluates the
  arguments in C#'s order. A named argument may skip an optional parameter. The value of each optional parameter that a
  call leaves out is written as a literal, as C# compiles it. A default is a constant: a number, a char, a bool, a
  string or null. Named arguments out of order are refused with the rule `call`. It costs nothing.
- **A `params` parameter is the collection of its type**: an array, a span, or `List<T>`, `IList<T>`,
  `IReadOnlyList<T>`, `IEnumerable<T>` or `ImmutableArray<T>`, which is a list. A call that passes its elements, none,
  one or many, makes the collection at the call site with them, as the collection expression of them does, and
  evaluates them in C#'s order. A call that passes one value of the parameter's type passes it whole. A `params`
  parameter of another type, as `HashSet<T>`, is refused with the rule `member`. A call that passes the elements of an
  array of a type parameter whose type argument is an int, a long, a double, a char or a bool is refused with the rule
  `call`, because Java and TypeScript hold the array of a type parameter as an array of objects, which `int[]` and
  `Int32Array` are not. **The cost** is the new collection of each such call, which C# makes too.
  `tests/InauguralSwim.Tests/Samples/ParamsCalls.cs` calls params arrays, spans and lists of a method, a constructor, a
  primary constructor and a local function with no element, one, many, the collection and a collection expression, and
  the probe `ParamsCalls.Probe` gives .NET's results in every target.
- **An out parameter is an array of one element**, which the callee writes and the caller reads at index 0. A local
  that a method passes as `out` is that array for its whole life, and `out var v` declares it before the statement
  that holds it: before a loop, for a loop's condition, and at the start of a lambda whose body is an expression. `out _`
  passes a new array. The value is of any type the subset lowers. A nullable value and a span are
  in the arrays the bullets below give, and a tuple in an array of its object, as [Tuples](#tuples) gives. An int, a long, a
  double, a char, a bool, a string and an object of a class, an interface or a struct of the sources that is not
  generic are in the array of their type. Any other value, as a uint, a list, a dictionary, a set, an array, a delegate, a
  generic class or a type parameter, is in an array of its type, as an array of arrays holds its arrays. A uint is in a
  `number[]`, a `List<int>` and an `Integer[]`, because it has no array of its own. Java makes no
  array of a generic type, so it makes such an array with `GenericArray.of` of the feature `generic_array`, whose unchecked cast is
  inside the runtime. A struct that is not readonly is out only when it has a zero, as an array of it does.
- **An out nullable value, nullable struct and nullable tuple are in an array of their type**, as a type parameter's
  value is. A nullable value, a nullable enum, a nullable struct and a nullable tuple hold null until they are written:
  `(number | null)[]`, `List<int?>`, and `Integer[]`, `Boolean[]` or `Double[]` in Java, which reads the box as a
  nullable value. A nullable struct is the struct's object or null and a nullable tuple the tuple's object or null, as
  [Nullable values](#nullable-values) gives, and a struct that is not readonly is copied where C# copies it into the
  array. **The cost** is Java's box of each value written, as for a nullable value.
- **An out span is three arrays of one element**, `v_a`, `v_o` and `v_n`, which hold the span's array, offset and
  length, as a span is three values. A method's out span parameter is the three, a span local passed as out is the
  three for its whole life, and `out var v` and `out _` declare or make the three as they do one array. Each read of
  the span reads index 0 of each, and its array is not null there, because C# assigns an out value before it is read. An
  assignment reads the new offset and length before it writes the three, as a span local's does. A method that returns
  a span does not return its out span parameter or a span local passed as out, which is refused with the rule
  `span-return`. The output knows the array of a returned span only when it is a slice of a span parameter or a span
  field. **The cost** is three arrays of one element for each such local and each discard.
- **An out parameter of a type parameter**, as `bool TryGet(out T value)`, takes `T[]` in Java and `(T | null)[]` in
  TypeScript, which an array of ints is not. So a local of an int, a long, a double, a char or a bool that a method
  passes to such a parameter is an array of the boxed value for its whole life: `Integer[]` in Java, read as its
  value, and `number[]` and `List<int>` that hold 0 until it is written in TypeScript and Dart. Such a local passed to
  another out parameter of its type too, and an out parameter of the method passed to one, are refused with the rule
  `out`, because the two arrays differ in Java. A value of a type parameter read from its array is the type parameter's,
  which Dart writes as `value[0] as T`, so a type argument that holds null reads null.
- **A ref parameter is an array of one element, as an out parameter is**, unless it is of a struct of the sources that
  is not readonly, a `ref struct` included. The callee reads and writes the element, and the caller reads it after the
  call. A local that a method passes by `ref` to a method of the sources is that array for its whole life, and a for
  statement whose local is one declares its locals before the loop, in a block that ends with the loop. A ref
  parameter passes its array on by `ref` or as `out`. The value is of the types an out parameter takes but a nullable
  value, a nullable struct and a nullable tuple, which are refused with the rule `out`, and a ref
  parameter of a type parameter takes the array of the boxed value in Java, as an out one does. A struct that is not
  readonly is one object in the output, which its ref parameter holds, so the callee changes the caller's struct in
  place, and an assignment of the whole struct to the parameter is refused with the rule `struct-copy`. A ref parameter
  of a span is refused with the rule `span`. **The cost** is that of an out parameter: one array of one element each
  time such a local is declared.
- **An out or ref argument of a field, an element of an array or a span, or a parameter passed by value is copied in and
  out.** No array
  of one element holds such a place for its whole life, so the output reads the object and the index that name it into
  locals, copies the place into a new array of one element, and runs the call before its statement in a `try` whose
  `finally` writes the element back to the place. So the place holds what the callee wrote when the call returns, and
  when it throws. The call's value is read into a local that the statement reads, and a void call is its statement.
  `Swap(ref _count, ref marks[i]);` is `let t1_r = new Int32Array(1); t1_r[0] = this._count; let t2_r = ...; try {
  swap(t1_r, t2_r); } finally { this._count = t1_r[0]; marks[i] = t2_r[0]; }` in TypeScript, and the same in Dart and
  Java. An out argument is copied in too, so a callee that throws before it writes the parameter leaves the place as it
  was, as C# does. **What differs from .NET:** .NET's callee works on the place itself, so a callee that reads or writes the place
  another way during the call, as through the field of `this`, sees it change when it writes the parameter, and the
  output's does not. The call is read before its statement only where that keeps C#'s order, as a call with a binding
  is, and its object and its other arguments have no side effect, or are lambdas. The right of `&&` and `||` and a
  branch of a conditional are read in an `if` of their own before the statement, so `count == numbers.Length ||
  !TryNumber(text, out numbers[count])` reads the call only when C# does. An operand of an operator that evaluates both
  operands, as `&`, may be such a call too, as `Read(a, out n[0]) & Read(b, out n[1])`, because it is read before the
  statement in its turn. Otherwise, as in a loop's condition, it is refused with the rule `out`. **The cost** is an array
  of one element per such argument at each call. An out or ref argument of anything else is refused with the rule
  `out`.
- **An `in` or a `ref readonly` parameter is a value parameter**, which the callee does not write. A struct that is not
  readonly is passed as its object without a copy, as .NET passes a reference, and a member of it that is not readonly
  is called on a copy, as C# calls it. An int, a string, an object of a class and a readonly struct are passed as their
  value, so a callee that changes the caller's variable during the call, as a field it writes, does not see the change
  in its parameter, which .NET's callee sees through the reference. It costs nothing.
  `tests/InauguralSwim.Tests/Samples/RefParameters.cs` passes ints, strings, objects of a class, a readonly struct, a
  struct that is not readonly and a type parameter by ref, by in and by ref readonly, and the probes
  `RefParameters.ProbeInts`, `RefParameters.ProbePlaces`, `RefParameters.ProbeObjects` and `RefParameters.ProbeStructs`
  give .NET's results in every target. `ProbePlaces` passes fields, elements of an array and a parameter by ref, and a
  callee that writes its ref parameter and throws.
- **An out argument is a local, an out or ref parameter of the method, a field, an element of an array or a span, a
  parameter passed by value or a discard**, and `out var` in a field's initializer or a constructor's `: this(...)` is refused. **The cost** is one array of one
  element in every target each time such a local is declared and for each discard, where .NET passes a reference. A
  JIT may remove the array when it inlines the call, and that was not measured.
- **A nested type is a type of its own** in every target, named with the names of the types around it joined, as
  `AccountEntry` for `Account.Entry`, in a file of its own. It reads the private members of the types around it, so a
  type with nested types writes its private members as public. Its name is its own within its unit, as every type's
  is.
- **A reference that may be null is typed so in TypeScript and Dart.** Where C#'s flow analysis knows it is not null,
  both write `!`, because Dart does not promote a field after a null check. C# types a `var` local as one that may be
  null, so the output types it so only when a value that may be null is assigned to it. Java's references may all be
  null. [Strings](#strings) gives `?.`, and `??` is written as [Nullable values](#nullable-values) gives it.
- **An array of objects holds null in every target until it is written**, as .NET's does. Its elements are typed as
  ones that may be null, so a read of `Foo[]` is asserted with `!`.
- **An array with elements is made in any expression**, of `int`, `long`, `double`, `char`, `bool`, `string`, or a
  class or a struct of the sources. A static readonly field's array holds constants of `int`, `long`, `double`, `char`
  or `bool`, and each target makes it once,
  when the class is loaded. An array that a call takes in the field's value is the call's, and holds any elements. **The cost**: TypeScript and Dart make a list of the elements and copy it into the typed
  array, two allocations where .NET and Java make one. An array of objects is one allocation in every target. An array
  made with a spread is made as a list and copied, as [Lists](#lists) gives.
- **String equality is ordinal**, as C#'s `==` is. Java calls `Objects.equals`, because its `==` compares references.
- **A delegate of an instance method reads its object once**, where C# makes the delegate. TypeScript writes the object
  twice, in `x.m.bind(x)`, so the object has no side effect.
- **A lambda captures `this` and the locals and parameters of the member around it**, as
  [Local functions and lambdas](#local-functions-and-lambdas) gives. Each target makes a new function each time a
  lambda runs, as .NET does for one that captures. .NET caches a lambda that captures nothing and the targets do not, so code that
  makes one often holds it in a field.
- **A switch is over a value of any type of the subset.** A case is a constant or a pattern of [Patterns](#patterns),
  with or without `when`, or `default`. The value is read once, into a local unless it is a name, and into a local when
  a case declares a local. The `break` that ends a section is dropped,
  and another `break` out of the switch is refused. A local of a section is used in that section only, because the
  output scopes it there. An `if` chain costs a comparison per case before the one that matches, where .NET may jump.
- **A switch expression ends with the arm `_` without `when`**, which the output takes when no other arm matches.
  Another arm may have `when`. Its value has no side effect, because each arm's test reads it again. An arm that reads
  values into locals, as a call that returns a span does, makes the switch expression a local declared before its
  statement, which an `if` chain of the arms' tests assigns from the arm C# takes, after that arm's own locals, where the
  statement can read it into a local, as [A span that a method returns](#a-span-that-a-method-returns) gives.
- **A discard assignment, `_ = value;`, evaluates the value for its effects** in C#'s order, in a statement, an
  expression-bodied member and a lambda's expression body. A call, `new`, a property read and any other value are a
  statement of their own. A conditional and a switch expression are an `if` chain whose branches discard their values,
  so a branch evaluates only what C# evaluates, and a branch that reads nothing is left out. A value that reads nothing,
  as a local, a parameter, `this` or a constant, is not written. Java's statement is a call, an assignment, `++`, `--`
  or `new`, so the pass `ReadsAsLocals`, which a target without `Profile.ValueStatements` takes, makes a statement that
  only reads, as of a field, an auto-property or an element, a local of its own, `t1_discard`. A value outside the
  subset is refused with its own rule. It costs nothing, and a local in Java.
- **The statements are** locals, local functions, assignments, deconstructions, `if`, `while`, `do`, `for`, `foreach`
  over a span, an array, a string, a [list](#lists) or an enumerator of the sources, `switch`, `return`, `break`, `continue`, `throw`, `try`, `using`, blocks and
  `unchecked` blocks.
- **`foreach` over a string is a `for` over its indexes**, of `charCodeAt`, `codeUnitAt` and `charAt`, which reads the
  string and its length once.
- **`foreach` over a value whose `GetEnumerator` is a method of the sources is the loop C# compiles**: a local of what
  `GetEnumerator()` gives, and a `while` over its `MoveNext()` whose body starts with the local of its `Current`, as
  `let t1_e: Walker = g.walk().getEnumerator(); while (t1_e.moveNext()) { let x: number = t1_e.current; ... }`. A struct
  enumerator that is not readonly is copied where C# copies it, as
  [Records and structs](#records-and-structs) gives, so a `GetEnumerator` that returns `this` walks a copy. `MoveNext` and
  `Current` are members of the sources. An enumerator with a `Dispose`, an extension `GetEnumerator` and one with
  parameters are refused with the rule `statement`, as is `IEnumerable<T>` of .NET on a type of the sources.
- **Arrays are `int[]`, `long[]`, `double[]`, `char[]`, `bool[]` and `string[]`, arrays of the sources' classes,
  interfaces and structs that are not generic, arrays of lists, dictionaries and sets, of a type parameter, of a generic
  class or interface of the sources and of tuples, and arrays of those arrays**, made with `new T[n]`, with their
  elements, with `Array.Empty`, with `ToArray` of a list or by `Array.Resize`.
  An array of a readonly struct holds null until it is written, where .NET holds the zero struct, as a field of a struct
  does in [Records and structs](#records-and-structs). An array of a struct that is not readonly holds a new zero struct
  in each element, as that section gives. A multidimensional array, `int[,]`, is refused with the rule `type`. An array
  of arrays is the target's own:

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int[][]`, `string[][]` | `(Int32Array \| null)[]`, `((string \| null)[] \| null)[]` | `List<Int32List?>`, `List<List<String?>?>` | `int[][]`, `String[][]` |
| `new int[n][]` | `new Array<Int32Array \| null>(n).fill(null)` | `List<Int32List?>.filled(n, null)` | `new int[n][]` |
| `int[][] g = [[1, 2], [3]];` | `[new Int32Array([1, 2]), new Int32Array([3])]` | `<Int32List?>[...]` | `new int[][] {new int[] {1, 2}, new int[] {3}}` |
| `g[i][j]` | `g[i]![j]` | `g[i]![j]` | `g[i][j]` |
| `List<int>[]`, `List<int>?[]`, `T?[]` | `(number[] \| null)[]`, `(T \| null)[]` | `List<List<int>?>`, `List<T?>` | `java.util.List<Integer>[]`, `T[]` |
| `new List<int>[n]`, `new T[n]` of a `T : class` | `new Array<number[] \| null>(n).fill(null)` | `List<List<int>?>.filled(n, null)` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, n)`, `GenericArray.<T>of(Object.class, n)` of the feature `generic_array` |
| `List<int>[] a = [[4], [5, 6]];` | `[[4], [5, 6]]` | `<List<int>?>[<int>[4], <int>[5, 6]]` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, new Object[] {...})` |
| `rows.ToArray()` of a `List<List<int>>` | `rows.slice()` | `List<List<int>?>.of(rows, growable: false)` | `rows.toArray(GenericArray.<java.util.List<Integer>>of(java.util.List.class, 0))` |
| `(double X, double Y)[]`, `new (double, double)[n]` | `([number, number] \| null)[]`, `new Array<[number, number] \| null>(n).fill(null)` | `List<(double, double)?>`, `List<(double, double)?>.filled(n, null)` | `SamplesTupleDoubleDouble[]`, `new SamplesTupleDoubleDouble[n]` |
| `a[i..j]`, `a[i..]`, `a[1..^1]` | `a.slice(i, j)`, `a.slice(i, a.length)`, `a.slice(1, a.length - 1)` | `a.sublist(i, j)` and so on | `java.util.Arrays.copyOfRange(a, i, j)` and so on |
| `Make()[1..]`, `a[Next()..]` | `let t1_r = make();` before the statement, then `t1_r.slice(1, t1_r.length)`, and `let t2_s = next();`, then `a.slice(t2_s, a.length)` | the same | the same |

- **A range of an array is a new array of the run, and a range of a string a new string**, as in .NET, so a later
  write to the array is not seen through it. A range of a span is a slice of the span, which [Spans](#spans) gives, and
  sees the array's writes. A bound with a side effect is read into a local before the statement, because the output
  writes the start twice. A collection with a side effect is too, where the range has no end or an index from the end,
  which read its length, or where a bound is read into a local. Where a local before the statement would change what
  runs first, as in the condition of a loop, either is refused with the rule `span` or `expression`. A range of an array
  of structs that are not readonly is refused with the rule `struct-copy`, because the new array would share each struct
  with the old. As with an index, the output does not check a range: TypeScript's `slice` and `substring` clamp a run
  past the end where .NET throws, and Java's `copyOfRange` pads it. A range of a `List<T>` is its `GetRange`, as
  [Lists](#lists) gives. A range of a span of chars that a switch or a pattern tests is refused with the rule `span`, as
  a switch over the span is. A range of another collection, as an `ImmutableArray<T>`, is refused with the rule
  `expression`.

- **An array of arrays holds null until its elements are written**, as .NET's does, so a read of one is asserted with `!`
  where C# knows it is not null. It costs nothing more than the arrays it holds.
- **An array of lists, of a generic type or of a type parameter constrained to `class` holds null until it is
  written**, as .NET's does. A new array of a count, `Array.Resize` and `Array.Clear` of an array of a type parameter
  that is not constrained to `class` are refused with the rule `expression`, because .NET holds `default` of the type
  parameter there, the zero of a type argument that TypeScript and Java erase, as `default` of it is refused. Such an
  array made with its elements, by `ToArray` or by `Array.Empty` is in the subset. Java's `new` makes no array of a
  generic type, so the pass `GenericArraysAsFeature`, which a target without
  `Profile.GenericArrays` takes, makes each such array with `GenericArray.of` of the feature `generic_array`. The array is
  of the erased class of its elements, as `List[]` or `Object[]` for a type parameter, and its unchecked cast is
  inside the runtime. **The cost** in Java is a reflective `Array.newInstance` per array and, for an array with its
  elements, a copy of them from an `Object[]`, which was not measured.
- **An array of a type parameter is read where its type is the type parameter's.** A field, a property or a method's
  return of a type of the sources whose type is `T[]`, read where `T` is another type, as `box.Make(2)` of a `Box<string>`,
  is refused with the rule `type`, because Java's array is an `Object[]`, which a cast to `String[]` fails. An array of a
  type parameter constrained to an interface is refused with the rule `type` too, because Java erases it to an array of
  the interface.
- **An array of tuples holds null until its elements are written**, where .NET holds the tuple of zeros, as an array of a
  readonly struct does. A read of an element is asserted with `!`, because a tuple is never null in C#. Java's array is
  of the class of the tuple's shape, which is not generic, so it takes no feature.

`tests/InauguralSwim.Tests/Samples/GenericArrays.cs` makes, reads, writes, grows, clears and deconstructs arrays of lists,
of nullable lists, of dictionaries, of a type parameter, of a generic class and of tuples, and the probe `GenericArrays.Probe` gives
.NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Discards.cs` discards calls, getters with effects, fields, auto-properties, an
element, conditionals and switch expressions of calls, a delegate, and reads and calls in lambdas, and the probe
`Discards.Probe` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Ranges.cs` takes ranges of arrays, strings, lists and spans, from the start, to the
end and from the end, of a call's array, with bounds of calls and in `?[]`, writes the originals after and reads the
slices. It reads indexes that choose between the start and the end, as `part[atStart ? 0 : ^1]`, and `^1` of a value
C# is told is not null, as `a![^1]`. The probe `Ranges.Probe` gives .NET's results in every target.

## Lists

`List<T>` is each target's own list: an array in TypeScript, a `List` in Dart and a `java.util.List` in Java, which
`new` makes as a `java.util.ArrayList`. `IList<T>`, `IReadOnlyList<T>` and `IEnumerable<T>` are the same type in the
output, because a value of them is a list in the subset: C# converts a list or an array to them, and the transpiler
takes nothing else. An array converted to one is the array, or a view of it, as the table gives. `ImmutableArray<T>`
is the same type too: a list that no member of the subset changes. So is `ReadOnlyCollection<T>`, which is the list
it wraps. The members are bindings of the built-in
binding file, `src/InauguralSwim/bindings.json`, and the table below is its templates, except the creation, the
indexer, `foreach`, a collection expression and `ToArray`, which no template can say.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `List<int>`, `IList<Racer>`, `IReadOnlyList<string>`, `IEnumerable<int>` | `number[]`, `Racer[]`, `string[]`, `number[]` | `List<int>`, `List<Racer>`, `List<String>`, `List<int>` | `java.util.List<Integer>`, `java.util.List<Racer>` and so on |
| `List<Racer?>` | `(Racer \| null)[]` | `List<Racer?>` | `java.util.List<Racer>` |
| `IReadOnlyList<int> l = ints;` of an `int[]`, as of a `double[]`, a `long[]` or a `char[]` | `ints as unknown as number[]` | `ints` | `ListViews.of(ints)` of the feature `list_views` |
| `IReadOnlyList<bool> l = flags;`, `IList<Spot> l = spots;` of an array of structs | `flags`, `spots` | `flags`, `spots` | `ListViews.of(flags)`, `ListViews.<Spot>of(spots)` |
| `IEnumerable<Racer> l = racers;` of a `Racer[]`, as of a `string[]` | `racers as unknown as Racer[]` | `racers.cast<Racer>()` | `ListViews.<Racer>of(racers)` |
| `IReadOnlyList<Shape> l = circles;` of a `List<Circle>` | `circles` | `circles` | `ListViews.<Shape>readOnly(circles)` |
| `new List<int>()`, `List<int> l = [];` | `[]` | `<int>[]` | `new java.util.ArrayList<Integer>()` |
| `new List<int>(n)` | `[]` | `<int>[]` | `new java.util.ArrayList<Integer>(n)` |
| `List<int> l = [1, x];` | `[1, x]` | `<int>[1, x]` | `new java.util.ArrayList<Integer>(java.util.Arrays.<Integer>asList(1, x))` |
| `new List<int> { 1, x }`, `new List<int>(n) { 1, x }` | `[1, x]` | `<int>[1, x]` | as `[1, x]` |
| `List<int> l = [0, .. a, 4, .. b];` of a list, a set or an array | `[0, ...a, 4, ...b]` | `<int>[0, ...a, 4, ...b]` | `new ListSpread<Integer>().add(0).addAll(a).add(4).addAll(b).toList()` of the feature `list_spread` |
| `int[] c = [.. l, 1];`, `Racer[] r = [.. l];` | `Int32Array.from([...l, 1])`, `[...l].slice()` | `Int32List.fromList(<int>[...l, 1])`, `List<Racer?>.of(<Racer?>[...l], growable: false)` | as `ToArray` of the `ListSpread`'s list |
| `new List<int>(other)` | `Array.from(other)` | `List.of(other)` | `new java.util.ArrayList<>(other)` |
| `l.Count` | `l.length` | `l.length` | `l.size()` |
| `ImmutableArray<int> a = [1, x];`, `a.Length`, `a.IsEmpty` | `[1, x]`, `a.length`, `a.length === 0` | `<int>[1, x]`, `a.length`, `a.isEmpty` | as a list, `a.size()`, `a.isEmpty()` |
| `l[i]`, `l[i] = v` | `l[i]`, `l[i] = v` | the same | `(int) l.get(i)`, `l.set(i, v)` |
| `l[i..j]`, `l[..^1]` of a `List<T>` | `ListMembers.getRange<number>(l, i, j - i)`, `getRange(l, 0, l.length - 1)` of the feature `list_members` | the same | `ListMembers.<Integer>getRange(l, i, j - i)` and so on |
| `l[^1]`, `a[^n]`, `text[^1]` | `l[l.length - 1]`, `a[a.length - n]`, `text.charCodeAt(text.length - 1)` | `l[l.length - 1]` and so on | `(int) l.get(l.size() - 1)`, `a[a.length - n]`, `text.charAt(text.length() - 1)` |
| `l[i] += v`, `l[i]++` | `l[i] += v`, `l[i]++` | the same | `l.set(i, l.get(i) + v)`, `l.set(i, l.get(i) + 1)` |
| `l.Add(v)`, `l.AddRange(m)` | `l.push(v)`, `listAddRange(l, m)` of the feature `list_add_range` | `l.add(v)`, `listAddRange(l, m)` | `l.add(v)`, `l.addAll(m)` |
| `l.Insert(i, v)`, `l.RemoveAt(i)`, `l.Clear()` | `l.splice(i, 0, v)`, `l.splice(i, 1)`, `l.length = 0` | `l.insert(i, v)`, `l.removeAt(i)`, `l.clear()` | `l.add(i, v)`, `l.remove(i)`, `l.clear()` |
| `l.Contains(v)`, `l.IndexOf(v)` | `l.includes(v)`, `l.indexOf(v)` | `l.contains(v)`, `l.indexOf(v)` | `l.contains(v)`, `l.indexOf(v)` |
| `l.Reverse()` | `l.reverse()` | `listReverse(l)` of the feature `list_reverse` | `java.util.Collections.reverse(l)` |
| `l.Sort((a, b) => a - b)`, `l.Sort(Compare)` | `l.sort((a: number, b: number): number => a - b)`, `l.sort(Owner.compare)` | `l.sort(...)` | `l.sort(...)`, `l.sort(Owner::compare)` |
| `l.Sort()` of ints | `l.sort((a, b) => a - b)` | `l.sort()` | `l.sort(null)` |
| `l.Exists(p)`, `l.TrueForAll(p)` | `l.some(p)`, `l.every(p)` | `l.any(p)`, `l.every(p)` | `l.stream().anyMatch(p)`, `l.stream().allMatch(p)` |
| `l.FindIndex(p)` | `l.findIndex(p)` | `l.indexWhere(p)` | `ListMembers.<Integer>findIndex(l, p)` of the feature `list_members` |
| `l.FindAll(p)` | `l.filter(p)` | `l.where(p).toList()` | `l.stream().filter(p).collect(java.util.stream.Collectors.toCollection(java.util.ArrayList::new))` |
| `l.ConvertAll(c)` | `l.map(c)` | `l.map(c).toList()` | `l.stream().map(c).collect(...)`, as `FindAll` |
| `l.Remove(v)` | `ListMembers.remove<number>(l, v)` | `l.remove(v)` | `ListMembers.<Integer>remove(l, v)` |
| `l.FindLast(p)` | `ListMembers.findLast<Racer>(l, p)` | the same | `ListMembers.<Racer>findLast(l, p)` |
| `l.AsReadOnly()`, `new ReadOnlyCollection<Racer>(l)`, `r.Count`, `r.Contains(x)`, `r.IndexOf(x)` of a `ReadOnlyCollection<Racer>` | `l`, `r.length`, `r.includes(x)`, `r.indexOf(x)` | `l`, `r.length`, `r.contains(x)`, `r.indexOf(x)` | `l`, `r.size()`, `r.contains(x)`, `r.indexOf(x)` |
| `l.Find(p)`, `l.RemoveAll(p)`, `l.GetRange(i, n)`, `l.RemoveRange(i, n)`, `l.InsertRange(i, m)`, `l.Reverse(i, n)` | `ListMembers.find<Racer>(l, p)` and so on | the same | `ListMembers.<Racer>find(l, p)` and so on |
| `l.ToArray()` of ints, doubles | `Int32Array.from(l)`, `Float64Array.from(l)` | `Int32List.fromList(l)`, `Float64List.fromList(l)` | `l.stream().mapToInt(Integer::intValue).toArray()`, `mapToDouble` |
| `l.ToArray()` of strings, objects | `l.slice()` | `List<Racer?>.of(l, growable: false)` | `l.toArray(new Racer[0])` |
| `foreach (var x in l)` | a `for` over an index | the same | the same, with `get` |
| `foreach (var (name, length) in legs)` of positional records | a `for` over an index, then `let name: string = t4_e.name;` | the same | the same, with `get` |
| `l is { Count: > 2 }` | `l !== null && l!.length > 2` | the same, with `!=` | `l != null && l.size() > 2` |

- **Java holds a list's elements boxed**, as [Generics](#generics) gives for a type argument: `List<int>` is
  `ArrayList<Integer>`. Java reads an element of an int, a double, a char or a bool as its value, as `(int) l.get(i)`, so
  two elements compare as numbers. **The cost** is Java's: an allocation for each int outside -128 to 127, each double
  and each char above 127 that is stored, which was not measured. TypeScript holds numbers in an array of numbers, and
  Dart's VM holds a `List<int>` unboxed where it can, which was not measured either.
- **Java writes an element with `set`**, which gives the element it replaced, so an assignment to an element of a list is
  a statement of its own, or a part of a for statement's header. `ListElementsAsCalls` writes a compound assignment and
  `++` of one as `set` of `get`, so the list and the index are locals, parameters, fields or constants there, and the
  element is not a char, whose arithmetic gives an int in Java. When `java` is a target, anything else is refused with
  the rule `list`.
- **An array converted to a list type is the array, or a view of it, and is not copied.** C# converts an array to
  `IList<T>`, `IReadOnlyList<T>` and `IEnumerable<T>` where it passes, returns, assigns or holds one, and the list it
  gives reads and writes the array's elements. So a write to an element of the array after is read through the list,
  and a write through an `IList<T>` is read from the array, in every target. TypeScript's array and Dart's `List` are
  their list already. TypeScript asserts the type of a typed array, as `Int32Array` is, and of an array whose elements
  may be null, whose methods of the subset a typed array has too. Dart's typed lists are a `List`, and Dart casts an
  array whose elements may be null with `cast`, a view that checks each element it reads. Java's list type is
  `java.util.List`, so a view is a list: `ListViews.of` of the feature `list_views` is `java.util.Arrays.asList` of an
  array of objects and strings, and a class of its own of an array of ints, longs, doubles, chars or bools, which boxes each
  element it reads. A null array is a null list. An array of a derived class is a list of its base by the covariance of
  arrays, as `IReadOnlyList<Shape>` of a `Circle[]`. An array of structs that are not readonly gives copies, as a list
  of them does. The list has the array's length, so `Add`, `Insert`, `RemoveAt` and `Clear` of it throw
  `NotSupportedException` in .NET. The output does not hold to that: TypeScript adds to an array of objects or strings,
  and the other targets throw their own exception. **The cost** in Java is a view of each conversion and a box of each
  element of a primitive type that is read, and in Dart a check of each element read through a cast, which was not
  measured.
- **A list converts by variance to a list of a base type or an interface of its elements**, as `List<Circle>` to
  `IEnumerable<Shape>` or `IReadOnlyList<IPriced>`, and a list of lists to a list of read-only lists. TypeScript's arrays and
  Dart's lists are covariant, so the list is itself. Java's generics are not, so `ListViews.readOnly` of the feature
  `list_views` is `java.util.Collections.unmodifiableList`, a read-only view that sees the list's later changes. C#
  converts by variance only to `IEnumerable<T>` and `IReadOnlyList<T>`, which have no member that changes the list. A
  list of tuples converts to a list of the same tuples whose elements C# names otherwise, as `List<(int, string)>` to
  `IReadOnlyList<(int Rank, string Name)>`, which is the list itself in every target, because the output does not
  write the names.
- **A view is another object** in Java, and the cast of Dart is too, so a list made of an array, or by variance, in Java
  and of an array whose elements may be null in Dart is not the same reference as another made of the same array or
  list. So `==` of two such lists, and the equality of two records that hold them, is false there, where .NET's is
  true. TypeScript's list is the array itself. Code that compares lists by reference converts the array once and keeps the list.
- **`foreach` over a list reads the list and its count once**, as a `for` over its indexes, and allocates nothing. The
  body does not add or remove elements, as in .NET, which throws where it does. The output does not check it.
- **`Sort` is the target's own sort, and no sort is stable in every target.** .NET's `List.Sort` is an introsort, which is
  not stable. TypeScript's `sort` and Java's `List.sort`, a TimSort, are stable. Dart's `sort` is an insertion sort up to
  32 elements and a quicksort above, which is not stable. So elements that the comparison finds equal may end in another
  order in each target. A comparison that orders every two elements that differ, as by a key and then by a unique
  number, gives one order everywhere. Code that needs one order of equal elements on every target sorts with a sort
  written in the subset, as `tests/InauguralSwim.Tests/Helpers/StableSort.cs` is. Java's sort may throw for a comparison
  that is not consistent, where .NET does not.
- **`Contains`, `IndexOf` and `Remove` compare as .NET's `Equals` does** for ints, longs, chars, bools, strings by their
  characters, and objects of classes by their references. A list of doubles and a list of records or readonly structs are refused
  with the rule `call`: the targets do not agree with .NET on a double's NaN and -0.0, and TypeScript compares an object
  by its reference. Search those with `==` in a loop.
- **`AddRange` takes a list**, as every `IEnumerable<T>` of the subset is, the list itself included. TypeScript and Dart
  write the feature `list_add_range`, a loop over the count read once: `push` of a spread passes each element as an
  argument, and a call takes a bounded number of them, and Dart's `addAll` throws when a list adds itself. Java's
  `addAll` copies its argument first. Dart writes the feature `list_reverse`, because Dart's `reversed` is a view that a copy would allocate.
- **A collection initializer is a collection expression**: `new List<int> { a, b }` adds its values in order, as
  `[a, b]` does, so it is written as `[a, b]` is. An element that is itself an initializer, as `{ { a } }`, is refused
  with the rule `initializer`.
- **A spread adds the elements of a list, a set or an array in order**, of the collection's element type, or of a list
  type of it, as `List<T>` in `IReadOnlyList<T>`. TypeScript and Dart write their own spread. Java has none, so the
  feature `list_spread` adds each element and copies each collection where Java evaluates it, and boxes the elements
  of an array of ints, longs, doubles, chars or bools. C# leaves it open whether a spread is read before or after
  the elements after it are evaluated, and the output reads it in its place. An array of strings or objects holds null
  in the output, so its spread makes a collection whose elements may be null, or the rule `expression` refuses it. A
  struct that is not readonly is copied in C#, so a spread of one is refused with the rule `struct-copy`. An array of
  longs, chars or bools made with a spread is refused with the rule `expression`, because Java has no stream of them.
  **The cost**: Java's `ListSpread` holds a list that a set or an array then copies, and an array is made as a list in
  every target, then copied, which was not measured.
- **A predicate is called as .NET calls it**: `Exists`, `TrueForAll`, `Find` and `FindIndex` call it on each element
  from the first until one decides, `FindLast` on each from the last until one matches, and `FindAll`, `ConvertAll` and `RemoveAll` once on each element in order. The
  feature `list_members` is C# of the subset, generic in the list's element type, which `CSharpFeatureTests` holds to
  `List<T>`: `RemoveAll` keeps the elements that do not match in their order and gives how many it removed, and
  `GetRange`, `RemoveRange` and `Reverse` throw `ArgumentOutOfRangeException` or `ArgumentException` where .NET does.
  `InsertRange` copies what it inserts first, so a list may insert itself. **The cost** in Java is a stream for each
  `Exists`, `TrueForAll`, `FindAll` and `ConvertAll`, which was not measured.
- **`Sort()` without a comparison takes a list of ints**, which every target orders as .NET does. Another element type
  is refused with the rule `call`, because each target orders doubles, strings and objects by another comparer.
- **`Find` and `FindLast` take a list of objects**, whose default where nothing matches is null. Of a list of values they
  are refused with the rule `call`. `Find`, `FindLast`, `FindAll`, `GetRange`, `InsertRange` and `ConvertAll` of a list of structs that are not
  readonly are refused with the rule `struct-copy`, because C# copies the structs into what they give and the output
  would share them.
- **`Count` is read in a property pattern**, as `points is not { Count: >= 2 } pts`, by its binding. A property pattern
  reads any property with a binding so, and the `Count` of a dictionary or a set as its size.
- **`foreach` deconstructs the elements of a list or an array** of positional records, each local read from the
  property of its parameter, as `foreach (var (name, length) in legs)`, and of tuples, as a set's are. An array of
  tuples is refused with the rule `type`, so its loop does not run. A deconstruction is not nested, and
  a record's own `Deconstruct` that C# did not write is refused with the rule `statement`.
- **A capacity is Java's only**, so TypeScript and Dart leave it out, and it has no side effect, or the rule `expression`
  refuses it. `new List<T>(other)` copies the list.
- **`^n` of an index is the length less n**, of a list, an array, a string or a span, and of the start or the end of a
  range of a span, an array or a string, as `span[1..^1]`. A conditional of a `System.Index`, as `a[c ? 0 : ^1]`, is the
  conditional of each branch's position, `a[c ? 0 : a.length - 1]`. The output reads the collection twice, so it has no
  side effect, or the rule `expression` refuses it. `a![^1]` has none when `a` has none. Another `System.Index` value, as
  a local of the type, is refused with the rule `type`. As with any index, the output does not check it.
- **The output does not check an index**, where .NET throws: an index past the end reads `undefined` in TypeScript, and
  `splice` takes an index past the end. Dart and Java throw. As with an array, .NET's tests hold it.
- **`ImmutableArray<T>` is made by a collection expression**, and read with `Length`, `IsEmpty`, the indexer, `Contains`,
  `IndexOf` and `foreach`, as a list's are. A static field or property may hold one, because no member of the subset
  changes it. Its `default`, whose array is null in .NET, is null in the output. A member that makes a new one, as `Add`,
  and `ImmutableArray.Create` are refused with the rule `call`, by their names.
- **A `ReadOnlyCollection<T>` is the list it wraps.** `AsReadOnly()` of a list and `new ReadOnlyCollection<T>(list)`
  give the list, which .NET wraps without a copy, so each sees what the list gains after, as in .NET. Its `Count`,
  indexer, `Contains`, `IndexOf` and `foreach` are the list's. **The difference** is the identity: the output's
  collection is the list itself, so `object.ReferenceEquals` or `==` of the two through `IReadOnlyList<T>` is true where
  .NET's is false. The output does not check it. A class that derives from `ReadOnlyCollection<T>` is refused, as a
  class that derives from another class of .NET is.
- **`Array.AsReadOnly` is refused by design** with the rule `call`. .NET's collection is a view of the array, so it sees
  what the array is written after, and Java's array is not its list, so the output could only copy it. Code that reads
  an array as a list makes a list of it, as `List<T> items = [.. array];`, and reads that.
- **A list is compared by its reference** in every target, with `==` and as a field of a record. C# compares two
  ImmutableArrays by their arrays' references, so a record that holds one compares it as it compares a list. Java's `ArrayList` compares
  its elements in `equals`, so a record's equality compares a list field with `==` and hashes it with
  `System.identityHashCode` there.
- **What stays refused.** With the rule `type`: a string where C# converts it to a list type, because the
  output's value would not be a list; an array of arrays or a list of arrays converted to a list of lists, as `int[][]`
  to `IEnumerable<IEnumerable<int>>`, because each target's inner array is not its list; and `ICollection<T>`,
  `IReadOnlyCollection<T>` and the other collections of .NET. With the rule `call`: a member without a binding, by its name, such as
  `BinarySearch` and `Sort(IComparer<T>)`, `Sort()` of elements other than ints, `Find` of values, and `ToArray` of a list of chars or bools,
  because Java has no stream of them. With the rule `initializer`: a list's initializer of an indexer, as
  `new List<int> { [0] = 1 }`. With the rule `static-state`: a static field of a list type, which is global mutable
  state. With the rule `expression`: a spread of another type, as of a dictionary or of a list of another element type,
  and a collection expression with a spread of another collection than a list, a set or an array. With the rule
  `linq`: LINQ over a list, as [Refused](#refused) gives.

`tests/InauguralSwim.Tests/Samples/ListWork.cs` fills, sorts with a comparison, searches and enumerates lists of ints and
of a class of the sources through `List<T>`, `IList<T>`, `IReadOnlyList<T>` and `IEnumerable<T>`, with arrays of arrays,
and the probe `TranspileProbe.ProbeFrameworkLists` gives .NET's results in every target. `Samples/ListCalls.cs` calls each member above that takes
a predicate, a converter or a range, reads `Count` in property patterns, and runs `foreach` over struct and class
enumerators of the sources, strings and the deconstructed records of a list and an array, and the probe `TranspileProbe.ProbeListMembers` gives
.NET's results in every target.
`Samples/ArraysAsLists.cs` passes, holds and returns arrays of ints, strings, records, structs, doubles, longs, chars,
bools, lists and arrays as `IReadOnlyList<T>`, `IList<T>` and `IEnumerable<T>`, writes each array after and reads the
list, writes through an `IList<T>` and reads the array, copies such a list, converts lists and arrays of a derived class
to lists of its base and of an interface, and converts a list of tuples to lists of tuples named otherwise, and the probe `ArraysAsLists.Probe` gives .NET's results in every target.
`Samples/StackWork.cs` reads a static ImmutableArray, ones
of a switch expression and records that hold one, and the probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `tests/InauguralSwim.Tests/Samples/Gathered.cs` makes
lists, sets and arrays with spreads of lists, sets and arrays, with collection initializers of lists, sets and
dictionaries, assigns objects with initializers to elements of an array, a list and a dictionary and from a
conditional's branches, and makes spans of collection expressions, constant strings and static tables, and the
probe `TranspileProbe.ProbeGatherings` gives .NET's results in every target.

## Dictionaries and sets

`Dictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>` and `OrderedDictionary<TKey, TValue>` are each target's
own map, and `HashSet<T>` is its own set: a `Map` and a `Set` in TypeScript and Dart, and a `java.util.LinkedHashMap`
and a `java.util.LinkedHashSet` in Java. `FrozenDictionary<TKey, TValue>` and `FrozenSet<T>` are the same map and set,
made once and never written. Each of them enumerates in the order of insertion. The members are bindings of the built-in binding file,
`src/InauguralSwim/bindings.json`, and the table below is its templates, except the creation, the indexer, `Count`,
`TryGetValue`, `foreach` and a collection expression, which no template can say.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Dictionary<string, int>`, `IReadOnlyDictionary<int, Racer>` | `Map<string, number>`, `Map<number, Racer>` | `Map<String, int>`, `Map<int, Racer>` | `java.util.LinkedHashMap<String, Integer>`, `java.util.LinkedHashMap<Integer, Racer>` |
| `HashSet<int>` | `Set<number>` | `Set<int>` | `java.util.LinkedHashSet<Integer>` |
| `new Dictionary<string, int>()`, `Dictionary<string, int> d = [];` | `new Map<string, number>()` | `<String, int>{}` | `new java.util.LinkedHashMap<String, Integer>()` |
| `new HashSet<int>()`, `HashSet<int> s = [1, x];` | `new Set<number>()`, `new Set<number>([1, x])` | `<int>{}`, `<int>{1, x}` | `new java.util.LinkedHashSet<Integer>()`, `new java.util.LinkedHashSet<Integer>(java.util.Arrays.<Integer>asList(1, x))` |
| `new HashSet<int> { 1, x }`, `HashSet<int> s = [1, .. list];` | `new Set<number>([1, x])`, `new Set<number>([1, ...list])` | `<int>{1, x}`, `<int>{1, ...list}` | as `[1, x]`, `new java.util.LinkedHashSet<Integer>(new ListSpread<Integer>().add(1).addAll(list).toList())` |
| `var d = new Dictionary<string, int> { ["a"] = 1, [k] = v };` | `let d = new Map<string, number>(); d.set("a", 1); d.set(k, v);` | `d["a"] = 1;` and so on | `d.put("a", 1);` and so on |
| `new HashSet<int>(list)` | `new Set(list)` | `Set.of(list)` | `new java.util.LinkedHashSet<>(list)` |
| `new Dictionary<string, int>(other)`, `new OrderedDictionary<string, int>(readOnly, StringComparer.Ordinal)` of a dictionary or an `IReadOnlyDictionary` | `new Map(other)` | `Map<String, int>.of(other)` | `new java.util.LinkedHashMap<String, Integer>(other)` |
| `new Dictionary<string, int>(n)`, `new HashSet<int>(n)` | `new Map<string, number>()`, `new Set<number>()` | `<String, int>{}`, `<int>{}` | `new java.util.LinkedHashMap<String, Integer>()`, `new java.util.LinkedHashSet<Integer>()` |
| `new Dictionary<Node, int>(ReferenceEqualityComparer.Instance)` of a class compared by reference | `new Map<Node, number>()` | `<Node, int>{}` | `new java.util.LinkedHashMap<Node, Integer>()` |
| `new OrderedDictionary<string, int>()`, `new Dictionary<string, int>(StringComparer.Ordinal)`, `new HashSet<string>(StringComparer.Ordinal)` | `new Map<string, number>()`, `new Set<string>()` | `<String, int>{}`, `<String>{}` | `new java.util.LinkedHashMap<String, Integer>()`, `new java.util.LinkedHashSet<String>()` |
| `d[k]` | `dictionaryGet(d, k)` of the feature `dictionary_get` | `dictionaryGet<String, int>(d, k)`, whose type arguments Dart would otherwise infer from the context | `DictionaryGet.get(d, k)`, as `(int) DictionaryGet.get(d, k)` where it is compared |
| `d[k] = v;` | `d.set(k, v);` | `d[k] = v;` | `d.put(k, v);` |
| `d[k] += v;`, `d[k]++;` | `d.set(k, dictionaryGet(d, k) + v);`, `d.set(k, dictionaryGet(d, k) + 1);` | `d[k] = dictionaryGet<String, int>(d, k) + v;`, and the same for `++` | `d.put(k, DictionaryGet.get(d, k) + v);`, and the same for `++` |
| `d.Count`, `s.Count` | `d.size` | `d.length` | `d.size()` |
| `d.ContainsKey(k)` | `d.has(k)` | `d.containsKey(k)` | `d.containsKey(k)` |
| `d.Add(k, v)` | `dictionaryAdd(d, k, v)` of the feature `dictionary_add` | `dictionaryAdd(d, k, v)` | `DictionaryAdd.add(d, k, v)` |
| `d.TryAdd(k, v)` | `dictionaryTryAdd(d, k, v)` of the feature `dictionary_add` | `dictionaryTryAdd(d, k, v)` | `DictionaryAdd.tryAdd(d, k, v)` |
| `d.GetValueOrDefault(k)` of ints, of lists | `dictionaryGetValueOrDefault(d, k, 0)` of the feature `dictionary_get_value_or_default`, `dictionaryGetOrNull(d, k)` | `dictionaryGetValueOrDefault<String, int>(d, k, 0)`, `d[k]` | `d.getOrDefault(k, 0)`, `d.get(k)` |
| `d.GetValueOrDefault(k, v)` | `dictionaryGetValueOrDefault(d, k, v)` | `dictionaryGetValueOrDefault<String, int>(d, k, v)` | `d.getOrDefault(k, v)` |
| `d.Remove(k)` | `d.delete(k)` | `dictionaryRemove(d, k)` of the feature `dictionary_remove` | `d.keySet().remove(k)` |
| `d.Remove(k, out var v)` of ints | `dictionaryTryGetValue(d, k, v, 0) && d.delete(k)` | `dictionaryTryGetValue<String, int>(d, k, v, 0) && dictionaryRemove(d, k)` | `DictionaryTryGetValue.tryGetValue(d, k, v) && d.keySet().remove(k)` |
| `o.IndexOf(k)` of an `OrderedDictionary` | `orderedDictionaryIndexOf(o, k)` of the feature `ordered_dictionary` | `orderedDictionaryIndexOf<String, int>(o, k)` | `OrderedDictionary.indexOf(o, k)` |
| `o.GetAt(i)` of an `OrderedDictionary` | `orderedDictionaryGetAt(o, i)`, an array of the key and the value | `orderedDictionaryGetAt<String, int>(o, i)`, a record | `OrderedDictionary.getAt(o, i, SamplesTupleStringInt::new)` |
| `d.TryGetValue(k, out var v)` of ints | `dictionaryTryGetValue(d, k, v, 0)` of the feature `dictionary_try_get_value` | `dictionaryTryGetValue<String, int>(d, k, v, 0)` | `DictionaryTryGetValue.tryGetValue(d, k, v)` |
| `d.Clear()`, `s.Clear()` | `d.clear()` | `d.clear()` | `d.clear()` |
| `s.Add(x)` | `hashSetAdd(s, x)` of the feature `hash_set_add` | `s.add(x)` | `s.add(x)` |
| `s.Remove(x)`, `s.Contains(x)` | `s.delete(x)`, `s.has(x)` | `s.remove(x)`, `s.contains(x)` | `s.remove(x)`, `s.contains(x)` |
| `foreach (var k in d.Keys)`, `d.Values` | `for (const k of d.keys())`, `d.values()` | `for (final String k in d.keys)`, `d.values` | `for (String k : d.keySet())`, `d.values()` |
| `foreach (var (k, v) in d)`, and `foreach (var p in d)` that reads `p.Key` and `p.Value` | `for (const [k, v] of d)` | `for (final MapEntry(key: k, value: v) in d.entries)` | `for (java.util.Map.Entry<String, Integer> e : d.entrySet())`, then `String k = e.getKey();` and `int v = e.getValue();` |
| `foreach (var x in s)` | `for (const x of s)` | `for (final int x in s)` | `for (int x : s)` |
| `KeyValuePair<string, int>`, `KeyValuePair.Create(k, v)`, `new KeyValuePair<string, int>(k, v)`, `p.Key`, `p.Value` | `[string, number]`, `[k, v]`, `p[0]`, `p[1]` | `(String, int)`, `(k, v)`, `p.$1`, `p.$2` | `SamplesTupleStringInt`, `new SamplesTupleStringInt(k, v)`, `p.item1`, `p.item2` |
| `List<KeyValuePair<string, int>> l = [.. d];` | `[...d]` | `<(String, int)>[...dictionaryPairs<String, int>(d)]` of the feature `dictionary_pairs` | `new ListSpread<SamplesTupleStringInt>().addAll(DictionaryPairs.pairs(d, SamplesTupleStringInt::new)).toList()` |
| `List<string> l = [.. d.Keys];`, `[.. d.Values]` | `[...d.keys()]`, `[...d.values()]` | `<String>[...d.keys]`, `[...d.values]` | `new ListSpread<String>().addAll(d.keySet()).toList()`, `d.values()` |
| `KeyNotFoundException` | `KeyNotFoundException` of the feature `exceptions` | `KeyNotFoundException` of the feature `exceptions` | `java.util.NoSuchElementException` |
| `DecoderFallbackException`, `EncoderFallbackException` | the class of each of the feature `exceptions`, which extends `ArgumentException` | the same, which extends `ArgumentError` | `Exceptions.DecoderFallbackException` and `Exceptions.EncoderFallbackException` of the feature `exceptions`, which extend `IllegalArgumentException` |
| `HashSet<(int, int)>`, `Dictionary<Cell, int>` of a record | `Set<[number, number]>`, `Map<Cell, number>` | `Set<(int, int)>`, `Map<Cell, int>` | `java.util.LinkedHashSet<SamplesTupleIntInt>`, `java.util.LinkedHashMap<Cell, Integer>` |
| `new HashSet<(int, int)>()`, `new Dictionary<Cell, int>()` | `new ValueSet<[number, number]>()`, `new ValueMap<Cell, number>()` of the feature `value_keys` | `<(int, int)>{}`, `<Cell, int>{}` | `new java.util.LinkedHashSet<SamplesTupleIntInt>()`, `new java.util.LinkedHashMap<Cell, Integer>()` |
| `s.Add((v, w))`, `d[(name, side)]` | `hashSetAdd(s, [v, w])`, `dictionaryGet(d, [name, side])` | `s.add((v, w))`, `dictionaryGet<(String, int), int>(d, (name, side))` | `s.add(new SamplesTupleIntInt(v, w))`, `DictionaryGet.get(d, new SamplesTupleStringSide(name, side))` |
| `foreach (var (a, b) in s)`, `foreach (var t in s)` of tuples | `for (const t1_e of s)`, then `let a: number = t1_e[0];` | `for (final (int, int) t1_e in s)`, then `int a = t1_e.$1;` | `for (SamplesTupleIntInt t1_e : s)`, then `int a = t1_e.item1;` |
| `FrozenSet<string>`, `FrozenDictionary<string, int>` | `Set<string>`, `Map<string, number>` | `Set<String>`, `Map<String, int>` | `java.util.LinkedHashSet<String>`, `java.util.LinkedHashMap<String, Integer>` |
| `FrozenSet.Create(StringComparer.Ordinal, "a", x)`, `FrozenSet.Create(["a", x])` | `new Set<string>(["a", x])` | `<String>{"a", x}` | `new java.util.LinkedHashSet<String>(java.util.Arrays.<String>asList("a", x))` |
| `FrozenSet.Create(StringComparer.Ordinal, [.. names, "g"])` | `new Set<string>([...names, "g"])` | `<String>{...names, "g"}` | `new java.util.LinkedHashSet<String>(new ListSpread<String>().addAll(names).add("g").toList())` |
| `d.ToFrozenDictionary()`, `d.ToFrozenDictionary(StringComparer.Ordinal)` | `new Map(d)` | `Map<String, int>.of(d)` | `new java.util.LinkedHashMap<String, Integer>(d)` |
| `f.Contains(x)`, `fd.ContainsKey(k)` | `f.has(x)`, `fd.has(k)` | `f.contains(x)`, `fd.containsKey(k)` | `f.contains(x)`, `fd.containsKey(k)` |
| `Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>>`, `d.GetAlternateLookup<ReadOnlySpan<char>>()` | `Map<string, number>`, `d` | `Map<String, int>`, `d` | `java.util.LinkedHashMap<String, Integer>`, `d` |
| `l.TryGetValue(span, out var v)`, `l[span]`, `l.ContainsKey(span)`, `l.Contains(span)` of a span of a string | `dictionaryTryGetValue(l, stringFromChars(a, o, n), v, 0)` of the feature `string_from_chars`, `dictionaryGet(l, …)`, `l.has(…)`, `l.has(…)` | the same with `String.fromCharCodes(a, o, o + n)` | the same with `new String(a, o, n)` |
| `l.TryGetValue(span, out var actual, out var v)` of a dictionary, `l.TryGetValue(span, out var actual)` of a set | `let t1_f: boolean = dictionaryTryGetValue(l, k, v, 0); actual[0] = t1_f ? k : null;` before the statement, and `t1_f` | the same | the same |
| `HashCode.Combine(x, name)` | `HashCodeCombine.combineIntInt(x, HashCodeCombine.hashString(name))` of the feature `hash_code_combine` | the same | `HashCodeCombine.combine(x, HashCodeCombine.hash(name))` |
| `var h = new HashCode();`, `HashCode h = default;` | `let h: HashCode = new HashCode();` of the feature `hash_code` | `HashCode h = HashCode();` | `HashCode h = new HashCode();` |
| `h.Add(x)`, `h.Add(name, StringComparer.Ordinal)`, `h.ToHashCode()` | `h.add(x)`, `h.add(HashCodeCombine.hashString(name))`, `h.toHashCode()` | the same | `h.add(x)`, `h.add(HashCodeCombine.hash(name))`, `h.toHashCode()` |
| `Add(ref h, v)`, `var c = h;` | `add(h, v)`, `let c: HashCode = h.copy();` | the same | the same |
| `class Tile : IEquatable<Tile>` with `Equals(Tile? other)` and `override Equals(object? obj)` | `equalsTile(other)` and `equals(obj)` | the same, and `operator ==` | `equals(Tile other)` and `equals(Object obj)` |

- **A key is a string, an int, a char, an enum, an object of a class of the sources, a record, a readonly struct or a
  tuple.** Each target compares those as .NET's default comparer does. A string, an int and a char are compared by their
  values and an enum as its int, in each target's own map and set. An object of a class that keeps object's `Equals` and
  `GetHashCode` is compared by its reference, which every target's own map and set do too. A record, a record struct
  and a readonly struct are compared by their fields, a class that overrides both `Equals(object)` and `GetHashCode` by
  those, and a tuple by its elements. The owner decided on 2026-12-14 that these keys are compared by value in every
  target, with a hash of the transpiler's own. An element of a set takes the same types.
- **A tuple key has 2 to 7 elements**, each of them a key, a double, a long, a uint or a bool, or a string, a record or an
  object of a class that may be null, or an int, a double or a bool that may be null. A tuple key is an object of its
  shape's class, as [Tuples](#tuples) gives, so where no unit shares the shape a call of another unit's method that
  returns a tuple is read into a local first, with the rule `tuple`. `foreach` over a set of tuples, over a dictionary's `Keys` of tuples or over its pairs gives each
  tuple as a local of its own elements, as a tuple local is, or deconstructs it, as `foreach (var (a, b) in s)` and
  `foreach (var ((name, side), count) in d)`. `pair.Key.Item1` reads an element of a pair's key.
- **Each target compares these keys by value its own way.** Dart's `Map` and `Set` call `==` and `hashCode`, which a
  Dart record has, which the output gives a record and a readonly struct, and which call a class's overrides of `Equals`
  and `GetHashCode`. Java's `LinkedHashMap` and `LinkedHashSet` call `equals` and `hashCode`, which `TuplesAsClasses`
  gives each class of a tuple too, so a tuple key is a new object of its shape's class. TypeScript's `Map` and `Set`
  compare an object by its reference, so `ValueKeysAsFeature` makes a map or a set of such keys a `ValueMap` or a
  `ValueSet` of the feature `value_keys`, which extend `Map` and `Set`. They find a key by its hash among the keys they
  hold, and hold the key they found, so they enumerate in the order of insertion and every helper of a dictionary takes
  them. A record's hash there is of its fields, and an object's of its `hashCode`. **The cost** is an allocation for
  each tuple key that is passed, in TypeScript an array and in Java an object, where .NET passes the tuple in place.
  Each lookup in TypeScript hashes the key in the feature's code, a string by each of its units, and keeps a second map
  of the hashes, and a record that holds an object other than a record hashes that object as 0. None of it was
  measured.
- **Dart compares a double of a tuple key with `==`**, so a NaN element of a tuple does not equal itself there, where
  .NET's tuple equals it. A record and a readonly struct compare a NaN field as .NET does in every target. A tuple key
  of a NaN therefore finds no entry in Dart. The output does not check it.
- **A class that overrides `Equals(object)` and `GetHashCode`** is a key, and so is a class that derives from one. Its
  `Equals` takes the `object` it compares, which is `unknown` in TypeScript and `Object` in Dart and Java, and tests it
  with `is` or `as`, the only `object` of the subset. Each target names it `equals`, so the class declares no other
  `Equals` but the `Equals(T)` of its `IEquatable<T>` of itself, with the rule `member`. `GetHashCode` is `hashCode` in TypeScript and Java and `getHashCode` in Dart, whose
  `hashCode` is a getter of every object. Dart's class gets `operator ==` and the getter `hashCode`, which call them.
  `==` of two of its objects compares their references, as in C#, and is `identical` in Dart. `Contains` and `IndexOf`
  of a list of them are refused with the rule `call`, as for a record. A class that overrides one of the two, or that
  implements `IEquatable<T>`, is refused as a key.
- **A class or a struct may implement `IEquatable<T>` of itself.** Its `Equals(T)` is a method of the type, which a call
  of `Equals` with a `T` reaches, as in C#, so the output writes no interface. TypeScript and Dart name it as an
  overload, as `equalsTile`, and the override of `Equals(object)` keeps the name `equals`, which their maps and sets and
  Dart's `==` call, as does each call of it. Java keeps both as overloads of `equals`. What .NET reaches through the
  interface the subset refuses: a key, as above, and `IEquatable<T>` as a type or a constraint, with the rule `type`.
  `IEquatable<T>` of another type is an interface of .NET, refused with the rule `type`. A readonly struct and a record
  declare no `Equals`, as [Records and structs](#records-and-structs) gives. It costs nothing.
- **`HashCode.Combine` gives the same value in every target and on .NET** through the feature `hash_code_combine`, of
  one to eight values. .NET's own `HashCode` takes a seed at random for each process, so its values differ from run to
  run and from the targets'. The transpiler hashes each value to an int and mixes the ints in as xxHash32 mixes the
  last words of a short input, from the seed 0. An int, a char and an enum are their own hash, a bool 1 or 0, and a uint its bits. A string is hashed by its
  UTF-16 units and is 0 when it is null, a long as .NET's `GetHashCode` of a long, and a double as an odd integer times a
  power of 2, which is the same for -0.0 and 0.0 and for every NaN. An object of a class of the sources that overrides
  `GetHashCode` is its `GetHashCode`. A record, a struct, an object that keeps object's `GetHashCode`, an interface, a
  type parameter, an object that may be null and a nullable value are refused with the rule `hash`, because their hash
  is the target's own. **The cost** is a call of the feature for each value that is not an int, and a loop over a
  string's units or over a double's powers of 2. `GetHashCode` of a record and a struct is refused with the rule `record`.
- **`HashCode` as a value is the struct `HashCode` of the feature `hash_code`**, C# of the subset in
  `src/InauguralSwim/Runtime/csharp/HashCode.cs`, which every target writes as `hash_code.ts`, `hash_code.dart` and
  `HashCode.java`. `h.Add(x)` hashes `x` to an int as `HashCode.Combine` does, with the rule `hash` for the same values,
  and calls the struct's `Add` with it, and `h.ToHashCode()` gives what `HashCode.Combine` of the same values gives, as
  .NET's do, which `CSharpFeatureTests` holds. `h.Add(text, StringComparer.Ordinal)` of a string is `h.Add(text)`,
  because .NET's ordinal hash of a string is its own. Another comparer is refused with the rule `call`, and so is a
  member the struct does not declare, as `AddBytes`. The struct is not readonly, so it is copied where C# copies it and
  a `ref` parameter of it passes the object, as [Records and structs](#records-and-structs) gives. `default` and
  `new HashCode()` make an empty one. **The cost** is an allocation for each HashCode made and each copy, where .NET
  allocates none.
- **A struct that is not readonly, a double, a long, a bool, an interface, a type parameter and a key that may be null are
  refused** with the rule `key`, once for each type. Java's `LinkedHashMap` takes a struct by its reference where C#
  copies it, and the targets compare a double's NaN and -0.0 otherwise. A `long` and a `bool` are refused until a
  change gives them a lowering.
- **`OrderedDictionary<TKey, TValue>` is the same map**, because each target's map keeps its keys in the order
  OrderedDictionary does: a new key goes last, a removal keeps the order of the others, and an assignment to a key it
  holds keeps the key's place. Its creation, indexer, `Count`, `ContainsKey`, `Add`, `Remove`, `Clear`, `TryGetValue`,
  and `foreach` over it, its `Keys` and its `Values` are those of a dictionary.
- **`IndexOf` and `GetAt` of an OrderedDictionary walk the map from its first key**, through the feature
  `ordered_dictionary`, because no target's map has an index. `IndexOf` gives the index of a key in the order of
  insertion, or -1. `GetAt` gives a new `KeyValuePair` of the key and the value at an index, and throws .NET's
  `ArgumentOutOfRangeException` as the target's `ArgumentException` for an index outside the dictionary, which a catch of
  `ArgumentException` catches. `IndexOf` of a key that .NET compares by value, a tuple, a record, a readonly struct or an
  object of a class that overrides `Equals`, is refused with the rule `call`, because TypeScript's `ValueMap` holds an
  object equal to the key and the feature compares keys by reference there. **The cost** is a walk of the keys up to the
  index, where .NET reads its array of entries, so a loop of `GetAt` over every index walks the map once for each
  index. It was not measured. `SetAt`, `Insert`, `RemoveAt` and the other members by index are refused with the rule
  `call`, because a target's map would be rebuilt to write one.
- **`Remove(key, out value)` is `TryGetValue` and then `Remove`** of the key when it is found, of a dictionary and an
  OrderedDictionary, so it writes the value or .NET's default of the value's type and gives whether it removed the key,
  as .NET does. The output reads the dictionary and the key twice, so they have no side effect, or the rule `expression`
  refuses it.
- **A `KeyValuePair<TKey, TValue>` is a tuple of the key and the value**, as [Tuples](#tuples) gives one held outside a
  local: an array in TypeScript, a record in Dart and an object of the class of the tuple's shape in Java, whose first
  element is `Key` and second `Value`. `KeyValuePair.Create(key, value)`, `new KeyValuePair<TKey, TValue>(key, value)` and
  `new(key, value)` make a new one. It is a local, a parameter, a field, a property, an element of a list or what a
  method returns, it is read with `Key` and `Value`, and `var (key, value) = pair` and `foreach (var (key, value) in
  pairs)` deconstruct it. No member writes a KeyValuePair, so the output shares one where C# copies it, as it shares a
  tuple. Its key and value are a tuple's elements, so neither is a tuple, a span or a type parameter. `Equals`,
  `ToString` and `Deconstruct` called by name have no binding and are refused with the rule `call`, a KeyValuePair as a
  key with the rule `key`, and a nullable one with the rule `type`.
- **A spread of a dictionary adds its pairs, its `Keys` or its `Values` in its order**, to a list, a set or an array of
  the KeyValuePair, the key or the value type, as `[.. d]`, `[.. d.Keys]` and `[.. d.Values]`. Each is a copy in .NET
  too. TypeScript spreads its map's entries, which are its tuples, Dart writes the feature `dictionary_pairs`, a record
  of each entry, and Java the feature `dictionary_pairs`, which makes an object of the class of the tuple's shape of each
  entry with its constructor.
- **A dictionary read as an `IReadOnlyDictionary` is copied by the constructor of a dictionary**, as `new
  OrderedDictionary<string, V>(value.Entries, StringComparer.Ordinal)`, where C# converts it to an
  `IEnumerable<KeyValuePair<TKey, TValue>>`: the copy is the map's, as of any dictionary.
- **A frozen set or dictionary is made once and read after**, as a dictionary or a set is read: `Count`, `Contains`,
  `ContainsKey`, the indexer, which throws for a missing key, `TryGetValue`, `GetValueOrDefault` and `foreach` over it,
  its `Keys` and its `Values`. C# has no member that writes one, so the output writes none. A static field or property may
  hold one, as it may an `ImmutableArray<T>`. `FrozenSet.Create` makes a set of the elements it is given one by one or as
  a collection expression, whose spreads add the elements of a list, a set or an array, as a set's collection expression
  does. `ToFrozenDictionary` copies a dictionary, as `new Dictionary<TKey, TValue>(other)` does. Each takes no comparer,
  or one that compares keys as the target's own map and set do, as a dictionary and a set take.
- **An alternate lookup by a span of chars is its collection, and finds a key by the span's text.**
  `GetAlternateLookup<ReadOnlySpan<char>>()` of a `Dictionary`, a `HashSet`, a `FrozenDictionary` or a `FrozenSet` of
  string keys gives the collection itself, and its type `AlternateLookup<ReadOnlySpan<char>>` is the collection's type,
  so a lookup held in a field finds a key added to the dictionary after it was made, as in .NET. Its members are those
  of the collection with the span's text as the key: `TryGetValue`, `ContainsKey`, `Contains`, the indexer, which
  throws for a missing key and writes a key, `TryAdd`, `Add` and `Remove`, and `Dictionary` and `Set`, which give the
  collection. The text is the string a span of a string is, as `AsSpan` gives its `Substring`, or a new string of the
  span's chars. Every target compares a string by its UTF-16 units, as the ordinal comparer the subset takes does, so
  each finds what .NET finds. `TryGetValue` of a dictionary with the actual key, `TryGetValue(span, out actualKey, out
  value)`, and of a set, `TryGetValue(span, out actualValue)`, write the text as the actual key, or null when it is
  missing. They are read into locals before their statement, as a call that returns a span is, and refused with the rule
  `call` where that would change what runs first. The text equals the key the collection holds, and is another string
  in Java, where `==` of two strings compares their texts too. **The cost** is a new string for each lookup by a span
  that is not a whole string or its `AsSpan`, where .NET allocates nothing. It was not measured. Another alternate key,
  a collection of other keys, `TryGetAlternateLookup` and the `Remove` that gives the actual key and the value are
  refused with the rule `type` or `call`.
- **.NET does not give the order a frozen set or dictionary enumerates in**, and it is not the order of insertion. Each
  target enumerates it in the order of insertion, which is one order .NET allows. So a loop whose result depends on the
  order gives another result in .NET, and the output does not check it. Code that enumerates a frozen collection sums,
  counts or tests what it reads, or sorts it first.
- **`StringComparer.Ordinal` is the comparer of a dictionary or a set of string keys**, as `new()` with no comparer is:
  every target compares a string by its UTF-16 units. Another comparer is refused with the rule `call`. So is
  `StringComparer.OrdinalIgnoreCase` of a frozen set or dictionary, by design: each target's set and map compare a string
  by its UTF-16 units, and a set that ignores case would hash each key by .NET's own case mapping in a feature of each
  target. Code that needs it keeps its keys in lower case and lowers what it looks up, as `ToLowerInvariant` does.
- **Each target enumerates in the order of insertion, and .NET does until a key is removed**, for every key above. .NET's `Dictionary` and
  `HashSet` put the next new key in the place of the last key removed. So after `Remove` and then `Add`, .NET enumerates
  the new key where the removed one was, and each target enumerates it last. The output does not check it. A removal
  that no add follows gives the same order everywhere. Code that enumerates after it removes and adds sorts what it
  enumerates.
- **A missing key throws.** `d[k]` throws .NET's `KeyNotFoundException` in each target, through the feature
  `dictionary_get`, which reads the value and tests the key when the value is undefined or null. TypeScript's `get`,
  Dart's `[]` and Java's `get` give undefined or null instead. A catch of `KeyNotFoundException` catches it in each
  target: TypeScript's and Dart's are classes of the feature `exceptions`, and Java's is `NoSuchElementException`. Its
  message is the target's, and `Message` of an exception of .NET is refused, as [Exceptions](#exceptions) gives. **The
  cost** is a call for each read, and a second lookup for a missing key or a value that is null.
- **`GetValueOrDefault` gives the default for a missing key only**, and a value of null that the dictionary holds for
  a key it has, as .NET does. Without a default, it gives .NET's default of the value's type, as `TryGetValue` writes:
  0, false, `'\0'`, the zero of a struct, or null. Dart and Java read a default of null with their own map's lookup,
  which gives null for a missing key. Java's `getOrDefault` gives another default for a missing key only, and TypeScript
  and Dart write the feature `dictionary_get_value_or_default`, which reads the key once. The call is the extension method of a dictionary, as
  `d.GetValueOrDefault(k)`, with its arguments in order.
- **A dictionary and a set are made with a capacity, a collection to copy, or neither**, and with or without a
  comparer that compares keys as the target's own map and set do: `StringComparer.Ordinal` of string keys, and
  `ReferenceEqualityComparer.Instance` of keys of a class of the sources that keeps object's `Equals` and `GetHashCode`.
  The targets make it without its capacity, so the capacity has no side effect, or the rule `expression` refuses it. A
  dictionary copies a dictionary, in its order, and a set copies a list, an array or a set. TypeScript copies a
  dictionary of keys compared by value into a `ValueMap`.
- **`Add` throws `ArgumentException` for a key the dictionary holds**, through the feature `dictionary_add`, and `TryAdd`
  gives false for one and adds nothing.
  `HashSet<T>.Add` gives whether it added, which TypeScript's `add` does not, so TypeScript writes the feature
  `hash_set_add`. Dart's `remove` of a map gives the value, so Dart writes the feature `dictionary_remove`, and Java's
  `keySet().remove` gives whether it removed.
- **An assignment to an entry is a statement of its own**, a part of a for statement's header, or the body of a member
  that returns nothing, because TypeScript's `set` and Java's `put` do not give the value assigned. A simple assignment
  whose value is used, as `return seen[key] = true;`, writes the entry before its statement, where a call of a binding
  reads its values, and gives the value: a name or a constant as it is, and another value read into a local first. That
  local is read before the dictionary and the key, so they have no side effect then. A compound assignment
  and `++` read the entry, which throws when it is missing as in .NET, and write it. So the dictionary and the key have
  no side effect, and the value is an int, a long or a double, or a string that `+=` appends to. When one of those does
  not hold, the rule `dictionary` or `expression` refuses it.
- **A dictionary's initializer sets each key in order after the dictionary is made**, as statements, as an object
  initializer assigns members: `[k] = v` is the indexer, which keeps the last value of a key. The dictionary is made
  into a local before its statement, where an object with an initializer is, and refused with the rule `initializer`
  elsewhere. A set's collection initializer is its collection expression, as a list's is.
- **`TryGetValue` writes its out value as an out argument of the sources does**, an array of one element of any type
  that [an out parameter](#types-members-and-statements) takes. A missing key writes .NET's default of the value's type:
  0, false, `'\0'`, the zero of a struct, or null. A struct with constructors has no zero in the output, so a dictionary
  of it has no `TryGetValue`, which the rule `struct` refuses.
- **`foreach` runs over a set, over a dictionary's `Keys` or `Values`, or over a dictionary's pairs**, as the target's own
  loop. A pair is read as `pair.Key` and `pair.Value` or deconstructed as `var (key, value)`, and the output declares only
  what the body reads. A pair the body reads whole, as `list.Add(pair)`, is a new KeyValuePair of the entry's key and
  value, declared at the start of the body. The body does not add or remove, as .NET requires of a set and of an add to a dictionary. .NET lets a loop over a dictionary remove, where Dart
  and Java throw and TypeScript goes on, so the body does not remove either. The output does not check it. **The cost** is
  TypeScript's array of two for each pair, which was not measured.
- **Java holds keys and values boxed**, as a list's elements, and reads a value of an int, a double, a char or a bool as
  its value, as `(int) DictionaryGet.get(d, k)`. The cost is the one [Lists](#lists) gives.
- **A dictionary and a set are compared by their reference** in every target, with `==` and as a field of a record.
  Java's maps and sets compare their entries in `equals`, so a record's equality compares such a field with `==` and
  hashes it with `System.identityHashCode` there.
- **What stays refused.** With the rule `type`: `IDictionary<TKey, TValue>`, `ISet<T>`, `IReadOnlySet<T>`,
  and the other collections of .NET but those of [Queues and stacks](#queues-and-stacks) and
  [Sorted sets and dictionaries](#sorted-sets-and-dictionaries), `Keys` and `Values` outside a `foreach` and a
  spread, and a dictionary or a set where C# converts it to `IEnumerable<T>` other than the copy of a dictionary's
  constructor, because every target writes that as its list. With the rule `call`: a member without a binding, such as
  `UnionWith` and the other operations of a set, `SetAt`, `Insert`, `RemoveAt` and `IndexOf` of a key compared by value of an OrderedDictionary,
  `GetValueOrDefault` called as a static method or with named arguments, a constructor with another comparer or of
  other arguments, `FrozenSet.Create` of a span or with named arguments, `ToFrozenSet`, `ToFrozenDictionary` of anything
  but a dictionary or with a selector of its keys, `TryGetValue` of a frozen set by a string, and an alternate lookup by
  another key than a span of chars, `TryGetAlternateLookup` and `Remove(span, out actualKey, out value)` of one. With the
  rule `member`: `Keys` and `Values` of a frozen dictionary outside a `foreach`, which are `ImmutableArray<T>`s in .NET. With the rule `initializer`: a dictionary's initializer of Add, as
  `new Dictionary<string, int> { { "a", 1 } }`, and a set's initializer where the set copies a collection. With the rule `static-state`: a static field of a dictionary or a set
  that is not frozen, which is global mutable state. With the rule `linq`: LINQ over a dictionary or a set.

`tests/InauguralSwim.Tests/Samples/DictionaryWork.cs` fills, reads, writes and enumerates dictionaries of strings, chars,
an enum and a class of the sources and sets of ints, strings and a class of the sources, reads a missing key and catches
the `KeyNotFoundException`, adds a key twice and catches the `ArgumentException`, and the probe `TranspileProbe.ProbeDictionaries` gives .NET's
results in every target. `tests/InauguralSwim.Tests/Samples/ValueKeys.cs` fills a `HashSet<(int, int)>`, dictionaries
keyed by a record, by tuples of a string and an enum, of doubles and of a string that may be null, and by a class that
overrides `Equals` and `GetHashCode`, and a set of a readonly record struct with NaN and -0.0. It finds each by an equal
new key and enumerates each, and the probe `TranspileProbe.ProbeValueKeyed` gives .NET's results in every target. Its `Hashes` calls
`HashCode.Combine` of each kind of value, and the probe `TranspileProbe.ProbeValueKeyHashes` gives the feature's results on .NET in every target.

`tests/InauguralSwim.Tests/Samples/Lookups.cs` reads dictionaries with `GetValueOrDefault` with and without a default,
of ints, of lists, of strings that may be null and of tuple keys, adds with `TryAdd`, makes dictionaries and sets with a
capacity, a copy, the ordinal comparer and `ReferenceEqualityComparer.Instance`, writes `??=` of a local, a field and an
element, reads `^n` of an array, a list, a string and a span and a span's range, and tests the values of calls with
patterns. The probe `TranspileProbe.ProbeLayoutIdioms` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/AlternateLookups.cs` finds keys of a dictionary, a set, a frozen set and a frozen
dictionary of strings by slices of strings and of a stackalloc span through their alternate lookups: in a field made
before the dictionary is filled, in a local that caches strings as STM's `AttributeStyles` does, with `TryGetValue` of
the actual key as STM's `SvgWriter` does, and with `ContainsKey`, the indexer read and written, `TryAdd`, `Add`,
`Remove` and `Dictionary`. The probe `AlternateLookups.ProbeAlternateLookups` gives .NET's results in every target.
`tests/InauguralSwim.Tests/Samples/OrderedPairs.cs` reads an OrderedDictionary by index with `IndexOf` and `GetAt`,
past its end too, removes keys with their values, walks it and a list of its pairs as KeyValuePairs that it makes,
deconstructs and returns, copies a dictionary read as an `IReadOnlyDictionary`, spreads a dictionary's pairs, keys and
values, binary searches arrays of ints, shorts, ushorts and strings, whole and in runs, finds the last match in a list
and reads lists through `ReadOnlyCollection`, and the probe `OrderedPairs.ProbeOrderedPairs` gives .NET's results in
every target.

`tests/InauguralSwim.Tests/Samples/FrozenLookups.cs` makes frozen sets of strings and ints with `FrozenSet.Create` of
elements, of a collection expression with spreads and of the ordinal comparer, and frozen dictionaries of strings with
`ToFrozenDictionary` of a dictionary, holds them in static and instance fields, reads them with `Contains`,
`ContainsKey`, `Count`, the indexer and its `KeyNotFoundException`, `TryGetValue` and `GetValueOrDefault`, and sums what
`foreach` over a set, over pairs, over `Keys` and over `Values` reads. The probe `FrozenLookups.ProbeFrozenLookups` gives
.NET's results in every target.

`tests/InauguralSwim.Tests/Samples/QueueWork.cs` fills, reads, removes from and enumerates OrderedDictionaries of ints and
of lists made with the ordinal comparer, with a dictionary and a set of that comparer, and the probe `TranspileProbe.ProbeOutsAndQueues` gives
.NET's results in every target.

## Queues and stacks

`Queue<T>` is the class `Queue<T>` of the feature `queue`, C# of the subset in `src/InauguralSwim/Runtime/csharp/Queue.cs`,
which every target transpiles as it transpiles the sources and writes as `queue.ts`, `queue.dart` and `Queue.java` in its
runtime. TypeScript has no queue, Java's `ArrayDeque` refuses null, and one C# source gives .NET's results in every
target, as `CSharpFeatureTests` holds it to .NET's `Queue<T>`. Each member is the class's member of its name.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Queue<int>`, `new Queue<int>()` | `Queue<number>`, `new Queue<number>()` | `Queue<int>`, `Queue<int>()` | `Queue<Integer>`, `new Queue<Integer>()` |
| `q.Enqueue(x)`, `q.Dequeue()`, `q.Peek()`, `q.Clear()` | `q.enqueue(x)`, `q.dequeue()`, `q.peek()`, `q.clear()` | the same | the same, as `(int) q.dequeue()` where it is compared |
| `q.Count` | `q.count` | `q.count` | `q.count()` |
| `q.TryDequeue(out var x)` of ints | `q.tryDequeue(x, 0)`, with `x` a `number[]` | `q.tryDequeue(x, 0)`, with `x` a `List<int>` | `q.tryDequeue(x, 0)`, with `x` an `Integer[]` |
| `foreach (var x in q)` | a `for` over an index, of `q.at(i)` | the same | the same |

- **The queue is a ring buffer**, as .NET's is: `Enqueue` writes at the tail and `Dequeue` reads at the head, each in
  constant time but when the ring grows to twice its size, from 4. The ring is a list, because Java makes no array of a
  type parameter. **The cost** is a list's: in Java each int is a box, as [Lists](#lists) gives.
- **A slot the queue does not hold holds an element it held or the one whose `Enqueue` grew the ring**, because the subset
  has no default of a type parameter to write there, where .NET writes the default. So the queue keeps such an object
  alive until an `Enqueue` writes over its slot or the queue is collected. Nothing reads it.
- **`Dequeue` and `Peek` of an empty queue throw `InvalidOperationException`**, which a catch of it catches in every target
  as [Exceptions](#exceptions) gives. `TryDequeue` of an empty queue writes .NET's default of the element type, which the
  transpiler passes after the out value, as `TryGetValue` takes it: 0, false, `'\0'`, the zero of a struct, or null. Its
  out value is an out parameter of a type parameter, so a local of an int it writes is the array that
  [an out parameter of a type parameter](#types-members-and-statements) gives.
- **`foreach` reads the queue and its count once**, as a `for` from the head over the feature's `At`, and allocates
  nothing. The body does not enqueue or dequeue, as in .NET, which throws where it does. The output does not check it.
- **What stays refused.** With the rule `call`: `TryPeek`, `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a
  constructor other than `new()`. With the rule `static-state`: a static field of a queue. With the rule `linq`: LINQ over
  a queue. The other collections of .NET but `Stack<T>`, `SortedSet<T>` and `SortedDictionary<TKey, TValue>` are
  refused with the rule `type`.

`Stack<T>` is the class `Stack<T>` of the feature `stack`, C# of the subset in `src/InauguralSwim/Runtime/csharp/Stack.cs`,
which every target writes as `stack.ts`, `stack.dart` and `Stack.java` in its runtime, as `CSharpFeatureTests` holds it
to .NET's `Stack<T>`. Each member is the class's member of its name. TypeScript's arena of `stackalloc` is `stackArena`,
so the two do not share a name.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Stack<int>`, `new Stack<int>()` | `Stack<number>`, `new Stack<number>()` | `Stack<int>`, `Stack<int>()` | `Stack<Integer>`, `new Stack<Integer>()` |
| `s.Push(x)`, `s.Pop()`, `s.Peek()`, `s.Clear()` | `s.push(x)`, `s.pop()`, `s.peek()`, `s.clear()` | the same | the same |
| `s.Count` | `s.count` | `s.count` | `s.count()` |
| `s.TryPop(out var x)`, `s.TryPeek(out var x)` of ints | `s.tryPop(x, 0)`, `s.tryPeek(x, 0)` | the same | the same |
| `foreach (var x in s)` | a `for` from the top over an index, of `s.at(i)` | the same | the same |

- **The stack is a list whose end is the top**, as .NET's is an array: `Push` and `Pop` take constant time but when the
  list grows. A slot above the top holds the element a `Pop` left, until a `Push` writes over it, as a queue's slot does.
- **`Pop` and `Peek` of an empty stack throw `InvalidOperationException`**, and `TryPop` and `TryPeek` write .NET's
  default of the element type, which the transpiler passes after the out value, as `TryDequeue` takes it.
- **`foreach` reads the stack and its count once**, from the top, as .NET enumerates it.
- **What stays refused.** With the rule `call`: `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a constructor
  other than `new()`. With the rule `static-state`: a static field of a stack.

`tests/InauguralSwim.Tests/Samples/QueueWork.cs` walks links breadth first, grows a ring with its head in the middle,
enumerates it, empties it with `TryDequeue` and throws from `Dequeue` of an empty queue, and holds null in a queue of
strings, and the probe `TranspileProbe.ProbeOutsAndQueues` gives .NET's results in every target. `Samples/StackWork.cs` pushes, pops, peeks,
enumerates and empties stacks of ints, of strings that may be null and of lists, walks a tree in pre-order with one,
and throws from `Pop` of an empty stack, and the probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `Samples/OutValues.cs` passes out values of each
type, and the probe `TranspileProbe.ProbeOutsAndQueues` gives them. `Samples/OptionalOuts.cs` passes out values of a
nullable enum, a nullable struct that is not readonly, a `bool?`, a `double?`, an `int?`, a `uint` and a span of chars,
through locals that out var declares, locals declared before, out parameters passed on and discards, reads
`TryGetValue` of dictionaries of an `int?` and of a nullable enum, whose missing key writes null, and the probe
`OptionalOuts.ProbeOptionalOuts` gives .NET's results in every target.

## Sorted sets and dictionaries

`SortedSet<T>` is the class `SortedSet<T>` of the feature `sorted_set`, and `SortedDictionary<TKey, TValue>` the class
`SortedDictionary<TKey, TValue>` of the feature `sorted_dictionary`, C# of the subset in
`src/InauguralSwim/Runtime/csharp/SortedSet.cs` and `SortedDictionary.cs`, which every target writes as
`sorted_set.ts`, `sorted_set.dart` and `SortedSet.java`, and `sorted_dictionary.ts`, `sorted_dictionary.dart` and
`SortedDictionary.java`, in its runtime. `CSharpFeatureTests` holds them to .NET's classes. Each member is the class's
member of its name, and the indexer is the class's indexer, which [an indexer](#types-members-and-statements) gives as
`getItem` and `setItem`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new SortedSet<int>()` | `new SortedSet<number>((a, b) => a < b ? -1 : a > b ? 1 : 0)` | `SortedSet<int>((a, b) => ...)` | `new SortedSet<Integer>((a, b) -> ((int) a) < ((int) b) ? -1 : ...)` |
| `new SortedDictionary<(int, int), int>()` | `new SortedDictionary<TupleIntInt, number>((a, b) => { ... })`, which orders the first elements and then the second | the same, with `(int, int)` | the same, with the class `TupleIntInt` |
| `s.Add(x)`, `s.Remove(x)`, `s.Contains(x)`, `s.Clear()` | `s.add(x)`, `s.remove(x)`, `s.contains(x)`, `s.clear()` | the same | the same |
| `d[k]`, `d[k] = v` | `d.getItem(k)`, `d.setItem(k, v)` | the same | the same |
| `d.Add(k, v)`, `d.ContainsKey(k)`, `d.Remove(k)`, `d.Clear()` | `d.add(k, v)`, `d.containsKey(k)`, `d.remove(k)`, `d.clear()` | the same | the same |
| `d.TryGetValue(k, out var v)` of ints | `d.tryGetValue(k, v, 0)`, with `v` a `number[]` | the same, with `v` a `List<int>` | the same, with `v` an `Integer[]` |
| `s.Count`, `d.Count` | `s.count`, `d.count` | the same | `s.count()`, `d.count()` |
| `foreach (var x in s)` | a `for` over an index, of `s.at(i)` | the same | the same |
| `foreach (var (k, v) in d)`, `foreach (var pair in d)` | a `for` over an index, of `d.keyAt(i)` and `d.valueAt(i)` | the same | the same |

- **The order is .NET's default comparer's**, which the transpiler writes as a comparison of two keys that it passes to
  the class's constructor, because the subset has no comparer of a type parameter. A key is an `int`, a `short`, a
  `ushort`, a `byte`, a `uint`, a `long`, a `char`, a `double` or a `bool`, or a tuple of those, which is ordered by its
  first element that differs. A double is ordered as `double.CompareTo` orders it: NaN is equal to NaN and before every
  other value, and -0.0 is equal to 0.0. A bool is ordered false first. Java's comparator takes boxes, so the comparison
  of a key that is not a tuple unboxes it, as `(int) a`.
- **The class is a sorted list**, in which a binary search finds a key. **The cost** is that `Add`, a new key of the
  indexer and `Remove` move the elements after the place they change, where .NET's red-black tree takes a logarithmic
  time. Keys added in their order, as a font's tables hold them, go at the end. In Java each int is a box, as
  [Lists](#lists) gives.
- **The indexer of a missing key throws `KeyNotFoundException`, and `Add` of a key the dictionary holds throws
  `ArgumentException`**, as .NET's do, and a catch of each catches it in every target. `TryGetValue` of a missing key
  writes .NET's default of the value type, which the transpiler passes after the out value, as `TryDequeue` takes it.
- **`foreach` reads the collection and its count once**, as a `for` over the feature's `At`, or its `KeyAt` and
  `ValueAt`, in the order of the keys. `pair.Key` and `pair.Value` of a pair are the key and the value the loop reads,
  and a deconstruction of a pair, `var ((left, right), value)`, deconstructs a tuple key too, as of a dictionary. The
  body does not add or remove keys, as in .NET, which throws where it does. The output does not check it.
- **What stays refused.** With the rule `key`: a key of another type, such as a string, which .NET's default comparer
  orders by the current culture, an enum, a type of the sources, or a tuple of a tuple or of a string. With the rule
  `call`: a constructor other than `new()`, as one of a comparer or of a collection to copy, `Reverse`,
  `GetViewBetween`, `UnionWith` and the other operations of a set, `TryAdd` and `CopyTo`. With the rule `member`: `Min` and
  `Max`. With the rule `type`: `Keys` and `Values`. With the rule `initializer`: an initializer of either. With the rule `static-state`: a static field of either. With the rule
  `linq`: LINQ over either.

`tests/InauguralSwim.Tests/Samples/SortedWork.cs` fills a sorted set of ints out of order and walks it, reads the pairs
of a table into a sorted dictionary of tuple keys with the indexer, as STM's `OpenTypeKerning.KernTablePairs` does, and
walks it with a nested deconstruction, reads and writes a sorted dictionary with each member above and `foreach` over
`pair.Key` and `pair.Value`, throws from its indexer and from `Add`, and orders sets of doubles with NaN and -0.0, of
uints above `int.MaxValue`, of chars, of bools and of shorts, and a dictionary of tuples of a double and a bool. The
probe `SortedWork.ProbeSortedCollections` gives .NET's results in every target.

## TimeSpan

`System.TimeSpan` is the readonly struct `TimeSpan` of the feature `time_span`, C# of the subset in
`src/InauguralSwim/Runtime/csharp/TimeSpan.cs`, a count of ticks in a long, which every target writes as `time_span.ts`,
`time_span.dart` and `TimeSpan.java` in its runtime, as `CSharpFeatureTests` holds it to .NET's `TimeSpan`. Each member
is the struct's member of its name and parameters. The subset declares no operator, so each operator is the struct's
static method named after the operator's name in .NET, as `Addition` of `op_Addition`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `TimeSpan`, `TimeSpan?` | `TimeSpan`, `TimeSpan \| null` | `TimeSpan`, `TimeSpan?` | `TimeSpan` |
| `TimeSpan.Zero`, `TimeSpan.MaxValue` | `TimeSpan.zero`, `TimeSpan.maxValue` | the same | `TimeSpan.zero()`, `TimeSpan.maxValue()` |
| `TimeSpan.FromTicks(t)`, `FromSeconds(1.5)`, `FromMilliseconds(250)`, `FromHours(1)` | `TimeSpan.fromTicks(t)`, `fromSecondsDouble(1.5)`, `fromMillisecondsLong(250n)`, `fromHoursInt(1)` | the same, with `250` | `TimeSpan.fromTicks(t)`, `fromSeconds(1.5)`, `fromMilliseconds(250L)`, `fromHours(1)` |
| `t.Ticks`, `t.TotalSeconds`, `t.TotalMilliseconds` | `t.ticks`, `t.totalSeconds`, `t.totalMilliseconds` | the same | `t.ticks()`, `t.totalSeconds()`, `t.totalMilliseconds()` |
| `a + b`, `a - b`, `-a`, `a / 2`, `a += b` | `TimeSpan.addition(a, b)`, `TimeSpan.subtraction(a, b)`, `TimeSpan.unaryNegation(a)`, `TimeSpan.division(a, 2.0)`, `a = TimeSpan.addition(a, b)` | the same | the same |
| `a < b`, `a <= b`, `a > b`, `a >= b` | `TimeSpan.lessThan(a, b)` and so on | the same | the same |
| `a == b`, `a != b`, `a.Equals(b)`, `a.CompareTo(b)`, `a.Duration()` | `a.equals(b)`, `!(a.equals(b))`, `a.equals(b)`, `a.compareTo(b)`, `a.duration()` | `a == b`, `!(a == b)` and so on | `a.equals(b)` and so on |
| `default`, a field `TimeSpan _t;`, `TimeSpan t = default` of a parameter | `new TimeSpan()` | `TimeSpan()` | `new TimeSpan()` |
| `new TimeSpan[n]` | `TimeSpan.newArray(n)` | the same | the same |

- **A TimeSpan is a readonly struct of the sources**, as [Records and structs](#records-and-structs) gives: one object,
  shared where .NET copies it, compared by its ticks, so it is a key of a dictionary or a set, a field of a record that
  the record compares, an element of a tuple, a list and an array, and a nullable value that is the object or null.
  **The cost** is an allocation for each TimeSpan made, `Zero` and `MaxValue` included, which are getters so that the
  feature makes no state at load. A long is a bigint in TypeScript, as [Numbers](#numbers) gives, so each tick count is
  one there too.
- **Each result and each exception is .NET's.** `FromSeconds`, `FromMilliseconds` and `FromHours` of a double truncate
  the ticks, throw `ArgumentException` for NaN and `OverflowException` past a long's ticks. Of an integer they throw
  `ArgumentOutOfRangeException` past it, which is thrown as `ArgumentException`. `/` of a double rounds the ticks to
  even with `Math.Round` and throws `ArgumentException` for NaN. `+`, `-`, unary `-`, `/` and `Duration` throw
  `OverflowException` where .NET's do, which the target's error of throw is, as
  [Exceptions](#exceptions) gives. `TotalMilliseconds` is held to a long's milliseconds as .NET's is.
- **Its zero is a TimeSpan of no ticks**, which `default`, a field without a value, an auto-property without one, a
  parameter whose default is `default`, the out value of a `TryGetValue` that finds nothing and each element of
  `new TimeSpan[n]` hold, as .NET's zero. The struct has a constructor, so the zero is the constructor without
  parameters that [Records and structs](#records-and-structs) gives it, and a `new TimeSpan[n]` is the feature's
  `NewArray`, which writes one zero to each element. Its constructor of ticks is `new TimeSpan().ofLong(t)` in
  TypeScript and `TimeSpan.ofLong(t)` in Dart, because the struct has two constructors.
- **The constants of TimeSpan**, as `TimeSpan.TicksPerSecond`, are folded by Roslyn and written as literals.
- **What stays refused.** With the rule `member`: a property or a field the struct does not declare, as `TotalDays` or
  `MinValue`. With the rule `call`: a method it does not declare, as `Parse`, `ToString` or `FromMinutes`. With the rule
  `expression`: `*`, `/` of two TimeSpans, and a constructor of .NET, as `new TimeSpan(1, 0, 0)`. With the rule `nullable`: an
  operator other than `==` and `!=` of a nullable TimeSpan. On Dart compiled for the web, `MaxValue` does not compile, as
  a long past 2^53 does not.

`tests/InauguralSwim.Tests/Samples/Durations.cs` makes TimeSpans from seconds, milliseconds, hours and ticks, adds,
subtracts, negates and compares them, reads their ticks and seconds, holds them nullable, in fields, lists, tuples,
arrays, records, record structs, a dictionary and a set, halves them, and throws from each overflow, and the probe `Durations.Probe`
gives .NET's results in every target.

## Buffer writers

`System.Buffers.ArrayBufferWriter<byte>` is the class `ArrayBufferWriter` of the feature `array_buffer_writer`, C# of the
subset in `src/InauguralSwim/Runtime/csharp/ArrayBufferWriter.cs`, which every target writes as `array_buffer_writer.ts`,
`array_buffer_writer.dart` and `ArrayBufferWriter.java` in its runtime, as `CSharpFeatureTests` holds it to .NET's
`ArrayBufferWriter<byte>`. Each member is the class's member of its name, and `BuffersExtensions.Write` of one is the
class's `Write`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ArrayBufferWriter<byte>`, `new ArrayBufferWriter<byte>()`, `new(256)` | `ArrayBufferWriter`, `new ArrayBufferWriter().of()`, `new ArrayBufferWriter().ofInt(256)` | `ArrayBufferWriter`, `ArrayBufferWriter.of()`, `ArrayBufferWriter.ofInt(256)` | `ArrayBufferWriter`, `new ArrayBufferWriter()`, `new ArrayBufferWriter(256)` |
| `w.Write(bytes)` | `w.write(a, o, n)` | the same | the same |
| `var s = w.GetSpan(n);`, `w.Advance(n)` | `let s_p = w.getSpan(n);`, `s_a = w.Buffer`, then `w.advance(n)` | the same | `long s_p = w.getSpan(n);`, `int[] s_a = w.Buffer`, then the same |
| `w.WrittenSpan` | `w.writtenSpan`, of the array `w.Buffer` | the same | `w.writtenSpan()`, of the array `w.Buffer` |
| `w.WrittenCount`, `w.Capacity`, `w.FreeCapacity` | `w.writtenCount`, `w.capacity`, `w.freeCapacity` | the same | `w.writtenCount()`, `w.capacity()`, `w.freeCapacity()` |
| `w.Clear()`, `w.ResetWrittenCount()` | `w.clear()`, `w.resetWrittenCount()` | the same | the same |

- **The writer grows as .NET's does**: by the larger of the size asked and its length, and to 256 bytes from empty, so
  `Capacity` and `FreeCapacity` are .NET's after each call. `Write` fills the free span and asks for one more byte
  until the value is written, as `BuffersExtensions.Write` does.
- **`GetSpan` and `WrittenSpan` return a slice of the field `Buffer`**, as [a span that a method
  returns](#a-span-that-a-method-returns) gives, so the caller reads the array after the call, and nothing is allocated
  for the span. The field has no underscore, because Dart would make it private to the feature's library.
- **Each exception is .NET's**: `ArgumentException` for a capacity under 1, a negative count of `Advance` and a negative
  size of `GetSpan`, and `InvalidOperationException` for `Advance` past the array's end. Past an array of 0x7FFFFFC7
  bytes, where .NET throws `OutOfMemoryException`, the feature throws `InvalidOperationException`.
- **What stays refused.** With the rule `type`: `ArrayBufferWriter<T>` of another element, because the subset has no span
  of a type parameter; `IBufferWriter<byte>` as a type, a base or an interface, because a span that a call through an
  interface returns has no array a caller can read, as a span returned by a class's own field has; `Memory<T>`, so
  `GetMemory` and `WrittenMemory` too; and `ArrayPool<T>`.

`tests/InauguralSwim.Tests/Samples/ByteBuffers.cs` writes bytes through `Write` and through `GetSpan` and `Advance`, from
empty and from a capacity, reads the written span, its counts and `ToArray`, clears and resets a writer, and throws from
`Advance` and a capacity of 0. It indexes generic structs of bytes, ints and strings and structs whose indexer gives a
ref, and its probe `ByteBuffers.Probe` gives .NET's results in every target.

## UTF-8, Ascii and Rune

`System.Text.Encoding` and `UTF8Encoding` are the class `Utf8Encoding` of the feature `utf8_encoding`, `System.Text.Ascii`
is the class `Ascii` of the feature `ascii`, and `System.Text.Rune` is the readonly struct `Rune` of the feature `rune`,
C# of the subset in `src/InauguralSwim/Runtime/csharp`, which every target writes in its runtime, as `CSharpFeatureTests`
holds each to .NET's. A member is the feature's member of its name, and of its parameters where the feature declares
more than one of the name. The encoder is C# and not each target's own, because `TextEncoder`, Dart's `utf8` and Java's
`getBytes` do not all write .NET's bytes for a lone surrogate or .NET's text for invalid bytes.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Encoding`, `UTF8Encoding` | `Utf8Encoding` | the same | the same |
| `Encoding.UTF8`, `new UTF8Encoding(false, true)` | `Utf8Encoding.uTF8`, `new Utf8Encoding().ofBoolBool(false, true)` | `Utf8Encoding.uTF8`, `Utf8Encoding.ofBoolBool(false, true)` | `Utf8Encoding.uTF8()`, `new Utf8Encoding(false, true)` |
| `e.GetBytes(text)`, `e.GetBytes(chars, bytes)` | `e.getBytesString(text)`, `e.getBytesCharSpanByteSpan(c_a, c_o, c_n, b_a, b_o, b_n)` | the same | `e.getBytes(text)`, `e.getBytes(c_a, c_o, c_n, b_a, b_o, b_n)` |
| `e.GetString(bytes)`, `e.GetString(span)` | `e.getStringByteArray(bytes)`, `e.getStringByteSpan(a, o, n)` | the same | `e.getString(bytes)`, `e.getString(a, o, n)` |
| `e.GetByteCount(text)`, `e.GetMaxByteCount(n)`, `e.GetMaxCharCount(n)`, `e.GetPreamble()` | `e.getByteCountString(text)`, `e.getMaxByteCount(n)`, `e.getMaxCharCount(n)`, `e.getPreamble()` | the same | `e.getByteCount(text)` and so on |
| `catch (DecoderFallbackException)`, `catch (EncoderFallbackException)` | `DecoderFallbackException`, `EncoderFallbackException` of the feature `exceptions` | the same | `Exceptions.DecoderFallbackException`, `Exceptions.EncoderFallbackException` of the feature `exceptions` |
| `Ascii.IsValid(text)`, `Ascii.IsValid(bytes)`, `Ascii.IsValid(c)` | `Ascii.isValidCharSpan(chars(text), 0, text.length)`, `Ascii.isValidByteSpan(a, o, n)`, `Ascii.isValidChar(c)` | the same | `Ascii.isValid(...)` |
| `Ascii.FromUtf16(text, bytes, out n)`, `Ascii.ToUtf16(bytes, chars, out n)`, `Ascii.EqualsIgnoreCase(a, b)` | `Ascii.fromUtf16(...)`, `Ascii.toUtf16(...)`, `Ascii.equalsIgnoreCase(...)`, whose status is an int | the same | the same |
| `Rune`, `new Rune(i)`, `new Rune(c)`, `new Rune(high, low)` | `Rune`, `new Rune().ofInt(i)`, `new Rune().ofChar(c)`, `new Rune().ofCharChar(high, low)` | `Rune.ofInt(i)` and so on | `new Rune(i)` and so on |
| `Rune.IsValid(i)`, `Rune.ReplacementChar`, `r.Value`, `r.EncodeToUtf16(chars)`, `r.EncodeToUtf8(bytes)` | `Rune.isValid(i)`, `Rune.replacementChar`, `r.value`, `r.encodeToUtf16(a, o, n)`, `r.encodeToUtf8(a, o, n)` | the same | `Rune.isValid(i)`, `Rune.replacementChar()`, `r.value()` and so on |
| `r.ToString()`, `r < s`, `r == s`, `default`, `new Rune[n]` | `r.toUtf16String()`, `Rune.lessThan(r, s)`, `r.equals(s)`, `new Rune()`, `Rune.newArray(n)` | the same, with `r == s` | the same |

- **The encoder writes .NET's bytes.** A surrogate pair is four bytes, and a lone surrogate is U+FFFD, `EF BF BD`, as
  .NET's replacement fallback writes it. `GetMaxByteCount(n)` is `(n + 1) * 3` and `GetMaxCharCount(n)` is `n + 1`, as
  .NET's are. `GetBytes` into a span shorter than the text's bytes throws `ArgumentException` and writes nothing, where
  .NET may write a part first.
- **The decoder writes .NET's text.** Each maximal part of an invalid sequence is one U+FFFD, as the Unicode Standard
  recommends and .NET does: a lead byte and the continuation bytes that could still begin a valid sequence, or the one
  byte when there are none. An overlong form, a surrogate's bytes and a code point past U+10FFFF are invalid.
- **A UTF8Encoding made with `throwOnInvalidBytes: true` throws** `DecoderFallbackException` for invalid bytes and
  `EncoderFallbackException` for a lone surrogate. Each is bound in the built-in binding file to a class of the feature
  `exceptions` that extends the target's `ArgumentException`, as .NET's do, so a catch of either catches it and so does a
  catch of `ArgumentException`. Java nests them in the class `Exceptions`, because a Java file holds one public class.
- **`Encoding.UTF8` and `new UTF8Encoding(...)` make an object each time**, which holds whether it throws and whether its
  preamble is the byte order mark, so the feature makes no state at load. **The cost** is an allocation for each, where
  .NET shares `Encoding.UTF8`.
- **`Ascii`'s results are .NET's**: `FromUtf16` and `ToUtf16` copy up to the first char that is not ASCII or the end
  of the destination, and give `Done`, `InvalidData` or `DestinationTooSmall` as .NET does. `OperationStatus` is an
  enum, an int in the output, as [Types, members and statements](#types-members-and-statements) gives enums.
  `EqualsIgnoreCase` gives false for a pair with a char that is not ASCII, as .NET does.
- **A Rune is a readonly struct of the sources** as TimeSpan is: one object, compared by its value, a key, an element
  and a field as [Records and structs](#records-and-structs) gives. Its constructors throw `ArgumentOutOfRangeException`
  for a surrogate or a value past U+10FFFF, which is thrown as `ArgumentException`. A readonly struct of the subset
  declares no `ToString`, so .NET's `ToString` is the struct's `ToUtf16String`. Its zero is U+0000, which `default`, a
  field without a value and each element of `new Rune[n]` hold. **The cost** is an allocation for each Rune made.
- **What stays refused.** With the rule `member` or `call`: a member the features do not declare, as `Encoding.ASCII`,
  `Encoding.Unicode`, `GetString(byte[], int, int)`, whose parameters in the output are those of `GetString` of a span,
  so it is written `GetString(bytes.AsSpan(i, n))`, `GetChars`, `GetDecoder`, `Rune.DecodeFromUtf16` and the overloads
  of `Ascii` of bytes and chars together, as `Ascii.Equals(bytes, chars)`. With the rule `type`: `string.EnumerateRunes`,
  whose enumerator has no lowering. With the rule `static-state`: a static field of an encoding. With the rule
  `expression`: a conversion to a Rune, as `(Rune)c`, and a Rune in a string, as `$"{rune}"`, which is written
  `rune.ToString()`.

`tests/InauguralSwim.Tests/Samples/Utf8Text.cs` encodes text with lone surrogates and astral chars with
`Encoding.UTF8` into arrays and spans, decodes it and invalid sequences again, with a UTF8Encoding that throws and a
catch of each exception and of `ArgumentException`, copies ASCII into bytes with `Ascii.FromUtf16`, compares keywords
with `Ascii.EqualsIgnoreCase`, and reads code points and YAML escapes as runes. Its probes `Utf8Text.ProbeEncodes`,
`ProbeDecodes`, `ProbeAscii` and `ProbeRunes` give .NET's results in every target.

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
  `abstract override`. With the rule `type`: a base class or an interface of .NET, such as `ArgumentException` or
  `IComparable<T>`, other than `IEquatable<T>` of the type itself, as [Dictionaries and sets](#dictionaries-and-sets)
  gives it, a native one, and a generic one of a type argument that Java boxes, as [Generics](#generics)
  gives. A struct implements interfaces of the sources as a class does. `Exception` as a base and `IDisposable` of a class are as [Exceptions](#exceptions)
  gives them. A member that a call through its
  base or its interface reaches takes no `[TargetName]`, with the rule `target-name`, is not `[DotNetOnly]`, with the
  rule `dotnet-only`, and has no binding, with the rule `binding`. [Patterns](#patterns) gives the patterns of
  `is` and of a switch.

## Generics

A class, an interface, a method and a delegate of the sources may be generic. Every target has generics of its own, so a
type parameter is a type parameter in each, and the output writes each type argument that C# gives or infers.
`Func`, `Action`, `Predicate`, `Comparison` and `Converter` of .NET are each target's own function types.
`Converter<TInput, TOutput>` is the `Func<TInput, TOutput>` of each target.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `class Box<T> : IHolder<T>` | `export class Box<T> implements IHolder<T>` | `base class Box<T> implements IHolder<T>` | `public class Box<T> implements IHolder<T>` |
| `interface IHolder<T>` | `export interface IHolder<T>` | `abstract interface class IHolder<T>` | `public interface IHolder<T>` |
| `delegate R Mapper<T, R>(T value)` | `export type Mapper<T, R> = (value: T) => R;` | `typedef Mapper<T, R> = R Function(T value);` | `public interface Mapper<T, R> { R invoke(T value); }` |
| `T Pick<T>(T a, T b)` | `pick<T>(a: T, b: T): T` | `T pick<T>(T a, T b)` | `public <T> T pick(T a, T b)` |
| `where T : IShape` | `<T extends IShape>` | the same | the same |
| `where T : class`, `where T : notnull`, `where T : struct` | nothing | nothing | nothing |
| `new Box<int>(1)`, `Box<Shape>` | `new Box<number>(1)`, `Box<Shape>` | `Box<int>(1)`, `Box<Shape>` | `new Box<Integer>(1)`, `Box<Shape>` |
| `Generics.Pick(true, 1, 2)` | `Generics.pick<number>(true, 1, 2)` | `Generics.pick<int>(true, 1, 2)` | `Generics.<Integer>pick(true, 1, 2)` |
| `default` of a `T : class` | `null` | the same | the same |
| `Func<R>`, `Func<A, R>`, `Func<A, B, R>` | `() => R`, `(arg0: A) => R`, `(arg0: A, arg1: B) => R` | `R Function()`, `R Function(A)`, `R Function(A, B)` | `java.util.function.Supplier<R>`, `Function<A, R>`, `BiFunction<A, B, R>` |
| `Action`, `Action<A>`, `Action<A, B>` | `() => void` and so on | `void Function()` and so on | `Runnable`, `java.util.function.Consumer<A>`, `BiConsumer<A, B>` |
| `Predicate<T>`, `Comparison<T>` | `(arg0: T) => boolean`, `(arg0: T, arg1: T) => number` | `bool Function(T)`, `int Function(T, T)` | `java.util.function.Predicate<T>`, `java.util.Comparator<T>` |
| `f(x)` of a delegate of .NET | `f(x)` | `f(x)` | `f.get()`, `f.apply(x)`, `f.run()`, `f.accept(x)`, `f.test(x)` or `f.compare(a, b)` |
| a lambda of a generic delegate, `(a, b) => a - b` | `(a: number, b: number): number => a - b` | `(int a, int b) => a - b` | `(a, b) -> ((int) a) - ((int) b)` |

- **Java boxes int, long, uint, double, char and bool as type arguments.** Java has no type argument of a primitive
  type, so `Box<int>` is `Box<Integer>`, `Func<int, int>` is `Function<Integer, Integer>`, a `long` is a `Long`, a
  `uint` an `Integer`, a `char` a `Character` and a `bool` a `Boolean`. An `int?` is an `Integer` already. A lambda of a
  generic delegate takes the boxes, so Java writes its parameters without types. **The cost** is Java's: each int
  outside -128 to 127, each double and each char above 127 that is stored, passed or returned where C# declares a type
  parameter is an allocation, and so is each long, and each read of one reads the box. Allocation in Java was not
  measured. TypeScript holds a number as it does elsewhere. Dart's VM may box an int where a type parameter is, which
  was not measured either.
- **An array of primitives stays unboxed.** `int[]`, `double[]`, `char[]` and `bool[]` are the arrays of
  [Types, members and statements](#types-members-and-statements) in generic code too, and an array is a type argument
  as it is, as `Box<int[]>` is `Box<int[]>` in Java.
- **Java reads a boxed value as its value.** Where C# reads one of those types from a type parameter's place, Java
  writes a cast, as `(int) box.value()`: what a generic method, a member of a generic type or a generic delegate gives,
  a field of a generic type, and a parameter of a lambda of a generic delegate. Java's `==` compares two boxes by their
  references, so without the cast `Pick(true, 1000, 5) == Pick(false, 5, 1000)` would be false there. The cast unboxes
  once, as Java's arithmetic on the box would. A value that no statement reads takes no cast.
- **Each type argument is written**, on each created object and each call of a generic method, as C# gives or infers
  it, so no target infers another. It costs nothing.
- **A constraint is `class`, `notnull`, `struct` or one interface of the sources**, alone or with each other. The
  interface is the bound in every target. `class`, `notnull` and `struct` write nothing. `class` lets `default` be null
  and `T?` hold null. A parameter of `T?` without `class` is `T | null` in TypeScript and `T?` in Dart too, because it
  takes .NET's default of `T`, which is null for a type argument of a reference type, as the value a feature's
  `TryGetValue` writes for a missing key takes it. Dart gives a type parameter one bound, so two interfaces are refused. `unmanaged`, `new()`,
  `allows ref struct`, a class, a type parameter and an interface of .NET as a constraint are refused with the rule
  `type`.
- **A struct may be generic**, as `struct GrownList<T>` is, and so may a struct that is not readonly, whose `copy`
  makes one of the same type arguments. A generic record and a generic ref struct are refused with the rule `type`.
- **An array of an int, a long, a uint, a double, a char, a bool or an enum is not passed as an array of a type
  parameter of the sources**, as `new GrownList<byte>(new byte[4])` would pass it for a `T[]`. Java holds such an
  array as `int[]` and a `T[]` of it as `Integer[]`, so the argument is refused with the rule `type`. Pass an array of a
  class or a list.
- **A struct that is not readonly is the type argument of a type parameter constrained to `struct` only**, as
  `Run<TCurve>(TCurve curve) where TCurve : struct, ICurve` takes one. Generic code does not know the struct's type, so
  it has no `copy` to call, and a copy of a value of such a type parameter is refused with the rule `struct-copy`:
  the value of a local, an assignment, an argument passed by value, an element and a member's return. A call of the
  value's members, a return of a parameter and a pass by `ref` copy nothing. A struct that is not readonly as the type
  argument of another type parameter of the sources is refused with the rule `struct-copy`, because its generic code
  would share the object where C# copies it.
- **A base class or an interface of the sources may be generic**, with type arguments that are not int, long, uint,
  double, char, bool or an enum. Java would box those, and a member that implements or overrides one would take an `Integer` where C#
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
  generic type; and a new array of a count, `Array.Resize` and `Array.Clear` of an array of a type parameter that is not
  constrained to `class`. With the rule `type`: `in` and `out` on a type parameter, and a conversion that C# makes by variance, as
  of `Func<Tin>` to `Func<Box>`, because Java's generics have no variance; an array of a type parameter read as an array
  of its type argument or constrained to an interface, as [Types, members and statements](#types-members-and-statements) gives; and a generic record or
  ref struct. With the rule `member`: a static member reached through a type
  parameter, as `T.Size()`.

## Records and structs

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `record P(int X, int Y)`, `readonly record struct`, `readonly struct` | a class with `equals(other)` and `copy()` | a class with `==`, `hashCode`, `copy()` and the constructor `P._copy` | a `final class` that `implements Cloneable`, with `equals`, `hashCode` and `copy()` |
| a positional parameter `X` | a field `x`, which the constructor assigns | the same | the same |
| `a == b`, `a != b`, `a.Equals(b)` | `a.equals(b)`, `!(a.equals(b))` | `a == b`, `!(a == b)` | `a.equals(b)`, `!(a.equals(b))` |
| `var c = a with { X = 1 };` | `let c = a.copy(); c.x = 1;` | the same | the same |
| `struct S`, `ref struct S`, `record struct S` that is not readonly | a class with `copy()` | a class with `copy()` and the constructor `S._copy` | a `final class` that `implements Cloneable`, with `copy()` |
| `var b = a;`, `M(a)`, `return _field;`, `x = items[i];` of such a struct | `let b = a.copy();`, `m(a.copy())`, `return this._field.copy();`, `x = items[i].copy();` | the same | the same |
| `M(ref a)`, `var b = new S();`, `var b = Make();` | `m(a)`, `let b = new S();`, `let b = make();` | the same | the same |
| `default(S)`, a local `S s;`, a field `S _s;` | `new S()` | `S()` | `new S()` |
| `struct S { int _n = 5; public S(int n) { ... } }` | `constructor() {}`, `ofInt(n: number): S { this._n = 5; ...; return this; }`, `new S().ofInt(n)` | `S() {}`, `S.ofInt(int n) { this._n = 5; ... }`, `S.ofInt(n)` | `public S() {}`, `public S(int n) { this._n = 5; ... }`, `new S(n)` |
| `class Meter(string text, int seed) : Gauge(seed)`, with `int _first = seed * 10;` and `Text => text;` | a class with a field `_text`, whose constructor calls `super(seed)` and assigns `this._text = text;` and `this._first = seed * 10;` | the same, with `: super(seed)` | the same |
| `new S[n]` | `Array.from({ length: n }, (): S => new S())` | `List<S>.generate(n, (_) => S(), growable: false)` | `java.util.stream.Stream.generate(S::new).limit(n).toArray(S[]::new)` |

- **A record, a record struct and a readonly struct are compared by their instance fields**, as C# compares a record's
  and .NET's `ValueType.Equals` a struct's. A double equals itself when both are NaN, and -0.0 equals 0.0. A string is
  compared by its characters, a field of a record or a readonly struct by its own fields, a field of a tuple or a
  KeyValuePair by its elements, as [Tuples](#tuples) gives, and any other object by its reference. Dart and Java hash the same fields, so the objects are keys of the targets' own maps. A record compared
  with `==` is not null, because the output calls `equals` on it, and a record compared with null is compared as a
  reference. These are refused with the rule `record`: a value type's own `Equals`, `GetHashCode`, `ToString` or
  `PrintMembers`, a member whose name in the output is `copy`, `equals` or `hashCode`, and a call of a member that C#
  writes for a record other than `Equals`, such as `ToString`, and a record that extends a record, because its
  equality compares the fields of its own type. A record may implement interfaces of the sources.
- **A with expression copies the object, then assigns each member** in order, as an object initializer does, into a
  local before its statement where it is not the value of a local, an assignment or a return. It is refused with the
  rule `initializer` where an object initializer is. It copies a record or a readonly struct, and a with expression of another struct is refused
  with the rule `record`. The copy runs no constructor. TypeScript makes it with `Object.assign` over `Object.create`,
  Dart with the constructor `_copy`, which copies each field a constructor may write, and Java with `clone`. **The
  cost** is one object, as in .NET for a record. V8 may give a copy another hidden class than its constructor's
  objects, so a property read that sees both is polymorphic. That was not measured.
- **A readonly struct is one object in the output**, as a class is, and is shared where .NET copies it, which no code
  can tell apart, because it does not change. **The cost** is an allocation for each struct made, where .NET allocates
  none.
- **A struct that is not readonly is copied where C# copies it.** The owner decided on 2026-12-14 that the output
  writes an explicit copy at each place C# copies such a struct, a positional one, a ref struct and one that implements
  an interface included. A readonly struct and a readonly record struct stay one shared object, because they do not
  change. The output holds the struct as one object, and its member `copy` makes another with the same fields, a field
  that holds such a struct copied too. The places are the value of a local, an assignment, an argument passed by value,
  an element of an array with elements, a member of an object initializer, a field's initializer, a value converted to
  an interface, the local of `foreach`, an element of a tuple local that a deconstruction, another tuple local or a return
  reads, and a return. The value is copied unless no other place holds it: a new object
  and what a call gives, which the callee copied where it returned it. A return of a local or of a parameter passed by
  value copies nothing, because the struct ends with it, unless a lambda or a local function captures it. A `ref`
  argument copies nothing, and `ref` is how code that changes a caller's struct writes it.
- **A member that is not readonly is called on a copy of a struct that C# does not change in place**, as C# calls it:
  a readonly field outside its type's constructors, the local of `foreach`, `this` in a readonly member, an
  auto-property's value, which the output holds as a field, and an element of a [list](#lists). So no element of a list
  changes in place, and lists that share elements give .NET's results. Mark a member that changes nothing `readonly`, and it is
  called on the struct itself.
- **The cost** is one allocation for each copy, where .NET copies the fields in place, and a copy of each field that
  holds such a struct. Dart's copy also makes a field's own value first, so a struct that holds a struct allocates twice
  for it. A JIT may remove a copy that does not escape. None of it was measured.
- **What stays refused**, with the rule `struct-copy`: an assignment of a whole struct to a `ref` parameter, which the
  output's parameter cannot pass back to the caller, so assign its fields; `Fill`, `Clear`, `Copy` and `CopyTo` of an
  array of such structs, which would put one object in several elements, so write a loop; `ToArray` of a list of them,
  which would share each struct with the array, so copy the list into an array in a loop; and a copy of a type
  parameter's value, as [Generics](#generics) gives. A member whose name in the output is `copy` is refused with the
  rule `member`. Such a struct has no equality and no with expression.
- **A struct has a zero, `new S()`**, whose fields hold their zeros, as .NET's zero struct does. So `default`, `new S()`
  without arguments, a local of it without a value, an element of `new S[n]` of a struct that is not readonly and an
  instance field of such a struct without a value hold a new zero of their own. A readonly field that holds a zero is
  not readonly in the output, so a constructor may assign it in Dart.
- **A struct with constructors has a constructor without parameters of its own in the output**, a primary one or a
  record struct's included. Its body is empty, so its fields hold their zeros, and it has no name in TypeScript and Dart,
  where the struct's other constructors are named as [Types, members and statements](#types-members-and-statements) gives. The struct's instance fields are not
  readonly in the output, because the zero assigns none of them. An initializer of an instance field or an
  auto-property of such a struct is an assignment at the start of each of its constructors that calls no other, in the
  initializers' order, as C# runs it there and not for the zero. `: this()` of the struct's implicit constructor is no
  call, and the constructor runs the initializers after it, as C# does. A struct that declares a constructor without
  parameters, `S()` or a primary `struct S()`, has no zero in the output, because `new S()` runs that constructor. So a
  local of it without a value, `default` of it and `new S[n]` of it when it is not readonly are refused with the rule
  `struct`, and an instance field of it holds no value until it is assigned.
- **A field that holds no value until it is assigned**, of a readonly struct, of a struct without a zero or of a
  reference type that is not nullable, is not .NET's zero. A copy of the object that holds it before then fails, and a
  read of it gives `undefined` in TypeScript, throws in Dart and gives null in Java. As with an index, .NET's tests hold
  it.

`tests/InauguralSwim.Tests/Samples/Structs.cs` copies a struct that is not readonly by assignment, by an argument, by a
return of a field and of an element, into an interface, in `foreach`, out of a tuple local and into a list, changes each
copy and reads the original. It holds a struct in a struct, structs in a class's fields, in an array and in a list, a readonly field whose struct a call does not
change, and a generic method constrained to `struct`, and the probe `TranspileProbe.ProbeStructCopies` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/StructZeros.cs` reads `default`, `new()` and a local of a struct with constructors
and field initializers, one whose constructor calls `this()` and one that calls another, a readonly struct's, a readonly
record struct's and the zero of a struct with a primary constructor whose initializers read its parameter. It fills a
new array of one, changes an element and a copy of it, reads the zero a struct with constructors holds in its field,
and a class's field and array of one, and the probe `StructZeros.ProbeStructZeros` gives .NET's results in every
target.
- **A positional record's parameter is its property**, which the record does not declare again. A field or property
  initializer that reads the parameter is an assignment in the record's constructor, after the parameters', because the
  targets run an initializer before the constructor, where its parameters are not.
- **A primary constructor of a class or a struct is the type's constructor**, `class Meter(string text, int seed)`. It
  calls the base's constructor with the arguments of the base type, as `: Gauge(scale + 1)` or an exception's
  `: Exception(message)`. A parameter that a member reads or writes is a private field of its name, which C# keeps
  too, or of its name with a leading underscore when a member of the type has the name in the output, as a property
  `Text` has `text`. The constructor assigns those fields, and then the initializers that read a parameter, in their
  order. Another initializer stays where it is, as the targets run it before the constructor, which changes nothing
  that C# can see, because an initializer reads no member. A field whose name both choices take is refused with the
  rule `member`. A struct with a primary constructor has constructors, so its zero is the constructor without
  parameters that [Records and structs](#records-and-structs) gives, and its initializers do not run for the zero.

`tests/InauguralSwim.Tests/Samples/Primaries.cs` holds a class whose primary constructor's parameters initializers read
and methods read and write, one whose field is `_text`, a derived class whose primary constructor calls its base's, an
exception's, a struct's that a copy keeps apart, and a record's initializer that reads its parameters, and the probe
`TranspileProbe.ProbePrimaryConstructors` gives .NET's results in every target.

## Tuples

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `(int Q, string R) M()`, `return (a, b);` | `[number, string]`, `return [a, b];` | `(int, String)`, `return (a, b);` | `SamplesTupleIntString`, a class of the shape's unit, `return new SamplesTupleIntString(a, b);` |
| `var (q, r) = M();` | `let t1_t = m(); let q = t1_t[0]; let r = t1_t[1];` | `t1_t.$1`, `t1_t.$2` | `t1_t.item1`, `t1_t.item2` |
| `M().R` | `m()[1]` | `m().$2` | `m().item2` |
| `var t = (1, x); t.Item1++;` | `let t_1 = 1; let t_2 = x; t_1++;` | the same | the same |
| `(a, b) = (b, a);` | `let t1_d = b; let t2_d = a; a = t1_d; b = t2_d;` | the same | the same |
| `(double X, double Y) p`, a parameter | `p: [number, number]` | `(double, double) p` | `SamplesTupleDoubleDouble p` |
| `(int Low, int High) _bounds;`, a field | `_bounds: [number, number] = [0, 0];` | `(int, int) _bounds = (0, 0);` | `SamplesTupleIntInt _bounds = new SamplesTupleIntInt(0, 0);` |
| `List<(int From, int To)>`, `Func<int, (int, int)>` | `([number, number])[]`, `(arg0: number) => [number, number]` | `List<(int, int)>`, `(int, int) Function(int)` | `java.util.List<SamplesTupleIntInt>`, `java.util.function.Function<Integer, SamplesTupleIntInt>` |
| `edges.Add((v, w));`, `_bounds = (v, _bounds.High);` | `edges.push([v, w]);`, `this._bounds = [v, this._bounds[1]];` | `edges.add((v, w));`, `this._bounds = (v, this._bounds.$2);` | `edges.add(new SamplesTupleIntInt(v, w));` and so on |
| `edges[i].To`, `p.X` | `edges[i][1]`, `p[0]` | `edges[i].$2`, `p.$1` | `edges.get(i).item2`, `p.item1` |
| `var (from, _) = edges[i];` | `let t1_t = edges[i]; let from = t1_t[0];` | `t1_t.$1` | `t1_t.item1` |
| `foreach (var (a, b) in edges)`, `foreach (var e in edges)` of a list | a `for` over the indexes, then `let t1_e = t2_l[t3_i]; let a = t1_e[0];` | `t1_e.$1` | `t1_e.item1` |
| `t == (a, 1)`, `t != u` | `t[0] === a && t[1] === 1`, `!(t[0] === u[0] && t[1] === u[1])` | `t.$1 == a && t.$2 == 1` and so on | `t.item1 == a && t.item2 == 1` and so on |
| `bool Split(out (string H, string T) p)`, `p = (a, b);`, `Split(out var p)`, `p.T` | `p: ([string, string] \| null)[]`, `p[0] = [a, b];`, `p[0]![1]` | `List<(String, String)?> p`, `p[0] = (a, b);`, `p[0]!.$2` | `SamplesTupleStringString[] p`, `p[0] = new SamplesTupleStringString(a, b);`, `p[0].item2` |
| `ranges.TryGetValue(k, out var r)` of `(double, double)` values | `dictionaryTryGetValue(ranges, k, r, [0.0, 0.0])` | `dictionaryTryGetValue<String, (double, double)>(ranges, k, r, (0.0, 0.0))` | `DictionaryTryGetValue.tryGetValue(ranges, k, r, new SamplesTupleDoubleDouble(0.0, 0.0))` |
| `(double X, long Y) w = pair;` of `(int, int)` | `let w_1: number = pair_1; let w_2: bigint = BigInt(pair_2);` | `double w_1 = pair_1.toDouble(); int w_2 = pair_2;` | `double w_1 = (double) pair_1; long w_2 = (long) pair_2;` |
| `var (s, e) = new Stretch(3, 7);` of a positional record | `let t1_r = new Stretch(3, 7); let s = t1_r.start; let e = t1_r.end;` | the same | the same |
| `(Memo(k).Count, Memo(k).Unit) = (4, "ms");` | `let t1_p = memo(k); let t2_p = memo(k); t1_p.count = 4; t2_p.unit = "ms";` | the same | the same |

- **A tuple local is a local for each element**, `t_1`, `t_2` and on, so it allocates nothing in any target, and a copy
  of it copies its elements, as C#'s does. A whole tuple local is assigned, deconstructed, returned or read as one value,
  and its elements are read and written. A tuple local without a value declares its elements' locals without one, as C#
  assigns every element before it reads one. `foreach` over a list of tuples gives each as a tuple local or
  deconstructs it.
- **A tuple anywhere else is one object**: an array in TypeScript, a record in Dart and an object of the class of its
  shape in Java. That is a method's return, a parameter, a field, a property, an element of a list or a value of a dictionary,
  and a lambda's parameter or return. A tuple literal or a tuple local read as one value is a new object, and a conditional
  of tuples is the object of its branch. **The output writes no element of a tuple object**, so a copy of one is the
  object itself, and C#'s copy on assignment holds without a copy. An element of a tuple object is read, and the tuple is
  assigned whole, so writing an element of a parameter, a field or an element of a list is refused with the rule `tuple`.
  A struct that is not readonly is written through its fields, as `p.C.X = 5`, so a tuple object has no element of one
  or of a nullable one, and such a tuple or nullable tuple outside a local is refused with the rule `tuple`. A tuple
  local of one copies the struct, as [Records and structs](#records-and-structs) gives.
  **The cost** is one allocation for each tuple made, where .NET holds the tuple in place. A JIT may remove the
  allocation of a tuple that does not leave its method. That was not measured. Dart's VM may hold a record without
  allocating, and that was not measured either.
- **A deconstruction reads every value before it writes any place**, as C# does, so `(a, b) = (b, a)` swaps. It
  declares locals, or writes a local, a parameter, a field, a property, an element of a tuple local, or an element of an
  array or a list. C# finds each place before it reads the values, so the object of a member and the array and the
  index of an element are read into locals, `t1_p`, in order before the values, unless they are names or constants or
  the place is a member or an element of a local or a parameter at indices of locals, parameters and constants that the
  values do not assign, as `(list[i], list[i + 1]) = (list[i + 1], list[i])`. A discard reads its value and keeps none. A
  tuple object is held in a local, `t1_t`, and then each element is read from it. A local it declares of a tuple, as
  `p0` and `p1` of `var (p0, p1) = (points[i], points[i + 1]);`, is a local of each element of the tuple object, which
  is held in a local first, as a tuple local of a tuple object is.
- **A deconstruction of a positional record of the sources reads its properties**, as `var (start, end) = stretch;`,
  which C#'s Deconstruct of a positional record writes. The record is held in a local, `t1_r`, and each value is the
  property of its parameter. The Deconstruct that a type declares is refused with the rule `tuple`.
- **An out tuple is in an array of one element of the tuple object**, as [Types, members and
  statements](#types-members-and-statements) gives for other values: `([string, string] | null)[]` in TypeScript,
  `List<(String, String)?>` in Dart and an array of the tuple's class in Java. A local passed as out is that array for its
  whole life, so it is one object and not a local for each element, and a lambda captures it. A method writes the
  parameter whole, and its elements are read from the object. `TryGetValue` of a dictionary whose values are tuples
  writes a tuple of each element's zero when the key is not found, as .NET's default of the tuple, or null when an
  element is a reference that is not null, as a tuple field's zero is. **The cost** is the array of one element and the
  tuple object.
- **A tuple converts to a tuple of other element types element by element**, as C# converts it: a tuple local's locals
  and a tuple object's elements are read, each converted to the element type it becomes, and a new tuple is made of them
  where one object is needed. An element converts when C# converts it implicitly to the same type, to a base or an
  interface, to a nullable value or struct, or to a wider number, as `(double X, long Y) w = pair;` of `(int, int)` does.
  Another conversion of an element is refused with the rule `tuple`.
- **A field of a tuple holds .NET's zero, a tuple of each element's zero, until it is assigned.** A tuple with an element
  of a reference that is not null has no zero in Dart, so a field of one holds nothing until it is assigned, as a field
  of such a reference does.
- **Java has no tuples**, so `TuplesAsClasses` makes each shape of tuple a class of one unit, which every unit that
  names the shape uses or is, so the units share it. A shape whose elements hold types of the sources, through their type
  arguments and arrays too, is a class of the unit of those types that uses the units of the others. Any other shape is
  a class of the unit that every other unit of the run uses, such as `helpers` of the tests, which writes the class
  though it may not name the shape. Its name is that unit's, `Tuple` and the element types, such as
  `SamplesTupleIntString`, and its fields are `item1` and on. So a unit reads a tuple, a nullable tuple and a member
  whose type holds a tuple of a unit it uses as its own. When no unit is shared so, as for two units that use neither
  each other nor a unit below both, the shape is a class of each unit that names it, and a member of another unit whose
  type holds such a tuple, other than a method that returns one, and such a tuple of another unit's method read as one
  value, are refused with the rule `tuple`, because the two units' classes differ. A feature of C# keeps its own
  classes.
- **`==` and `!=` of two tuples compare their elements in order**, as C# does. Each side is a tuple literal, a tuple local
  or a tuple object without a side effect, and each element is a number, a char, a bool, a string or an enum. Another
  comparison of tuples is refused with the rule `tuple`. `Contains` and `IndexOf` of a list of tuples are refused with
  the rule `call`, because TypeScript compares an array by its reference.
- **A tuple has 2 to 7 elements, none a tuple, a span or a type parameter.** A nullable tuple is one object, as
  [Nullable values](#nullable-values) gives. A nested tuple or deconstruction is refused with the rule `tuple`. An array
  of tuples is in the subset, as [Types, members and statements](#types-members-and-statements) gives.
- **A record or a readonly struct compares a tuple field by its elements**, as .NET's tuple compares them with each
  element's default comparer. TypeScript compares each element of the array, and a double as the record compares one,
  so NaN equals itself. Dart compares each element of the record too, because a record's `==` finds NaN unequal to
  itself, and Java calls `equals` of the tuple's class. A nullable tuple field is null in both, or its elements are
  equal. A `KeyValuePair` field is a tuple of two.
- **A `KeyValuePair<TKey, TValue>` is a tuple object of its key and its value**, as
  [Dictionaries and sets](#dictionaries-and-sets) gives.
- **A tuple is one value as a key of a dictionary or an element of a set**, as [Dictionaries and sets](#dictionaries-and-sets)
  gives. Java's class of a tuple has `equals` and `hashCode`, which compare and hash its elements.

`tests/InauguralSwim.Tests/Samples/Pairs.cs` holds tuples that methods return, and `Placed.cs` holds tuples as
parameters, fields, a property, elements of a list and values of a dictionary, a lambda's return and parameters, their
whole assignments and deconstructions, a copy of a tuple field written apart from it, `==` and `!=` of tuples, and swaps
of two properties of a local and of two elements of an array. The probes `TranspileProbe.ProbeTuples` and `Placed.Probe` give .NET's results in every
target. `Samples/TuplePlaces.cs` reads tuples from `TryGetValue`, found, not found and in a lambda's expression, passes
out tuples of a method on, reads, deconstructs and captures them, passes elements of an array and of spans and fields as
out arguments, reads tuple members of the unit `helpers`, compares records and a readonly struct with tuple fields that hold
NaN, converts tuples element by element, deconstructs a record and into fields of a call's object and an element at a
call's index, and calls local functions that return tuples. Its probes `TuplePlaces.ProbeTupleRanges`,
`ProbeTupleOutParts`, `ProbeOutElements`, `ProbeOutSpanElements`, `ProbeSharedTuples`, `ProbeTupleFields`, `ProbeTupleConversions`,
`ProbeDeconstructions` and `ProbeLocalTupleReturns` give .NET's results in every target.

## Nullable values

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int?`, `double?`, `bool?` | `number \| null`, `boolean \| null` | `int?`, `double?`, `bool?` | `Integer`, `Double`, `Boolean` |
| `x.HasValue`, `x is null` | `x !== null`, `x === null` | `x != null`, `x == null` | `x != null`, `x == null` |
| `x.Value`, `(int)x` | `x!` | `x!` | `x.intValue()` |
| `x ?? y`, `x.GetValueOrDefault(y)` | `x ?? y` | `x ?? y` | `(x != null) ? x.intValue() : y` |
| `x ??= y`, `(list ??= []).Add(v)` | `x = x ?? y`, `(list = list ?? []).push(v)` | the same | `x = (x != null) ? x : y` and so on |
| `c ? null : 1.5` | `c ? null : 1.5` | the same | `c ? null : Double.valueOf(1.5)` |
| `x * w + 1` of a `double? x` | `(x === null) ? null : ((x! * w) + 1)` | the same, with `==` | `(x == null) ? null : Double.valueOf((x.doubleValue() * w) + 1)` |
| `x < y` of `double? x`, `double? y` | `(x !== null) && ((y !== null) && (x! < y!))` | the same, with `!=` | `(x != null) && ((y != null) && (x.doubleValue() < y.doubleValue()))` |
| `Side?` of an enum | `number \| null` | `int?` | `Integer` |
| `Rect?` of a struct, a record struct or a readonly struct of the sources | `Rect \| null` | `Rect?` | `Rect` |
| `r.Value`, `r.Value.Width`, `r?.Width ?? 0` | `r!`, `r!.width`, `r === null ? 0 : r!.width` | the same, with `==` | `r`, `r.width()`, `(r == null) ? 0 : r.width()` |
| `r.GetValueOrDefault()` of a struct without constructors | `r ?? new Rect()` | `r ?? Rect()` | `(r != null) ? r : new Rect()` |
| `(int Q, int R)? M() => b == 0 ? null : (a, b);` | `[number, number] \| null`, `b === 0 ? null : [a, b]` | `(int, int)?`, `b == 0 ? null : (a, b)` | `SamplesTupleIntInt`, `(b == 0) ? null : new SamplesTupleIntInt(a, b)` |
| `t.Value.Q`, `t?.Q ?? 0`, `var (q, r) = t.Value;` | `t![0]`, `t === null ? 0 : t![0]`, `let t1_t = t!; let q = t1_t[0];` | `t!.$1` and so on | `t.item1` and so on |

- **A nullable value is tested against null and read** with `Value`, `GetValueOrDefault` or `??`. Its conversion to a
  nullable of another type is refused with the rule `nullable`.
- **`+`, `-`, `*`, `/`, `%`, `<`, `<=`, `>` and `>=` of an `int?` or a `double?` are lifted as C# lifts them.** Arithmetic
  gives null when an operand is null, and an ordering gives false. The output tests each operand that may be null, then
  computes with the values, so arithmetic over lifted arithmetic, as `(x * w + y) / n`, tests `x` and `y` once in one
  conditional. Each such operand is read twice, so one with a side effect is refused with the rule `nullable`, and so are
  `==` and `!=` of a nullable value and another value, a unary operator, and a compound assignment of one. **The cost**
  is a test against null for each operand that may be null, as .NET's lifted operator does. A nullable of another type, such as `long?`, is refused with the rule `type`. A nullable enum is a
  nullable int, as its enum is an int, and a switch over a nullable value tests null before it reads the value.
- **A nullable struct is the struct's object or null**, in every target, as a reference that may be null is. The struct
  is one of the sources: a struct, a record struct or a readonly struct that is not a ref struct. `HasValue`, `Value`,
  `??`, `?.`, a test against null and a pattern read it as they read a reference. `Value` of a struct that is not
  readonly is copied where C# copies it, as [Records and structs](#records-and-structs) gives, so `kept = tally` keeps
  a copy. `GetValueOrDefault()` gives the struct's zero, which a struct with constructors has not, so it is refused for
  one with the rule `struct`. `a == b` of two nullable records is refused with the rule `record`, as a record compared
  with null is. **The cost** is nothing more than the struct's own object, because the output allocates one for each
  struct already.
- **A nullable tuple is the tuple's one object or null**: an array in TypeScript, a record in Dart and the class of its
  shape in Java, as a tuple object is in [Tuples](#tuples). So it is a local, a parameter, a field or a method's
  return, where a tuple local is a local for each element. A tuple literal or a tuple local converted to one, as in `c ? (a, b) : null`,
  is a new tuple, and a call's tuple is the one the call gives. `Value` and a pattern's local read its elements, and a
  deconstruction of its `Value` holds it in a local first. Where no unit shares the shape, as [Tuples](#tuples) gives,
  Java's class is each unit's, so a call of a method of another unit that returns a nullable tuple, and a tuple of a call
  of another unit converted to one, are refused with the rule `tuple`. `GetValueOrDefault()` of a nullable tuple is
  refused with the rule `tuple`. **The cost** is one allocation for each tuple made, as for a
  tuple a method returns.
- **`Value` of null throws in .NET, Dart and Java**, and TypeScript's `x!` gives null. Java's `Value` of a nullable
  struct or tuple is the reference itself, so it throws only where the code reads a member of it. As with an index,
  .NET's tests hold it.
- **Java boxes a nullable value.** A conditional whose value is one boxes its branches, so Java does not unbox the
  other branch to meet a primitive. **The cost** is an allocation for each value that Java does not cache: an int
  outside -128 to 127, and every double. TypeScript allocates nothing, and Dart's VM may box a double that may be null.
  That was not measured.
- **`??` evaluates its right only when its left is null**, of a nullable value and of a reference alike. TypeScript
  and Dart write `??`, which reads the left once. Java has no `??`, so `CoalesceAsConditional` writes a conditional that
  reads the left twice, `(x != null) ? x : y`, where `x` is a local, a parameter, `this`, a constant, a field, a property,
  a length or an element of those, or a `?.` of those. Another left is written once, as
  `java.util.Objects.requireNonNullElse(x, y)`, which evaluates `y` first, so `y` is such a value and is not null, as in
  `Next() ?? 0`. Anything else is refused with the rule `coalesce` when `java` is a target. A `?.` on the left of `??`
  is one conditional with it, as [Strings](#strings) gives.
- **`x ??= y` is `x = x ?? y`**, whose value is the value assigned, as C#'s is. It writes `x` again when `x` is not null,
  with the value it holds. So `x` is a local, a parameter, a field, an auto-property or an element of an array or a
  list, and it has no side effect, or the rule `expression` refuses it. A dictionary's entry is refused with the rule
  `expression`, because its indexer throws for a missing key in .NET before `??=` could add it. Java writes an element of
  a list with `set`, so `??=` of one is a statement of its own there. A statement `x ??= y;` whose `y` reads values into
  locals before the statement, as `id ??= Plain(Rest(text));`, is `if (x == null) { ...; x = x ?? y; }`, so `y`'s
  locals are read only when C# evaluates `y`.

`tests/InauguralSwim.Tests/Samples/Optionals.cs` holds a nullable record struct, a nullable struct that is not
readonly, a nullable enum, a switch over one, a nullable tuple a conditional gives, a nullable tuple local and its
deconstruction, `?.` of each, and the bits of doubles, and the probe `TranspileProbe.ProbeOptional` gives .NET's results in every target.

## Local functions and lambdas

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `void Add(int v) => total += v;`, `static int Square(int v) => v * v;` | `const add = (v: number): void => { total += v; };` | `void add(int v) => total += v;` | `private static void sum_add(int v, int[] total)`, a method of the class |
| `Add(value)` | `add(value)` | `add(value)` | `Sample.sum_add(value, total)` |
| `f.Invoke(x)`, `f?.Invoke(x);` | `f(x)`, `if (f !== null) { f!(x); }` | `f(x)`, `if (f != null) { f!(x); }` | `f.apply(x)`, `if (f != null) { f.apply(x); }` |
| `var count = 0; Visit visit = v => count++;` | `let count: number = 0; let visit: Visit = (v: number): void => { count++; };` | `int count = 0; Visit visit = (int v) => count++;` | `int[] count = new int[] {0}; Visit visit = (int v) -> count[0]++;` |

- **A local function is declared where its block declares the last local it captures**, itself or through the local
  functions it calls, in TypeScript and Dart. Dart names no local before its declaration, and C# calls a local function
  after the locals it reads are assigned, so a statement that calls the function before that, or two local functions
  that call each other, are refused with the rule `local-function`. A function that captures nothing is declared at the
  top of its block, so a call before its declaration in C# is one after it in the output. Its name is in camel case, as
  a method's is, so it does not hide a type. When a local or a parameter of its member has that name, the function is
  that name with `Fn` after it, as `positionFn`, and when one has that name too, it is refused.
- **A local function as a delegate**, as `sorted.Sort(ByLength)`, is a lambda of fresh parameters that calls it, so Java
  passes the captures of its method there. A static method with a binding, as `string.CompareOrdinal`, is made a
  delegate the same way, with the binding's template in the lambda.
- **Java has no local functions**, so `LocalFunctionsAsMethods` makes each a private method of its class, named after its
  member and itself, as `sum_add`, which is static when the function is or its member is. A local function inside a
  lambda of a field's value is named after the field, as `_f_g`. The method takes the function's
  parameters and then each local and parameter it captures, and each call passes them, so the method reads each as it
  is at the call, as the function does. **The cost** is one argument for each capture on each call.
- **A lambda and a local function capture the locals and the parameters of the member around them.** TypeScript's and
  Dart's closures capture a local as it is, so a write by either is seen by the other. Java's capture only a local that
  does not change, so `HoldCapturedLocals` makes each captured local that changes after its declaration an array of one
  element for its whole life, as an out local is, and each read and write is of its element. A local that a pattern
  declares is held too, because the output assigns it in the test. **The cost** is an array of one element in Java for
  each such local each time it is declared, which a JIT may remove where the lambda does not escape. That was not
  measured. A held local of a nullable value has no array in Java and is refused with the rule `lambda` when `java`
  is a target.
- **What is refused**, with the rule `lambda` or `local-function`: a capture of a parameter that changes, which Java
  cannot hold, so copy it to a local; a capture of a span or a tuple local; a capture of a `for` statement's local by a
  lambda, which C# shares between the loop's rounds and TypeScript and Dart make anew for each; a capture of a catch
  clause's exception that changes. A tuple local passed as out is its array, which a lambda captures. With the rule
  `local-function`: a generic, async, extern or unsafe local function, a generic local function or one of a ref, out,
  span or tuple value as a delegate, and two
  local functions of one name in a member. A local function that returns a span returns a slice of one of its span
  parameters, as [A span that a method returns](#a-span-that-a-method-returns) gives, and one that returns a tuple
  returns its object, as a method does. With the rule `binding`: an instance method with a binding as a
  delegate.

`tests/InauguralSwim.Tests/Samples/Flow.cs` holds a capturing local function, static local functions, a recursive one,
one of an instance method that reads a field, a lambda that changes two locals and one that outlives its method, and
the probe `TranspileProbe.ProbeFlows` gives .NET's results in every target. Its probe `Flow.ProbeCapturedWrites` holds a
lambda and a local function that assign locals only their method reads. `Samples/SpanTables.cs` names a local function as a local is
named, passes a static one and a capturing one as delegates, and passes `string.CompareOrdinal` to `Sort`, and the
probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. It also reads the spans that getters return as slices of an array
field in loops' conditions and steps, and static tables as spans.

## Patterns

A pattern of `is`, of a switch statement's case and of a switch expression's arm is a test of the value, which reads it
once per test it makes. A switch statement holds its value in a local. A value of `is` with a side effect, as a call, is
held in a local that the output declares before the statement and that the test's first read assigns, as
`(t1_p = next()) > 3 && t1_p < 10`. A test that reads the value once, as `Next() is { } x`, reads it in its place. A
switch expression's value has no side effect.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `x is 3`, `x is > 0 and < 10`, `c is >= 'a' or 'z'` | `x === 3`, `(x > 0) && (x < 10)`, `(c >= 97) \|\| (c === 122)` | the same, with `==` | the same, with `==` |
| `x is not (> 0)` | `!(x > 0)` | the same | the same |
| `s is Circle`, `s is Circle c` | as [Interfaces and inheritance](#interfaces-and-inheritance) gives them | the same | the same |
| `s is Rect { Width: > 2 } r` | `(r = s instanceof Rect ? s : null) !== null && r!.width > 2` | `(r = s is Rect ? s as Rect : null) != null && r!.width > 2` | `(r = s instanceof Rect ? (Rect) s : null) != null && r.width > 2` |
| `text is { Length: > 0 }` | `text !== null && text!.length > 0` | the same, with `!=` | `text != null && text.length() > 0` |
| `n is > 0 and var m`, `case var m when m > 3:` | `n > 0`, and `m` is `n` | the same | the same |
| `int? x is > 0` | `x !== null && x! > 0` | the same | `x != null && x.intValue() > 0` |
| `case Circle c when c.Radius > 1:` | the pattern's test `&&` the condition | the same | the same |

- **A pattern is** a constant, a relational pattern of a constant, `and`, `or`, `not`, a type with or without a local,
  `var`, `_`, and a property pattern of one level, with or without a type and a local. A member of a property pattern
  is a field or a property of the sources, a property with a binding, as the `Count` of a list, the `Count` of a
  dictionary or a set, or the `Length` of a string or an array, and its pattern has no members of its own. A positional pattern, a list pattern and a property pattern of more than one level are refused with the
  rule `expression`.
- **A local of a pattern of an object is declared before the statement**, null until the test assigns it, as the local
  of `out var` is. Two arms or sections that each declare a local of one name have a name each in the output, the
  second with `_2`. A local of a value, as `var m` or `int m` of an int, is the value the pattern tests, which the
  output reads in its place. So it does not change, and the value is a local the output holds or a local or a
  parameter that does not change. `var` of an object is refused: name its type.
- **A property pattern reads each member once per test**, where C# reads it once. A getter with a body runs once for
  each.
- **A constant of NaN is refused**, because a pattern of NaN matches NaN and the output's `==` does not. Test with
  `double.IsNaN`.
- **A switch tests its cases in C#'s order**, with `default` last, so `when` runs only when its case's pattern matches.

`Flow.cs` holds relational and logical patterns, property patterns of a string, of a nullable value and of classes,
type patterns with and without locals, and `when` in switch statements and switch expressions.

## Exceptions

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `class Failure : Exception`, `: base(message)` | `class Failure extends Error`, `super(message);` | `class Failure implements Exception` with `final String message;`, `: message = message` | `class Failure extends RuntimeException`, `super(message);` |
| `failure.Message` | `failure.message` | `failure.message` | `failure.getMessage()` |
| `throw new Failure("x")`, `throw failure;` | `throw new Failure("x");` | `throw Failure("x");` | `throw new Failure("x");` |
| `ArgumentException` | `ArgumentException` of the feature `exceptions` | `ArgumentError` | `IllegalArgumentException` |
| `InvalidOperationException` | `InvalidOperationException` of the feature `exceptions` | `StateError` | `IllegalStateException` |
| `IndexOutOfRangeException` | `IndexOutOfRangeException` of the feature `exceptions` | `RangeError` | `IndexOutOfBoundsException` |
| `KeyNotFoundException` | `KeyNotFoundException` of the feature `exceptions` | `KeyNotFoundException` of the feature `exceptions` | `java.util.NoSuchElementException` |
| `DecoderFallbackException`, `EncoderFallbackException` | the class of each of the feature `exceptions`, which extends `ArgumentException` | the same, which extends `ArgumentError` | `Exceptions.DecoderFallbackException` and `Exceptions.EncoderFallbackException` of the feature `exceptions`, which extend `IllegalArgumentException` |
| `FormatException`, `new FormatException(text)` | `FormatException` of the feature `exceptions`, `new FormatException(text)` | `FormatException`, Dart's own, `FormatException(text)` | `Exceptions.FormatException` of the feature `exceptions`, `new Exceptions.FormatException(text)` |
| `InvalidDataException`, `new InvalidDataException(text)` | `InvalidDataException` of the feature `exceptions`, `new InvalidDataException(text)` | the same, without `new` | `Exceptions.InvalidDataException` of the feature `exceptions`, `new Exceptions.InvalidDataException(text)` |
| another exception of .NET, as `new TimeoutException("x")` | `throw new Error("TimeoutException: x")` | `throw Exception("TimeoutException: x")` | `throw new RuntimeException("TimeoutException: x")` |
| `try { } catch (Failure f) { } catch (ArgumentException) { } catch { } finally { }` | `try { } catch (e) { if (e instanceof Failure) { } else if (e instanceof ArgumentException) { } else { } } finally { }` | the same, with `is` | a catch clause of each type, and of `RuntimeException` for every exception |
| `throw;` | `throw e;` | `rethrow;` | `throw e;` |
| `x ?? throw new Failure("x")`, `c ? v : throw ...`, `_ => throw ...` | `x ?? (() => { throw new Failure("x"); })()` | `x ?? (throw Failure("x"))` | `ThrowExpression.<Foo>raise(new Failure("x"))` of the feature `throw_expression` |
| `ArgumentNullException.ThrowIfNull(x)` | `if (x === null) { throw new ArgumentException("ArgumentNullException: x"); }` | the same, with `ArgumentError` | the same, with `IllegalArgumentException` |
| `ArgumentException.ThrowIfNullOrEmpty(s)`, `ThrowIfNullOrWhiteSpace(s)` | `if (s === null) { throw new ArgumentException("ArgumentNullException: s"); } if (!s) { throw new ArgumentException("ArgumentException: s"); }`, the second test `CharIsWhiteSpace.isNullOrWhiteSpace(s)` | the same, with `ArgumentError` and Dart's test of `IsNullOrEmpty` | the same, with `IllegalArgumentException` and Java's test of `IsNullOrEmpty` |
| `ArgumentOutOfRangeException.ThrowIfNegative(n)`, `ThrowIfGreaterThan(n, m)` | `if (n < 0) { throw new ArgumentException("ArgumentOutOfRangeException: n"); }`, `if (n > m) ...` | the same, with `ArgumentError` | the same, with `IllegalArgumentException` |
| `using (var r = new R()) { }`, `using var r = new R();` | `let r: R = new R(); try { } finally { r.dispose(); }` | the same | the same |

- **An exception of the sources is a class that derives from `Exception`**, directly or through another of the
  sources, and each target writes it as an exception of its own. Its constructor calls `base(message)`, so the
  message is the sources'. `base()`, whose message .NET writes from the type's name, an inner exception, and a class
  that declares no constructor are refused with the rule `exception`. When `ts` or `dart` is a target, it has one
  constructor, which the rule `overload` holds, as for a class that extends another. A member whose name in the
  output is one of the target's exception, as `message`, `name`, `stack` or `getMessage`, is refused with the rule
  `exception`. Java writes `serialVersionUID`, because `Throwable` is serializable. It costs nothing.
- **`ArgumentException`, `InvalidOperationException`, `IndexOutOfRangeException` and `KeyNotFoundException` are each
  target's own**, bound in the built-in binding file, which writes their type and their constructor of a message.
  TypeScript has none of its own, so the feature `exceptions` declares a class of each that extends `Error`. Dart has no
  `KeyNotFoundException`, so the feature declares one there too. A new exception of .NET that derives from
  one of them, as `ArgumentNullException`, is thrown as that one, so a catch of it catches it as .NET's does.
  `DecoderFallbackException` and `EncoderFallbackException`, which the feature `utf8_encoding` throws, are bound too,
  to a class of each of the feature `exceptions` that extends the target's `ArgumentException`, as
  [UTF-8, Ascii and Rune](#utf-8-ascii-and-rune) gives. `FormatException` and `InvalidDataException` are bound with
  their constructor of a message, so a catch of each catches them, and of nothing else, as in .NET: TypeScript's are
  classes of the feature `exceptions` that extend `Error`, Dart's `FormatException` is its own and its
  `InvalidDataException` the feature's, and Java's are classes of `Exceptions` that extend `RuntimeException`. The
  feature `double_parse` and `int.Parse` throw the bound `FormatException`, as .NET's do. Another new exception of .NET is the target's error of throw,
  with the text of its type and its constant message, which only a catch of every exception catches. A new bound
  exception made with another constructor, as `new InvalidDataException(text, inner)`, is thrown as one of its type with
  the text of its type and its constant message, because an inner exception is not read in the subset.
- **`ArgumentNullException.ThrowIfNull(x)` is a statement of its own**, which throws `ArgumentNullException` as a new
  exception of .NET is thrown, so a catch of `ArgumentException` catches it. It tests a reference: a value is refused
  with the rule `call`.
- **The ThrowIf methods of `ArgumentException` and `ArgumentOutOfRangeException` are statements of their own** too, each
  an `if` that throws as a new exception of .NET is thrown, so a catch of `ArgumentException` catches each, as in .NET.
  `ThrowIfNullOrEmpty` and `ThrowIfNullOrWhiteSpace` throw `ArgumentNullException` for null and `ArgumentException` for
  an empty string or one of white space, as `string.IsNullOrEmpty` and `string.IsNullOrWhiteSpace` give it.
  `ThrowIfZero`, `ThrowIfNegative`, `ThrowIfNegativeOrZero`, `ThrowIfEqual`, `ThrowIfNotEqual`, `ThrowIfGreaterThan`,
  `ThrowIfGreaterThanOrEqual`, `ThrowIfLessThan` and `ThrowIfLessThanOrEqual` test an int or a long. A double is refused
  with the rule `call`, because .NET tests its sign, so -0.0 is negative, and orders NaN below every number. The tested
  value is read into a local when it is not a name, and the name the exception gives is the argument's text or a
  constant `paramName`. Of constants, whose result C# knows, the output writes nothing, or throws in `if (true)`, because
  tsc refuses a test of constants, as `!""`, and Java a statement after a `throw`. A call that is not a statement, and a
  `paramName` that is not a constant, are refused with the rule `call`. Their cost is the test, as in .NET.
- **`Message` is read of an exception of the sources.** .NET writes its own text for its exceptions, which the targets
  do not, so `Message` of one of .NET is refused with the rule `exception`, a bound one's included: the text of a
  `FormatException` that `int.Parse` throws differs between .NET and the targets.
- **A catch clause catches an exception of the sources, a bound exception of .NET, or every exception**, as `catch` and
  `catch (Exception)` do. TypeScript and Dart test the one exception they catch against each clause's type in C#'s
  order, and throw it again when none matches. Dart's `RangeError` extends `ArgumentError`, so a clause of
  `ArgumentException` tests `e is ArgumentError && e is! RangeError`. Java writes a clause for each, and catches every
  exception as `RuntimeException`, because every exception the output throws is unchecked. A filter, a clause of
  another exception of .NET, and the name of a clause of `Exception` that is read other than to throw it are refused
  with the rule `exception` or `type`. **The cost** is a type test for each clause before the one that matches in
  TypeScript and Dart, which is what their engines do for a catch of a type.
- **`throw;` and `throw e;` of the caught exception throw it again**, in Dart with `rethrow`. A member or a lambda whose
  body is `=> throw ...` throws as a statement does.
- **A throw expression throws as a throw statement does**, as the right of `??`, a branch of a conditional or an arm of a
  switch expression, and is of the type of the expression around it. Dart writes its own `throw`. TypeScript calls an
  arrow function that throws, whose type is `never`. Java has none, so it calls `ThrowExpression.raise` of the feature
  `throw_expression`, which throws the exception and is of the type its type argument gives. Java writes `x ?? throw`
  with a left that has a side effect as `Objects.requireNonNullElseGet(x, () -> ...)`, so the exception is made of
  constants there, as a new exception of .NET with its constant message is, or the rule `coalesce` refuses it, because a
  Java lambda reads only a local that does not change. `throw e` of the caught exception is refused with the rule
  `exception`. **The cost** is a call where .NET throws, in TypeScript and Java, which only runs when it throws.
- **An exception that .NET throws itself is the target's**: an index past an array's end throws in Dart and Java, as
  `RangeError` and `IndexOutOfBoundsException`, which a catch of `IndexOutOfRangeException` catches, and does not throw
  in TypeScript. As with an index, .NET's tests hold it.
- **`using` is a try whose finally calls `Dispose`**, of each resource in turn, the last innermost, as C# does, and of
  the rest of the block for a using declaration. A resource is an object of a class of the sources that implements
  `IDisposable` with a public `Dispose`, which is a method of the class in the targets. A resource that may be null is
  tested first. A struct, an interface and `await using` are refused with the rule `statement`. It costs nothing.

`Flow.cs` holds an exception of the sources and one derived from it, caught in order, its message and property read,
`finally`, `throw;` and `throw e;` to a try around them, the three exceptions of .NET, `ArgumentNullException` and
`Math.Clamp`'s caught as `ArgumentException`, one caught only by a catch of every exception, and a using declaration and
a using statement whose code throws.

`Checked.cs` hashes with `HashCode`, through a `ref` parameter and a copy, against `HashCode.Combine` of the same
values, compares a class with `IEquatable<T>` of itself by its `Equals(T)` and its override of `Equals`, throws and
catches `FormatException` of its own, of `int.Parse` and of `double.Parse`, `InvalidDataException` from a method that
makes it and thrown again, and `DecoderFallbackException` of strict UTF-8, and calls each ThrowIf method of
`ArgumentException` and `ArgumentOutOfRangeException`. The probes `Checked.ProbeHashCodes`, `Checked.ProbeEquatables`
and `Checked.ProbeExceptions` give .NET's results in every target. .NET's `HashCode` takes a seed at random, so
`ProbeHashCodes` gives whether hashes are equal, not the hashes.

`Indexers.cs` holds an indexer of a key read, assigned, compound-assigned and stepped, a generic one, one of two
indexes of a readonly struct, and one whose switch arm throws, throw expressions after `??` with a left with and
without a side effect, in a conditional and in a switch arm, lifted arithmetic and orderings of `int?` and `double?`,
sbyte casts, steps and compound assignments that wrap, and `Invoke` and `?.Invoke` of delegates. The probe
`TranspileProbe.ProbeIndexersAndThrows` gives .NET's results in every target.

## Allowed by the rule and not emitted yet

Each of these has a lowering to write here and to emit before code uses it. The transpiler refuses them until then.

- A positional pattern, a list pattern, and a property pattern of more than one level.
- A lambda or a local function that writes a parameter or captures one that changes, which Java does not hold.
- A catch clause with a filter, and `Message` of an exception of .NET.
- A span of `uint`, of `ulong` or of a nullable number or bool, and `ulong`, `nint` and `nuint`.
- Records and tuples beyond these sections: record inheritance, a record's `ToString` and `Deconstruct`, and an out
  value of a tuple.

## Refused

- A static field that changes, which is global mutable state.
- `MemoryMarshal`, `Unsafe`, pointers, and `ref` locals and returns.
- A `ref` parameter of a type that is not a ref struct, a `params` parameter of a type that is not an array, a span
  or a list, and a static constructor, with the rule `member`.
- Reflection, `dynamic` and regex.
- A double's text in a format other than the shortest one, a format of a hole of an interpolation, and the text of a
  float or a decimal, with the rule `format`, and a culture other than the invariant one or a comparison other than the
  ordinal one, with the rule `culture`, as [Strings](#strings) gives.
- A `Math` function whose results differ between engines, as [Numbers](#numbers) lists them, with a text that points to
  a port in the subset. A binding file may bind one to each target's own, and a member with a binding may call one on
  .NET and the target's own in each target, as [escape-hatches.md](escape-hatches.md) gives it.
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
  the web, where an int is a double and `toSigned(32)` does not hold for a product. The cost of a bigint's arithmetic,
  of a tuple a method returns, of a copy that a with expression makes, of the copy of a struct that is not readonly,
  and of Java's boxed nullable values.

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
