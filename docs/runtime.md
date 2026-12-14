# The runtime

The runtime is the hand-written code each target needs beside what is transpiled. It replaces the parts of .NET's base
class library that the sources use and the target's own library lacks. A written package holds only the parts of the
runtime its C# uses, because the transpiler writes the file of each feature the lowered code uses and of each feature
those need, and no other.

## Three levels

A member of .NET that the subset takes is written at one of three levels in each target. The level can differ by
target.

| Level | What the target writes | Example |
|---|---|---|
| A template | The target's own API, with nothing of the runtime. | `Math.Floor(x)` is `Math.floor(x)` in TypeScript and `x.floorToDouble()` in Dart, as the built-in binding file gives it. |
| A helper function | A function of a feature over the target's own types. | `Array.Copy` is `arrayCopy(...)` of the feature `array_copy` in TypeScript, and `setRange` and `System.arraycopy` in Dart and Java. |
| A runtime type | A type of a feature that the target lacks. | `stackalloc` takes a run of the `StackArena` of the feature `stack_arena` in TypeScript and Dart, and is a new array in Java. |

Prefer the first level and then the second. A template costs nothing at run time and adds no file. A helper function
is one function, which a bundler or a compiler drops when nothing calls it. A runtime type carries state, and its
feature is a file of its own so a build that does not use it does not hold it.

## Features

A feature is a named piece of the runtime. It has one file in each target that needs one, and the list of the
features it needs. A target without a file for a feature writes what uses it with its own API. A feature is named
after the .NET type it replaces where there is one, in lower case words joined by `_`.

`src/InauguralSwim/Runtime/features.json` is the manifest of the built-in features and their needs. Each feature's
file is in `src/InauguralSwim/Runtime/<target>`:

| Feature | Replaces | TypeScript | Dart | Java |
|---|---|---|---|---|
| `array_empty` | `default` of a span | `array_empty.ts`: `emptyU16`, `emptyI32`, `emptyF64` | `array_empty.dart`: the same | `ArrayEmpty.java`: `EMPTY_U16`, `EMPTY_I32`, `EMPTY_F64` |
| `array_copy` | `Array.Copy`, `CopyTo` | `array_copy.ts`: `arrayCopy` | none, `setRange` | none, `System.arraycopy` |
| `string_chars` | a string as a `ReadOnlySpan<char>` | `string_chars.ts`: `chars` | `string_chars.dart`: `chars` | none, `toCharArray()` |
| `stack_arena` | `stackalloc` | `stack_arena.ts`: `Stack` | `stack_arena.dart`: `stack` | none, a new array |

Each target's emitter names the feature of each construct it writes with the runtime. A binding names its feature
with the key `feature` of its target, and a binding whose template is the target's own API names none. The entries of
the built-in binding file name none.

### Where the features are written

A build's units share one runtime folder. The transpiler writes the file of each feature the units use, and of each
feature that one needs, as each target names it:

| Target | Feature `array_empty` | Without a package name |
|---|---|---|
| `ts` | `src/runtime/array_empty.ts` | `runtime/array_empty.ts` |
| `dart` | `lib/src/runtime/array_empty.dart` | `runtime/array_empty.dart` |
| `java` | `src/main/java/<package>/runtime/ArrayEmpty.java`, the class `<package>.runtime.ArrayEmpty` | `<package>/runtime/ArrayEmpty.java` |

`<package>` is the root package of swim.json, so two libraries on one classpath do not share a runtime class. A unit
named `runtime` is refused, so the folder does not clash with a unit's.

A written file imports only the names of the runtime it uses. A TypeScript file imports each name from its feature's
file, as `import { chars } from '../runtime/string_chars.ts';`. A Dart unit's library imports the file of each
feature its parts use, as `import 'src/runtime/string_chars.dart';`. A Java file imports the class of each feature it
uses, as `import com.example.runtime.ArrayEmpty;`. Each emitter forms these imports in one method, `FeatureImport`.

### Writing a feature's file

- **TypeScript** exports each name where it declares it, as `export function chars(...)`. A file that a binding's
  template or a bound type names takes the names that the feature exports and that the template or the type writes,
  and a name exported as an `interface` or a `type` is imported as a type. A feature imports another feature as
  `./<feature>.ts`.
- **TypeScript** makes no state at load beside the functions of another feature. State a feature makes at load, such
  as the arena, is in a file of its own and marked `/* @__PURE__ */`.
- **Dart** is a library. A feature imports another feature as `'<feature>.dart'`, and the libraries it uses, such as
  `dart:typed_data`, itself.
- **Java** is one public final class named after the feature in Pascal case, `ArrayEmpty` for `array_empty`, in the
  package `swim.runtime`. The transpiler writes it in `<package>.runtime`.

## A pack

A pack is a binding file, the features its bindings need, and the dependencies those need. The binding file lists the
features under `features`, in the form of `features.json`, and names the folder of their files under
`featureFolder`. [escape-hatches.md](escape-hatches.md#features-of-a-binding-file) gives the keys and the checks.

```json
{
  "features": {
    "math_round": { "needs": [] }
  },
  "featureFolder": "Features",
  "M:System.Math.Round(System.Double,System.Int32)": {
    "ts": { "template": "roundDigits({0}, {1})", "feature": "math_round" },
    "dart": { "template": "roundDigits({0}, {1})", "feature": "math_round" },
    "java": { "template": "MathRound.round({0}, {1})", "feature": "math_round" }
  }
}
```

The folder holds a folder per target: `Features/ts/math_round.ts`, `Features/dart/math_round.dart` and
`Features/java/MathRound.java`. A dependency of a pack's feature, such as an npm package it imports, goes in the
`dependencies` of the target in [swim.json](config.md#targets). The tests' `tests/InauguralSwim.Tests/bindings.json` is
this pack, and every target runs `Samples/Framework.cs`, which calls `Math.Round`.

## Who trims

The transpiler leaves out each feature the units do not use, in every target. Within a written feature, and within the
written types, each target's own tools drop what a program does not reach:

| Target | Who trims | What it needs |
|---|---|---|
| TypeScript | The bundler of the program that imports the package, such as esbuild, drops unused types, functions and modules. | The written `package.json` has `"sideEffects": false`. State made at load is marked `/* @__PURE__ */`. `TranspileTests.AnEsbuildBundleOfOneMethodHoldsOnlyTheFeatureItUses` bundles one method and holds the bundle to the one feature it uses. |
| Dart | The compiler, `dart compile` or Flutter's build, drops unused members. | Nothing. |
| Java | Nothing by default. A shrinker such as ProGuard or R8 drops unused classes. | Each feature is a class of its own, so the jar holds only the classes of the features the units use. |

## Adding to the runtime

A new member of the runtime goes in the file of a feature, which the binding or the emitter that needs it names. It
goes in a new feature when no feature replaces the same .NET type, or when it makes state at load. A new feature has
its line in `features.json`, its file in each target that needs one, its line in the table above, and a sample that
every target runs.
