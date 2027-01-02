# Generics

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
| `_items[i] = item` of a `T` that a struct that is not readonly is the type argument of | `this._items[i] = copyValue(item)` of the feature `struct_value` | `this._items[i] = copyValue(item)` | `this._items[i] = StructValue.copyValue(item)` |
| `items.CopyTo(_items.AsSpan(n))` of such a `T` | `copyValues(items_a, items_o, this._items, n, items_n)` | the same | `StructValue.copyValues(…)` |
| `struct Tally`, a type argument of such a `T` | `export class Tally implements StructValue` with `get [StructValue.mark](): true` | `final class Tally implements StructValue` | `public final class Tally implements StructValue, Cloneable` |
| `Func<R>`, `Func<A, R>`, `Func<A, B, R>` | `() => R`, `(arg0: A) => R`, `(arg0: A, arg1: B) => R` | `R Function()`, `R Function(A)`, `R Function(A, B)` | `java.util.function.Supplier<R>`, `Function<A, R>`, `BiFunction<A, B, R>` |
| `Action`, `Action<A>`, `Action<A, B>` | `() => void` and so on | `void Function()` and so on | `Runnable`, `java.util.function.Consumer<A>`, `BiConsumer<A, B>` |
| `Func<A, B, C, R>`, `Action<A, B, C>` and wider, `f(a, b, c)` | `(arg0: A, arg1: B, arg2: C) => R`, `f(a, b, c)` | `R Function(A, B, C)`, `f(a, b, c)` | `Functions.Func3<A, B, C, R>`, `Functions.Action3<A, B, C>` of the feature `functions`, `f.invoke(a, b, c)` |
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
  [Types, members and statements](types-members-and-statements.md) in generic code too, and an array is a type argument
  as it is, as `Box<int[]>` is `Box<int[]>` in Java.
- **Java reads a boxed value as its value.** Where C# reads one of those types from a type parameter's place, Java
  writes a cast, as `(int) box.value()`: what a generic method, a member of a generic type or a generic delegate gives,
  a field of a generic type, and a parameter of a lambda of a generic delegate. Java's `==` compares two boxes by their
  references, so without the cast `Pick(true, 1000, 5) == Pick(false, 5, 1000)` would be false there. The cast unboxes
  once, as Java's arithmetic on the box would. A value that no statement reads takes no cast.
- **Each type argument is written**, on each created object and each call of a generic method, as C# gives or infers
  it, so no target infers another. It costs nothing.
- **A constraint is `class`, `notnull`, `struct`, or one interface or one class of the sources**, alone or with each
  other. The interface or the class is the bound in every target, as `T extends MermaidDocument`. `class`, `notnull` and `struct` write nothing. `class` lets `default` be null
  and `T?` hold null. A parameter of `T?` without `class` is `T | null` in TypeScript and `T?` in Dart too, because it
  takes .NET's default of `T`, which is null for a type argument of a reference type, as the value a feature's
  `TryGetValue` writes for a missing key takes it. Dart gives a type parameter one bound, so two interfaces, or a class
  and an interface, are refused. `unmanaged`, `new()`, `allows ref struct`, a type parameter, and an interface or a class
  of .NET as a constraint are refused with the rule `type`. A local function's type parameters take the same
  constraints, as [Local functions and lambdas](local-functions-and-lambdas.md) gives.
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
  value's members, a return of a parameter and a pass by `ref` copy nothing.
- **A struct that is not readonly is the type argument of another type parameter of the sources** too, as
  SplashTheMusical's `PooledList<Pending>` takes one. The transpiler finds each type parameter of the sources that such
  a struct is the type argument of in any unit, directly or through another type parameter, and its generic code copies
  a value of it where C# copies one, at the places above, with `copyValue` of the feature `struct_value`. `copyValue`
  calls the value's `copy` when it is such a struct and gives any other value as it is, because generic code does not
  know the type. Each struct that is the type argument of a type parameter of the sources implements the feature's
  `StructValue`, which TypeScript tells by the getter of its symbol `mark` and Dart and Java by the interface.
  `CopyTo` of a span of such a type parameter copies each struct with `copyValues`, and `AddRange` of a span of it
  copies each element it adds. A copy of a whole span or list of it otherwise, as a spread, `ToArray`, `GetRange`, a
  range, `Fill` and `Array.Copy`, is refused with the rule `struct-copy`, as of the struct itself. A type parameter that
  no such struct reaches copies nothing. **The cost** is a call and a test for each copy of a value of such a type
  parameter, which C# compiles to a copy of the struct's bytes, and an allocation for each copy of a struct.
- **A base class or an interface of the sources may be generic**, with type arguments that are not int, long, uint,
  double, char, bool or an enum. Java would box those, and a member that implements or overrides one would take an `Integer` where C#
  takes an `int`. So `class ShapeBox : Box<Shape>` and `class Reader<T> : IReader<T>` are in the subset, and
  `class Ints : IHolder<int>` is refused with the rule `type`. An override of a member that a generic base declares with
  a type parameter keeps that member's name where TypeScript and Dart name overloads.
- **A generic type has no static member** but a constant, because C# has one for each type argument and the targets
  have one. The rule `member` refuses it. A type nested in a generic type is refused with the rule `type`, because the
  output writes it as a type of its own, outside the type parameters it reads.
- **`Func` and `Action` of more than two parameters are interfaces of the feature `functions` in Java**, whose
  `java.util.function` takes two at most. The feature declares `Func3` to `Func16` and `Action3` to `Action16`, each
  with the method `invoke`, as a delegate of the sources has, and a Java file that writes one imports `Functions`.
  TypeScript and Dart write their own function type of any number of parameters. It costs nothing. A delegate of .NET
  other than `Func`, `Action`, `Predicate`, `Comparison` and `Converter` is refused with the rule `type`.
- **Java erases type arguments**, so two overloads whose parameters differ only by their type arguments, as `(Box<int>)`
  and `(Box<string>)`, or by a type parameter and its constraint, have a name each in Java, as
  [Types, members and statements](types-members-and-statements.md) gives.
- **What does not port is refused.** With the rule `expression`: `new T()`, because TypeScript and Java erase the type
  argument it would make; `default` of a type parameter that is not constrained to `class`, which is the zero of that
  erased type argument; `==` and `!=` of two values of a type parameter, which compare references in C# and a string's
  characters in TypeScript and Dart, so a value of a type parameter is compared with null only; a generic method as a
  delegate, where a lambda that calls it is in the subset; and a type test, `as` or a cast of a type parameter or of a
  generic type; and a new array of a count, `Array.Resize` and `Array.Clear` of an array of a type parameter that is not
  constrained to `class`. With the rule `type`: `in` and `out` on a type parameter, and a conversion that C# makes by variance, as
  of `Func<Tin>` to `Func<Box>`, because Java's generics have no variance; an array of a type parameter read as an array
  of its type argument or constrained to an interface, as [Types, members and statements](types-members-and-statements.md) gives; a span of an array
  field of a type parameter, read where the type argument is a number, a bool or a struct that is not readonly, as
  `chars.AsSpan()` of a `PooledList<char>` whose `AsSpan` returns a slice of its `T[]`, because TypeScript and Dart hold
  an array of chars or of ints as a typed array and the generic type holds a plain one, so such a list is a type of its
  own that is not generic, as SplashTheMusical's `PooledChars` is; a span of a type parameter that is returned with its
  array, as [Spans](spans.md) gives, read where the type argument is one of those; and a generic record or
  ref struct. With the rule `member`: a static member reached through a type
  parameter, as `T.Size()`.

`Samples/Callbacks.cs` calls a `Func` of three and of four parameters and an `Action` of three, passes one to a method,
and folds an array with a delegate nested in a class. Its probes `Callbacks.ProbeWideFunctions` and
`Callbacks.ProbeNestedDelegate` give .NET's results in every target.

`Samples/AppText.cs` holds a generic method and a generic class whose type parameters are constrained to a class of
the sources, and its probe `AppText.ProbeClassConstraints` gives .NET's results in every target.

`Samples/StructArguments.cs` holds a struct that is not readonly in a pooled list of a type parameter, which adds it,
adds a span of it, grows, gives a ref to an element, gives an element's value and makes a list of it, and its probe
`StructArguments.Probe` gives .NET's results in every target.
