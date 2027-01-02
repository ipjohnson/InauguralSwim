# Types, members and statements

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `sealed class`, `static class` | `export class` | `final class`, `abstract final class` | `final class` |
| `class`, `abstract class`, `interface` | as [Interfaces and inheritance](interfaces-and-inheritance.md) gives them | the same | the same |
| `ref struct`, `struct` | a class with `copy`, as [Records and structs](records-and-structs.md) gives it | the same | the same |
| `record`, `record struct`, `readonly struct` | a class with `equals` and `copy` | a class with `==`, `hashCode` and `copy` | a class with `equals`, `hashCode` and `copy` |
| `partial class` | one class | one class | one class |
| `enum E { A, B = 7 }` | a class of `static readonly` numbers | an `abstract final class` of `static const int` | a `final class` of `static final int` |
| a value of an enum type | `number` | `int` | `int` |
| several constructors | a method each: `new Foo().ofInt(1)` | a named constructor each: `Foo.ofInt(1)` | overloads: `new Foo(1)` |
| `Foo(Side side)` beside `Foo(int value)`, `new Foo(Side.North)` | `new Foo().ofSide(0)` | `Foo.ofSide(0)` | `Foo(int side, boolean $overload)`, `new Foo(0, false)` |
| `: this(1)` | `this.ofInt(1);`, the first statement | the called body is `initOfInt`, which both constructors call | `this(1);` |
| `new(1)`, target-typed | as `new Foo(1)` | as `Foo(1)` | as `new Foo(1)` |
| `var f = new Foo(1) { X = 2 };`, `return new() { X = 2 };`, `Use(new Foo { X = 2 })` | `let f = new Foo(1); f.x = 2;`, a local `t1_new` and `return t1_new;`, `let t1_new = new Foo(); t1_new.x = 2; use(t1_new);` | the same | the same |
| `int X { get; set; }`, `{ get; init; }`, `{ get; private set; }` | a field `x: number` | a field `int x` | a field `public int x` |
| `int X { get; }`, `string S { get; }` | `readonly x: number`, or `x: number` in a type with several constructors | `int x = 0`, `late final String s` | `public int x` |
| `Graph G { get; private set; } = null!;`, `private Foo _f = null!;` | `g!: Graph`, `private _f!: Foo` | `late Graph g`, `late Foo _f` | `public Graph g`, `private Foo _f` |
| a property with a getter and a setter with bodies | `get x()`, `set x(value)` | `get x`, `set x(int value)` | `x()`, `setX(int value)` |
| `f.X = 2` of such a property | `f.x = 2` | `f.x = 2` | `f.setX(2)` |
| `int this[string k] { get => ...; set => ...; }` | `getItem(k: string): number`, `setItem(k: string, value: number): void` | `int getItem(String k)`, `void setItem(String k, int value)` | `int getItem(String k)`, `void setItem(String k, int value)` |
| `c[k]`, `c[k] = v;`, `c[k] += v;`, `c[k]++;`, `c[i, j]` | `c.getItem(k)`, `c.setItem(k, v);`, `c.setItem(k, c.getItem(k) + v);`, the same with `1`, `c.getItem(i, j)` | the same | the same |
| `void M(int a, int b = 3)`, `M(1)`, `M(a: 1, b: 2)` | `m(1, 3)`, `m(1, 2)` | the same | the same |
| `ref int this[int i] { get { ...; return ref _items[i]; } }` | `getItem(i: number): number`, and `setItem(i: number, value: number): void`, the getter's body with `this._items[i] = value; return;` for each `return ref` | the same | the same |
| `c[^1]` of a type with `Count` or `Length` | `c.getItem(c.count - 1)` | the same | the same |
| `x = c[k] = v;` | `let t1_v = c; let t2_v = k; let t3_v = v; t1_v.setItem(t2_v, t3_v); x = t3_v;` | the same | the same |
| `ref var t = ref c[i];` of a struct that is not readonly, `t.Hits++` | `let t: HitTally = c.getItem(i);`, `t.Hits++` | the same | the same |
| `ref var n = ref a[i];` of an int, `n++` | `let n_a = a; let n_i = i;`, `n_a[n_i]++` | the same | the same |
| `M(b: F(), a: G())` | `let t1_arg = f(); let t2_arg = g(); m(t2_arg, t1_arg);` | the same | the same |
| `List<int> Sizes => field ??= Make();` | `private _sizes: number[] \| null = null;`, `get sizes() { return this._sizes = this._sizes ?? this.make(); }` | `List<int>? _sizes = null;`, the same | `private java.util.List<Integer> _sizes;`, `sizes() { return this._sizes = (this._sizes != null) ? this._sizes : this.make(); }` |
| `[InlineArray(8)] struct Eight { int _e; }`, a field `Eight e;`, `e[i]` | `e: Int32Array = new Int32Array(8)`, `e[i]` | `Int32List e = Int32List(8)`, `e[i]` | `int[] e = new int[8]`, `e[i]` |
| `int Sum(params int[] v)`, `Sum()`, `Sum(4)`, `Sum(1, 2)`, `Sum(given)` | `sum(emptyI32)`, `sum(new Int32Array([4]))`, `sum(new Int32Array([1, 2]))`, `sum(given)` | `sum(emptyI32)`, `sum(Int32List.fromList([4]))`, `sum(Int32List.fromList([1, 2]))`, `sum(given)` | `sum(ArrayEmpty.EMPTY_I32)`, `sum(new int[] {4})`, `sum(new int[] {1, 2})`, `sum(given)` |
| `Sizes(params ReadOnlySpan<Tag?> t)`, `Sizes(a, null)` | `sizes([a, null], 0, 2)` | `sizes(<Tag?>[a, null], 0, 2)` | `sizes(new Tag[] {a, null}, 0, 2)` |
| `Count(params IEnumerable<string> w)`, `Count("a", "b")` | `count(["a", "b"])` | `count(<String>["a", "b"])` | `count(new java.util.ArrayList<String>(java.util.Arrays.<String>asList("a", "b")))` |
| `bool TryGet(out int v)`, `TryGet(out var v)`, `v` | `v: (number)[]`, `let v: (number)[] = [0]; tryGet(v)`, `v[0]` | `Int32List v`, `Int32List(1)`, `v[0]` | `int[] v`, `new int[1]`, `v[0]` |
| `out Foo f`, `out _` | `f: (Foo \| null)[]`, `[null]` | `List<Foo?> f`, the same | `Foo[] f`, the same |
| `if (!d.TryGetValue(k, out var f)) return; var (w, h) = Size(f);` | `size(f[0]!)` | the same | `size(f[0])` |
| `out string s`, `out long n`, `out Extent e` of a readonly struct | `s: (string \| null)[]`, `n: (bigint)[]`, `e: (Extent \| null)[]` | `List<String?> s`, `List<int> n`, `List<Extent?> e` | `String[] s`, `long[] n`, `Extent[] e` |
| `out List<int> l`, `out int[] a`, `out T v` | `l: (number[] \| null)[]`, `a: (Int32Array \| null)[]`, `v: (T \| null)[]` | `List<List<int>?> l`, `List<Int32List?> a`, `List<T?> v` | `java.util.List<Integer>[] l`, `int[][] a`, `T[] v` |
| a new array of `out List<int> l` and of `out T v` | `[null]`, `[null]` | `List<List<int>?>.filled(1, null)`, `List<T?>.filled(1, null)` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, 1)` of the feature `generic_array`, `GenericArray.<T>of(Object.class, 1)` |
| `out Side? s` of an enum, `out bool? w`, `out Rect? r` of a struct | `s: (number \| null)[]`, `w: (boolean \| null)[]`, `r: (Rect \| null)[]`, each `[null]` | `List<int?> s`, `List<bool?> w`, `List<Rect?> r`, each `List<…>.filled(1, null)` | `Integer[] s`, `Boolean[] w`, `Rect[] r` |
| `bool TryGet(out ReadOnlySpan<char> v)`, `TryGet(out var v)`, `v.Length` | `v_a: (Uint16Array \| null)[], v_o: (number)[], v_n: (number)[]`, `tryGet(v_a, v_o, v_n)`, `v_n[0]`, with the array `v_a[0]!`, which is a `string` for a span over a string, as [Spans](spans.md#a-string-as-a-span) gives | `List<Uint16List?> v_a, Int32List v_o, Int32List v_n`, the same | `char[][] v_a, int[] v_o, int[] v_n`, the same, with the array `v_a[0]` |
| `void Bump(ref int at)`, `Bump(ref at)`, `at++` in `Bump` | `at: (number)[]`, `let at: (number)[] = [0]; at[0] = 0; bump(at)`, `at[0]++` | `Int32List at`, the same with `Int32List(1)` | `int[] at`, the same with `new int[1]` |
| `ref Foo f`, `ref string s` | `f: (Foo \| null)[]`, `s: (string \| null)[]` | `List<Foo?> f`, `List<String?> s` | `Foo[] f`, `String[] s` |
| `ref Spot s` of a struct that is not readonly | `s: Spot` | `Spot s` | `Spot s` |
| `in int v`, `in Extent e`, `ref readonly Spot s` | `v: number`, `e: Extent`, `s: Spot` | `int v`, `Extent e`, `Spot s` | `int v`, `Extent e`, `Spot s` |
| `slot.TryGet(out var n)` of an `out T` with `T` an int | `let n: (number)[] = [0]` | `List<int> n = List<int>.filled(1, 0)` | `Integer[] n = new Integer[1]`, read as `(int) n[0]` |
| `bool TryGet(out int v)` of `Lookup` whose every call takes a cell, `if (TryGet(out var v))` | `static TryGet$v: number = 0;`, `tryGet(): boolean` with `let v: number = 0;` and `Lookup.TryGet$v = v;` before each return, `let v: number = 0;`, `if (($t1 = Lookup.tryGet(), v = Lookup.TryGet$v, $t1))` | the array, as `TryGet(out int v)` above | the same |
| `void TwoSum(double a, double b, out double s, out double e)` of such a method, `TwoSum(a, b, out var s, out var e);` | `static readonly $doubles: Float64Array = new Float64Array(2);`, `Lookup.$doubles[0] = s;` and `Lookup.$doubles[1] = e;` before each return, `twoSum(a, b); s = Lookup.$doubles[0]; e = Lookup.$doubles[1];` | the array | the same |
| `void Bump(ref int at)` of such a method, `Bump(ref at);` | `bump(at: number): void`, `bump(at); at = Lookup.Bump$at;` | the array | the same |
| `d.TryGetValue(k, out var v)` of a local that takes a cell, `d.TryGetValue(k, out _)` | `($t1 = dictionaryTryGetValue(d, k, (dictionaryValueCell as (number)[]), 0), v = (dictionaryValueCell as (number)[])[0], $t1)`, `dictionaryTryGetValue(d, k, (dictionaryValueCell as (number)[]), 0)` | `dictionaryTryGetValue(d, k, v, 0)` | the same |
| `Scale(int)`, `Scale(double)` | `scaleInt`, `scaleDouble` | the same | overloads: `scale` |
| `Pick(int)`, `Pick(Side)` | `pickInt`, `pickSide` | the same | the same, because both take an `int` |
| `Outer.Inner`, a nested type | `OuterInner`, a file of its own | the same | the same |
| `Foo?`, `string?` | `Foo \| null` | `Foo?` | `Foo` |
| `null`, `x == null`, `x is null`, `x is not null` | `null`, `x === null`, `x !== null` | `x == null`, `x != null` | `x == null`, `x != null` |
| a reference C# knows is not null | `x!` | `x!` | `x` |
| `Foo[]`, `new Foo[n]` | `(Foo \| null)[]`, `new Array<Foo \| null>(n).fill(null)` | `List<Foo?>`, `List<Foo?>.filled(n, null)` | `Foo[]`, `new Foo[n]` |
| `long[]`, `new long[n]`, `long[] a = [1, x];` | `BigInt64Array`, `new BigInt64Array(n)`, `new BigInt64Array([1n, x])` | `List<int>`, `List<int>.filled(n, 0)`, `List<int>.of([1, x], growable: false)` | `long[]`, `new long[n]`, `new long[] {1L, x}` |
| `int[] a = [1, x];`, `new[] { 1, x }` | `new Int32Array([1, x])` | `Int32List.fromList([1, x])` | `new int[] {1, x}` |
| `int[] a = [];`, `long[] a = [];` | `emptyI32`, `emptyI64` of the feature `array_empty` | the same | `ArrayEmpty.EMPTY_I32`, `ArrayEmpty.EMPTY_I64` |
| `bool[] a = [];`, `Foo[] a = [];` | `[]` | `List<bool>.of([], growable: false)`, `<Foo?>[]` | `new boolean[] {}`, `new Foo[] {}` |
| `new int[0]`, `new int[] { }` | `new Int32Array(0)`, `new Int32Array([])` | `Int32List(0)`, `Int32List.fromList([])` | `new int[0]`, `new int[] {}` |
| `Foo[] a = [f, g];` | `[f, g]` | `<Foo?>[f, g]` | `new Foo[] {f, g}` |
| `a == b`, `a != b` of strings | `a === b`, `a !== b` | `a == b`, `a != b` | `java.util.Objects.equals(a, b)` and its negation |
| `a & b`, `a \| b`, `a ^ b` of bools | `a ? b : (b && false)`, `a ? (b \|\| true) : b`, `a !== b`, and `a && b`, `a \|\| b` of a `b` that may be skipped | `a & b`, `a \| b`, `a ^ b` | `a & b`, `a \| b`, `a ^ b` |
| `a &= b`, `a \|= b`, `a ^= b` of bools | `a = a ? b : (b && false)`, `a = a ? (b \|\| true) : b`, `a = a !== b` | `a &= b`, `a \|= b`, `a ^= b` | `a &= b`, `a \|= b`, `a ^= b` |
| `delegate` | a function type | a `typedef` | a functional interface |
| a static method as a delegate | `Owner.method`, or `Owner$method` of a method that is [a function](units.md) | `Owner.method` | `Owner::method` |
| an instance method as a delegate, `x.M` | `x.m.bind(x)` | `x.m` | `x::m` |
| a local function or a static method with a binding as a delegate, `l.Sort(ByLength)`, `l.Sort(string.CompareOrdinal)` | `(t1_v: string, t2_v: string): number => byLength(t1_v, t2_v)` | `(String t1_v, String t2_v) => byLength(t1_v, t2_v)` | `(String t1_v, String t2_v) -> Owner.member_byLength(t1_v, t2_v)` |
| a lambda | an arrow function | a function literal | a lambda |
| a local function | an arrow function in a constant | a local function | a private method of the class |
| `switch` | an `if` chain | an `if` chain | an `if` chain |
| a switch expression | conditionals | conditionals | conditionals |
| `_ = Take(x);`, `_ = box.Size;` of an auto-property, `_ = f ? A() : B();` | `take(x);`, `box.size;`, `if (f) { a(); } else { b(); }` | the same | `take(x);`, `int t1_discard = box.size;`, the same `if` |
| a getter with a body | `get name()` | `get name` | `name()` |
| `virtual int Size { get; }`, `string Text { get => field ??= Make(); private set; }` | `private _size: number = 0;`, `get size()`; `private _text: string \| null = null;`, `get text()`, `set text(value)` | `int _size = 0;`, `int get size`; `String? _text = null;`, `String get text`, `set text(String value)` | `private int _size;`, `size()`; `private String _text;`, `text()`, `setText(String value)` |
| a method `Name` | `name` | `name` | `name` |
| a method or a property whose camel case name Java or Dart reserves, such as `Throws` or `Return` | `throws_` | `throws_` | `throws_` |
| a local or a parameter whose name a target reserves, such as `function`, or a keyword of C#, such as `@class` | `function_`, `class_` | the same | the same |
| a static method named as an instance member of Dart's `Object`, such as `static string ToString(int value)` | `toString` | `toString_` | `toString` |
| a method or a property whose camel case name is `bool` or `num`, a type of Dart, or a function the runtime brings into a Dart library, such as `Bool` or `Chars` | `bool_`, `chars_` | the same | the same |
| an auto-property `Constructor`, whose camel case name TypeScript reserves in a class | `constructor_` | the same | the same |
| a field named as a type of the sources that is not nested, such as `const string Shape = "s";` beside a class `Shape` | `Shape_` | `Shape_` | `Shape_` |
| a lambda with two discards, `(_, value, _) => value` | `(__, value, __2) => value` | `(_, value, _2) => value` | `(_ignored1, value, _ignored2) -> value` |
| a parameter of a struct of the sources with the default `default`, left out of a call | `new Token()` | `Token()` | `new Token()` |
| `private readonly string? _owner;` that an `init` accessor assigns | `private _owner: string \| null = null;` | `String? _owner = null;` | `private String _owner = null;` |
| `private Token _last;` of a readonly struct, without an initializer | `private _last: Token = new Token();` | `Token _last = Token();` | `private Token _last = new Token();` |
| `[TargetName("other")]` on a type or a member | `other` | `other` | `other` |
| `throw`, `try`, `catch`, `finally`, `using` | as [Exceptions](exceptions.md) gives them | the same | the same |
| `object.ReferenceEquals(a, b)` | `a === b` | `identical(a, b)` | `a == b` |
| `object`, `object?`, `List<object>` | `unknown` | `Object`, `Object?`, `List<Object>` | `Object`, `java.util.ArrayList<Object>` |
| `o is string`, `o is bool`, `o is double` | `typeof o === "string"`, `"boolean"`, `"number"` | `o is String`, `o is bool`, `o is double` | `o instanceof String`, `Boolean`, `Double` |
| `o is Foo`, `o as Foo`, `(Foo)o`, `case Foo f:` | `o instanceof Foo`, `o instanceof Foo ? o : null`, `o as Foo`, as of a class | `o is Foo` and so on | `o instanceof Foo` and so on |
| `(string)o`, `(double)o`, `o is double d`, `o as string` | `o as string`, `o as number`, `typeof o === "number"` with `d` read as `o as number`, `typeof o === "string" ? o as string \| null : null` | `o as String` and so on | `(String) o`, `(double) o` and so on |
| `object.Equals(a, b)` of a class that overrides `Equals(object)` | `a === b \|\| a !== null && b !== null && a!.equals(b)` | `identical(a, b) \|\| ...` | `a == b \|\| ...` |
| `object.Equals(a, b)` of a sealed class that keeps object's `Equals` | `a === b` | `identical(a, b)` | `a == b` |
| `(Node)MemberwiseClone()` in a sealed class | `this.copy()`, the member a struct has | the same | the same |
| `RuntimeHelpers.GetHashCode(a)` | `identityHash(a)` of the feature `identity_hash` | `identityHashCode(a)` | `System.identityHashCode(a)` |
| `LazyInitializer.EnsureInitialized(ref _x, () => Make())` | `(this._x = this._x ?? this.make())` | the same | `(this._x = (this._x != null) ? this._x : this.make())` |
| `Enum.GetValues<Tone>()` of an enum of the sources | `new Int32Array([1, 5, 9])` | `Int32List.fromList([1, 5, 9])` | `new int[] {1, 5, 9}` |

- **`&`, `|` and `^` of bools evaluate both sides, the left first, and give a bool**, and so do `&=`, `|=` and `^=`.
  Dart and Java have them. TypeScript's give a number, and tsc refuses them on bools, so `BoolOperatorsAsLogical`
  writes them with `&&`, `||`, `!==` and a conditional, which evaluates `b` once on either branch. A `b` that may be
  skipped does nothing but give its value and cannot throw: a local, a parameter, a constant, a field of `this`, a
  static field, or `!`, a comparison or another operator of those other than `/` and `%`. A compound assignment is
  written in full, so its target is read twice. When `ts` is a target, a target whose object or index is not a local, a
  parameter, `this`, a field, a constant or an element of an array at those, as a local that an `out` argument or a
  lambda makes an array of one element is, such as `Make().Done |= b` or `a[Next()] &= b`, is refused with the rule
  `expression`. A compound assignment of a property with a setter is refused for Java as
  [Types, members and statements](types-members-and-statements.md) gives it, and an element of a list as
  [Lists](lists.md) gives it.
- **`object.ReferenceEquals` compares objects of classes, interfaces, delegates and arrays**, and null. Dart writes
  `identical`, because its `==` of a record compares the fields. A string, a value and a type parameter are refused with
  the rule `call`, because no target keeps the identity of a string or a value as .NET does.
- **An `object` holds a reference, a string, a double or a bool**, which TypeScript holds as `unknown` and Dart and
  Java as `Object`, and it is a local, a parameter, a field, an out value, and an element of a list, a tuple and a
  dictionary. A value of another type converted to `object`, as an int, a long, a char, an enum or a struct, is refused
  with the rule `object`, because TypeScript holds every number as one, so the test `o is double` is `typeof o ===
  "number"` only while an object holds no other number, and because a struct converts by a copy the output does not
  make. A value of a type parameter is held when its constraints make it a reference type, as `where T : class` or a
  class, and is refused with the rule `object` otherwise, because it may be an int. An int in an interpolated string, in a string's `+` or in `string.Concat` converts to `object` in C# and is not refused for it.
- **An object is tested for a string, a bool, a double, or a class or an interface of the sources** by `is`, `as`, a
  cast, a type pattern and a switch on it, and a declaration pattern's local of a string, a bool or a double is read as
  the cast of the object, so the object is a local or a parameter that does not change, as for any pattern's local of
  a value. A test of a generic type, as `o is List<object>`, of a type parameter, of a struct and of another number is
  refused with the rule `expression`, because Java and TypeScript erase a type argument and an object holds no other
  value. The refusal says what to write instead: a class of the sources that holds the generic value, a class of the
  sources or a delegate in place of the type parameter, and a double in place of another number. A cast is checked in
  Dart and Java and not in TypeScript, as of a class.
- **`==` and `!=` of an object compare it with null.** Another comparison is refused with the rule `expression`,
  because C# compares the references where Dart's `==` calls an override of `Equals` and TypeScript's `===` compares
  numbers and strings by value. `object.Equals(a, b)` of two objects of one class of the sources that overrides
  `Equals(object)` is .NET's: the same object, or neither null and equal by the override. Its arguments are written
  twice, so they have no side effect, or the rule `expression` refuses it. Of two objects of one sealed class of the
  sources that keeps object's `Equals`, it is whether they are the same object, which object's `Equals` gives. Of a
  class that a class may extend it is refused with the rule `call`, because an override there would compare them. `Equals`, `ToString`, `GetHashCode` and
  `GetType` of an object are refused with the rule `call`. The sample `Objects.Probe` holds an object.
- **`MemberwiseClone()` is the member `copy`** that the output gives a struct that is not readonly, as
  [Records and structs](records-and-structs.md) gives it, in a sealed class of the sources that extends no class: each
  field is copied, a field of such a struct by its own copy, and a field of a reference shares it, as .NET's shallow
  copy does. TypeScript assigns the fields to a new object of the class's prototype, Java clones the object, which
  implements `Cloneable`, and Dart's copy is a constructor that assigns them. Dart's runs no initializer, so a
  readonly field or a property without a setter whose initializer is not a constant or a parameter of the primary
  constructor is refused with the rule `member`, and so is a member named as `copy`. A class that another derives from
  or that extends another is refused with the rule `call`. **The cost** is the copy, as .NET's. The sample
  `Objects.Probe` clones one.
- **`RuntimeHelpers.GetHashCode` hashes the identity of an object** of a class, an interface, a delegate, an array or a
  list, and is the same for each call on one object. The hash is the target's, as .NET's differs from run to run.
  TypeScript has none of its own, so the feature `identity_hash` gives each object the next number on its first call
  and keeps it in a `WeakMap`. Dart's hash of null is its own, where .NET's and the others' is 0. A string, `object`, a
  value and a type parameter are refused with the rule `call`, as for `object.ReferenceEquals`. **The cost** in
  TypeScript is a lookup in the `WeakMap`, and an entry for each object hashed.
- **`LazyInitializer.EnsureInitialized(ref x, factory)` is `x = x ?? factory()`**, which gives `x`. A lambda without
  parameters whose body is an expression is that expression, so it runs only when `x` is null. The subset has no
  threads, so the value is made once, as .NET makes it when one thread reads `x`. The target is read and written, so it
  has no side effect, and a factory that is a lambda with a block body is refused, with the rule `call`. It costs what
  `??` costs.
- **`Enum.GetValues<T>()` of an enum of the sources is a new array of its values**, in the order of the values as
  unsigned numbers, as .NET gives them, with a value of two names twice. It costs the array, as in .NET.
- **A `ref struct` is one object in the output**, where .NET has none. It is a struct that is not readonly, which the
  output copies where C# copies it, as [Records and structs](records-and-structs.md) gives. Pass it by `ref` to copy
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
  that is an array of one element is `Ref` and its type's, such as `RefInt`. The name of a generic type leaves out its
  type arguments, as `List`, unless two overloads or two constructors of a type would then have one name, as
  `Count(List<int>)` and `Count(List<string>)`, which are `countListInt` and `countListString`. When `ts` or `dart` is
  a target, the name of an overload is not another member's in the output, a method's or a field's, an auto-property's
  included, and the rule `overload` refuses it. Java keeps C#'s
  overloads, but names those whose parameters are the same types in the output, as `(int)` and `(Side)` are, `(int)` and
  `(uint)`, `(int[])` and `(out int)`, and `(List<int>)` and `(List<string>)`. Each of them takes the name TypeScript
  gives it, and an overload whose types are its own keeps the method's name. So a second overload of the same types
  renames the first in Java, and [Interfaces and inheritance](interfaces-and-inheritance.md) gives the names in a
  hierarchy. When `java` is a target, the rule `overload` refuses such a name where another method has it with the same
  types. Java picks among the overloads as C# does for the types of the subset, because the output writes C#'s
  conversion of an int to a double. A name costs nothing.
  `tests/InauguralSwim.Tests/Samples/ErasedOverloads.cs` overloads methods by two enums, two lists, an int and a uint,
  an array and an `out int`, and in a derived class, and passes one as a delegate, as SplashTheMusical's `FigureSyntax`
  and `GanttWriter` overload theirs. Its probes `ErasedOverloads.ProbeEnums`, `ProbeLists`, `ProbeNumbers`,
  `ProbeTypeArguments`, `ProbeMethodGroup` and `ProbeDerived` give .NET's results in every target.
- **A type with several constructors is made by name** in TypeScript and Dart, which have one constructor each. The name
  is `of` and the name of each parameter's type, such as `ofIntArrayInt` for `(int[] items, int count)`. TypeScript
  makes the object with its field initializers, then calls the constructor's method, which returns `this`, so a field
  that is `readonly` in C# is not in TypeScript. Java keeps C#'s overloads. A constructor whose parameters are the
  types of an earlier constructor's in the output, as `(Side)` is of `(int)` where an enum is an int, takes a last
  parameter `boolean $overload`, and each `new`, `this(...)` and `super(...)` of it passes `false`. A constructor
  whose types with that parameter are still another's takes `$overload2` too, and so on, until its types are its own.
  C# has no identifier with a `$`, so the parameter's name is no other. It costs Java one argument per call. When
  `ts` or `dart` is a target, a constructor's name is not a method's or a field's, an auto-property's included.
  [Interfaces and inheritance](interfaces-and-inheritance.md) gives the names in a class that extends another.
  `tests/InauguralSwim.Tests/Samples/Scalars.cs` holds private constructors of two enums, one of byte, and of other
  types, as SplashTheMusical's `TomlValue` has. They chain with `: this(...)`, into and out of a constructor that
  takes `$overload`, one takes `$overload2`, and static methods call them. A derived class calls each of two
  constructors of its base that take the same types in Java. The probes `Scalar.Probe` and `ScalarLeaf.Probe` give
  .NET's results in every target.
- **A constructor may call another with `: this(...)`**, whose arguments the output evaluates first, as C# does.
  Java writes `this(...)`, and TypeScript calls the other constructor's method. A Dart constructor cannot run another's
  body, so the body of a constructor that another calls is a method, `init` and the constructor's name, such as
  `initOfStringInt`, which both constructors call. That costs Dart one call per object. The object is made once and
  its field initializers run once in every target, as in C#. When `dart` is a target, that method's name is not
  another member's in the output, a method's or a field's. A constructor that calls its base's with arguments or by its
  name, or that gives an exception its message, stays a constructor in Dart, and one that calls it is a redirecting
  constructor, `Foo.ofInt(int a) : this.ofList([a]);`, which has no statement of its own. When `dart` is a target, such
  a constructor with statements after `: this(...)` is refused with the rule `overload`. A static constructor is refused, and
  [Interfaces and inheritance](interfaces-and-inheritance.md) gives `: base(...)`.
- **An auto-property is a field** in every target, named in camel case as a getter is, so `Balance` is `balance`. A
  property with `get` only is `readonly` where a readonly field is. One with `set` or `init` is a field that any code
  may write, because C# has checked who writes it. A static auto-property with a setter is global mutable state and is
  refused with the rule `static-state`. The field's name is not another member's in the output, as a field `balance`
  beside `Balance` would be, and the rule `member` refuses it. It costs nothing.
- **A readonly field or a property with `get` only that has no initializer holds C#'s default** until a constructor
  assigns it, and a constructor may leave it unassigned. Dart writes one whose type has a default, a number, a `bool` or
  a nullable type, as a field with that default, `int x = 0`, because a `late final` field throws when it is read
  unassigned. It writes one of another type `late final`, which C#'s nullable analysis has checked is assigned.
  `UnassignedFields.Probe` gives .NET's result in every target.
- **An instance field or property initialized with `null!` has no initializer**, because C# holds that it is set
  before it is read. TypeScript writes a definite assignment, `g!: Graph`, Dart writes `late Graph g`, and Java a field
  without a value. A read before the field is set gives `undefined` in TypeScript and throws `LateInitializationError`
  in Dart where .NET gives null. A property whose getter tests `field` with `??` or `??=` holds null until it is set,
  as one without an initializer does. A static field keeps its initializer. `ForgivenNulls.Probe` gives .NET's result
  in every target.
- **A property is a private field with a getter and a setter over it** when a call through its base or its interface
  reaches it, or when it is not an auto-property and one of its accessors reads `field` or has no body. So a virtual or
  overriding auto-property, one that implements an interface's property, `{ get => field ??= Make(); private set; }`
  and `{ get; init => field = Check(value); }` are each a getter, and a setter when the property has `set` or `init`,
  which Java calls as the interface's or the base's methods. An accessor without a body reads or writes the field,
  `field` is the field, and the property's initializer is the field's. The field is the property's name in camel case
  after an underscore, `_size`, and the number of the overridden properties that have such fields, `_size1`, so an
  override's is not its base's. It is not another member's name in the output, of the type or of a base, and a derived
  type's field does not take it, which the rule `member` refuses. A constructor's assignment to such a property
  without a setter writes the field, as C# writes it. The field of a property of a reference type without an
  initializer whose accessor tests `field` with `??` or `??=` may be null, as C# holds it. **The cost** is a call of the
  getter or the setter where .NET's JIT inlines an auto-property's, and a JIT may inline it too. It was not measured.
- **A property with a setter has a body in both accessors**, or is a field with a getter and a setter as the item
  before says. TypeScript and Dart write an accessor pair, and an
  assignment, a compound assignment and `++` of the property are written as C# has them. Java has no properties, so
  the setter is the method `set` and the property's name. An assignment to the property is then a statement of its own
  or a part of a `for` statement's header, because the method gives no value. When `java` is a target, a compound
  assignment or `++` of such a property, an assignment whose value is read, and a method whose name is the setter's
  are refused with the rule `property`. A getter and a setter are one call each, as in .NET.
- **An indexer is two methods**, `getItem` of its indexes and, when it has a `set` accessor, `setItem` of its indexes
  and the value, in every target, since TypeScript and Java have no indexer of their own. An element of it is a call of
  the one, and an assignment to it a call of the other. A compound assignment and a step call both, so the object and
  the indexes have no side effect. Each accessor has a body. An indexer of a struct that is not readonly is called on a
  copy where C# copies the struct, as its other members are, unless its getter is readonly. An indexer that gives a span
  has no setter, and returns the span as [a span that a method returns](spans.md#a-span-that-a-method-returns) gives. An
  abstract, virtual or override indexer, one that takes a span or a ref, and one that gives a span and has a setter are
  refused with the rule `member`, and an element of one with a range with the rule `expression`. `c[k] ??= v;` as a
  statement is `if (c.getItem(k) == null)` around `c.setItem(k, v)`, so the object and the index have no side effect
  and `v` is evaluated only when the element is null, as in C#. `??=` of an element whose value is read is refused
  with the rule `expression`.
- **`c[^n]` of an indexer of one int is `c[c.Count - n]`**, of the property `Count` or `Length` of an int of the
  sources, as C# reads it. The object is written twice, so it has no side effect, or the rule `expression` refuses it.
- **An assignment to an indexer whose value is read**, as `x = c[k] = v`, reads the object, each index and the value
  into a local `t1_v` before its statement, in C#'s order, calls `setItem` there, and gives the local of the value, a
  copy of it when it is a struct that is not readonly. What the statement evaluates before the assignment has no side
  effect, or the rule `expression` refuses it, because the method of the setter gives no value.
- **An indexer that gives a ref, as `ref T this[int i] => ref _items[i];`, has no setter.** Its `getItem` returns the
  element itself, which is the element's object when it is a struct that is not readonly, so a change of a member of
  it, `c[i].Hits++`, changes the element, as C#'s ref does. A read that C# copies, as `var t = c[i];`, copies it. One
  that gives a `ref readonly` of such a struct, which C# copies before it calls a member, is refused with the rule
  `member`. One that does not give a `ref readonly` has the method `setItem` too, whose body is the getter's in which
  each `return ref e;` is `e = value; return;`, so an assignment, a step and a compound assignment of its element call `setItem` after the
  getter's checks, as for an indexer with a setter. The value is evaluated before those checks run, where C# runs them
  first, which only an index that throws can tell. An element passed by `ref`, `out` or `in` is refused with the rule
  `expression`, and a type with another member named `getItem` or `setItem` in the output, or an indexer with a
  parameter named `value`, with the rule `member`. A native type's indexer is refused with the rule `native`. It costs a
  call, as .NET's indexer is.
- **A ref local, `ref var x = ref e;`**, of a struct that is not readonly holds the object of `e` itself, so a change of
  a member of `x` changes `e`. An assignment of `x` whole is refused with the rule `struct-copy`, and so is a whole
  assignment, in the block of `x` after it, of what `x` refers to: of the same variable, or of an element of the same
  collection at any index, because `x` would keep the old object, where C#'s ref sees the new value. A ref local of another
  type is an element of an array or a list at an index from the start: the collection and the index are read into the
  locals `x_a` and `x_i` where C# takes the ref, and each read and assignment of `x` is of the element `x_a[x_i]`. Any
  other ref local is refused with the rule `expression`. It costs nothing.
- **A struct of `[InlineArray(n)]` of one field of a number, a bool or a char is an array of `n` elements**, which a
  field or a local of it holds from where it is made, as the struct's zero. `e[i]` is the element. A copy of it whole,
  as `var copy = e;` or an argument, is refused with the rule `struct-copy`, because the output would share the array,
  where C# copies its elements. So is a copy of a struct that holds one, in a field of its own or of a struct it holds,
  and such a field of a record or a readonly struct, which is compared and copied by its fields.
  It costs nothing.
  `tests/InauguralSwim.Tests/Samples/RefElements.cs` assigns, steps and reads from the end the elements of indexers that
  give a ref, of ints and of a struct, takes ref locals of them and of an array's element, and reads and writes an
  inline array and arrays of two dimensions, logging the order of an assignment's parts. Its probes
  `RefElements.ProbeAssigned`, `ProbeStructElements`, `ProbeRefLocals`, `ProbeInlineArray` and `ProbeTwoDimensions` give
  .NET's results in every target. `tests/InauguralSwim.Tests/Samples/ExpressionForms.cs` reads `default` of tuples,
  `>>>`, `field`, locals and parameters named by keywords of C#, a static `ToString`, a void `?.` member, StringBuilder
  and ArgumentException made with a value, and logs the order of the objects of `?.` and `as`, an indexer's assignment
  whose value is read and named arguments out of order. Its probes `ExpressionForms.ProbeDefaults`,
  `ProbeUnsignedShifts`, `ProbeFieldKeyword`, `ProbeKeywordNames`, `ProbeStaticObjectNames`, `ProbeVoidConditional`,
  `ProbeMade`, `ProbeOrder` and `ProbeOrderValues` give .NET's results in every target. `Samples/ElementWrites.cs` writes
  compound assignments of elements of lists at an `out` local, at a local that a lambda changes and at `^1`, with
  expressions assigned to `runs[^1]`, `??=` of an indexer of the sources and static readonly arrays made with a spread, and its
  probes `ElementWrites.ProbeHeldIndexes`, `ProbeFromEnd`, `ProbeWith`, `ProbeIndexerCoalesce` and
  `ProbeSpreadFields` give .NET's results in every target.
- **An object initializer sets members after the constructor runs**, as C# does. The output makes the object into a
  local, then assigns each member with `=` in order, as statements. An assignment, a return and any other expression
  take a local of their own, `t1_new`, made before the statement, which then reads the local. C# evaluates an
  assignment's target before the object, and the output makes the object first, so the target is a place no code can
  move: a local, a parameter, a field or a property of `this` or of a type, or an element of a local or a parameter at
  a local, a parameter or a constant that the object's creation does not assign, as `items[i]`. An element of a local
  or a parameter at a constant from its end, as `items[^1]`, is such a place where the object is a with expression
  that calls nothing, as `items[^1] = last with { Length = text.Length - last.Start }`, because then nothing changes
  the count that gives the place. Another target, as `items[Next()]` or `box.Inner`, is refused with the rule
  `initializer`. Inside another expression, the statement
  evaluates the object once and nothing with a side effect before it, as a binding's values held in locals do in
  [escape-hatches.md](../escape-hatches.md#each-value-once-and-in-cs-order). An object on the right of `&&` or `||` is
  made inside the `if` that writes the operator as statements, as that section gives. An object on the right of `??`,
  after a call in the same expression, or in a loop's condition is refused with that rule. An element of a collection
  expression or of a collection initializer is such an object when the elements before it have no side effect. A
  nested object initializer is refused with it too. An object with an initializer or a with expression that is a value
  of another object's initializer, as `Make() with { RoughCall = new Rough { Roughness = 0.2 } }`, is made after the
  other object and the members before it, as C# makes it, and an object before it in the statement, as the first of
  `Group(a with { X = 1 }, b with { X = 2 })`, is made into its own local before it, so neither counts as a side effect.
  A struct of a feature that replaces one of .NET, made of constants, as `new JsonReaderOptions { MaxDepth = 64 }`, is
  the same wherever it is made, so it is made before the statement after any call, as in
  `new Utf8JsonReader(Bytes(text), new JsonReaderOptions { MaxDepth = 64 })`. A static field's value that reads values
  into locals, as `new Dictionary<string, string> { ["a"] = "b" }.ToFrozenDictionary()`, is what a private static
  method of the type, `MakeColors` of a field `Colors`, returns after it makes them, and the field calls it. It costs
  nothing, and the static field's method costs a call when the field is made.
- **A conditional whose branch is an object with an initializer or a with expression** is a local declared before the
  statement, `Waypoint t1_c;`, which an `if` assigns from the branch C# takes, and which the statement then reads. The
  branch's object is made inside the `if`. It is lowered where an object with an initializer is read into a local
  before its statement, and refused with the rule `initializer` elsewhere.
- **`new(...)` takes its type from C#**, and is written as `new Foo(...)` is. An object of a class of the sources is
  made in any expression, an argument, a member's target and an instance field's initializer included, and so is a
  static field's, which TypeScript makes on its first read when it names another type of its unit, as
  [Units](units.md) gives.
- **A named argument is written in the order of the parameters**, because the output has no names. A named argument
  may skip an optional parameter. The value of each optional parameter that a call leaves out is written as a literal,
  as C# compiles it. A default is a constant: a number, a char, a bool, a string or null. When names put the arguments
  out of the parameters' order, each argument that is not a constant is read into a local `t1_arg` before the
  statement, in C#'s order, and the call passes the locals in the parameters' order. What the statement evaluates
  before the call has no side effect, and each such argument is passed by value, not to a `params`, span, `ref`, `out`
  or `in` parameter, or the rule `call` refuses it. It costs nothing, or a local of each argument out of order.
- **A `params` parameter is the collection of its type**: an array, a span, or `List<T>`, `IList<T>`,
  `IReadOnlyList<T>`, `IEnumerable<T>` or `ImmutableArray<T>`, which is a list. A call that passes its elements, none,
  one or many, makes the collection at the call site with them, as the collection expression of them does, and
  evaluates them in C#'s order. A call that passes one value of the parameter's type passes it whole. A `params`
  parameter of another type, as `HashSet<T>`, is refused with the rule `member`. A call that passes the elements of an
  array of a type parameter whose type argument is an int, a long, a double, a char or a bool is refused with the rule
  `call`, because Java and TypeScript hold the array of a type parameter as an array of objects, which `int[]` and
  `Int32Array` are not. **The cost** is the new collection of each such call, which C# makes too. A call that passes no
  element to an array of numbers or chars makes none, because it passes the shared empty array, as `[]` is.
  `tests/InauguralSwim.Tests/Samples/ParamsCalls.cs` calls params arrays, spans and lists of a method, a constructor, a
  primary constructor and a local function with no element, one, many, the collection and a collection expression, and
  the probe `ParamsCalls.Probe` gives .NET's results in every target.
- **An out parameter is an array of one element**, which the callee writes and the caller reads at index 0. A local that
  a method passes as `out` is that array for its whole life, and `out var v` declares it before the statement that holds
  it: before a loop, for a loop's condition, and at the start of a lambda whose body is an expression. `out _` passes a
  new array. The value is of any type the subset lowers. A nullable value and a span are in the arrays the bullets below
  give, and a tuple in an array of its object, as [Tuples](tuples.md) gives. An int, a long, a double, a char, a bool, a
  string and an object of a class, an interface or a struct of the sources that is not generic are in the array of their
  type. Any other value, as a uint, a list, a dictionary, a set, an array, a delegate, a generic class or a type
  parameter, is in an array of its type, as an array of arrays holds its arrays. A uint is in a `number[]`, a
  `List<int>` and an `Integer[]`, because it has no array of its own. Java makes no array of a generic type, so it makes
  such an array with `GenericArray.of` of the feature `generic_array`, whose unchecked cast is inside the runtime. A
  struct that is not readonly is out only when it has a zero, as an array of it does. The array of a reference holds
  null until it is written, so a read of the local is `v[0]!` in TypeScript and Dart where C#'s flow state gives the
  local not null, as after a `TryGetValue` that found the key. In the right side of a deconstruction, as
  `var (w, h) = Size(v)`, the flow state is read as [Tuples](tuples.md) gives.
- **An out nullable value, nullable struct and nullable tuple are in an array of their type**, as a type parameter's
  value is. A nullable value, a nullable enum, a nullable struct and a nullable tuple hold null until they are written:
  `(number | null)[]`, `List<int?>`, and `Integer[]`, `Boolean[]` or `Double[]` in Java, which reads the box as a
  nullable value. A nullable struct is the struct's object or null and a nullable tuple the tuple's object or null, as
  [Nullable values](nullable-values.md) gives, and a struct that is not readonly is copied where C# copies it into the
  array. **The cost** is Java's box of each value written, as for a nullable value.
- **An out or ref span is three arrays of one element**, `v_a`, `v_o` and `v_n`, which hold the span's array, offset
  and length, as a span is three values. A method's out or ref span parameter is the three, a span local passed as out
  or by ref is the three for its whole life, and `out var v` and `out _` declare or make the three as they do one array.
  A ref span's caller writes the three before the call, as a span local's assignment does, and reads what the callee
  wrote after it, as `Block(ref css)` that takes a block off the front of `css`. An out or ref span parameter passes its
  three on by `ref` or as `out`. A span parameter passed by value that its method passes on by `ref` or as `out` comes
  in as three values named with `_v`, as `css_v_a`, which the method copies into its three arrays before its first
  statement. An out or ref argument of a span is a local, a span parameter of a method or a discard. A span field, an
  element and such a parameter of a lambda, a local function or a constructor are refused with the rule `out`. Each read of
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
  of a span is the three arrays of an out span, as the bullet above gives. **The cost** is that of an out parameter:
  one array of one element each time such a local is declared, and three of a span.
- **An out or ref argument of a field, an element of an array or a span, or a parameter passed by value is copied in and
  out.** No array of one element holds such a place for its whole life, so the output reads the object and the index
  that name it into locals, copies the place into a new array of one element, and runs the call before its statement in
  a `try` whose `finally` writes the element back to the place. So the place holds what the callee wrote when the call
  returns, and when it throws. The call's value is read into a local that the statement reads, and a void call is its
  statement. `Swap(ref _count, ref marks[i]);` is `let t1_r = new Int32Array(1); t1_r[0] = this._count; let t2_r = ...;
  try { swap(t1_r, t2_r); } finally { this._count = t1_r[0]; marks[i] = t2_r[0]; }` in TypeScript, and the same in Dart
  and Java. An out argument is copied in too, so a callee that throws before it writes the parameter leaves the place as
  it was, as C# does. **What differs from .NET:** .NET's callee works on the place itself, so a callee that reads or
  writes the place another way during the call, as through the field of `this`, sees it change when it writes the
  parameter, and the output's does not. The call is read before its statement only where that keeps C#'s order, as a
  call with a binding is, and its object and its other arguments have no side effect, or are lambdas. The right of `&&`
  and `||` and a branch of a conditional are read in an `if` of their own before the statement, so `count ==
  numbers.Length || !TryNumber(text, out numbers[count])` reads the call only when C# does. An operand of an operator
  that evaluates both operands, as `&`, may be such a call too, as `Read(a, out n[0]) & Read(b, out n[1])`, because it
  is read before the statement in its turn. Otherwise, as in a loop's condition, it is refused with the rule `out`.
  **The cost** is an array of one element per such argument at each call. An out or ref argument of anything else is
  refused with the rule `out`.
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
  parameter passed by value or a discard**, and `out var` in a field's initializer or a constructor's `: this(...)` is
  refused. **The cost** is one array of one element each time such a local is declared and for each discard, where
  .NET passes a reference, except where TypeScript passes a scratch cell, as the next bullet gives. Dart's AOT compiler
  removes the array of a callee it inlines, and Java's C2 removes it by escape analysis when it inlines the callee, as
  the measures of ipjohnson/InauguralSwim#191 found.
- **In TypeScript an out or ref argument of a local passes through a static scratch cell**, where Dart and Java keep the
  array of one element: the profile's capability `OutCells` selects the pass `OutsAsCells`. The callee takes nothing
  for an out parameter and the value for a ref one, works in a local of the parameter's name, and writes the cell right
  before each return, after it evaluates the value it returns. The caller reads the cell into its local right after the
  call, before anything else runs. A call that is a statement or a local's value is followed by the reads, and a call
  inside an expression is a comma expression, `($t1 = call, v = cell, $t1)`. A double's cell is a slot of the class's
  static `Float64Array` `$doubles`, because V8 boxes a double written to a field, and any other value's is the class's
  static field `Method$parameter`. A recursive call writes the cell, and its caller reads it before it writes the cell
  itself. JavaScript runs one realm on one thread, so no code runs between the write and the read. C# allows no out or
  ref parameter on an iterator or an async method, neither of which the subset lowers, and no lambda or local function
  captures one. `Dictionary.TryGetValue` and `double.TryParse` pass the array `dictionaryValueCell` or
  `doubleParsedCell` that their feature exports, which the caller reads right after the call. A method has one form,
  so it takes cells only where every call of it is in the run and can take them. **What keeps the array:**
  - A method visible outside its assembly, public or protected in types that are all public, because a caller outside
    the run passes an array. A method of a feature
    of C# that is not private, because a binding calls it from the units of another run, as with a published runtime.
  - A virtual, abstract or override method, a member of an interface and a method that implements one, because a call
    reaches it through its declaration. A method that a method reference names, because a delegate passes the array.
  - A method with a `finally` in its body, which may change the parameter after a return wrote the cell.
  - A parameter of a type that names a type parameter, which a static field may not, and of a struct that is not
    readonly, which is one object in the output.
  - A method that a call passes an out or ref argument of a field, an element or a parameter passed by value. The
    output copies such a place back in a `finally`, so the place holds what the callee wrote before it threw, which a
    cell written on return would not give.
  - A method that a call passes a local inside a `try` with a `catch` or a `finally` of its function, where C# shows
    the handler what the callee wrote before it threw. A method that a call passes a local that a lambda or a local
    function names, which the callee may run before the cell is written. A method that one call passes a local twice,
    as `Both(out x, out x)`, whose two parameters alias the local in C#. A method that a call passes a local that
    another call passes to a method that keeps the array, or a local that one function of its member declares twice.
  - An out or ref span and an out of a type parameter, which have forms of their own, and a parameter of a lambda or a
    local function.

  TypeScript writes each array of one element that it keeps, of a value or of an out or ref span, as a plain array made
  as a literal of its zero, `[0]`, `[0n]`, `[false]` or `[null]`, of the type `(number)[]` and the like. V8 allocates a
  literal faster than a typed array of one element, which costs about 33 ns to make, as ipjohnson/InauguralSwim#191
  measured. An int, a long or a char in a plain array does not wrap to its width when it is written, as a typed array
  did. That matches their locals, whose arithmetic the output wraps only inside `unchecked`, as [Numbers](numbers.md)
  gives. Dart and Java keep their typed arrays.

  **The cost** is a static field or a slot per parameter, which holds its last value until the next call writes it.
  `tests/InauguralSwim.Tests/Samples/OutCells.cs` calls such methods recursively, from a lambda, from a local function,
  in a loop's condition, inside other expressions and with discards. It passes an out of a field, a local inside a
  `try`, a local that a callback reads and one local twice, and calls a method with a `finally` and an override. Its
  probes `OutCells.ProbeRecursion`, `OutCells.ProbeCallers`, `OutCells.ProbeKept`, `OutCells.ProbeLookups` and
  `OutCells.ProbeSpans` give .NET's results in every target.
- **A nested type or delegate is a type of its own** in every target, named with the names of the types around it
  joined, as `AccountEntry` for `Account.Entry`, in a file of its own. When a type of the unit that is not nested has
  that name, the names are joined with an underscore, `Account_Entry`. It reads the private members of the types around
  it, so a type with nested types writes its private members as public. Its name is its own within its unit, as every type's
  is.
- **A reference that may be null is typed so in TypeScript and Dart.** Where C#'s flow analysis knows it is not null,
  both write `!`, because Dart does not promote a field after a null check. C# types a `var` local as one that may be
  null, so the output types it so only when a value that may be null is assigned to it. Java's references may all be
  null. [Strings](strings.md) gives `?.`, and `??` is written as [Nullable values](nullable-values.md) gives it.
- **An array of objects holds null in every target until it is written**, as .NET's does. Its elements are typed as
  ones that may be null, so a read of `Foo[]` is asserted with `!`.
- **An array with elements is made in any expression**, of `int`, `long`, `double`, `char`, `bool`, `string`, or a
  class or a struct of the sources. A static readonly field's array holds constants of `int`, `long`, `double`, `char`
  or `bool`, and each target makes it once,
  when the class is loaded. An array that a call takes in the field's value is the call's, and holds any elements, and
  so does one made with a spread, as `private static readonly string[] Keys = [.. Kinds, "as"];`, which is made as a
  list and copied where the class is loaded. **The cost**: TypeScript and Dart make a list of the elements and copy it into the typed
  array, two allocations where .NET and Java make one. An array of objects is one allocation in every target. An array
  made with a spread is made as a list and copied, as [Lists](lists.md) gives. The JVM takes 64 KB for the method that
  makes a class's static fields, and a number of an array takes up to 8 bytes of it. So in Java a class whose static
  fields hold more than 4,096 elements in all makes each such array or list in a private static method,
  `private static final int[] Table = Tables.makeTable();`. One array of more than about 8,000 numbers is too large for
  a method of its own too, and javac refuses it.
- **String equality is ordinal**, as C#'s `==` is. Java calls `Objects.equals`, because its `==` compares references.
- **A delegate of an instance method reads its object once**, where C# makes the delegate. TypeScript writes the object
  twice, in `x.m.bind(x)`, so the object has no side effect.
- **A lambda captures `this` and the locals and parameters of the member around it**, as
  [Local functions and lambdas](local-functions-and-lambdas.md) gives. Each target makes a new function each time a
  lambda runs, as .NET does for one that captures. .NET caches a lambda that captures nothing and the targets do not, so code that
  makes one often holds it in a field.
- **A switch is over a value of any type of the subset.** A case is a constant or a pattern of [Patterns](patterns.md),
  with or without `when`, or `default`. The value is read once, into a local unless it is a name, and into a local when
  a case declares a local. The `break` that ends a section is dropped,
  and another `break` out of the switch is refused. A local of a section is used in that section only, because the
  output scopes it there. An `if` chain costs a comparison per case before the one that matches, where .NET may jump.
- **A switch expression ends with the arm `_` without `when`**, which the output takes when no other arm matches.
  Another arm may have `when`. Its value has no side effect, because each arm's test reads it again. An arm that reads
  values into locals, as a call that returns a span does, makes the switch expression a local declared before its
  statement, which an `if` chain of the arms' tests assigns from the arm C# takes, after that arm's own locals, where the
  statement can read it into a local, as [A span that a method returns](spans.md#a-span-that-a-method-returns) gives.
- **A discard assignment, `_ = value;`, evaluates the value for its effects** in C#'s order, in a statement, an
  expression-bodied member and a lambda's expression body. A call, `new`, a property read and any other value are a
  statement of their own. A conditional and a switch expression are an `if` chain whose branches discard their values,
  so a branch evaluates only what C# evaluates, and a branch that reads nothing is left out. A value that reads nothing,
  as a local, a parameter, `this` or a constant, is not written. Java's statement is a call, an assignment, `++`, `--`
  or `new`, so the pass `ReadsAsLocals`, which a target without `Profile.ValueStatements` takes, makes a statement that
  only reads, as of a field, an auto-property or an element, a local of its own, `t1_discard`. A value outside the
  subset is refused with its own rule. It costs nothing, and a local in Java.
- **The statements are** locals, local functions, assignments, deconstructions, `if`, `while`, `do`, `for`, `foreach`
  over a span, an array, a string, a [list](lists.md), `Split` and `SplitAny` of a span of chars, as
  [MemoryExtensions of a span of chars](spans.md#memoryextensions-of-a-span-of-chars) gives, `EnumerateRunes` of a
  string, as [UTF-8, Ascii and Rune](utf-8-ascii-and-rune.md) gives, or an enumerator of the sources, `switch`, `return`, `break`, `continue`, `throw`, `try`, `using`, blocks and
  `unchecked` blocks.
- **`foreach` over a string is a `for` over its indexes**, of `charCodeAt`, `codeUnitAt` and `charAt`, which reads the
  string and its length once.
- **`foreach` over an array made in its header is a loop over that array**, as `foreach (var x in new[] { a, b })` and
  `foreach (var s in (string[])["a", "b"])`, where C# converts the array to the `IEnumerable` it runs over. A
  collection expression cast to an array type is that array anywhere.
- **`foreach` over a value whose `GetEnumerator` is a method of the sources is the loop C# compiles**: a local of what
  `GetEnumerator()` gives, and a `while` over its `MoveNext()` whose body starts with the local of its `Current`, as
  `let t1_e: Walker = g.walk().getEnumerator(); while (t1_e.moveNext()) { let x: number = t1_e.current; ... }`. A struct
  enumerator that is not readonly is copied where C# copies it, as
  [Records and structs](records-and-structs.md) gives, so a `GetEnumerator` that returns `this` walks a copy. `MoveNext` and
  `Current` are members of the sources. An enumerator with a `Dispose`, an extension `GetEnumerator` and one with
  parameters are refused with the rule `statement`, as is `IEnumerable<T>` of .NET on a type of the sources.
- **Arrays are `int[]`, `long[]`, `double[]`, `char[]`, `bool[]` and `string[]`, arrays of the sources' classes,
  interfaces and structs that are not generic, arrays of lists, dictionaries and sets, of a type parameter, of a generic
  class or interface of the sources and of tuples, and arrays of those arrays**, made with `new T[n]`, with their
  elements, with `Array.Empty`, with `ToArray` of a list or by `Array.Resize`.
  An array of a readonly struct holds null until it is written, where .NET holds the zero struct, as a field of a struct
  does in [Records and structs](records-and-structs.md). A read of an element is asserted with `!` in TypeScript and
  Dart, because a struct is never null in C#: `let a: PathPoint = points[i]!;` and `PathPoint a = points[i]!;`, an element
  of a tuple literal that a deconstruction reads included. An array of a struct that is not readonly holds a new zero struct
  in each element, as that section gives. An array of two dimensions is the class of a feature, as [Lists](lists.md)
  gives. An array of arrays is the target's own:

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int[][]`, `string[][]` | `(Int32Array \| null)[]`, `((string \| null)[] \| null)[]` | `List<Int32List?>`, `List<List<String?>?>` | `int[][]`, `String[][]` |
| `new int[n][]` | `new Array<Int32Array \| null>(n).fill(null)` | `List<Int32List?>.filled(n, null)` | `new int[n][]` |
| `int[][] g = [[1, 2], [3]];` | `[new Int32Array([1, 2]), new Int32Array([3])]` | `<Int32List?>[...]` | `new int[][] {new int[] {1, 2}, new int[] {3}}` |
| `g[i][j]` | `g[i]![j]` | `g[i]![j]` | `g[i][j]` |
| `var (min, max) = Extremes(xss[a]);` of a `double[][] xss` | `let t1_t: [number, number] = extremes(xss[a]!);` | `(double, double) t1_t = extremes(xss[a]!);` | `SamplesTupleDoubleDouble t1_t = extremes(xss[a]);` |
| `List<int>[]`, `List<int>?[]`, `T?[]` | `(number[] \| null)[]`, `(T \| null)[]` | `List<List<int>?>`, `List<T?>` | `java.util.List<Integer>[]`, `T[]` |
| `new List<int>[n]`, `new T[n]` of a `T : class` | `new Array<number[] \| null>(n).fill(null)` | `List<List<int>?>.filled(n, null)` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, n)`, `GenericArray.<T>of(Object.class, n)` of the feature `generic_array` |
| `List<int>[] a = [[4], [5, 6]];` | `[[4], [5, 6]]` | `<List<int>?>[<int>[4], <int>[5, 6]]` | `GenericArray.<java.util.List<Integer>>of(java.util.List.class, new Object[] {...})` |
| `rows.ToArray()` of a `List<List<int>>` | `rows.slice()` | `List<List<int>?>.of(rows, growable: false)` | `rows.toArray(GenericArray.<java.util.List<Integer>>of(java.util.List.class, 0))` |
| `(double X, double Y)[]`, `new (double, double)[n]` | `([number, number] \| null)[]`, `new Array<[number, number] \| null>(n).fill(null)` | `List<(double, double)?>`, `List<(double, double)?>.filled(n, null)` | `SamplesTupleDoubleDouble[]`, `new SamplesTupleDoubleDouble[n]` |
| `a[i..j]`, `a[i..]`, `a[1..^1]` | `a.slice(i, j)`, `a.slice(i, a.length)`, `a.slice(1, a.length - 1)` | `a.sublist(i, j)` and so on | `java.util.Arrays.copyOfRange(a, i, j)` and so on |
| `Make()[1..]`, `a[Next()..]` | `let t1_r = make();` before the statement, then `t1_r.slice(1, t1_r.length)`, and `let t2_s = next();`, then `a.slice(t2_s, a.length)` | the same | the same |

An element of an array of arrays is read with `!` in TypeScript and Dart where C# knows it is not null. Roslyn gives no
flow state to a value in the right side of a deconstruction, so there an element is read with `!` when C# does not
annotate the array's element type nullable, as `double[]` of a `double[][]`. `tests/InauguralSwim.Tests/Samples/JaggedElements.cs`
passes elements of a `double[][]` where a `double[]` is expected in deconstructions, and the probe `JaggedElements.Probe`
gives .NET's results in every target.

- **`[]` of an array of `int`, `char`, `byte`, `double` or `long` is one array that every `[]` of the element type
  shares**, the constant of the feature `array_empty`, as .NET's is `Array.Empty<T>()`. The types that the output holds as
  an array of ints, as `short[]` and an array of an enum, share the one of `int`. `Array.Empty` and a `params` array
  without a value are the same array. No code can change it: it has no element to write, `Array.Resize` makes a new array
  and assigns it, and a fill, a copy or a sort of it writes nothing. Dart's empty list of longs is not `const`, because
  `setRange`, `fillRange` and `sort` of a `const` list throw, even of no element. A list can grow, so `[]` of a list is a
  new list. `new int[0]` and `new int[] { }` are new arrays, as in .NET, so `ReferenceEquals` gives .NET's result of each.
  `tests/InauguralSwim.Tests/Samples/EmptyArrays.cs` grows fields and locals that start as `[]`, and the probes
  `EmptyArrays.Probe`, `ProbeLocals`, `ProbeShared` and `ProbeWritten` give .NET's results in every target.
  **The cost** is a read of the constant. A new empty array for each object, which the output made before, cost
  SplashTheMusical's dagre layout 37% of its CPU time in TypeScript, 14% in Dart and 6% in Java, and its `SvgWriter`, which
  makes few, nothing beyond the noise. Those are the medians of 9 rounds of the old and the new code in turn, on an Apple
  M3 Pro with node 22.16.0, Dart 3.14.0 and Java 21 on 2026-12-30, at a load average of 13 to 26.

- **A range of an array is a new array of the run, and a range of a string a new string**, as in .NET, so a later
  write to the array is not seen through it. A range of a span is a slice of the span, which [Spans](spans.md) gives, and
  sees the array's writes. A bound with a side effect is read into a local before the statement, because the output
  writes the start twice. A collection with a side effect is too, where the range has no end or an index from the end,
  which read its length, or where a bound is read into a local. Where a local before the statement would change what
  runs first, as in the condition of a loop, either is refused with the rule `span` or `expression`. A range of an array
  of structs that are not readonly is refused with the rule `struct-copy`, because the new array would share each struct
  with the old. As with an index, the output does not check a range: TypeScript's `slice` and `substring` clamp a run
  past the end where .NET throws, and Java's `copyOfRange` pads it. A range of a `List<T>` is its `GetRange`, as
  [Lists](lists.md) gives. A range of a span of chars that a switch or a pattern tests is refused with the rule `span`, as
  a switch over the span is. A range of another collection, as an `ImmutableArray<T>`, is refused with the rule
  `expression`.

- **An array of arrays holds null until its elements are written**, as .NET's does, so a read of one is asserted with `!`
  where C# knows it is not null. A local declared with `var` from an element of an array of a reference type, as
  `var row = rows[i];` of a `new int[n][]` or of a `string[]`, may be null in the output and takes the element without
  `!`, because C# stores the null there and Dart's `!` throws on it. A later read of the local is asserted where C# knows
  it is not null. `JaggedElements.ProbeNullRows` gives .NET's result in every target. It costs nothing more than the
  arrays it holds, and a check of each read of such a local in Dart.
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
  of the class of the tuple's shape, which is not generic, so it takes no feature. An array of `KeyValuePair` is the
  array of the tuple of its key and value, as `KeyValuePair<string, string>[]` is `([string, string] | null)[]`,
  `List<(String, String)?>` and `SamplesTupleStringString[]`, and it holds null until it is written, where .NET holds
  the pair of the key's and the value's zeros.
- **An array of a nullable struct, a nullable tuple or a nullable `KeyValuePair` holds null until it is written**, as
  .NET's does, as `TextMark?[]` is `(TextMark | null)[]`, `List<TextMark?>` and `TextMark[]`. A nullable
  `KeyValuePair` is the tuple of its key and value or null, as a nullable tuple is, and `pair?.Key` and `pair?.Value`
  read an element of it after the test, as `(pair === null) ? 0 : pair![1]`.

`tests/InauguralSwim.Tests/Samples/Enumerables.cs` fills and reads arrays of `KeyValuePair`, of a nullable `KeyValuePair`
and of a nullable struct, and loops over arrays made in a loop's header, and the probe `Enumerables.ProbeEnumerables`
gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/GenericArrays.cs` makes, reads, writes, grows, clears and deconstructs arrays of lists,
of nullable lists, of dictionaries, of a type parameter, of a generic class and of tuples, and the probe `GenericArrays.Probe` gives
.NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Discards.cs` discards calls, getters with effects, fields, auto-properties, an
element, conditionals and switch expressions of calls, a delegate, and reads and calls in lambdas, and the probe
`Discards.Probe` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/AppShapes.cs` holds shapes of SplashTheMusical's core project that a target's
compiler or its run refused before, and its probe `AppShapes.Probe` gives .NET's results in every target:

- **A name that a target's file would hide takes a `_` in every target**: a method or a property named `Bool` or
  `Num`, whose camel case name is a type of Dart, or named as a function the runtime brings into a Dart library, such as
  `Chars`; an auto-property `Constructor`; and a field named as a type of the sources that is not nested, which would
  hide the type in its class in Dart. `[TargetName]` on the field names it instead.
- **Each discard of a lambda after the first takes a name of its own**, `_2`, `_3`, because no target takes two
  parameters of one name. Java reserves `_` and lets no parameter of a lambda take the name of a local around it, so
  each discard of a file's lambdas is `_ignored1`, `_ignored2` there.
- **A parameter of a struct of the sources whose default is `default` takes the struct's zero** where a call leaves
  it out, as a `default` expression of the struct does.
- **A readonly field that an `init` accessor assigns is not readonly in the output**, where the accessor is a setter.
- **An instance field of a readonly struct of the sources without an initializer holds the struct's zero**, as a
  field of a struct that is not readonly does, because C# reads it as its zero before it is assigned. **The cost** is
  an object for each such field of each object made, which a constructor that assigns the field replaces.
- **A static field is made on its first read in TypeScript when its value names another type of its unit**, or calls
  a method or a constructor of its own class that names one, itself or through the members of the class it calls, or
  reads a getter of its own class, which TypeScript declares after the field. TypeScript makes a class's static fields when its module runs, and a module that two modules import in a
  circle may not have run yet. .NET, Dart and Java make them on the class's first use. **The cost** is a test of a
  flag at each read of such a field in TypeScript.
- **A dictionary whose values may be null that a method returns as one whose values are not**, as `return options!;`
  of a `Dictionary<string, string?>` from a method of `IReadOnlyDictionary<string, string>`, is the same map in
  TypeScript and Java. Dart holds a map's type arguments when it runs, so it returns a view, `options.cast<String,
  String>()`, which checks each value it reads. **The cost** is the view's object in Dart at each such return.
- **TypeScript keeps what it knows of a member, a local or an element through a call or a loop that changes it**, so
  the output writes three things for it that Dart and Java need none of. A field or a getter that a method compares
  with a constant and reads again is read as its type, `(this.peek as number) === 29`. A `null` that is declared into a
  local that a loop or a function assigns, or assigned to an element, is `null as Shape | null`. An `as` of an operand that is not a
  name or a member, as an element, is `x[0] instanceof Note ? x[0] as Note : null`. A type that the file's tree names
  and no line of it writes, as the type of the item of a `foreach`, is not imported.

`tests/InauguralSwim.Tests/Samples/DeconstructedOuts.cs` passes the out locals of `TryGetValue` that found the key to
parameters that are not null in the right side of a deconstruction, after a `return`, after a `continue` in a loop and
in the statement of an `if`, and joins an out local that may be null to a string there. The probe
`DeconstructedOuts.Probe` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Ranges.cs` takes ranges of arrays, strings, lists and spans, from the start, to the
end and from the end, of a call's array, with bounds of calls and in `?[]`, writes the originals after and reads the
slices. It reads indexes that choose between the start and the end, as `part[atStart ? 0 : ^1]`, and `^1` of a value
C# is told is not null, as `a![^1]`. The probe `Ranges.Probe` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Callbacks.cs` hashes an object by its identity, makes a field on its first read
through `LazyInitializer.EnsureInitialized`, and reads `Enum.GetValues` of an enum whose values are out of order. Its
probes `Callbacks.ProbeIdentityHashes`, `Callbacks.ProbeEnsureInitialized` and `Callbacks.ProbeEnumValues` give .NET's
results in every target.
