# Interfaces and inheritance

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
| `int Weight => Count * 10;`, `int Twice(int by) => by * 2;` of an interface | `readonly weight: number;`, `twice(by: number): number;`, and the members with their bodies in each class that takes them | `int get weight;`, `int twice(int by);`, the same | `int weight();`, `int twice(int by);`, the same |
| `int IRanked.Rank(int seed) => Rank(seed);` beside `virtual int Rank(int seed)` | `rank(seed: number)` only | the same | the same |
| `: base(a, b)` | `super(a, b);`, the first statement | `: super(a, b)`, the initializer list | `super(a, b);`, the first statement |
| `: base()` or `: base(b: 2)` of `Shape(int a = 1, int b = 0)` | `super(1, 0);`, `super(1, 2);` | `: super(1, 0)`, `: super(1, 2)` | `super(1, 0);`, `super(1, 2);` |
| `class Rect : Shape` without a constructor, `Shape(int a = 1)` | `constructor() { super(1); }` | `Rect() : super(1)` | `public Rect() { super(1); }` |
| `base.Area()`, `base.Label`, `base.Label = v` | `super.area()`, `super.label`, `super.label = v` | the same | `super.area()`, `super.label()`, `super.setLabel(v)` |
| `x is Circle`, `x is not Circle` | `x instanceof Circle`, `!(x instanceof Circle)` | `x is Circle`, `!(x is Circle)` | `x instanceof Circle`, `!(x instanceof Circle)` |
| `x as Circle` | `x instanceof Circle ? x : null` | `x is Circle ? x as Circle : null` | `x instanceof Circle ? (Circle) x : null` |
| `x is Circle c`, `x is not Circle c` | `let c: Circle \| null = null;` before the statement, `(c = x as Circle) !== null` or `=== null` | the same | the same |
| `(Circle)x` | `x as Circle` | `x as Circle` | `(Circle) x` |
| `(Shape)circle`, to a type it derives from | `circle` | the same | the same |

- **A constructor calls its base's as C# does.** One without `: base(...)` calls the base's constructor that C# picks,
  with the defaults of its optional parameters, so TypeScript writes `super()`. Dart writes no `super()` without
  arguments, which it calls itself. `: base(...)` that leaves out optional parameters passes their defaults, as a call
  does. A class that declares no constructor, whose base's constructor has parameters, each optional, is written with
  a constructor without parameters that calls the base's with their defaults. Without it the TypeScript class would take
  the base's parameters, and Dart and Java would call a base constructor without arguments, which the base does not
  have. The base's constructor is the one C# calls: of those the class may call whose parameters are each optional or
  `params`, the one of the fewest parameters. **The order differs** where C# runs a derived class's field initializers before the
  base's constructor: TypeScript and Java run them after it, and Dart before it, as C# does. So a constructor of a class
  that is not sealed calls no virtual, abstract or overriding member of `this`, whose override could read a field before
  its initializer ran, and the rule `member` refuses such a call. A method the constructor calls is not followed.
- **A member of a derived type does not take the name of its base's or its interfaces' members** in the output, unless
  it overrides or implements it, because every target looks a member up by its name. A field of a derived type would be
  its base's in TypeScript and Dart, a private member's included, and a method that hides another would override it.
  The rule `member` refuses them, `new` included. A method of the same name and other parameters is an overload.
- **An overload in a hierarchy is named for the hierarchy** in TypeScript and Dart: when the classes and interfaces
  joined by extending and implementing declare a method's name with more than one list of parameters, each of them names
  it by its parameters, so an override of `Fit(int)` is `fitInt` as the method it overrides is. Java names those of them
  that take the same types in the output, because `Fit(Side)` of a derived class would override `Fit(int)` of its base.
- **A property that overrides or implements another is a getter**, and a setter when it has one. An auto-property that
  is virtual, an override or an interface's implementation is a private field with a getter and a setter over it, as
  [Types, members and statements](types-members-and-statements.md) gives, because Java's interface or base class calls
  the getter. A record's positional property is a field, so the rule `member` refuses one that implements an
  interface's property. An override declares the accessors of the property it overrides, because a TypeScript class
  that declares one accessor of a pair has no other.
- **A member of an interface with a default body**, a method or a property that is not static, is abstract in the
  interface in every target. Each class or struct that takes the body, because neither it nor a base of the sources
  that implements the interface declares the member, has the member with the body as its own. A call through the
  interface reaches it as C#'s does. **The cost** is the body's code once in each class that takes it.
- **An explicit interface implementation that forwards** to a member of the type or of a base of its name is not
  written: its body calls a method of `this` with its own parameters in their order, or reads a property of `this`, of
  the interface member's parameters and type, which is not private. That member implements the interface's in the
  output, and an override of it overrides it there, as a call through the interface reaches it in C#.
- **A type with several constructors extends a class of the sources, and a class extends it**, with its constructors
  named in TypeScript and Dart as [Types, members and statements](types-members-and-statements.md) gives. A class that
  such a type extends, and whose constructor takes a parameter, has its one constructor named too, as `new Tint(1)` is
  `new Tint().ofInt(1)` and `Tint.ofInt(1)`, because TypeScript makes the type's object, and with it its base's, before
  the named constructor runs. A base whose constructor takes no parameter keeps it. A name is `of`, the type's name
  and the parameters' types, as `ofNamedTintInt`, where a class it extends has a constructor of the shorter name, so
  no named constructor overrides another.

  | C# | TypeScript | Dart |
  |---|---|---|
  | `: base(x)` of a named constructor, in a named constructor | `super.ofInt(x);`, the first statement | `: super.ofInt(x)` |
  | `: base(x)` of a named constructor, in a type's one constructor | `super(); super.ofInt(x);` | `: super.ofInt(x)` |
  | `: base()` of a constructor without a name, in a named constructor | nothing, because `new` ran it | nothing |
  | `: base(message)` of an exception, in a named constructor | `this.message = message;` | `: message = message` |

  A class without a constructor that extends a class with named ones has the constructor C# gives it, which calls the
  base's by its name, with the defaults of its parameters where it has them. **The cost**: TypeScript runs a base's field initializers and a base's constructor without
  parameters when `new` makes the object, before the arguments of a named constructor are evaluated, where C#
  evaluates them first. When `ts` or `dart` is a target, the rule `overload` refuses a constructor whose name is a
  constructor's, a method's or a field's of a class its type extends.
- **`as` writes its operand twice**, so it has no side effect, or it is read into a local before the statement when it
  has one, as a call, where what the statement evaluates before it has no side effect. A pattern holds a value with a
  side effect in a local, as [Patterns](patterns.md) gives. A pattern's local is declared before the statement that holds the test, or
  at the start of the body of a lambda whose expression holds it, as a local of `out var` is, so a pattern with a local
  is not in a field's initializer. A local the member never reads is not declared, and the test is `is`.
- **A cast is checked in Dart and Java and not in TypeScript.** `(Circle)x` of an object that is not a `Circle` throws in
  .NET, Dart and Java, and TypeScript goes on with the object. As with an index, .NET's tests hold it. A cast of null
  gives null in every target, because the output casts to a type that may be null where the operand may be.
- **TypeScript erases an interface**, so `x is I`, `x as I` and a pattern of an interface read a getter there.
  `InterfaceTestsAsMarks` gives each class that lists an interface that a test names, or one that extends it, the
  getter `is` and the interface's name, `get isIRanked(): boolean { return true; }`, and a class that extends such a
  class has it from that class. `x is IRanked` is
  `(x as unknown as { readonly isIRanked?: boolean } | null)?.isIRanked === true`, which is false for null and for an
  object of a class without the getter. Dart and Java test the interface itself. A native class that implements such an
  interface declares the getter in its TypeScript file. When `ts` is a target, the rule `expression` refuses a test of
  a generic interface, whose type arguments TypeScript erases, and a class that has the getter and a member of its
  name. A cast to an interface writes nothing there. **The cost** is one getter in each such class and a property read
  for each test.
- **Java and TypeScript erase a type argument**, so `x is T`, `x as T` and a cast of a class or an interface of the
  sources to a type parameter `T` are refused with the rule `expression`, as SplashTheMusical's
  `(_engine ??= create()) as T` is.
- **A class whose base names it is in its base's file in TypeScript**, directly or through the types it names, as a
  base's static method that makes an object of a class that extends it does. TypeScript runs a module's imports
  before the module, so the class's own module would run while its base is not defined. `DerivedInBaseFiles` writes
  the class after its base in the base's module, `Livery.ts` for `DarkLivery`, with a class that extends it and that
  the base names too, and every file imports it from there. The unit's module exports each class by its name, so a
  package that imports the unit is not changed. A native file imports such a class from its base's file. A type named
  in an interface or a delegate only is imported as a type and counts for nothing. Dart and Java write each class in a
  file of its own. **The cost** is none when the program runs.
- **`IComparer<T>`, `IComparable<T>` and `IDisposable` of a class or a struct are not written**, when it implements
  their one method with a public method of its own, `Compare`, `CompareTo` or `Dispose`, which a call reaches as a
  method of the type. A value of the interface's type has no lowering. An object of such a class or struct is the
  comparer of `Array.Sort`, as [Spans](spans.md#sort-indexof-resize-clone-and-empty) gives.
- **`IEqualityComparer<T>` is the interface of the feature `key_comparer`**, which a class of the sources
  implements with its `Equals(T, T)` and `GetHashCode(T)`, and which a value may be, as
  [Dictionaries and sets](dictionaries-and-sets.md) gives.
- **What stays refused**, with the rule `member`: a static member of an interface, `static abstract` included; an
  explicit interface implementation that does not forward, because a type has one member of a name in the output; and
  an `abstract override`. With the rule `type`: a base class or an interface of .NET, such as `ArgumentException` or
  `IList<T>`, other than `IEquatable<T>` of the type itself, `IEqualityComparer<T>`, and `ReadOnlyCollection<T>` and
  `ReadOnlyDictionary<TKey, TValue>` as [Lists](lists.md) and [Dictionaries and sets](dictionaries-and-sets.md) give them, as [Dictionaries and sets](dictionaries-and-sets.md)
  gives it, and the interfaces of the item before, a native one, and a generic one of a type argument that Java boxes,
  as [Generics](generics.md) gives. A struct implements interfaces of the sources as a class does. `Exception` as a
  base and `using` are as [Exceptions](exceptions.md) gives them. A member that a call through its base or its
  interface reaches takes no `[TargetName]`, with the rule `target-name`, is not `[DotNetOnly]`, with the
  rule `dotnet-only`, and has no binding, with the rule `binding`. [Patterns](patterns.md) gives the patterns of
  `is` and of a switch.

`tests/InauguralSwim.Tests/Samples/Liveries.cs` holds a base class whose static methods make objects of classes that
extend it, one of them nested and one that extends another, a class with two constructors that extends a class without
one, a class with two constructors whose base's constructor takes a parameter, a class with one constructor that
extends it, an exception with two constructors that an exception extends, and tests and `as` of an interface and of
one that extends it, over objects of classes that list them, of a class that extends one, of other classes, a string
and null. The probes `Liveries.ProbeBaseNamesDerived`, `Liveries.ProbeConstructorsOfDerived` and
`Liveries.ProbeInterfaceTests` give .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Members.cs` holds overrides of a virtual getter and of a virtual auto-property by
auto-properties, an override of an override, an interface whose properties a class implements with auto-properties and
whose members have default bodies, an explicit implementation that forwards to a virtual method, properties that read
`field`, a record and a readonly struct with an `Equals`, a `GetHashCode` and a `ToString` of their own, compared where
they may be null and by `object.Equals`, a class and a struct that `using` disposes of, a comparer and a comparable of
the sources, and a nested type whose joined name is another type's, and the probe `Members.ProbeMembers` gives .NET's
results in every target.

`tests/InauguralSwim.Tests/Samples/BaseDefaults.cs` holds a generic class whose one constructor has only optional
parameters, a sealed class with a field initializer and an abstract class that declare no constructor, a class below
that abstract class that declares none either, a constructor with `: base()` and one with `: base(start: 5)`, and `new`
that leaves out the arguments, all of them or by a named argument, and the probe `BaseDefaults.ProbeBaseDefaults` gives
.NET's results in every target.
