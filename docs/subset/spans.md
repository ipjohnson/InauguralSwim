# Spans

A span is three values in the output: its array, its offset into the array and its length. No target allocates for
one. Its element is `char`, `int`, `sbyte`, `byte`, `short`, `ushort`, `double`, `long`, `bool`, `string`, a class, an
interface or a struct of the sources, a nullable struct of the sources, a tuple, a type parameter, a list, a dictionary or
a set, or another type that the subset lowers and that is not a number or a nullable one, as `ReadOnlyMemory<char>`. Its
array is the array the target writes for that element, as [Types, members and statements](types-members-and-statements.md)
gives arrays, or the string itself for a span over a string, which copies nothing in any target, as [A string as a
span](#a-string-as-a-span) gives, and an element that has no array of its own there, as a tuple or a type parameter, is held as an array of
its type is. A span of a nullable struct is the array of the struct, whose elements may be null already.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ReadOnlySpan<char> s`, `Span<char> s` | `s_a: Uint16Array`, `s_o`, `s_n` | `Uint16List s_a`, `s_o`, `s_n` | `char[] s_a`, `s_o`, `s_n` |
| `Span<int>`, `Span<double>` | `Int32Array`, `Float64Array` | `Int32List`, `Float64List` | `int[]`, `double[]` |
| `Span<byte>` | `Uint8Array` | `Uint8List` | `byte[]` |
| `Span<sbyte>`, `Span<short>`, `Span<ushort>` | `Int32Array` | `Int32List` | `int[]` |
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
| `shortened ?? s` of a string that may be null and a span | `(shortened !== null) ? shortened : s_a`, `(shortened !== null) ? 0 : s_o`, `(shortened !== null) ? shortened.length : s_n` | the same, with `!=` | the same, with `length()` |
| `Count(text)`, `text.AsSpan(i, n)` of a string | `text`, `0`, `text.length`, sliced as above | the same | the same, with `text.length()` |
| `default` | `emptyU16`, `0`, `0` | the same | `ArrayEmpty.EMPTY_U16`, `0`, `0` |
| `default` of a span of `long` | `emptyI64` | the same | `ArrayEmpty.EMPTY_I64` |
| `default` of a span of `bool`, `string` or `Foo` | `emptyList` | `const <bool>[]`, `const <String?>[]`, `const <Foo?>[]` | `new boolean[0]`, `new String[0]`, `new Foo[0]` |
| `default` of a span of a tuple or of `T` | `emptyList` | `List<(String, int)?>.empty()`, `List<T?>.empty()` | `new SamplesTupleStringInt[0]`, `GenericArray.<T>of(Object.class, 0)` |
| `ReadOnlySpan<int>.Empty`, `[]` of a span of `int`, `char`, `byte`, `double` or `long` | as `default` | the same | the same |
| `foreach (var c in s)` | a `for` over an index | the same | the same |
| `Span<int> s = [a, b];`, `(ReadOnlySpan<int>)[a, b]`, `Count([a, b])` | `new Int32Array([a, b])`, `0`, `2` | `Int32List.fromList([a, b])`, `0`, `2` | `new int[] {a, b}`, `0`, `2` |
| `ReadOnlySpan<int> s = [.. values, 100];` | `let t1_a = Int32Array.from([...values, 100]);` before the statement, then `t1_a`, `0`, `t1_a.length` | the array of the spread as [Lists](lists.md) gives it, the same | the same |
| `Count("abc")` of a constant string | `"abc"`, `0`, `3` | the same | the same |
| `var s = CollectionsMarshal.AsSpan(list);`, `s[i]`, `s[i] = v` | `let s_a: number[] = list; let s_n = s_a.length;`, `s_a[i]`, `s_a[i] = v` | `List<int> s_a = list;`, the same | `java.util.List<Integer> s_a = list;`, `s_a.get(i)`, `s_a.set(i, v)` |
| `Write("<a"u8)` in a type `Page` | `Page.U8_1`, `0`, `2`, of `private static readonly U8_1: Uint8Array = new Uint8Array([60, 97]);` | `Page.U8_1`, `0`, `2`, of `static final Uint8List U8_1 = Uint8List.fromList([60, 97]);` | `Page.U8_1`, `0`, `2`, of `private static final byte[] U8_1 = new byte[] {60, 97};` |
| `ReadOnlySpan<char> s;` of a local that holds arrays alone, and of one that holds a string | `s_a = emptyU16`, `0`, `0`, and `s_a = ""`, `0`, `0` | the same | `ArrayEmpty.EMPTY_U16`, `0`, `0`, and `""`, `0`, `0` |
| `ref ReadOnlySpan<char> css`, `out ReadOnlySpan<char> css` over strings | `css_a: (string \| null)[]`, `css_o: number[]`, `css_n: number[]` | `List<String?> css_a`, `Int32List css_o`, `Int32List css_n` | `String[] css_a`, `int[] css_o`, `int[] css_n` |
| the same over strings and arrays, and over arrays alone | `(string \| Uint16Array \| null)[]`, `(Uint16Array \| null)[]` | `List<Object?>`, `List<Uint16List?>` | `Object[]`, `char[][]` |
| `Block(ref css)` of a span local | `block(css_a, css_o, css_n)`, whose local is the three arrays for its whole life | the same | the same |
| `Pair(a, b)` of `Pair(..., ReadOnlySpan<int> join = default)` | `pair(a, b, emptyI32, 0, 0)` | the same | `pair(a, b, ArrayEmpty.EMPTY_I32, 0, 0)` |
| `Sum(CollectionsMarshal.AsSpan(points))` to a `ReadOnlySpan<T>` | `sum(points.slice(), 0, points.length)`, or `Int32Array.from(points)` of ints, as `points.ToArray()` | `List<Point?>.of(points, growable: false)`, `points.length` | `points.toArray(new Point[0])`, `points.size()` |
| `foreach (var line in MermaidText.SplitBreaks(text))` of an enumerator whose `Current` is a span | `let t1_e = ...; while (t1_e.moveNext()) { let line_a = t1_e.current_a; let line_o = t1_e.current_o; ... }` | the same | the same |

- **A collection expression of a span is a new array of its elements**, as C# makes a new run of them. Its length is
  the number of elements, so the output writes the array once. One with a spread is the array that a collection
  expression of the span's element type with the spread makes, read into a local before its statement under the rule of
  an array that is not a name, because its length is the array's. Where no local can be read before the statement, as in
  a loop's condition, it is refused with the rule `span`.
- **A UTF-8 string literal, `"<a"u8`, is a private static readonly field of its type that holds its UTF-8 bytes**,
  which the transpiler encodes, as a collection expression of those bytes is. The output makes the array once, as .NET
  reads the literal from the assembly's data, and each evaluation reads the field. Its fields are `U8_1`, `U8_2` and on,
  in the order of their first literal, past any name of a member of the type, and the literals of one text in a type
  share one. A class with base classes names them `U8_d_1` and on, d the number of its bases, because TypeScript refuses
  a private static field of a derived class that its base class declares too: `ClosingByteTag : ByteTag` has `U8_1_1`
  where `ByteTag` has `U8_1`. They come first among the type's fields, so a static field whose value reads one, as
  `static readonly byte[] Marker = "<"u8.ToArray();`, finds it made in TypeScript and Java, which make static fields in
  their order. C# gives the literal as a `ReadOnlySpan<byte>`, through which nothing writes, so the shared array never
  changes. A literal in a default method of an interface, whose output has no field, is a new array each time it is
  evaluated. `Samples/ByteArrays.cs` reads literals in a loop, from a generic class, a struct, a base class and two
  classes derived from it, and from a static field's value, and its probe `ByteArrays.ProbeLiterals` gives .NET's
  result in every target.
- **A span local without an initializer is the empty span** until it is assigned, which C# does before any read.
- **A span parameter is three parameters**, and a span field of a `ref struct` is three fields. An out or ref span
  parameter is three arrays of one element, which the callee reads and writes at index 0, and a span local passed as
  out or by ref is the three arrays for its whole life, as
  [Types, members and statements](types-members-and-statements.md) gives. So `css = css[(close + 1)..];` in
  `Block(ref ReadOnlySpan<char> css)` moves the caller's span. A span parameter passed by value that its method passes
  on by ref is copied into three arrays at the start of the method. **The cost** is the three arrays of each such local
  and parameter. They stay arrays in TypeScript too, where an out or ref value of another type passes through a scratch
  cell, as [Types, members and statements](types-members-and-statements.md) gives.
- **A span parameter's default is `default`, the empty span**, which a call that leaves it out passes as the empty
  array, 0 and 0, as `default` of the span is written above.
- **`CollectionsMarshal.AsSpan(list)` outside a span local's initializer, where C# converts it to a `ReadOnlySpan`, is
  a copy of the list's elements**, as `ToArray` of the list makes it, of the list's length. It holds the list's objects,
  as .NET's span views them. A list that is not a name is read into a local before the statement, as an array that is
  not a name. A `Span` of it, which writes the list, and a list of numbers other than ints and doubles, of chars or of
  bools, which Java holds boxed, are refused with the rule `span`. **The cost** is the copy, where .NET views the list's
  own array. A write to the list while the span is read is not seen through the copy, where .NET's span sees one that
  does not grow the list.
- **A span auto-property of a ref struct is a span field of its name**, as `Current { get; private set; }`, which an
  assignment writes as a span field. `foreach` over an enumerator whose `Current` is a span declares the loop's span
  local from it, as `foreach` over a value whose `GetEnumerator` is a method of the sources does in
  [Types, members and statements](types-members-and-statements.md). A `Current` with a getter is a call that returns a
  span, read as below.
- **A span is assigned in a statement of its own, or as the body of a member that returns nothing**, as
  `private Lexer(ReadOnlySpan<char> source) => _source = source;`. The new offset and length are read into locals
  before the three parts are written, because the value may be a slice of the target. An assignment inside another
  expression is refused with the rule `span`.
- **A span field's initializer is an assignment in each constructor of its `ref struct` that calls no other**, as
  `private readonly ReadOnlySpan<char> _text = text;` of a primary constructor's parameter, where the initializers of a
  struct with constructors run. C# gives a struct with a field initializer a constructor.
- **TypeScript writes no value it never reads**, as `tsc` with `noUnusedParameters` and `noUnusedLocals` asks. A
  parameter that a method's body never names, such as the length of a span it only indexes, is written `_s_n`. A local
  that the statements after it in its block never read is not declared, though another block reads a local of its
  name, as an element of a tuple local that only one of two blocks reads. Its value is evaluated as a statement when it
  may do something. An assignment of a local that is never read is written as its value, as of the local that holds a
  switch expression's value when only its first arm reads it. `Samples/UnreadLocals.cs` holds both, and its probe
  `UnreadLocals.Probe` gives .NET's result in every target.
- **The argument of a slice with a side effect is read into a local before its statement**, as
  `int t1_s = write(buffer_a, buffer_o, buffer_n, 42);` for `buffer[..Write(buffer, 42)]`, because the output writes it
  twice. That is where a binding's values are read, as below for an array that is not a name. Elsewhere it is refused
  with the rule `span`.
- **An array that becomes a span and is not a name is read into a local before its statement**, because the output
  writes it twice. That is where a binding's values are read, as [Strings](strings.md) gives: the statement evaluates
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
- **`??` of a string or an array that may be null and a span is a span of a conditional**, of the left when it is not
  null and of the right otherwise, as a conditional's is of each branch. The left is written in the test and in each
  part, so one with a side effect is refused with the rule `span`.
- **An element of a span of objects is typed as one that may be null**, as an element of an array of objects is, and a
  read is asserted with `!`. A read of a span of a nullable struct is not asserted. `foreach` over a span of tuples,
  `foreach (var keyword in keywords)`, reads each element into a local and declares a local of each of its elements, as
  `foreach` over a list of tuples does. `default` of such a span is an empty array that no write may change: frozen in
  TypeScript and const in Dart. Java makes a new empty array, because it has no array of a class to share.
- **A span of a struct holds the objects of the array**, as an array of a struct does. An element of a struct that is
  not readonly is copied where C# copies it, as [Records and structs](records-and-structs.md) gives.
- **The output does not check an index against the span's length.** An index past the span's end and inside its array
  reads the neighbour, where .NET throws. .NET's tests hold the bounds.
- **A span local of `CollectionsMarshal.AsSpan(list)` holds the list itself as its array**, from 0, and its count as
  its length, because no target's list has an array of its own that a span can hold. So it is read and written by
  index, its `Length` is read, and a `foreach` reads it, and each write is a write of the list, as .NET's span writes
  the list's array. Any other use of the local, as an argument, an assignment, a slice or `ref` of an element, is
  refused with the rule `span`. `AsSpan` of a list elsewhere is a copy where C# converts it to a `ReadOnlySpan`, as
  above, and is refused with the rule `span` otherwise. .NET's span keeps the
  array the list had when it was made, so a list that grows, shrinks or moves its elements while the span is read
  differs: the output reads the list as it is. **The cost** is none in TypeScript and Dart, and in Java a call of `get`
  or `set` for each element, as for any element of a list. `Samples/LayoutCalls.cs` reads and writes spans of lists of
  ints and of objects, and its probe `LayoutCalls.Probe` gives .NET's result in every target.

## A span that a method returns

A method, a local function, a getter or an indexer that returns a slice of one span parameter, of one span field of
`this` or of one array or string field of `this` returns one number: the offset times 2^26, plus the length. It is a
`number` in TypeScript, an `int` in Dart and a `long` in Java, and nothing is allocated. The caller takes the array from
what it passed. In TypeScript a caller computes the offset and the length itself or reads them from two static cells, as
two bullets below give. One that returns another span returns a tuple of its array, its offset and its length.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Rest(text)` of `Rest(ReadOnlySpan<char> t) => t[1..]` | `let t1_o = text_o + 1;`, `let t1_n = text_n - 1;`, then `text_a`, `t1_o`, `t1_n` | `int t1_p = rest(text_a, text_o, text_n);`, then `text_a`, `t1_o`, `t1_n` | `long t1_p = ...`, then the same |
| `Value(name, value)` of a member that returns `value` or a scratch buffer | `let t1_r = value(name, value_a, value_o, value_n);`, then `t1_r[0]`, `t1_r[1]`, `t1_r[2]` | `t1_r.$1`, `t1_r.$2`, `t1_r.$3` of a record `(Uint16List, int, int)` | `t1_r.item1`, `item2`, `item3` of the class `AppTupleCharArrayIntInt` |
| `return chars[..at];` in such a member | `return [chars_a, chars_o, at];` | `return (chars_a, chars_o, at);` | `return new AppTupleCharArrayIntInt(chars_a, chars_o, at);` |

- **The returned span is a slice of one span parameter, of one span field of `this`, or of one array or string field of
  `this`**, as `public Span<int> Low => _values.AsSpan(_size, _size);` or
  `public ReadOnlySpan<char> Rest => _text.AsSpan(_at);`, for the packed number. The transpiler finds which by
  following each `return`, through conditionals, the arms of a switch expression, slices and `Trim`, `TrimStart` and
  `TrimEnd`, as `SkipBlanks(ReadOnlySpan<char> text) => text.TrimStart(" \t")`. The caller reads the field after
  the call. So a method that assigns the field a new array or string and then takes the slice, as one that grows its
  array, returns a slice of the new one. A member that may assign the field after it takes the slice returns its array or
  its string in a tuple, as the next item gives, because .NET's span stays on the old one. The same holds of a field
  that a base class declares. A
  slice of what a member of `this` returns, as `this[i][1..]`, is a slice of that member's span. A span auto-property of
  a ref struct is its span field.
  An array field of a nullable type, as `private int[]? _items;` of a member that returns
  `_items is null ? [] : _items.AsSpan(0, _count)`, is read as the empty array where it is null, `list._items ?? []`,
  because the member returned the empty span then. `Samples/AppShapes.cs` reads one before and after it is made. A string
  field that may be null is read as `cursor._note ?? ""`. A virtual member, an override and a member of an interface
  return a slice of a string field with its string, in a tuple, because another member of the family may return a span
  over another string.
- **Another member returns its array with the span, in a tuple**, as tuples are written in
  [Tuples](tuples.md): one that returns one of two, as its parameter or a scratch buffer, a slice of what another object
  returns, as `_document.Span(start, length)` or `root.Id` of a local, a static array, an out or ref span, or a span that
  a call of such a member gives. So does one that may assign the field after it takes the slice, as
  `var head = _text.AsSpan(0, n); _text = _text.Substring(n); return head;`, `var all = Rest; Rest = default; return all;`
  of a ref struct, and `_text.AsSpan(0, Cut(n))` where `Cut` assigns `_text`. The transpiler follows what runs after the
  slice: the rest of the member, a `finally` around the `return`, and the members of the sources that they call. A call of
  a delegate or a virtual member, and one of .NET that takes a type of the sources, counts as an assignment of a field
  that anything but a constructor assigns. `Rest = Rest[1..]` leaves the array, so it does not count. The caller reads the tuple into a local and its three elements into the span's locals.
  In Java, a tuple whose array holds references is one generic class for every type of its elements, as
  `AppTupleArrayIntInt<String>` with a `T[]`. So a member of a `Pool<T>` that returns a slice of its `T[]` and then
  assigns the field returns `AppTupleArrayIntInt<T>`, which a caller with a `Pool<string>` reads as a `String[]`. Such a
  span is refused with the rule `type` where `T` is a number, a bool or a struct that is not readonly, as
  [Generics](generics.md) gives. The array must be one that a caller passed in: Java makes an array that the generic type
  makes itself, as `_items = [first, second];`, as an `Object[]`, and a caller that reads a span of it as a span of
  strings throws a ClassCastException. The transpiler does not report that, for the packed number or for the tuple.
  **The cost** is the tuple, which TypeScript and Java allocate at each call, where .NET returns the span in registers.
  A tuple of a span over a string holds the string, as [A string as a span](#a-string-as-a-span) gives. Every target keeps the tuple. A static scratch cell that the callee writes and the caller reads was measured on
  SplashTheMusical's `SvgValueHandler.Room` for ipjohnson/InauguralSwim#191: it saved 1.4 ns a call in Node when the
  callee is not inlined and cost 0.2 ns when it is, and saved 1.3 ns in Dart AOT, under 2 µs for the 1,351 tuples of one
  run of STM's app probe. Java's C2 removes the tuple when it inlines the callee, and a static cell would be shared
  between Java's threads.
- **In TypeScript a member that only slices is written at its call as an offset and a length**, where Dart and Java keep
  the packed `int` and `long`. The profile's capability `PackedSpans`, which TypeScript does not have, selects the pass
  `SlicesAsReads`. The packed number is past V8's 31-bit integers, so it is a double, and each caller divided it twice.
  `var rest = Rest;` of `Rest => _text[_position..]` is `let rest_o = this._text_o + this._position;` and
  `let rest_n = this._text_n - this._position;`. In a loop's condition, each part is written in place. The member is
  still written, and it returns the packed number to a caller outside the run. A private one that no call reaches any
  more is dropped, and so is one that only a dropped one called. A private field that C# reads and the output does not is
  written without `private`, because tsc refuses a private name that nothing reads. Its last read went with a dropped
  member, or it was the receiver or an argument of a call whose caller does not read that part, as `_from` of
  `var w = _t.Window(_from, 3); return w.Length;`.
  - The body returns one slice whose offset and length are fields, parameters, constants, elements, lengths, arithmetic,
    conditionals and `Math.Max` or `Math.Min` of them, or the slice of another such member, as `Tail => Rest[1..]` is. So
    is a slice of a parameter, as `Text(ReadOnlySpan<char> text) => text.Slice(Start, Length)`.
  - The receiver and the arguments are read once and in C#'s order. Those up to the last one with a side effect are read
    into locals first, as `let $s1 = cursor; let $s2 = cursor.move(2);` for `cursor.From(cursor.Move(2))`, whose slice
    reads the field that `Move` changed.
  - A private field that a caller in another class reads for the offset or the length is written without `private`, as the
    field that is sliced is.
  - **What keeps the packed number:** a virtual member and an override, because the object picks the body. A member with
    an out or ref parameter. A body with a `finally`, which runs after the `return` and may slice again. A local
    function. A call of a member of a feature of C# from another unit, because a published runtime may hold another
    version of the body. A member that does more than read, and is none of these, passes its slice through cells, as the
    next item gives.

  Two forms were timed on SplashTheMusical's `FlowchartLexer` for ipjohnson/InauguralSwim#212, each written by hand in the
  18 reads of `Rest`, in node 22.16.0. Neither allocates.

  | Form | Median of 9 rounds | Fastest round |
  |---|---:|---:|
  | The packed number | 6.38 ms | 5.92 ms |
  | The offset and the length at the call | 5.43 ms, -15% | 4.91 ms, -17% |
  | The offset and the length through two static scratch cells | 5.60 ms, -12% | 5.14 ms, -13% |

  The form at the call is the faster, so TypeScript takes it. As the pass writes it, for every such member of the run,
  `FlowchartLexer` took 5.12 ms in the median of 11 rounds, from 6.04 ms, and 4.95 ms in the fastest, from 5.76 ms.
  **The cost** is the text of the offset and the length at each
  call. `Samples/ReturnedSlices.cs` calls such members on `this`, on receivers with a side effect, with arguments that
  change the fields the slice reads, inside other calls' arguments and in a loop's condition, and calls a virtual member
  and its override. Its probes `ReturnedSlices.ProbeReturnedSlices`, `ProbeChangedFields`,
  `ProbeReceivers`, `ProbeNestedCalls`, `ProbePrivateSlices`, `ProbeUnreadFields` and `ProbeOverrides`
  give .NET's results in every target.
- **In TypeScript a member that does more than read passes its slice through two static scratch cells of its class**, as
  one that assigns, loops or calls another method before it slices, or that has several returns. The same pass writes
  it. Dart and Java keep the packed number. `GetSpan(int size) { Grow(size); return _buffer.AsSpan(_written); }` is

  ```ts
  getSpan$cells(size: number): void {
  	this.grow(size);
  	PooledBufferWriter.$offset = this._written;
  	PooledBufferWriter.$count = this._buffer.length - this._written;
  }
  ```

  and a call of it is `output.getSpan$cells(n);`, `let span_o = PooledBufferWriter.$offset;` and
  `let span_n = PooledBufferWriter.$count;`.
  - The statements run once and in C#'s order. Each `return` evaluates its offset and its length, and writes the cells
    last. One that does more than read, as `_items.AsSpan(Move())` or `return Skip(n);`, is read into locals before
    either cell is written.
  - The caller reads both cells right after the call, before anything else runs. So a nested call, a recursive one and
    one in an argument of another write the cells before or after that read, and never between a call and its read.
  - The member is still written. It calls the method of the cells and returns the packed number to a caller outside the
    run. A member that no call of the run reaches has no cells.
  - Each class whose members write cells has two of its own. Those of a class that extends another with cells, in its unit
    or in one it uses, are `static override $offset`, because the package's `noImplicitOverride` asks for it.
  - A cell is a static field that holds an integer, so the form allocates nothing.

  Two forms were timed on SplashTheMusical's `SvgWriter` for ipjohnson/InauguralSwim#224, each as the pass wrote it. The
  other one writes the member's statements as a method of their own, and the caller reads the fields after it:
  `output.getSpan$before(n);`, `let span_o = output._written;` and `let span_n = output._buffer.length - output._written;`.
  It takes only a body with one `return` at its end, whose slice names no local of the statements.

  | Form | Median of 9 rounds | Fastest round |
  |---|---:|---:|
  | The packed number | 7.81 ms | 6.87 ms |
  | The statements as a call, then reads of the fields | 6.27 ms, -20% | 5.25 ms, -24% |
  | Two static scratch cells | 6.62 ms, -15% | 5.38 ms, -22% |

  The times are CPU time in node 22.16.0, a process each round and the forms in turn, on an Apple M3 Pro whose load
  average was 27 to 39. The two forms are level: in 17 rounds of them alone the cells took 7.97 ms in the median and
  5.94 ms in the fastest, and the other form 8.43 ms and 6.33 ms. TypeScript takes the cells for every such member, because
  they also take several returns and a slice of a local. They leave 139 divisions for an offset in SplashTheMusical's
  output, of 344 before, where the other form leaves 332. Most of the 139 are calls of `Trim`, `TrimStart` and `TrimEnd`
  of the feature `char_span`.
  `Samples/ReturnedSlices.cs` calls members that grow an array, move a field, change a parameter and return from several
  places before they slice, inside each other's arguments and in a member that calls itself. Its probes
  `ReturnedSlices.ProbeSlicesAfterStatements`, `ProbeNestedSlicesAfterStatements` and
  `ProbeInheritedSlicesAfterStatements`, whose classes extend one of another unit, give .NET's results in every target.
- **The caller reads an object that it would write twice into a local**, in the call and to read the field:
  `let t1_s = make(text); let t2_p = t1_s.take(2); let t3_a = t1_s._text;` for `Make(text).Take(2)`. It does so for an
  object with a side effect, and for one that is not `this` or a local where the member assigns or calls anything.
- **An argument of a slice that may assign the field of the slice is read after the field**, as C# reads it. The array,
  the offset and the length of the field are read into locals first.
- **A local function returns a slice of one of its span parameters as the packed number**, as
  `static ReadOnlySpan<char> Number(ReadOnlySpan<char> s, int at) => s[at..End(s, at)];`. The caller takes the array
  from its argument. One that returns a slice of a field returns the tuple, because Java writes the local function as a
  method of the class, and a static one reads no field of `this`.
- **An indexer that returns a span is a getter of its indexes**, `getItem(i)`, which returns the number or the tuple, as
  `public ReadOnlySpan<char> this[int i] => _chars.AsSpan(_starts[i], _lengths[i]);`. It has no setter, or it is refused
  with the rule `member`.
- **A call that returns a span is the whole right side of a declaration, an assignment or a return, or a statement.**
  Anywhere else, as `Rest(text).Length` or an argument `Count(Rest(text))`, the output reads it into locals before
  its statement: `let t1_p = rest(text_a, text_o, text_n);`, its array, `t1_o` and `t1_n`. It is read there under the
  rule of an array that is not a name, which also takes it on the right of `&&` or `||`, in a branch of `?:`, on the
  right of a `??=` statement, in an arm of a switch expression, in a hole of an interpolated string after holes without a
  side effect, and after an argument or an object that is `AsSpan` or `Trim` of a name or a call that returns a span, as
  `new Parser(text.AsSpan(), tokens.AsSpan())` and `text.TrimStart().StartsWith(Header(), ...)`.
- **An argument with a side effect before an argument that reads a call that returns a span, or an array or a string
  that becomes a span, into locals is read into a local before the statement first**, as `let t1_b = note("first");` for `Pair(Note("first"), Cut(text))`, so C#'s
  order holds. `Math.Min` and `Math.Max` of values without a side effect never throw, so a call after them is read into
  locals without them.
- **A call that returns a span, where no local can be read before the statement**, as in a loop's condition or step or a
  `when` of a switch statement's case, is written in place for each part of the span: `t.Lim[i]` is the field's array
  at the call's offset plus the index, `t._values[(2 * t._size) + i]` in TypeScript and
  `t._values[(t.lim ~/ 2^26) + i]` in Dart, and `Starts(_cursor.Remaining)` passes the field's array, the call's offset
  and the call's length. A call that returns the tuple is written for each element
  that is read, as `db.commits[2]` for `db.Commits.Length`. The output reads the field before the call and may call it
  more than once, so the call is a getter or a method that assigns nothing and calls nothing but `AsSpan` and `Slice`,
  and its object and arguments have no side effect. Elsewhere the call is refused with the rule `span-return`, and the
  message asks for a local before the statement.
- **A length stays under 2^26 units and an offset under 2^27**, so the number stays under 2^53, which a double holds.

`Samples/SpanCarried.cs` returns spans with their arrays from a method that returns its parameter or a scratch buffer,
from getters and an indexer of another object's slices, from a getter that walks parents, from a static array and from a
local function's slice of a field, reads them in a loop's condition and a `when`, loops over an enumerator whose
`Current` is a span auto-property, leaves a span parameter to its default, passes lists as read-only spans, and reads an
argument with a side effect before a call that returns a span. Its probe `SpanCarried.Probe` holds every target to
.NET's result.

## Static data as a span

`private static ReadOnlySpan<double> Table => [0.5, -0.25];` is the C# idiom for a table of constants in the assembly.
A static property that returns a `ReadOnlySpan` of ints, bytes, shorts, ushorts, longs, doubles, chars or bools, whose body is a collection
expression of constants, is a static readonly array of its name in the output, which each target makes once, when the
class is loaded, as a static readonly field's array. `private static ReadOnlySpan<char> Stops => " -";` of a constant
string is the string, `static readonly Stops: string = " -";`. `Table[i]`, `Table.Length` and `foreach` read the array or
the string, so a read of the table may be anywhere a span may be. Another static property that returns a span is a getter, as above,
and a method that returns a slice of such a table is refused with the rule `span-return`.

## A string as a span

A span over a string is the string, its offset and its length in every target. `AsSpan` of a string, its implicit
conversion and its slices copy nothing, through parameters, locals, fields, `out` and `ref` spans and returned spans, and
`new string(span)` of one is a substring. [What copies a string](#what-copies-a-string) lists each exception with its
reason. A span over a string is a string, a constant, `AsSpan()`,
`AsSpan(i)` or `AsSpan(i, n)` of a string, a cast of a string to a span, or a slice of any of those, `Slice(i)`,
`Slice(i, n)` or `[a..b]`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `text.AsSpan(1).EndsWith("-->")` | `CharSpan.endsWithOnTextText(text, 1, text.length - 1, "-->", 0, 3)` | the same | the same, with `length()` |
| `array.AsSpan().EndsWith("-->")` | `CharSpan.endsWithOnCharsText(array, 0, array.length, "-->", 0, 3)` | the same | the same |
| `text.AsSpan().IndexOf('B')` | `SpanIndexOf.indexOfOnText(text, 0, text.length, 66)` | the same | the same |
| `text.AsSpan().IndexOfAny(values)` | `SearchValues.indexOfAnyOnText(text, 0, text.length, values)` | the same | the same |
| `text.AsSpan(7, 5)[i]` | `text.charCodeAt(7 + i)` | `text.codeUnitAt(7 + i)` | `text.charAt(7 + i)` |
| `new string(text.AsSpan(7, 5))`, `text.AsSpan(7, 5).ToString()` | `text.substring(7, 7 + 5)` | the same | the same |

- **Each method of a feature that reads a `ReadOnlySpan<char>` has a body for each kind of each of its
  `ReadOnlySpan<char>` parameters**, an array or a string: of `char_span`, `span_index_of`, `search_values`, `int_parse`,
  `decimal`, `ascii`, `invariant_case`, `utf8_encoding`, `string_trim`, `span_try_copy_to` and `array_binary_search`.
  `encoding_utf8`, written by hand in each target, has a method over a string and one over an array. The body over arrays has the method's name. Another body's
  name is the method's with `On` and `Text` or `Chars` for each span, in the order of the parameters, as
  `startsWithOnCharsText`. Each body is the transpiled C# of the feature, in which a span over a string reads its chars
  with `charCodeAt`, `codeUnitAt` or `charAt` and a slice of it is a substring. The call site knows the kind of each
  span, so it calls the body of those kinds, with no test at run time. A run writes only the bodies that its calls
  reach. A runtime published by `swim runtime` holds every body.
- **A span parameter or a span local of the sources that holds only spans over strings is the string, its offset and
  its length**, `text_a: string`, `String text_a` and `String text_a`, as a body of a feature takes one. A whole-run
  analysis finds them before the units are lowered. It starts from every `ReadOnlySpan<char>` parameter by value of a
  method, a constructor, a primary one included, or a local function, from every span local, that of a `foreach` over
  an enumerator of the sources included, from every span field and span auto-property of a ref struct, and from every member
  that returns its span in a tuple, and joins the kinds of the values each receives, until no kind changes. A constructor receives values from `new`, from
  `: this(...)` and from the base call of a derived class. A value over a string is a string, `AsSpan` of one, a cast of one, a
  slice, one by a `Range` value included, `Trim`, `TrimStart` or `TrimEnd` of such a span, `Span` of a
  `ReadOnlyMemory<char>`, a static property of a constant string, a parameter or a local that holds a string, or a call of
  the sources that returns a slice of such a parameter or of a string field. `default`, `ReadOnlySpan<char>.Empty` and `[]` are the empty
  string. A value the analysis cannot follow is over an array. In such a body, an element read and `foreach` use
  `charCodeAt`, `codeUnitAt` or `charAt`, `new string(span)` and `ToString()` are a substring, a slice moves the
  offset and the length, and the calls of the features above call their bodies over a string. A call that returns a slice of such a parameter returns its packed offset and length as before, and its
  caller's span is over the string it passed.
- **A span parameter that receives spans over strings and over arrays holds either kind**, `text_a: string |
  Uint16Array`, `Object text_a` and `Object text_a`. The analysis gives each place one of three kinds: a string, an
  array, or either, the join of the kinds of every value it receives. A place of the run is of its kind, a call of the
  sources that returns a slice of a parameter or of a span field is of the kind of what it passes there or of the
  field, a conditional, a switch expression and `??` are of the join of the kinds of their spans, and any other value that the analysis cannot follow
  is an array. A span field or a span auto-property of a ref struct takes the join of the values assigned to it, and
  holds a string or either kind as a parameter does, so `MoveNext` that sets `Current` to a slice of a field copies
  nothing. The span local of a `foreach` over an enumerator is of the kind of its `Current`.
- **A span field or a span auto-property of chars of a ref struct holds the empty span until it is assigned**, as in
  .NET, so the members of a `default` ref struct give .NET's results. The field has the empty string as its value, or
  the empty array where it holds only arrays, and it is not readonly in the output, because a constructor assigns it.
  A field of a span of another element has no array until it is assigned, so a member of a `default` ref struct that
  reads the array, as a slice of the field or `foreach` over it does, throws in Dart.
- **A method or a local function with one or two span parameters of either kind has a body per kind and an entry.**
  Each body is the method lowered once with each such parameter as a string or as an array, as the methods above, and
  its name is the method's with `On` and `Text` or `Chars` for each parameter in order, as `commonOnTextChars`. Each
  body lowers its span locals again, with the kind of their values in that body. The entry keeps the method's name and
  its parameters of either kind, tests each kind once, `typeof text_a === "string"`, `text_a is String` or
  `text_a instanceof String`, and calls the body of those kinds with each array cast to its kind. A call whose
  arguments are of known kinds calls the body, and a call of a span of either kind calls the entry. The pass
  `span-bodies`, which every target takes after the calls of the features, points the calls and then drops each body
  and entry that no call reaches, except the entry of a method that a caller outside the run may call.
- **A body takes a name that the source does not have.** Where another member has the body's name in the output, every
  body of the method takes the first number from 2 that makes its names free, as `sumOnText2` and `sumOnChars2` beside a
  method `SumOnText`, and the other member keeps its name. A name is taken when a member of the method's type, or of a
  type that it extends or implements, that extends or implements it, or that is joined to one of those the same way, has
  it in any target: a method, alone or with the types of its parameters as an overload is named, a field, a property, the
  field or the setter of a property, a constructor's name, or a name that `[TargetName]` gives. For a local function, the
  names of the locals, the parameters and the other local functions of its member are taken.
- **A method of a ref struct that reads its span field of either kind has a body per kind of the field**, with the
  field cast to its kind in each body, and its entry tests the field of `this` on each call. A field has bodies per
  kind only where it keeps its kind: outside the constructors of its type, nothing assigns it anything but a slice of
  itself. Another field, as one that `Reset(ReadOnlySpan<char> text)` assigns, is read as either kind in every body,
  because a call in the body may assign it a span of the other kind. The same holds of a span auto-property. A method
  with span parameters of either kind too has a body per kind of each, up to two in all.
- **An `out` or `ref` span parameter and what a call passes to it hold one box, so they are of one kind**: a string, an
  array, or either where the box receives both. `half_a: (string | Uint16Array | null)[]`, `List<Object?> half_a` and
  `Object[] half_a` hold either kind. A span parameter by value that its method passes on by `ref` is copied into such a
  box. The `ref` span parameter of a public method holds either kind, and its `out` span is of the kind that the method
  assigns.
- **A member that carries the array of the span it returns carries the string** where each span it returns is over a
  string: its tuple is `[string, number, number]`, `(String, int, int)` or the class `TupleStringIntInt` with the unit's
  prefix. Where it returns both kinds, its tuple is `[string | Uint16Array, number, number]`, `(Object, int, int)` or the
  class `TupleTextOrCharsIntInt`. The members of one family return one kind.
- **A span parameter of a delegate, a lambda or a method that a name reads as a delegate holds either kind**, because the
  callers of a delegate are not followed, and so does the hole of an interpolated string handler,
  `AppendFormatted(ReadOnlySpan<char>)`.
- **A public method takes either kind.** A span parameter of a method that a caller outside the run may call, public
  or protected in types that are all public or protected, by value, `in` or `ref`, holds either kind, and the method keeps its name as the
  entry, so a caller in the target may pass a string or the target's array of chars.
- **A method takes either kind in one body where bodies per kind cannot cover it**: a constructor, whose body assigns
  fields that only a constructor may, a virtual, abstract, override or interface member, which shares its signature
  with the others of its family, a getter, a setter or an indexer, a generic method, and one of more than two places
  of either kind. Each read of such a span tests its kind. An element read and `foreach` call `charOf`,
  `new string(span)` and `ToString()` call `textOf` and `CopyTo` calls `copyChars`, all of the feature `text_or_chars`, and
  a call of a feature with a body per kind tests the kind once and calls the body of that kind, as do `GetBytes` and
  `GetByteCount` of `Encoding.UTF8`.
- **A method that overrides, implements or is implemented by another shares its signature with it in every target**, so
  its span parameters take the join of the kinds of every call of every one of them.
- **A `params` span parameter receives an array where a call gives its chars one by one**, and the span itself where a
  call gives one, so it holds an array, a string or either kind as another parameter does.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `static int Common(ReadOnlySpan<char> left, ReadOnlySpan<char> right)`, called with each pair of kinds | `commonOnTextText`, `commonOnTextChars`, `commonOnCharsText`, `commonOnCharsChars` | the same | the same |
| `Common(text, chars)` | `TextAndArraySpans.commonOnTextChars(text, 0, text.length, chars_, 0, chars_.length)` | the same | the same, with `length()` |
| `public static int Fields(ReadOnlySpan<char> text)` | `static fields(text_a: string \| Uint16Array, ...)`, whose body is `if (typeof text_a === "string") { return PublicSpans.fieldsOnText(text_a as string, ...); } else { return PublicSpans.fieldsOnChars(text_a as Uint16Array, ...); }` | `static int fields(Object text_a, ...)`, with `text_a is String` and `text_a as Uint16List` | `public static int fields(Object text_a, ...)`, with `instanceof` and `(String)` and `(char[])` casts |
| `private readonly ReadOnlySpan<char> _text;` of a ref struct that receives both kinds | `text_a: string \| Uint16Array = ""` | `Object text_a = ""` | `Object text_a = ""` |
| `abstract int Of(ReadOnlySpan<char> text)`, `text[1]` | `of(text_a: string \| Uint16Array, ...)`, `charOf(text_a, text_o + 1)` | `charOf` | `TextOrChars.charOf` |

- **A string is a span anywhere a span is**: an argument, `AsSpan()`, `AsSpan(i)` and `AsSpan(i, n)`, a slice and the
  receiver of a call of `MemoryExtensions`. A constant, a name or a field is the string where the span is, and its length
  is the string's. Another string, as `Count(Make())` or `Make().AsSpan().EndsWith("3")`, is read
  into a local before its statement, under the rule of an array that is not a name, and elsewhere it is refused with
  the rule `span`.
- **A string that may be null is the empty span**, as in .NET: the span is over `text ?? ""`.
- **`AsSpan()` of a type of the sources is its own method**, which returns a span as [a span that a method
  returns](#a-span-that-a-method-returns) gives.

### What copies a string

- **C# copies a span into an array where it makes one**, and so does the output: `span.ToArray()`,
  `text.ToCharArray()`, a spread of a span into a list or an array, `AddRange` and `CopyTo`. `CopyTo` and `AddRange` read
  the string and make no array between.
- **A member of a target that takes a string is given the span's substring**, which copies the span's own chars in Dart
  and Java and, of 13 chars or more, none in V8. These are `double.Parse` and `double.TryParse`, `StringBuilder.Append`,
  a hole of an interpolated string, `string.Concat`, `string.GetHashCode` and a lookup in a set or a dictionary by a span.
  No target's parser reads a double from a part of a string. A parse of a slice of five chars took 84 ns with its
  substring and 55 ns of a string made before in Node, 37 ns and 27 ns in Java and 59 ns and 36 ns in Dart AOT, the
  median of 5 runs of at least 5 million parses. A parser of the feature's own would have to round as the target's does.
- **A span parameter of a method or a constructor with an overload that Java could call in its place keeps the array**,
  and a span over a string is copied there by `chars(text)` or `text.toCharArray()`. Either kind is an `Object` in Java,
  so an overload with as many parameters in the output, of types that may take what the method takes, and with a string,
  an object, a type parameter or an array of chars where the span is, would be the same method or be called instead, as
  `Read(string text, int start, int length)` beside `Read(ReadOnlySpan<char> text)`. Such a
  method whose calls all pass a string holds the string, and is refused with the rule `overload` where its overload then
  takes the same types. Where a name reads such a method as a delegate, each delegate of the run keeps the array. The output of SplashTheMusical's app and layout and of the four units of ReindeerRenderingKernel
  has no such copy, and STM's app probe copies 0 chars for it.
- **A method with `[Bind]`, `[Native]` or `[DotNetOnly]` on it or on a type around it takes the target's array of chars**,
  because its code in the target is written by hand for one, so a span over a string is copied there. Neither project
  has such a method with a span of chars.
- **A `Span<char>` is an array**, because C# writes through it, and no string converts to one.

`Samples/TextSpanUses.cs` passes spans over strings, and over strings and arrays, through `out` and `ref` parameters,
returned tuples, a virtual member and its override, conditionals, switch expressions, patterns, `??`, the parts of `Split`
and of a span of ranges, delegates, a static property, string fields and memories, and to each member of .NET that reads
a span. Its probes `TextSpanUses.ProbeOutSpans`, `TextSpanUses.ProbeReturnedSpans`, `TextSpanUses.ProbeChosenSpans`,
`TextSpanUses.ProbeSplitParts`, `TextSpanUses.ProbeParsedSpans`, `TextSpanUses.ProbeCopiedSpans`,
`TextSpanUses.ProbeSpanMembers`, `TextSpanUses.ProbeSpanDelegates`, `TextSpanUses.ProbeOverlaps`,
`TextSpanUses.ProbeHeldStrings` and `TextSpanUses.ProbeHandlerHoles` hold every target to .NET's results.
`TextSpanUses.ProbeReplacedStrings` and `TextSpanUses.ProbeReplacedSpans` take slices of a string field, an array field
and a span auto-property of both kinds that the member, what it calls, an argument of the slice, a loop, a delegate or a
`finally` then assigns, slices of a string field and an array field of a base class, and slices of an object made for
the call and of one that the call replaces. `TextSpanUses.ProbeReplacedGenericArrays` takes slices of an array field of a
type parameter, own and of a generic base, that the member, what it calls or a delegate then assigns, and reads them
where the type argument is a string, a list or a class.

`Samples/TextSpans.cs` passes spans over strings, over arrays and one of each in one call to the members of `char_span`,
`span_index_of` and `search_values`, reads and slices spans over strings, tests one in a switch, splits one in `foreach`
and makes strings of them. Its probes `TextSpans.ProbeTextSpanCompares`, `TextSpans.ProbeTextSpanSearches` and
`TextSpans.ProbeTextSpanStrings` hold every target to .NET's results.

`Samples/TextSpanParameters.cs` passes spans over strings to private methods, a constructor, two overrides of an
abstract method and a local function, through locals, a local assigned after its declaration, slices, `Trim`, a
parameter that its method assigns, a default argument and spans that methods return. Its probe
`TextSpanParameters.ProbeTextSpanParameters` holds every target to .NET's result, and
`TextSpanParameters.ProbeTextAndArraySpanParameter` passes spans over strings and over arrays to one method, whose
bodies per kind its calls reach.

`Samples/TextAndArraySpans.cs` passes spans over strings and over arrays to one method, which forwards them to another
and to a local function, to each pair of kinds of a method of two span parameters, to a method of three and a virtual
method, which take either kind in one body, to a ref struct's constructor, whose methods read the field and return
slices of it, one of them through another struct, and to a public method. Its probes
`TextAndArraySpans.ProbeOneMethodOfBothKinds`, `TextAndArraySpans.ProbeTwoSpanParameters`,
`TextAndArraySpans.ProbeRefStructOfBothKinds` and `TextAndArraySpans.ProbePublicSpanMethod` hold every target to .NET's
results. `TextAndArraySpans.ProbeSpanAutoProperty` runs over enumerators whose `Current` is an auto-property,
`TextAndArraySpans.ProbeSpanFieldOfAnotherKind` moves a field from a string to an array and back inside a method that
reads it before and after, `TextAndArraySpans.ProbeDefaultRefStruct` calls the members of `default` ref structs that
hold spans of both kinds, of strings and of arrays, `TextAndArraySpans.ProbePrimaryConstructorOfBothKinds` passes both
kinds to primary constructors from `new`, an initializer, `: this(...)` and a derived class, and
`TextAndArraySpans.ProbeSideEffectBeforeSpan` passes an argument with a side effect before a trimmed slice that depends
on it.

`Samples/SpanBodyNames.cs` declares members named as the bodies of a method. `SpanBodyNames.ProbeBodyNameOfAnotherMethod`,
`SpanBodyNames.ProbeBodyNameOfAnInheritedMethod`, `SpanBodyNames.ProbeBodyNameOfALocalFunction` and
`SpanBodyNames.ProbeBodyNameOfAnotherMember` hold every target to .NET's results for them.
`SpanBodyNames.ProbeOverloadInThePlaceOfASpan` calls methods and constructors that have an overload of a string or an
object, and `SpanBodyNames.ProbeNestedLocalFunctions` calls a local function inside another, each with a body per kind.

## ReadOnlyMemory of chars

`ReadOnlyMemory<char>` is the readonly struct `CharMemory` of the feature `char_memory`, C# of the subset, which every
target transpiles. A field or a collection holds it past its statement, where a span cannot be. It holds the string, and
the start and the length of its run, as .NET's does, so `AsMemory` copies nothing.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `text.AsMemory()`, `text.AsMemory(i)`, `text.AsMemory(i, n)` | `new CharMemory().ofString(text)`, `ofStringInt`, `ofStringIntInt` | `CharMemory.ofString(text)` and the same | `new CharMemory(text)` and the same |
| `m.Length`, `m.IsEmpty`, `m.ToString()`, `ReadOnlyMemory<char>.Empty` | `m.length`, `m.isEmpty`, `m.toUtf16String()`, `CharMemory.empty` | the same | `m.length()`, `m.isEmpty()`, `m.toUtf16String()`, `CharMemory.empty()` |
| `m.Span` | the getter that returns the packed span, with the string `m.Text` | the same | the same |
| `default` | `new CharMemory().of()`, the constructor without parameters, whose string is empty | `CharMemory.of()` | `new CharMemory()` |

- **Each constructor is `AsMemory` of a string and throws where it throws**, and a string that is null is the empty
  memory, as in .NET. `CSharpFeatureTests` holds each member to .NET's.
- **`AsMemory` takes an int start and length in order and without names**, and another call, as one of an `Index` or a
  `Range`, is refused with the rule `call`. `AsMemory` of an array makes a `Memory<T>`, which is refused with the rule `type`, and so is any other
  `Memory<T>` or `ReadOnlyMemory<T>`.
- **The cost** is the object of the struct, which holds the string and allocates no copy of it.

`Samples/SpanElements.cs` holds spans of tuples, of a type parameter, of a nullable struct and of lists in parameters,
`params`, locals assigned later and fields that constructors set, stackalloc of longs and tuples and in a branch, a
spread into a span, `ReadOnlySpan<int>.Empty`, and memories of chars in a list and in a span, and its probe
`SpanElements.Probe` holds every target to .NET's result.

## MemoryExtensions of a span of chars

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s.StartsWith(v)`, `s.EndsWith(v)`, of a span or a char | `CharSpan.startsWithCharSpanCharSpan(a, o, n, b, p, m)` of the feature `char_span`, C# | the same | `CharSpan.startsWith(a, o, n, b, p, m)` |
| `s.StartsWith("->")` of a literal of up to 8 chars | `n >= 2 && a.charCodeAt(o) === 45 && a.charCodeAt(o + 1) === 62`, `a[o]` over an array | the same, with `codeUnitAt` | `CharSpan.startsWithOnTextText(a, o, n, "->", 0, 2)` |
| `s.SequenceEqual(v)`, `s.Equals(v, StringComparison.Ordinal)` | `CharSpan.sequenceEqual(...)` | the same | the same |
| `s.Equals(v, StringComparison.OrdinalIgnoreCase)` | `CharSpan.sequenceEqualIgnoreCase(a, o, n, b, p, m)` | the same | the same |
| `s.StartsWith(v, StringComparison.OrdinalIgnoreCase)`, `s.EndsWith(v, ...)` | `CharSpan.startsWithIgnoreCase(a, o, n, b, p, m)`, `CharSpan.endsWithIgnoreCase(...)` | the same | the same |
| `s.IndexOf(v, StringComparison.OrdinalIgnoreCase)`, `s.LastIndexOf(v, ...)`, `s.Contains(v, ...)` | `CharSpan.indexOfIgnoreCase(a, o, n, b, p, m)`, `CharSpan.lastIndexOfIgnoreCase(...)`, `CharSpan.containsIgnoreCase(...)` | the same | the same |
| `s.IndexOf(v)` of a span, `s.LastIndexOf(v)`, `s.Contains(v)` of a span or a char, `s.Count(v)` | `CharSpan.indexOfCharSpanCharSpan(...)` | the same | `CharSpan.indexOf(...)` |
| `s.IndexOfAny(...)`, `s.IndexOfAnyExcept(...)`, `s.ContainsAny(...)`, `s.ContainsAnyExcept(...)` of one to three chars or a span | `CharSpan.indexOfAnyCharSpanCharChar(a, o, n, x, y)` | the same | `CharSpan.indexOfAny(a, o, n, x, y)` |
| `s.IndexOfAny(Stops)` of a constant set of more than 3 chars | `SearchValues.indexOfAnyOnText(a, o, n, Lexer.Stops_s)` of the feature `search_values` | the same | the same |
| `s.LastIndexOfAny(...)` of one to three chars or a span | `CharSpan.lastIndexOfAnyCharSpanCharChar(a, o, n, x, y)` | the same | `CharSpan.lastIndexOfAny(a, o, n, x, y)` |
| `s.IndexOfAnyInRange(lo, hi)`, `IndexOfAnyExceptInRange`, `LastIndexOfAnyInRange`, `LastIndexOfAnyExceptInRange`, `ContainsAnyInRange`, `ContainsAnyExceptInRange` | `CharSpan.indexOfAnyInRange(a, o, n, lo, hi)` | the same | the same |
| `s.IsWhiteSpace()` | `CharSpan.isWhiteSpace(a, o, n)` | the same | the same |
| `s.Reverse();` of a `Span<char>` | `CharSpan.reverse(a, o, n);` | the same | the same |
| `s.TryWrite(CultureInfo.InvariantCulture, $"L_{x}", out var w)`, `s.TryWrite($"L_{x}", out var w)` | `CharSpan.tryWrite(a, o, n, `` `L_${x}` ``, w)` | `CharSpan.tryWrite(a, o, n, "L_${x}", w)` | `CharSpan.tryWrite(a, o, n, "L_" + x, w)` |
| `s.Overlaps(t, out var d)`, `s.Overlaps(t)` | `CharSpan.overlapsCharArrayIntIntCharArrayIntIntOutInt(a, o, n, b, p, m, d)` | the same | `CharSpan.overlaps(a, o, n, b, p, m, d)` |
| `s.Split(parts, ',')`, `s.Split(parts, ", ", StringSplitOptions.TrimEntries)`, `s.SplitAny(parts, ",;", options)` into a `Span<Range>` | `CharSpan.splitCharSpanRangeSpanCharBoolBool(a, o, n, p_a, p_o, p_n, 44, false, false)`, `splitCharSpanRangeSpanCharSpanBoolBool`, `CharSpan.splitAny(...)` | the same | `CharSpan.split(a, o, n, p_a, p_o, p_n, (char) 44, false, false)`, `CharSpan.splitAny(...)` |
| `var t = s.Trim();`, `TrimStart`, `TrimEnd`, of white space, a char or a span of chars | `let t1_p = CharSpan.trimCharSpan(a, o, n);` before the statement, then `a`, `t1_o`, `t1_n` | the same | `long t1_p = CharSpan.trim(a, o, n);`, then the same |
| `foreach (var r in s.Split(','))`, `s.SplitAny(' ', '\t')`, `s.SplitAny(" ;")` | `let t1_s = 0; let t2_e = CharSpan.splitEnd(a, o, n, t1_s, 44); for (; t1_s <= n; t1_s = t2_e + 1, t2_e = CharSpan.splitEnd(...))`, `CharSpan.splitAnyEnd(a, o, n, t1_s, b, p, m)` | the same | the same |
| `s[r]`, `text.AsSpan(r)`, `text[r]` of a string, `r.Start.GetOffset(n)`, `r.End.GetOffset(n)`, `r.Start.Value`, `r.End.Value` of the loop's `r` | `a`, `o + t1_s`, `t2_e - t1_s`, the substring of `text` from `t1_s` of length `t2_e - t1_s`, and `t1_s`, `t2_e` | the same | the same |

- **Each member calls the method of the feature `char_span` of its name**, of the same parameters, and `Equals` calls
  `SequenceEqual`. A span over a string calls the body of the method that takes it as a string, as [A string as a
  span](#a-string-as-a-span) gives. A span of another element and an `IEqualityComparer` have no lowering, and are refused with the
  rule `call`. A `SearchValues<char>` calls the feature `search_values`, as [SearchValues of
  chars](#searchvalues-of-chars) gives. `IndexOf` of one char calls `span_index_of`, as
  [Sort, IndexOf, Resize, Clone and Empty](#sort-indexof-resize-clone-and-empty) gives.
- **`StartsWith` of a literal of up to 8 chars is compared in place in TypeScript and Dart**, as [StartsWith of a
  literal](#startswith-of-a-literal) gives.
- **`StartsWith` of another value compares the first char before it calls the loop**, as [StartsWith of another
  value](#startswith-of-another-value) gives.
- **`IndexOfAny` of a constant set of more than 3 chars reads a table**, as [IndexOfAny of a constant
  set](#indexofany-of-a-constant-set) gives.
- **A `StringComparison` is `Ordinal` or `OrdinalIgnoreCase`.** `OrdinalIgnoreCase` calls the method whose name ends
  with `IgnoreCase`, which compares each char by `char.ToUpperInvariant`, except U+017F, which .NET keeps, and a
  surrogate pair by its code point's upper case. Another comparison is refused with the rule `culture`.
- **`Trim` returns a slice of its span** as a method of the sources does, so the call is read into locals before its
  statement. Where it cannot be, as in a loop's condition, it is refused with the rule `span-return`. `Trim`, `TrimStart` and
  `TrimEnd` of a span over a string call their body over a string, and the trimmed span is over the same string. `Trim` of no chars trims
  white space, as in .NET.
- **An empty value is found at the start by `IndexOf` and at the end by `LastIndexOf`**, and `Count` of it is 0, as in
  .NET.
- **A range is tested as .NET tests it**, by the 16-bit difference of a char from the low against the high's, so a
  range whose high is below its low wraps past U+FFFF. `IsWhiteSpace` of an empty span is true.
- **`TryWrite` writes the text of its interpolated string**, which is made as [Strings](strings.md) makes one, so a hole
  is a string, a char, an int, a bool or a span of chars. Its `IFormatProvider` is `CultureInfo.InvariantCulture`, and
  another is refused with the rule `culture`. When the text fits, it is copied to the start of the span, and the out
  value is its length. When it does not, the call gives false and 0 and writes nothing, where .NET may leave the part
  that fitted in the span. .NET does not promise that part, so a caller reads the span only after a true.
- **`Overlaps` compares the two spans' arrays by reference** and their runs, and gives where the second starts from the
  start of the first, as .NET does. A span over a string overlaps no span over an array, so the call gives false and 0
  where one is over a string and the other over an array, and tests the kind of a span of either kind first. Two spans
  that may both be over strings are refused with the rule `span`. .NET's spans of one string overlap and those of two
  equal strings do not, and TypeScript compares strings by value, so the output cannot tell the two cases apart.
- **`Split` and `SplitAny` write the range of each part into the span of ranges** and give the number they wrote, as
  .NET's do: until the last slot of the span, which takes the rest of the source, with `RemoveEmptyEntries` past the
  separators of empty parts. `Split` of an empty run splits nothing, and `SplitAny` of no chars splits at white space.
  Their `StringSplitOptions` is a constant of `None`, `RemoveEmptyEntries`, `TrimEntries` or both, which the call
  passes as two bools, and another is refused with the rule `call`. `SplitAny` of a span of strings is refused with the
  rule `call`. `CSharpFeatureTests` holds them to .NET's ranges for every text of five chars of commas, semicolons,
  spaces and a letter, each separator, each option and each length of the span of ranges.
- **`foreach` over `Split` of a span of chars by a char, or `SplitAny` by chars or a span of chars, is a `for` over the
  parts.** The span and the separators are read into locals before the loop, as C# reads them once. `SplitEnd` or
  `SplitAnyEnd` of `char_span` gives the end of the part that starts at an index, the next separator or the span's
  length, and the next part starts after it. So an empty span gives one empty part, and a separator at the end gives
  an empty part after it, as in .NET. `SplitAny` of no separators splits at white space, as in .NET. The loop's
  `Range` is the start and the end of its part, two ints, so it is read only as the index of a span or of a string,
  whose substring it gives, as the argument of `AsSpan` of a string, or by `GetOffset` or `Value` of its `Start` or `End`, which are the start and the end
  counted from the span's start. Another use of it is refused with the rule `expression`, as is a `GetOffset` whose
  length has a side effect, because the output does not read the length. `Split` by a span of chars and `SplitAny` by
  a `SearchValues<char>` are refused with the rule `statement`. **The cost** is a call of the feature for each part,
  and no allocation, where .NET's enumerator is a struct too.
- **`AsMemory` of an array is refused with the rule `type`.** It makes a `Memory<T>`, which a field or a collection
  holds past its statement, and the output's span is the array, offset and length of a local, a parameter or a field of
  a ref struct. The sources hold the array with the offset and the length. `AsMemory` of a string is
  [ReadOnlyMemory of chars](#readonlymemory-of-chars).

`Samples/SpanSearch.cs` passes strings as spans and calls each row, and its probe `SpanSearch.Probe` holds every target
to .NET's result. `Samples/SpanReturns.cs` calls the rows of ranges, `LastIndexOfAny`, `IsWhiteSpace`, `Reverse`,
`TryWrite` and `Overlaps`, and its probe `SpanReturns.Probe` holds every target to .NET's result. `Samples/Enumerables.cs`
loops over `Split` and `SplitAny` with empty parts, a `continue` and each use of the part's `Range`, and its probe
`Enumerables.ProbeEnumerables` holds every target to .NET's result. `CSharpFeatureTests` holds `char_span` to
`MemoryExtensions` on .NET, `SplitEnd` and `SplitAnyEnd` to `Split` and `SplitAny`.

### StartsWith of a literal

`span.StartsWith("->")` of a constant string is a test of the span's length and one compare per char in TypeScript and
Dart, with no call and no loop. An empty literal is `n >= 0`. A span of either kind is tested once, and each branch
compares in place.

- **The span is read once for each char**, so the output writes this only where its array, offset and length are names,
  fields, constants, and sums, differences and products of them. A receiver with a side effect is one of those, because
  it is read into a local before the statement, as every span is. Another span, as one of a getter's string, of a string
  that may be null or at an offset from an array, calls `char_span`, which reads it as before.
- **The longest literal in place is 8 chars.** A longer one calls `char_span`. The limit is a choice of size, because the
  compares were faster than the call at each length measured. FlowchartLexer gained nothing past 5 chars, the longest it
  writes at a call. 8 takes in the keywords that a lexer tries at each line, as `accTitle`, `classDef` and `subgraph`.
  The longer literals of SplashTheMusical are mostly the names of diagrams, which are tried once for each text, and they
  are half of the code that writing every literal in place adds.

  | Longest in place | FlowchartLexer in TypeScript | in Dart | Generated TypeScript |
  |---|---:|---:|---:|
  | none | 6.54, 6.06 ms | 3.47, 3.30 ms | 12.23 MB |
  | 3 | 6.04, 5.43 ms | 3.28, 3.13 ms | +0.1% |
  | 5 | 5.62, 5.26 ms | 3.41, 2.92 ms | +0.2% |
  | 8 | 6.43, 5.22 ms | 3.08, 2.91 ms | +0.3% |
  | 12 | 5.28, 5.20 ms | 3.17, 2.90 ms | +0.5% |
  | every literal | 5.37, 5.20 ms | 2.96, 2.91 ms | +0.6% |

  Each pair is the median and the fastest of 7 rounds, measured on 2026-12-29 on an Apple M3 Pro with Node 22 and Dart
  3.14, with a load average of 7 to 10. The medians of so loaded a host are not settled, so the fastest rounds decide.
  In 11 more rounds of the calls and of the limit of 8 in turn, FlowchartLexer's median went from 6.67 to 5.65 ms in
  TypeScript and from 3.60 to 2.94 ms in Dart, and SvgWriter's changed by 3% or less in both.
- **Java calls `char_span` for every literal**, because the compares gained nothing there. A loop that tries six literals of
  one length at each char of a text of 3,000 lines took these times, the median of 5 rounds of the call and then of the
  compares:

  | Length | TypeScript | Dart | Java |
  |---|---:|---:|---:|
  | 2 | 1.27, 0.88 ms | 1.18, 0.26 ms | 0.16, 0.16 ms |
  | 4 | 1.57, 1.17 ms | 1.37, 0.29 ms | 0.12, 0.24 ms |
  | 8 | 1.76, 1.49 ms | 2.06, 0.35 ms | 0.14, 0.31 ms |
  | 12 | 2.27, 1.66 ms | 1.86, 0.41 ms | 0.19, 0.31 ms |
  | 16 | 2.55, 1.87 ms | 2.18, 0.46 ms | 0.31, 0.37 ms |
  | 24 | 2.91, 2.44 ms | 3.24, 0.59 ms | 0.38, 0.44 ms |

`Samples/SpanPrefixes.cs` tries an empty literal, literals of 1 to 12 chars and spans shorter than each, over a string, an
array and either, and receivers with a side effect. Its probes, as `SpanPrefixes.ProbeLengths`, hold every target to
.NET's results.

### StartsWith of another value

`span.StartsWith(keyword)` of a value that is not a literal in place calls `StartsWith` of `char_span`, which tests the
lengths and compares the first chars before it calls `Same`, whose loop compares every char. So a value whose first char
differs costs one compare and no loop. An empty value starts every span, and the test reads no char of it, because it
may lie at the end of its string or array, where there is none.

FlowchartLexer passes its keywords this way, and most differ at the first char. It took these times, the old and the new
code in turn:

| Target | Rounds | Median | Fastest round | Median of the change per round | Rounds with less time |
|---|---:|---:|---:|---:|---:|
| Dart | 21 | 2.908 to 2.848 ms, -2.1% | 2.864 to 2.765 ms, -3.5% | -2.1% | 15 |
| Dart, a second run | 31 | 3.149 to 3.164 ms, +0.5% | 2.966 to 2.877 ms, -3.0% | -2.7% | 20 |
| TypeScript | 21 | 4.084 to 4.083 ms, 0.0% | 3.958 to 3.981 ms, +0.6% | -0.2% | 11 |
| Java | 21 | 2.399 to 2.321 ms, -3.3% | 2.298 to 2.260 ms, -1.6% | -3.4% | 15 |

They were measured on 2026-12-30 on an Apple M3 Pro with Node 22, Dart 3.14 and JDK 21, with a load average of 8 to 14.
The medians of so loaded a host are not settled, so the change per round decides. Dart and Java gain and TypeScript
loses nothing, so every target has the test. In the second run, a copy of the Dart with
`@pragma('vm:prefer-inline')` on the body over two strings, written by hand, took 6.0% less median time than the old code
without the test and 9.1% less with it.

`SpanPrefixes.ProbeValues` tries values over a string and an array against spans over each: empty values and spans at the
end of theirs, values of one char, and values that differ first at the first, a middle and the last char.

### IndexOfAny of a constant set

`span.IndexOfAny(Stops)` of a constant set of more than 3 chars reads each char of the span once, in the table of a
`SearchValues` that is made once. As a call of `char_span` it compares each char of the span with each char of the set.

- **A constant set** is a string literal or constant, a collection expression of constant chars, a static property of
  constant chars as [Static data as a span](#static-data-as-a-span) gives, or a static readonly string of a literal. A
  static readonly `char[]` is not one, because its elements may be written, and neither is a set known when the program
  runs. Those call `char_span`.
- **The set is a static field.** The set of a field or a property `Stops` is `Stops_s` after it, `static readonly
  Stops_s: SearchValues = SearchValues.ofOnText(Lexer.Stops, 0, Lexer.Stops.length);`, which every class that searches for it
  reads. It is a `static final` field in Dart and Java. The set of a literal is the private field `Set_1` and on of the
  class that searches for it, one for each run of chars, and `Set_1_1` and on in a class of one base. A name that the
  class or a base of it declares is passed over, as `Stops_s2` for `Stops_s`.
- **The constant properties of a class and their sets are its first fields**, because TypeScript and Java make static
  fields in their order, and C# lets a static field's value search for a property that is declared after it.
- **A set of up to 3 chars calls `char_span`**, which reads no more than 3 chars of it.
- **`IndexOfAnyExcept`, `LastIndexOfAny`, `ContainsAny` and `ContainsAnyExcept` of a constant set call `char_span`.** A
  `SearchValues<char>` in the C# gives each of them the table in every target.
- **The table is the 128 bools of `SearchValues`**, because no other table was faster. FlowchartLexer, which searches the
  text of each node for the 8 chars of `TextStops`, took these times in TypeScript, the median and the fastest of 12
  rounds of each in turn:

  | Search | FlowchartLexer in TypeScript |
  |---|---:|
  | the loop of `char_span` | 6.23, 5.81 ms |
  | `SearchValues`, 128 bools and a list of the other chars | 5.45, 5.16 ms |
  | the same with 128 bytes | 5.52, 5.17 ms |
  | 65,536 bytes for each set | 5.45, 5.03 ms |

  They were measured on 2026-12-29 on an Apple M3 Pro with Node 22, with a load average of 8.
- **Dart and Java take the table because FlowchartLexer took less time with it.** Each row is one run of the old and the
  new code in turn, a process each, on 2026-12-30 on an Apple M3 Pro with 11 cores. It gives the median and the fastest
  round, the rounds that the table won, and the load average of a minute before and after the run:

  | Target | Rounds | the loop of `char_span` | `SearchValues` | Change | Won | Load average |
  |---|---:|---:|---:|---:|---:|---:|
  | Dart 3.14.0, `dart compile exe` | 20 | 2.81, 2.75 ms | 2.60, 2.56 ms | -7.4%, -6.9% | 20 | 12, 6 |
  | | 24 | 2.89, 2.77 ms | 2.66, 2.57 ms | -8.3%, -7.2% | 22 | 15, 9 |
  | | 24 | 4.81, 2.78 ms | 4.33, 2.66 ms | -9.9%, -4.4% | 17 | 14, 15 |
  | | 40 | 4.06, 2.78 ms | 3.99, 2.62 ms | -1.9%, -5.9% | 27 | 19, 12 |
  | | 20 | 4.30, 3.52 ms | 3.98, 2.83 ms | -7.5%, -19.7% | 17 | 29, 21 |
  | Java, JDK 21 | 30 | 3.14, 2.31 ms | 2.66, 2.20 ms | -15.2%, -4.7% | 27 | 8, 7 |
  | | 30 | 2.84, 2.36 ms | 2.50, 2.22 ms | -12.1%, -6.1% | 28 | 12, 11 |
  | | 24 | 3.37, 2.38 ms | 3.16, 2.28 ms | -6.3%, -4.1% | 19 | 14, 15 |
  | | 40 | 3.11, 2.38 ms | 2.74, 2.26 ms | -11.8%, -4.9% | 28 | 19, 12 |
  | | 20 | 2.78, 2.49 ms | 3.05, 2.50 ms | +9.6%, +0.3% | 9 | 29, 21 |
  | Java, JDK 25 | 30 | 2.81, 2.43 ms | 2.69, 2.42 ms | -4.4%, -0.3% | 20 | 11, 8 |
  | | 20 | 2.29, 2.27 ms | 2.30, 2.24 ms | +0.1%, -1.3% | 13 | 12, 6 |
  | | 24 | 2.38, 2.28 ms | 2.39, 2.26 ms | +0.7%, -0.9% | 14 | 15, 9 |

  Java gains on JDK 21, except in the run at the highest load. On JDK 25 the table is about as fast as the loop.

`Samples/SpanSets.cs` searches for an empty set, sets of 1 to 8 chars and sets with chars outside ASCII in strings,
arrays and either, in empty spans and in slices, and for sets of a base class, a generic class, a struct, an interface's
default body, an array that is written and properties declared after the fields that search for them. Its probes, as
`SpanSets.ProbeSets`, hold every target to .NET's results.

## A span sliced by a Range

`System.Range` is the readonly struct of the feature `range`, as [Index and Range](index-and-range.md) gives. A span of
ranges and a range value in a span slice are written here.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Span<Range> parts = stackalloc Range[5];` | `let t1_a = Range.newArray(5);`, then `t1_a`, `0`, `t1_a.length` | the same | the same |
| `s[r]` of a span and a `Range` value | `s_a`, `s_o + r.offsetIn(s_n)`, `r.lengthIn(s_n)` | the same | the same |
| `a[r]` of an array and a `Range` value | a copy of the run from `r.offsetIn(a.length)` of `r.lengthIn(a.length)` elements | the same, with `sublist` | `java.util.Arrays.copyOfRange(...)` |

- **`s[r]` of a `Range` value is a slice by the range's `OffsetIn` and `LengthIn`** of the span's or the array's length,
  which throw `ArgumentOutOfRangeException` for a range outside the length, as .NET's `GetOffsetAndLength` throws, which
  is thrown as `ArgumentException`. A range with a side effect is read into a local before the statement, because the
  output writes it twice, and elsewhere it is refused with the rule `span`. A range expression in brackets, as
  `s[1..^1]`, is a slice as above, without a `Range`, and the range of a loop over `Split` is its two ints.
- **A span of ranges is an array of the feature's struct**, whose zero is `0..0`, so `stackalloc Range[n]` is
  `NewArray` of zeros, as `new Range[n]` is.

`CSharpFeatureTests` holds `OffsetIn` and `LengthIn` to `GetOffsetAndLength` for each bound from the start and from the
end and each length.

## A span of chars in a pattern

A span of chars is tested by `is`, by the cases of a switch statement and by the arms of a switch expression, as C# tests
it against constant strings. Its parts have no side effect, as a span's are, so each test writes them again, and a call
that returns a span, as `text.Trim() is "nowrap"` or `Text(_text) switch`, is read into locals before the statement.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s is "hsl"`, `case "hsl":`, `"hsl" => 1` | `CharSpan.isText(s_a, s_o, s_n, "hsl")` of the feature `char_span` | the same | the same |
| `s is "hsl" or "hsla"`, `s is not ("rgb" or "rgba")` | `CharSpan.isText(...) \|\| CharSpan.isText(...)`, `!(...)` | the same | the same |
| `s is { Length: > 6 }`, `s is { IsEmpty: true }` | `s_n > 6`, `(s_n === 0) === true` | the same, with `==` | the same, with `==` |
| `s is ['(', '-', ..]`, `[.., '-', '>']`, `['x']` | `(s_n >= 2) && (s_a[s_o] === 40) && (s_a[s_o + 1] === 45)`, `s_a[s_o + (s_n - 2)]`, `(s_n === 1) && ...` | the same, with `==` | the same, with `==` |
| `switch (s) { case "a": ... }` | an `if` chain of the tests, as of any switch | the same | the same |

- **A constant string matches a span of the same chars**, as `SequenceEqual` compares them. `IsText` compares the
  span with the string without a copy, and a span over a string, as `text.AsSpan(7, 5) is "click"`, calls
  `CharSpan.isTextOnText(text, 7, 5, "click")`.
- **A list pattern of a span of chars tests its length and each char**: the number of its patterns, or at least that with
  one `..`, and each char at its index from the start before the `..` and from the end after it, by the pattern of a
  char. A `..` with a pattern of its own, and more than one, are refused with the rule `span`.
- **Another pattern of a span, as a type or `var`, is refused with the rule `span`**, and so is a pattern of a span of
  another element.

`Samples/SpanRanges.cs` splits spans into ranges by each overload and option, makes and reads ranges as values, out
values and a span of them, slices strings and spans by them, tests spans by constant strings, list patterns and
property patterns in `is`, switch statements and switch expressions, writes the case of a span into a buffer, takes
`??` of a string and a span, runs `foreach` over the enumerators of `Split` and `SplitAny`, and passes spans of chars by ref, as `ReadText(ref part, atStart: true)` that takes a
`|text|` off a part, `Block(ref css)` that a method passes its own ref span on to, and a `ref Span<char>` written
through. Its probe `SpanRanges.Probe` holds every target to .NET's result.

## SearchValues of chars

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `SearchValues<char>` | `SearchValues` of the feature `search_values`, C# | the same | the same |
| `SearchValues.Create("0123456789")`, `SearchValues.Create(['\n', '\r'])` | `SearchValues.ofOnText("0123456789", 0, 10)`, `SearchValues.of(new Uint16Array([10, 13]), 0, 2)` | the same, with `Uint16List.fromList` | the same, with `new char[]` |
| `SearchValues.Create(Escaped("&<"))`, of a string with a side effect | `SearchValues.ofText(Escaped("&<"))` | the same | the same |
| `values.Contains(c)` | `values.contains(c)` | the same | the same |
| `s.IndexOfAny(values)`, `s.IndexOfAnyExcept(values)`, `s.LastIndexOfAny(values)`, `s.LastIndexOfAnyExcept(values)`, `s.ContainsAny(values)`, `s.ContainsAnyExcept(values)` | `SearchValues.indexOfAny(a, o, n, values)` | the same | the same |

- **`SearchValues.Create` reads the chars of its span** into a table of the 128 ASCII chars and a list of the others,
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

## stackalloc

`Span<char> buffer = stackalloc char[11];` is the initializer of a span local, and it lives to the end of its block.
Its element is `char`, `int`, `byte` or `double` for the arena below. It gives one length and no initializer, and one with an
initializer is refused with the rule `span`.

- **Another stackalloc is a new array of zeroed elements**, read into a local before its statement under the rule of an
  array that is not a name: one of another element, as `stackalloc long[4]` or `stackalloc (double, double)[n]`, and one
  that is not the whole initializer of a span local, as `n <= 8 ? stackalloc char[8] : new char[n]` or an argument
  `new Lexer(text, stackalloc int[8])`. `let t1_a: BigInt64Array = new BigInt64Array(4);`, `List<int>.filled(4, 0)` and
  `new long[4]`. An element of a struct is its zero, as `new S[n]` makes it, and an element of a tuple is null until it is
  written, as an element of a new array of tuples is. Where no local can be read before the statement, as in a loop's
  condition, it is refused with the rule `span`. **The cost:** the output allocates where .NET takes the stack.

- **TypeScript and Dart** take a zeroed run from an arena of the runtime, `stackArena` and `stack`, and give it back in a
  `finally`. TypeScript's arena holds bytes in a `Uint8Array` of their own, and Dart's in a `Uint8List` of their own. A call allocates nothing. C# does not let such a span leave its method, which is what makes the arena
  safe. A run that does not fit starts a longer array, and the runs handed out before stay in the old one.
  `Samples/ArenaRuns.cs` writes runs of each element, gives them back and takes them again, at lengths up to 5000, and
  its probes find only zeros in every target. [The runtime](../runtime.md#the-zeros-of-a-stackalloc-in-dart) gives how
  Dart zeroes a run and what it costs.
- **Java** writes `new char[n]`, and `new byte[n]` of bytes. The arena would be shared between threads there, and the JVM allocates a short-lived
  array cheaply.

## Fill, Clear and CopyTo

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `s.Fill(v)`, `Array.Fill(a, v)`, `Array.Fill(a, v, i, n)` | `a.fill(v, o, o + n)` | `a.fillRange(o, o + n, v)` | `java.util.Arrays.fill(a, o, o + n, v)` |
| `s.Clear()`, `Array.Clear(a)`, `Array.Clear(a, i, n)` | the same, with `0`, `0n`, `false` or `null` | the same, with `0`, `false` or `null` | the same, with `0`, `0L`, `false` or `null` |
| `s.Fill(v)`, `s.Clear()` of bytes | the same | the same | `java.util.Arrays.fill(a, o, o + n, (byte) v)`, with `(byte) 0` |
| `s.CopyTo(t)`, `a.CopyTo(b, i)`, `Array.Copy(a, b, n)`, `Array.Copy(a, i, b, j, n)` | `arrayCopy(a, o, b, p, n)` | `b.setRange(p, p + n, a, o)` | `System.arraycopy(a, o, b, p, n)` |
| the same of bytes | `arrayCopyBytes(a, o, b, p, n)` | the same | the same |
| `s.TryCopyTo(t)` of int, double or char | `SpanTryCopyTo.tryCopyToCharSpanCharSpan(a, o, n, b, p, m)` of the feature `span_try_copy_to`, C# | the same | `SpanTryCopyTo.tryCopyTo(a, o, n, b, p, m)` |

- **None of them allocates in TypeScript but a long copy of bytes.** The runtime's `arrayCopy` copies within one array
  with `copyWithin` and between two with a loop, because `set` of a `subarray` makes a view. `arrayCopyBytes` copies a
  run of 32 bytes or more between two arrays with `set` of a `subarray`, whose view costs less than the loop there. In
  node 22, a loop of 2048 bytes took 18.7 µs and `set` 0.5 µs, and a loop of 4 bytes took 22 ns and `set` 295 ns.
  `Samples/ByteArrays.cs` copies short and long runs, within one array both ways and between two, and its probe
  `ByteArrays.ProbeCopies` gives .NET's result in every target. Allocation in Dart and Java was not measured.
- **A copy within one array is right where the runs overlap**, as .NET's is: `copyWithin`, `setRange` and
  `System.arraycopy` each copy as memmove does.
- **`TryCopyTo` copies the whole source or nothing**, and gives whether it copied, as .NET does. The feature
  `span_try_copy_to` compares the lengths and copies as `CopyTo` does, so it allocates nothing either.
- **`CopyTo` and `Copy` do not check that the target is long enough**, where .NET throws. As with an index, .NET's tests hold
  it.
- **A start or a length given to `Array.Fill`, `Array.Clear` or `Array.Copy` has no side effect**, because the output
  writes it twice, as a slice's argument.

## BinaryPrimitives

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `BinaryPrimitives.ReadInt16LittleEndian(s)`, `ReadInt16BigEndian(s)` | `BinaryPrimitives.readInt16LittleEndian(a, o, n)` of the feature `binary_primitives`, C# | the same | the same |
| `BinaryPrimitives.ReadUInt16LittleEndian(s)`, `ReadUInt16BigEndian(s)` | `BinaryPrimitives.readUInt16LittleEndian(a, o, n)` | the same | the same |
| `BinaryPrimitives.ReadUInt32LittleEndian(s)`, `ReadUInt32BigEndian(s)` | `BinaryPrimitives.readUInt32LittleEndian(a, o, n)` | the same | the same |

- **A read of `BinaryPrimitives` is a call of the feature `binary_primitives`** with the span of bytes, a slice, an
  array as a span or a table of constant bytes, as any span is passed. It reads the first two or four bytes, in the byte
  order of its name, and gives a short, a ushort or a uint as [Numbers](numbers.md) holds them. A span shorter than the
  value throws `ArgumentOutOfRangeException`, which is thrown as `ArgumentException`, as .NET's does. Its other members,
  the reads of other types, the writes and `ReverseEndianness`, are refused with the rule `call`. `CSharpFeatureTests`
  holds each read to .NET's at each offset of random bytes and of the edges of each value. **The cost** is a call and
  the shifts of two or four bytes, where .NET reads them at once. That was not measured.

`Samples/Shorts.cs` reads each of these at each offset of a table of constant bytes, of an array, of a slice and of a
span field of a ref struct, and catches the throw of a span too short. Its probe `Shorts.Probe` gives .NET's results in
every target.

## Sort, IndexOf, Resize, Clone and Empty

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Array.Sort(a)`, `Array.Sort(a, i, n)`, `s.Sort()` of int, long or double | `ArraySort.sortIntSpan(a, o, n)` of the feature `array_sort`, C# | the same | `ArraySort.sort(a, o, n)` |
| `Array.Sort(items, (a, b) => a.Weight - b.Weight)`, `s.Sort(comparison)` | `ArraySort.sortTSpanComparison<Weighed>(items, 0, items.length, (a: Weighed, b: Weighed): number => ...)` | the same, with `(Weighed a, Weighed b) => ...` | `ArraySort.<Weighed>sort(items, 0, items.length, (a, b) -> ...)` |
| `Array.Sort(order, comparison)` of ints | `ArraySort.sortIntSpanComparison(order, 0, order.length, ...)` | the same | `ArraySort.sort(order, 0, order.length, ...)` |
| `Array.Sort(names, StringComparer.Ordinal)`, `names.AsSpan().Sort(StringComparer.Ordinal)` | `ArraySort.sortTSpanComparison<string>(names, 0, names.length, (a: string, b: string): number => StringCompareOrdinal.compareOrdinal(a, b))` | the same | the same |
| `Array.Sort(slots, 0, n, SlotOrder.Instance)` of an `IComparer<Slot>` of the sources | `ArraySort.sortTSpanComparison<Slot>(slots, 0, n, (a: Slot, b: Slot): number => SlotOrder.Instance.compare(a, b))` | the same, with `(Slot a, Slot b) => ...` | `ArraySort.<Slot>sort(slots, 0, n, (a, b) -> SlotOrder.Instance.compare(a, b))` |
| `Array.Sort(keys, items)` of double keys, `keys.Sort(items)` of spans of long keys, with int items | `ArraySort.sortDoubleSpanIntSpanBool(a, o, n, b, p, m, false)`, `ArraySort.sortLongSpanIntSpanBool(..., true)` | the same | `ArraySort.sort(a, o, n, b, p, m, false)` |
| `Array.IndexOf(a, v)`, `Array.IndexOf(a, v, i)`, `Array.IndexOf(a, v, i, n)` | `ArrayIndexOf.indexOfIntArrayInt(a, v)` of the feature `array_index_of`, C# | the same | `ArrayIndexOf.indexOf(a, v)` |
| `Array.LastIndexOf(a, v)`, `Array.LastIndexOf(a, v, i)`, `Array.LastIndexOf(a, v, i, n)` | `ArrayIndexOf.lastIndexOfCharArrayChar(a, v)` of the feature `array_index_of`, C# | the same | `ArrayIndexOf.lastIndexOf(a, v)` |
| `Array.IndexOf(nodes, null)`, `Array.IndexOf(nodes, v, i)` of objects | `ArrayIndexOf.findIndexTArrayPredicate<Node>(nodes, (e: Node \| null): boolean => e === null)` | `ArrayIndexOf.findIndexTArrayPredicate<Node>(nodes, (Node? e) => identical(e, null))` | `ArrayIndexOf.<Node>findIndex(nodes, (e) -> e == null)` |
| `Array.BinarySearch(a, v)`, `Array.BinarySearch(a, i, n, v)`, `Array.BinarySearch(names, name, StringComparer.Ordinal)` | `ArrayBinarySearch.binarySearchIntArrayInt(a, v)` of the feature `array_binary_search`, C# | the same | `ArrayBinarySearch.binarySearch(a, v)` |
| `s.BinarySearch(v)` of a span of int, sbyte, short, ushort or char | `ArrayBinarySearch.searchSpanIntSpanInt(a, o, n, v)` of the feature `array_binary_search`, C# | the same | `ArrayBinarySearch.searchSpan(a, o, n, v)` |
| `s.BinarySearch(v)` of a span of bytes | `ArrayBinarySearch.searchByteSpan(a, o, n, v)` | the same | the same |
| `s.IndexOf(v)` of a span of int, byte, sbyte, short, ushort, double, char or string | `SpanIndexOf.indexOfCharSpanChar(a, o, n, v)` of the feature `span_index_of`, C# | the same | `SpanIndexOf.indexOf(a, o, n, v)` |
| `s.Contains(v)` of a span of the same elements except char | `SpanIndexOf.indexOfStringSpanString(a, o, n, v) >= 0` | the same | `SpanIndexOf.indexOf(a, o, n, v) >= 0` |
| `s.StartsWith(t)`, `s.EndsWith(t)`, `s.SequenceEqual(t)` of spans of int, byte, sbyte, short, ushort or double | `SpanSequence.startsWith(a, o, n, b, p, m)` of the feature `span_sequence`, C# | the same | the same |
| `s.IndexOf(t)` of spans of int, byte, sbyte, short or ushort | `SpanSequence.indexOf(a, o, n, b, p, m)` | the same | the same |
| `s.IndexOfAny(x, y)`, `s.IndexOfAny(x, y, z)` of a span of int, byte, sbyte, short or ushort | `SpanIndexOf.indexOfAnyIntSpanIntInt(a, o, n, x, y)` of the feature `span_index_of` | the same | `SpanIndexOf.indexOfAny(a, o, n, x, y)` |
| `text.Split(' ').Contains("a")`, `IndexOf` or `Contains` of an array that is not a name as a span | `ArrayIndexOf.indexOfStringArrayString(text.split(...), "a") >= 0` of the feature `array_index_of` | the same | `ArrayIndexOf.indexOf(...) >= 0` |
| `Array.Resize(ref a, n)` | `if (a.length !== n) { let t = new Int32Array(n); arrayCopy(a, 0, t, 0, ...); a = t; }` | the same, with `setRange` | the same, with `System.arraycopy` |
| `(int[])a.Clone()` | `a.slice()` | `a.sublist(0)` | `a.clone()` |
| `s.ToArray()` of a span | `a.slice(o, o + n)` | `a.sublist(o, o + n)` | `java.util.Arrays.copyOfRange(a, o, o + n)` |
| `Array.Empty<int>()`, and of `char`, `byte`, `double` and `long`, `Array.Empty<Foo>()` | `emptyI32`, `new Array<Foo \| null>(0).fill(null)` | `emptyI32`, `List<Foo?>.filled(0, null)` | `ArrayEmpty.EMPTY_I32`, `new Foo[0]` |

- **`Sort` gives .NET's order**, because the feature `array_sort` is a port of .NET's introsort, which is not stable.
  Of doubles, .NET moves each NaN to the front first, and where -0.0 and 0.0 fall is its introsort's, which no target's
  own sort gives. It sorts ints, longs and doubles by their order. A `Comparison` sorts an array, a run of an array or a span of
  ints, strings, or classes, records and readonly structs of the sources, as .NET's `ArraySortHelper<T>` sorts by one,
  so elements that the comparison finds equal end in .NET's order. `StringComparer.Ordinal` is the comparison of
  `CompareOrdinal` of the feature `string_compare_ordinal`, as .NET sorts by it. A comparer of a class or a struct of
  the sources that implements `IComparer<T>` with a public `Compare` is the comparison of its `Compare`, as .NET's
  `ArraySortHelper<T>` sorts by `comparer.Compare`. The comparer is read once, as in .NET, into a local before the
  statement unless it is a name, and then the arguments before it have no side effect. Double keys and spans of long keys sort
  with int items, which move with their keys, as .NET's `Array.Sort(keys, items)` and `MemoryExtensions.Sort(keys,
  items)` sort them. Items shorter than the keys throw `ArgumentException` as .NET's `Array.Sort` does, and a span of
  items of another length throws as `MemoryExtensions.Sort` does. Another comparer, as one of .NET, a value of the
  type `IComparer<T>` or one whose `Compare` is an explicit implementation, keys or items of other types, keys with items by a comparison or a comparer or of a run, whose items .NET
  moves too, an array of another type, and a struct that is not readonly by a comparison,
  which the generic sort moves without a copy, are refused with the rule `call` or `struct-copy`. **The cost** is a
  call of the comparison for each comparison, as in .NET. `CSharpFeatureTests` holds it to .NET's order bit for bit.
  `Samples/Enumerables.cs` sorts records and ints by comparisons with ties, strings by `StringComparer.Ordinal` and
  keys with their items, and its probe `Enumerables.ProbeEnumerables` gives .NET's result in every target.
  `Samples/LayoutCalls.cs` sorts a run and a whole array of record structs by an `IComparer<T>` of the sources, with
  ties, and its probe `LayoutCalls.Probe` gives .NET's result in every target.
- **`IndexOf` and `LastIndexOf` find an int, a double, a char, a string or a bool** by its type's `Equals`, so NaN finds
  NaN and 0.0 finds -0.0. An array of enums is searched as the array of ints it is in the output, as
  `Array.IndexOf(ScreenActions, kind)`, and `TokenKinds.ProbeEnumIndexOf` gives .NET's result in every target. `LastIndexOf` searches back from its start, and of an empty array takes the start -1 or 0
  and the count 0, as .NET's does.
  `Array.IndexOf` of an array of a class of the sources that is not a record and does not override `Equals` finds the
  same object, or null, as .NET's `Equals` of object does: `FindIndex` of the feature with a lambda of whether each
  element is the value. The value is read once, into a local before the statement unless it is a constant, a local or
  a parameter that does not change, or `this`, and then the array too when it has a side effect, so the output reads
  them in C#'s order. A start or a count outside the array throws `ArgumentOutOfRangeException` as .NET's does. An
  array of another type, as of records, of a class that overrides `Equals` or of `object`, is refused with the rule
  `call`, because .NET calls the element's `Equals`. `Samples/LayoutCalls.cs` finds objects and null, from a start and
  for a count, and its probe `LayoutCalls.Probe` gives .NET's result in every target.
  `IndexOf` of a span is `MemoryExtensions.IndexOf` of one value, which gives the index in the span, and finds an int,
  a double, a char or a string the same way. `Contains` of a span is whether that index is 0 or more. A span of
  sbyte, short or ushort is an array of ints in every target, so it calls the method of ints. A span of bytes, a
  `Uint8Array` in TypeScript, a `Uint8List` in Dart and a `byte[]` in Java, calls `IndexOfByte`, and so does an array of bytes that is not a name, of
  `array_index_of`. A span of chars to find in
  a span of chars, and `Contains` of a char, call `char_span`, as
  [MemoryExtensions of a span of chars](#memoryextensions-of-a-span-of-chars) gives, and of another element they have
  no lowering and are refused with the rule `call`.
- **`StartsWith`, `EndsWith` and `SequenceEqual` of spans of int, byte, sbyte, short, ushort or double** call the
  feature `span_sequence`, which compares each element as its `Equals` does, as .NET does, so NaN equals NaN and -0.0
  equals 0.0. `IndexOf` of a span of ints in another gives the start of the first run equal to it, and 0 for an empty
  one, as .NET does. Spans of bytes call the methods of bytes, `StartsWithBytes` and the others, which are named apart
  from those of ints, because a target that holds bytes as ints would write both with one signature. Of chars they
  call `char_span`. A span of another element, as a span of records whose `Equals` .NET calls, and a comparer are
  refused with the rule `call`, whose message asks for a loop that compares each element.
- **`IndexOfAny` of a span of int, byte, sbyte, short or ushort and two or three values** calls the feature
  `span_index_of`, which gives the index of the first element equal to one of them, by `IndexOfAnyByte` of bytes. Of
  chars it calls `char_span`. A span of values, and a span of another element, are refused with the rule `call`.
  `Samples/ByteArrays.cs` searches a span of bytes above 127 with each of these and with `BinarySearch`, and its probe
  `ByteArrays.ProbeSearches` gives .NET's result in every target.
- **`IndexOf` and `Contains` of an array that is not a name as a span**, as `text.Split(' ').Contains("a")`, pass the
  array whole to `array_index_of`, which compares as `span_index_of` does and evaluates the array once wherever the call
  is.
- **`BinarySearch` gives .NET's index**, because the feature `array_binary_search` halves the range in .NET's steps:
  the index of an element equal to the value, which of a run of equal elements is the one .NET finds, or the bitwise
  complement of the index of the first element greater than it. It searches an array of `int`, `short`, `ushort`
  or `char` by their order, whole or a run of it, and an array of strings with `StringComparer.Ordinal`, which
  orders null first. A start or a length below 0 throws `ArgumentOutOfRangeException`, and a run past the end
  `ArgumentException`, as .NET's do. Strings without a comparer are ordered by the current culture, so they are refused
  with the rule `call`, as are another comparer, an array of another type and `BinarySearch` of a list.
  `BinarySearch` of a span is `MemoryExtensions.BinarySearch` of a value of its element, which gives the index in the
  span in the same steps. It searches a span of `int`, `byte`, `sbyte`, `short`, `ushort` or `char`, each of which but
  `char` is an array of ints in every target. A comparer, an `IComparable<T>` of another type and a span of another
  element are refused with the rule `call`. `CSharpFeatureTests` holds it to .NET's index for random sorted arrays, every
  run and the span of each run.
- **`Resize` is a statement of its own, of a local, a parameter, or a field of this, of a type, of a local or of a
  parameter**, which the output reads more than once. It throws `ArgumentOutOfRangeException` for a negative size, makes a new array of null when C#'s
  flow says the array may be null, and makes a new array and copies the first elements only when the length differs, so
  an array of the size stays the same object, as in .NET. A size that is not a name is read into a local first. A
  local passed as out or ref, as the out local of `TryGetValue`, is the one element of its array, which the output reads
  and writes as it reads the local. `Samples/LayoutCalls.cs` resizes the out local of `TryGetValue`, and its probe
  `LayoutCalls.Probe` gives .NET's result in every target.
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
.NET's results in every target. `Samples/StructArguments.cs` calls `BinarySearch` of a span of ints and of a span of
chars, and its probe `StructArguments.Probe` gives .NET's results in every target.
