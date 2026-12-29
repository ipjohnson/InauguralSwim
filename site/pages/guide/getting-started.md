# Getting started

InauguralSwim reads a C# library and writes a TypeScript, a Dart and a Java package from it, and each package gives
.NET's results. This page takes
[samples/quickstart](https://github.com/ipjohnson/InauguralSwim/tree/main/samples/quickstart) from the install to a call
of its code in each language. Pick a language on any tab, and every sample of the site shows that language.

## What the library must be

The library is a C# project that builds with the .NET 10 SDK. It is a library of logic and algorithms that must behave
the same in several languages, such as a parser, layout code, a checksum or a numeric routine.

Its code keeps to [the subset](/guide/the-subset) of C# that InauguralSwim takes. Spans, `stackalloc`, structs,
records, generics and the common collections are in it. Reflection, `dynamic`, async code and LINQ are not, and
neither is the part of the base class library that the subset's documents do not list. The transpiler refuses what is outside the subset at its file and line, so the build tells
you where the library stands.

The code to transpile lives in folders that `swim.json` names, and each folder belongs to a unit. A unit compiles on
its own, as a .NET project does. A folder named `Platform` is skipped, so code written by hand for each platform can
sit beside the units.

## Install

A library installs InauguralSwim with package references, all of them development dependencies:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Build" Version="0.5.0-alpha" PrivateAssets="all" />
  <PackageReference Include="InauguralSwim.Annotations" Version="0.5.0-alpha" PrivateAssets="all" />
  <PackageReference Include="InauguralSwim.Portable" Version="0.5.0-alpha" PrivateAssets="all" />
</ItemGroup>
```

- **InauguralSwim.Build** is the transpiler and the MSBuild targets that run it. It is the one package every library
  needs, and it needs no tool installed.
- **InauguralSwim.Annotations** adds the attributes of the [escape hatches](/guide/escape-hatches), such as
  `[DotNetOnly]`, as a source file. A library that uses no escape hatch leaves it out.
- **InauguralSwim.Portable** adds `JsMath`, the `Math` functions such as `Atan2` and `Pow` that give the same double in
  .NET and in every target, as source files. A library that calls none of them leaves it out.

`dotnet add package InauguralSwim.Build --prerelease` writes the reference with `PrivateAssets="all"`, and so do the
others. Nothing of InauguralSwim ships with the library. Its package lists no InauguralSwim package as a dependency, and
a pack whose reference has no `PrivateAssets="all"` fails. The attributes are marked `[Conditional]`, so the
library's assembly carries none of them.

## swim.json

`swim.json` in the project's folder lists the units and the targets to write. The quickstart's has one unit, `logic`,
read from `src`, and the three targets, each with its out folder and a package name:

<<< ../../../samples/quickstart/swim.json

The Java target names the root package, under which the unit is the package `com.example.quickstart.logic`, and the
Maven group and artifact. [swim.json](/reference/config) gives every key.

## Check the library with dotnet build

```bash
cd samples/quickstart
dotnet build
```

`dotnet build` compiles the library, then runs `swim check` on the units when the project's folder holds `swim.json`. A
construct outside the subset fails the build with an error at its file and line, which an editor shows at that line:

```text
/path/to/quickstart/src/Totals.cs(10): error SWIMlinq: Enumerable.Sum is LINQ, which is not in the subset. Write a loop.
```

The word after `SWIM` is the rule. [The subset](/guide/the-subset) says what to do about a refusal.
`<SwimCheck>false</SwimCheck>` in the project turns the check off.

## Write the packages with dotnet build -t:SwimBuild

```bash
dotnet build -t:SwimBuild
```

`-t:SwimBuild` runs `swim build`, which writes each target of `swim.json` as a package under `out`. It does not compile
the project, and `-t:Build;SwimBuild` does both. `-p:SwimTarget=ts` writes the one target it names. When a construct
is refused, `swim build` writes nothing.

`out` then holds a package of each language:

```text
out/ts/     package.json, tsconfig.json
            src/logic.ts, src/logic/Bearing.ts, Luhn.ts, RunningStats.ts
            src/runtime/<feature>.ts
out/dart/   pubspec.yaml, analysis_options.yaml
            lib/logic.dart, lib/src/logic/bearing.dart, luhn.dart, running_stats.dart
            lib/src/runtime/<feature>.dart
out/java/   pom.xml
            src/main/java/com/example/quickstart/logic/Bearing.java, Luhn.java, RunningStats.java
            src/main/java/com/example/quickstart/runtime/<Feature>.java
```

Each type of the C# is a file of its own in every target. `runtime` holds the features of the
[runtime](/reference/runtime) that the units use, and no other. `Bearing` calls `JsMath.Atan2`, so each runtime holds
`js_math`. `swim build` does not delete what is already in `out`.

This is `Luhn` and what each target writes for it:

::: code-group

<<< ../../../samples/quickstart/src/Luhn.cs [C#]

<<< @/examples/quickstart/ts/src/logic/Luhn.ts [TypeScript]

<<< @/examples/quickstart/dart/lib/src/logic/luhn.dart [Dart]

<<< @/examples/quickstart/java/src/main/java/com/example/quickstart/logic/Luhn.java [Java]

:::

A `ReadOnlySpan<char>` parameter of a public method is three parameters in every target: a string or an array of UTF-16
units, an offset into it and a length. [Spans](/reference/subset/spans) gives the lowering of each span construct.

## Build each package

Each package builds with its language's own tools:

::: code-group

```bash [TypeScript]
cd out/ts
npm install
npx tsc
```

```bash [Dart]
cd out/dart
dart pub get
dart analyze
```

```bash [Java]
cd out/java
mvn package
```

:::

`npx tsc` compiles `src` to `dist`. `mvn package` writes `target/quickstart-1.0.0.jar`, and `mvn install` puts it in
the local Maven repository, where another project finds it.

## Call it

A .NET program references the library as it references any other. A program in another language depends on the
package by its name, as the pages of [TypeScript](/guide/typescript), [Dart](/guide/dart) and [Java](/guide/java)
show, and calls the same types:

::: code-group

```csharp [C#]
using Quickstart;

Console.WriteLine(Luhn.IsValid("79927398713"));

var stats = new RunningStats();
foreach (var value in new[] { 2.0, 4, 4, 4, 5, 5, 7, 9 })
	stats.Add(value);
Console.WriteLine($"{stats.Mean} {stats.StandardDeviation}");

Console.WriteLine(Bearing.Degrees(0, 0, -1, -1));
```

```ts [TypeScript]
import { Bearing, Luhn, RunningStats } from 'quickstart/logic';

// A span parameter takes a string or an array of UTF-16 units, an offset and a length.
const number = '79927398713';
const units = new Uint16Array(number.length);
for (let i = 0; i < number.length; i++) units[i] = number.charCodeAt(i);
console.log(Luhn.isValid(units, 0, units.length));

const stats = new RunningStats();
for (const value of [2, 4, 4, 4, 5, 5, 7, 9]) stats.add(value);
console.log(stats.mean, stats.standardDeviation);

console.log(Bearing.degrees(0, 0, -1, -1));
```

```dart [Dart]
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

```java [Java]
import com.example.quickstart.logic.Bearing;
import com.example.quickstart.logic.Luhn;
import com.example.quickstart.logic.RunningStats;

public final class Main {
	public static void main(String[] args) {
		// A span parameter takes a string or an array of chars, an offset and a length.
		char[] units = "79927398713".toCharArray();
		System.out.println(Luhn.isValid(units, 0, units.length));

		RunningStats stats = new RunningStats();
		for (double value : new double[] { 2, 4, 4, 4, 5, 5, 7, 9 }) {
			stats.add(value);
		}
		System.out.println(stats.mean() + " " + stats.standardDeviation());

		System.out.println(Bearing.degrees(0, 0, -1, -1));
	}
}
```

:::

Each prints that the number is valid, the mean 5 and the standard deviation 2.138089935299395, and the bearing 225.
A member's name starts lower case in every target, and a property is a getter in TypeScript and Dart and a method in
Java.

## Next

- [The subset](/guide/the-subset): how to think about what the transpiler takes, and what to do about a refusal.
- [TypeScript](/guide/typescript), [Dart](/guide/dart) and [Java](/guide/java): each package, its runtime and its costs.
- [Escape hatches](/guide/escape-hatches): what to do with code that does not port.
