# Units

A unit is what a target writes as one module, library or package, and it is the same in every language. Each lies
over the ones it uses, as .NET projects do.

- **A unit lists its folders in place.** The owner decided on 2026-12-10 that the transpiler enforces the subset where
  the code is. A unit is the folders it names in [swim.json](../config.md), read where they are, and no code moves
  between projects to be transpiled. A project may hold folders outside its unit.
- **A unit compiles on its own**, as a project does, over the units it uses and with their internal members, as
  [config.md](../config.md#units) gives. A type of a unit it does not use is not seen, and the rule `csharp` refuses it.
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
  a tuple's class are named by their types, as [Types, members and statements](types-members-and-statements.md) and
  [Tuples](tuples.md) give, such a type's word is its unit's name and its own, as `LayoutPathData`. A tuple's class is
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
- **A static field whose value names another type of its unit is made on its first read in TypeScript**, because
  TypeScript loads the files of a unit in the order of their imports. Two types of one unit may import each other, and
  one may not be loaded when the other's static fields are made. `StaticFieldsAsGetters` makes such a field, and one
  whose value reads such a field of its own type, a static getter of the field's name over the private static fields
  `<name>_v`, which holds the value, or null until it is made where its type has no zero, and `<name>_m`, which says
  whether it is made. The getter sets `<name>_m` before it makes the value, so a value that reads its own field reads
  it unmade, as .NET reads a static field that is not made yet as its zero. Dart makes a static field on its first read too, and the JVM initializes a class on its first use,
  so both keep the field. A type of another unit is loaded before the unit, so naming one makes no field a getter. A
  constant is folded, so it is not a reference. A type with a member named `<name>_v` or `<name>_m` is refused with the
  rule `load`. **The cost** in TypeScript is a test of a bool on each read of the field. `Samples/Callbacks.cs` declares
  two types whose static fields read each other's, and its probe `Callbacks.ProbeLoadOrder` gives .NET's result in
  every target.
- **A static method that only the sources call is a function beside its class in TypeScript**, because a bundler drops
  a function that nothing calls and keeps a class whole. A private or internal `Twice` of `StaticCalls` is
  `export function StaticCalls$twice(value: number): number` in `StaticCalls.ts`, and a file that calls it imports the
  function and not the class. A static getter is such a function too, and its read is a call, `StaticCalls$heaviest()`.
  - The function is marked `/** @internal */`, and `tsconfig.json` has `stripInternal`, so the package's declarations
    do not hold it. A private member of the class that a function reads loses `private` and takes the same mark,
    because TypeScript lets only the class read a private member.
  - A public method stays in its class, because it is the package's API. So does a getter with a setter of its name, and
    an internal method of a class that no other type of the sources names, which only code written by hand can call. In a feature of C# only a private
    method is a function.
  - Where the value of a static field of the class calls a method or a constructor of the class, a method that names
    the class stays in it, and so does one that calls such a method. TypeScript makes the value while it defines the
    class, and a function beside the class cannot read it yet.
  - A static field's value that runs code is marked `/* @__PURE__ */`, so a bundler drops a class that nothing uses
    with the value. C# makes the value only when the class is used, so dropping it changes no result.

  Dart and Java keep the static method, because Dart's compiler and R8 drop one that nothing calls. **The cost** is a
  longer name in the TypeScript, which a bundler shortens. `Samples/StaticCalls.cs` calls such methods from their class,
  from another class and as delegates, and its probe `StaticCalls.Probe` gives .NET's result in every target.

A target that swim.json gives a `name` writes a package of its language, with a `package.json`, a `pubspec.yaml` or a
`pom.xml`. [config.md](../config.md#the-packages) gives the files of each.
