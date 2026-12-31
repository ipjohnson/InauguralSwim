# Dart

The target `dart` writes a pub package for a Dart SDK of 3.0 or later, which `dart analyze` checks and any Dart or
Flutter program imports. This page uses the quickstart's package, which [Getting started](/guide/getting-started)
writes.

## The package

A `dart` target with a `name` and a `version` in `swim.json` writes a package under its `out` folder:

- `pubspec.yaml`, with the `dependencies` of the target in `swim.json`.
- `analysis_options.yaml`, which turns on the analyzer's strict casts, strict inference and strict raw types.
- `lib/<unit>.dart`, the library of each unit, which another package imports as `package:<name>/<unit>.dart`. Each type
  is a part of it, under `lib/src/<unit>`, so the types share the library's imports.
- `lib/src/runtime/<feature>.dart`, a file for each feature of the runtime that the units use.

The quickstart's `pubspec.yaml` and its library `logic.dart`:

<<< @/examples/quickstart/dart/pubspec.yaml

<<< @/examples/quickstart/dart/lib/logic.dart

Without a `name`, the target writes the same sources with no manifest, straight under its `out` folder.
[The packages](/reference/config#the-packages) gives the files of each target.

## Build it

```bash
cd out/dart
dart pub get
dart analyze
```

Dart compiles the package with the program that imports it, so the package has no build step of its own.

## Use it from another project

A project depends on the package by its name, from a path or from a repository you publish it to:

```yaml
dependencies:
  quickstart:
    path: ../quickstart/out/dart
```

It imports each unit's library:

```dart
import 'dart:typed_data';

import 'package:quickstart/logic.dart';

void main() {
  // A span parameter takes a string or a list of UTF-16 units, an offset and a length.
  final units = Uint16List.fromList('79927398713'.codeUnits);
  print(Luhn.isValid(units, 0, units.length));

  final stats = RunningStats();
  for (final value in [2.0, 4.0, 4.0, 4.0, 5.0, 5.0, 7.0, 9.0]) {
    stats.add(value);
  }
  print('${stats.mean} ${stats.standardDeviation}');

  print(Bearing.degrees(0, 0, -1, -1));
}
```

It prints `true`, then `5.0 2.138089935299395`, then `225.0`. The values are .NET's, and Dart writes a double with
its `.0`.

## How the C# reads in Dart

| C# | Dart |
|---|---|
| a sealed class, a static class | a `final class`, an `abstract final class` with static members |
| a method `IsValid`, a property `Mean` | a method `isValid`, a getter `mean` |
| `int`, `uint`, `long`, `char` | `int` |
| `double` | `double` |
| a parameter `ReadOnlySpan<char> s` of a public method | three parameters, `Object s_a`, a `String` or a `Uint16List`, `s_o` and `s_n` |

[Types, members and statements](/reference/subset/types-members-and-statements), [Numbers](/reference/subset/numbers)
and [Spans](/reference/subset/spans) give the whole lowering.

A small member has `@pragma('vm:prefer-inline')`, which tells `dart compile exe` to inline it.
[What was measured](/reference/subset/what-was-measured-and-what-was-not#small-members-that-dart-inlines) gives the rule.

This is `RunningStats` and `Bearing` of the quickstart, as `swim build` writes them:

<<< @/examples/quickstart/dart/lib/src/logic/running_stats.dart

<<< @/examples/quickstart/dart/lib/src/logic/bearing.dart

## The runtime

The key `runtime` of the target chooses where the files take the features of the [runtime](/reference/runtime) from.

- **Vendored**, the default, writes the file of each feature the units use under `lib/src/runtime`, and the unit's
  library imports it as `'src/runtime/js_math.dart'`. Two libraries built separately each hold their own copy, so
  `swim check` and `swim build` warn of each public member whose signature names a type of the runtime.
- **Published** writes no runtime file. The library imports the feature from the runtime package, as
  `'package:<runtime package>/js_math.dart'`, and `pubspec.yaml` lists the package as a dependency. The target names
  the package in `runtimePackage`, with its `name` and `version`. `swim runtime --target dart --out <folder>` writes
  it, with every feature, under the name `inauguralswim_runtime` unless `--name` gives another.

The compiler, `dart compile` or Flutter's build, drops the members a program does not reach.
[Vendored or published](/reference/runtime#vendored-or-published) and [Who trims](/reference/runtime#who-trims) give
the details.

## What it costs

The lowerings were picked on allocation, measured by hand on Node 22 and Dart 3.14, and Dart compiled for the web was
not measured. [What was measured](/reference/subset/what-was-measured-and-what-was-not) says what was and what was
not. The subset's documents name these costs in Dart:

- **A `long` is Dart's `int`**, which has 64 bits on the VM and in ahead-of-time compilation, so it costs nothing
  there. On the web an `int` is a double: a long past 2^53 loses its low bits, and the bit operators work on 32 bits.
  A library whose longs pass 2^53 does not run in Dart on the web. [Numbers](/reference/subset/numbers)
- **A `byte`, `sbyte`, `short` or `ushort` is an `int` that each conversion wraps**, and an array of them is an
  `Int32List`, of four bytes for each element. [Numbers](/reference/subset/numbers)
- **`stackalloc` of chars, ints or doubles takes a run of an arena** of the runtime, and allocates nothing. Another
  `stackalloc` is a new list. [Spans](/reference/subset/spans#stackalloc)
- **A struct is an object.** A readonly struct allocates once for each struct made, and a struct that is not readonly
  allocates for each copy, where .NET copies the fields in place. Dart's copy makes a field's own struct first, so a
  struct that holds a struct allocates twice for it. [Records and structs](/reference/subset/records-and-structs)
- **A nullable double may be boxed** by Dart's VM. That was not measured. [Nullable values](/reference/subset/nullable-values)
