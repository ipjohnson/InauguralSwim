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
- **`as` writes its operand twice**, so it has no side effect, or it is read into a local before the statement when it
  has one, as a call, where what the statement evaluates before it has no side effect. A pattern holds a value with a
  side effect in a local, as [Patterns](patterns.md) gives. A pattern's local is declared before the statement that holds the test, or
  at the start of the body of a lambda whose expression holds it, as a local of `out var` is, so a pattern with a local
  is not in a field's initializer. A local the member never reads is not declared, and the test is `is`.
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
  `IComparable<T>`, other than `IEquatable<T>` of the type itself, as [Dictionaries and sets](dictionaries-and-sets.md)
  gives it, a native one, and a generic one of a type argument that Java boxes, as [Generics](generics.md)
  gives. A struct implements interfaces of the sources as a class does. `Exception` as a base and `IDisposable` of a class are as [Exceptions](exceptions.md)
  gives them. A member that a call through its
  base or its interface reaches takes no `[TargetName]`, with the rule `target-name`, is not `[DotNetOnly]`, with the
  rule `dotnet-only`, and has no binding, with the rule `binding`. [Patterns](patterns.md) gives the patterns of
  `is` and of a switch.
