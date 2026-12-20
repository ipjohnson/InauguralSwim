# Records and structs

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `record P(int X, int Y)`, `readonly record struct`, `readonly struct` | a class with `equals(other)` and `copy()` | a class with `==`, `hashCode`, `copy()` and the constructor `P._copy` | a `final class` that `implements Cloneable`, with `equals`, `hashCode` and `copy()` |
| a positional parameter `X` | a field `x`, which the constructor assigns | the same | the same |
| `bool Equals(P? other)`, `override int GetHashCode()`, `override string ToString()` of `P` | `equals(other)`, `hashCode()`, `toString()` | `equals(other)` and `==`, `getHashCode()` and `hashCode`, `toString()` | `equals(P other)` and `equals(Object other)`, `hashCode()`, `toString()` |
| `a == b`, `a != b`, `a.Equals(b)` | `a.equals(b)`, `!(a.equals(b))` | `a == b`, `!(a == b)` | `a.equals(b)`, `!(a.equals(b))` |
| `var c = a with { X = 1 };` | `let c = a.copy(); c.x = 1;` | the same | the same |
| `record Pin(string Name, int Size) : Mark(Name)` | `class Pin extends Mark`, whose constructor calls `super(Name)`, with `override equals(other: Pin)`, `super.equals(other) && this.size === other.size`, and `override copy()` | `class Pin extends Mark` with `Pin._copy(Pin other) : super._copy(other)`, `==` that is `super == other && other is Pin && ...` and `hashCode` of `super.hashCode` and its fields | `class Pin extends Mark` with `equals(Object)` that is `super.equals(other) && other instanceof Pin that && ...` and `hashCode` from `super.hashCode()` |
| `record Mark(string Name)` that a record extends | `equals` tests `this.constructor === other.constructor` first | `==` tests `other.runtimeType == runtimeType` first | `equals` tests `that.getClass() == this.getClass()` first |
| `Nullable.Equals(a, b)` of a readonly struct or a readonly record struct | as `a == b` of the struct that may be null | the same | the same |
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
  KeyValuePair by its elements, as [Tuples](tuples.md) gives, and any other object by its reference. Dart and Java hash
  the same fields, so the objects are keys of the targets' own maps. A record compared with `==`, `!=` or `Equals` that
  may be null is tested for null first, as C# does, so two nulls are equal and a null is not equal to a record. Such a
  value is written twice in the output, so it has no side effect, and the rule `record` refuses one that has. A record
  compared with the null literal is compared as a reference. `object.Equals(a, b)` of two records, two readonly structs
  or two objects of a class that overrides `Equals` is the same comparison, and so is `Nullable.Equals(a, b)` of two
  readonly structs or readonly record structs that may be null. A record may implement interfaces of the sources.
- **A record may extend a record**, as C#'s records compare: two objects are equal when they are of one class and the
  fields of that class and of each base record are equal, as `EqualityContract` gives in C#. A record that extends a
  record or that a record of any unit extends compares the classes first, and one that extends a record compares its
  own fields after its base's equality: TypeScript's `equals` calls `super.equals`, Dart's `==` calls `super ==` and
  Java's `equals(Object)` calls `super.equals`. Dart's and Java's hash starts from the base's, and TypeScript's
  feature `value_keys` hashes every field of the object. A positional record passes its base the arguments of its base
  type, `: Mark(Name)`, and a parameter whose name is a property of a base record is passed and is not a field of its
  own, as C# declares no property of it. A record without arguments calls its base's constructor that takes none, as
  STM's `private protected` one. A with expression copies the object of the class it is, whatever the type it is read
  by, because `copy` is a method of each record of the hierarchy, and Dart's `_copy` of a record that extends a record
  calls its base's. An abstract record's `copy` is abstract in Dart. A record's own `Equals(T)` in a record that
  extends a record is called by a comparison through the base too, so TypeScript's tests that the other is a `T` or
  null before its body, as C#'s `Equals(object)` does before it calls it. Two records of one hierarchy compared with
  `==`, as a `Pin` with a `Mark`, are compared by the left's `equals`, which TypeScript casts to the right's type.
  **The cost** is a test of the class in each comparison of such a record, and a call of the base's equality for each
  record it extends.
- **A record's or a readonly struct's own `Equals(T)` and `GetHashCode()` are its equality**, declared together, in place
  of the comparison and the hash of its fields. TypeScript's `equals` and `hashCode` are the methods, which the feature
  `value_keys` calls, Dart's `==` is `other is T && equals(other)` and its `hashCode` calls `getHashCode`, and Java's
  `equals(Object)` is `other instanceof T that && this.equals(that)` beside its `equals(T)` and `hashCode`. A readonly
  struct's override of `Equals(object)` is written as nothing when it is `obj is T other && Equals(other)`, which the
  output's equality is. **A record's or a readonly struct's own `ToString()`** is the method `toString` of every target.
  These are refused with the rule `record`: an `Equals(T)` without a `GetHashCode` or the other way round, another
  `Equals`, `GetHashCode` or `ToString`, `PrintMembers`, a member whose name in the output is `copy`, `equals` or
  `hashCode`, a call of a member that C# writes for a record other than `Equals`, such as `ToString` and `GetHashCode`,
  whose hash TypeScript's record does not have, a `ToString` that is not sealed in a record that a record extends,
  because C# writes a `ToString` of its own for each record that extends it, which the output does not, and an
  `Equals(T)` of a record that extends a record with an `Equals` of its own, because Dart's override of a method takes
  the base's parameter.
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
  auto-property's value, which the output holds as a field, and an element of a [list](lists.md). So no element of a list
  changes in place, and lists that share elements give .NET's results. Mark a member that changes nothing `readonly`, and it is
  called on the struct itself.
- **The cost** is one allocation for each copy, where .NET copies the fields in place, and a copy of each field that
  holds such a struct. Dart's copy also makes a field's own value first, so a struct that holds a struct allocates twice
  for it. A JIT may remove a copy that does not escape. None of it was measured.
- **What stays refused**, with the rule `struct-copy`: an assignment of a whole struct to a `ref` parameter, which the
  output's parameter cannot pass back to the caller, so assign its fields; `Fill`, `Clear`, `Copy` and `CopyTo` of an
  array of such structs, which would put one object in several elements, so write a loop; `ToArray` of a list of them,
  which would share each struct with the array, so copy the list into an array in a loop; and a copy of a type
  parameter's value, as [Generics](generics.md) gives. A member whose name in the output is `copy` is refused with the
  rule `member`. Such a struct has no equality and no with expression.
- **A struct has a zero, `new S()`**, whose fields hold their zeros, as .NET's zero struct does. So `default`, `new S()`
  without arguments, a local of it without a value, an element of `new S[n]` of a struct that is not readonly and an
  instance field of such a struct without a value hold a new zero of their own. A readonly field that holds a zero is
  not readonly in the output, so a constructor may assign it in Dart.
- **A struct with constructors has a constructor without parameters of its own in the output**, a primary one or a
  record struct's included. Its body is empty, so its fields hold their zeros, and it has no name in TypeScript and Dart,
  where the struct's other constructors are named as [Types, members and statements](types-members-and-statements.md) gives. The struct's instance fields are not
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

`tests/InauguralSwim.Tests/Samples/Lineages.cs` holds records that extend records as STM's animation values do: an
abstract record without fields, positional records that extend it, one with its own `Equals` and `GetHashCode`, one made
by its private constructor, and a record two records deep that passes its base its parameters and prints itself with a
sealed `ToString`. It compares them through their bases both ways, copies them with with expressions read by a base,
and keys a set and a dictionary with them. It makes objects with initializers as STM's app does, and compares and
hashes a row by `object.Equals`, `Nullable.Equals` and `HashCode` of its fields. Its probes `Lineages.ProbeRecordLines`,
`ProbeInitializers`, `ProbeRowLines` and `ProbeNotDrawn` give .NET's results in every target.
