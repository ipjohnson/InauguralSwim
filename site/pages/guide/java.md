# Java

The target `java` writes a Maven project of a jar for Java 17 or later. This page uses the quickstart's package, which
[Getting started](/guide/getting-started) writes.

## The package

A `java` target with a `name`, a `version`, a `groupId` and an `artifactId` in `swim.json` writes a project under its
`out` folder:

- `pom.xml`, of the group and the artifact of `swim.json`, with its `dependencies`. Its compiler runs with
  `-Xlint:all -Werror`.
- `src/main/java/<package path>/<unit>/<Type>.java`, a file for each type, in the package `<package>.<unit>`.
  `<package>` is the root package of `swim.json`, `swim` when it gives none.
- `src/main/java/<package path>/runtime/<Feature>.java`, a class for each feature of the runtime that the units use,
  in the package `<package>.runtime`.

The quickstart's `pom.xml`:

<<< @/examples/quickstart/java/pom.xml

Without a `name`, the target writes the same sources with no `pom.xml`, straight under its `out` folder.
[The packages](/reference/config#the-packages) gives the files of each target.

## Build it

```bash
cd out/java
mvn package
```

`mvn package` writes `target/quickstart-1.0.0.jar`. `mvn install` puts the jar in the local Maven repository, and
`mvn deploy` in a repository you publish to.

## Use it from another project

A project depends on the jar by its group, its artifact and its version:

```xml
<dependency>
  <groupId>com.example</groupId>
  <artifactId>quickstart</artifactId>
  <version>1.0.0</version>
</dependency>
```

It imports each type from the unit's package:

```java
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

## How the C# reads in Java

| C# | Java |
|---|---|
| a sealed class, a static class | a `final class`, a `final class` with a private constructor and static members |
| what C# leaves `internal` | `public`, because another unit is another package |
| a method `IsValid`, a property `Mean` | a method `isValid`, a method `mean()` |
| `int`, `long`, `double`, `char` | `int`, `long`, `double`, `char` |
| `uint` | an `int` of the same bits |
| a parameter `ReadOnlySpan<char> s` of a public method | three parameters, `Object s_a`, a `String` or a `char[]`, `s_o` and `s_n` |

[Types, members and statements](/reference/subset/types-members-and-statements), [Numbers](/reference/subset/numbers)
and [Spans](/reference/subset/spans) give the whole lowering.

This is `RunningStats` and `Bearing` of the quickstart, as `swim build` writes them:

<<< @/examples/quickstart/java/src/main/java/com/example/quickstart/logic/RunningStats.java

<<< @/examples/quickstart/java/src/main/java/com/example/quickstart/logic/Bearing.java

## The runtime

The key `runtime` of the target chooses where the files take the features of the [runtime](/reference/runtime) from.

- **Vendored**, the default, writes the class of each feature the units use in the package `<package>.runtime`, and a
  file imports it as `com.example.quickstart.runtime.JsMath`. Each library's copy is in its own package, so the
  classes of two libraries do not clash, and a type of one library's runtime is not the type of the other's. `swim
  check` and `swim build` warn of each public member whose signature names a type of the runtime.
- **Published** writes no runtime class. A file imports the feature from the runtime package, as
  `swim.runtime.JsMath`, and `pom.xml` lists the runtime jar as a dependency. The target names it in `runtimePackage`,
  as `{ "groupId": "inauguralswim", "artifactId": "inauguralswim-runtime", "version": "0.5.0-alpha" }`.
  `swim runtime --target java --out <folder>` writes its project, with every feature.

Java drops nothing by default, and a shrinker such as ProGuard or R8 drops the classes a program does not reach. Each
feature is a class of its own, so under the runtime vendored the jar holds only the classes of the features the units
use. Under published, the runtime jar holds every feature. [Vendored or published](/reference/runtime#vendored-or-published) and
[Who trims](/reference/runtime#who-trims) give the details.

## What it costs

Allocation in Java was not measured. [What was measured](/reference/subset/what-was-measured-and-what-was-not) says
what was and what was not. The subset's documents name these costs in Java:

- **A type argument of a primitive type is boxed**, because Java has none: `List<int>` is `ArrayList<Integer>`. Each
  int outside -128 to 127, each double and each char above 127 that a list or a generic type stores is an allocation,
  and so is each long. [Generics](/reference/subset/generics) and [Lists](/reference/subset/lists)
- **A nullable value is boxed**, so an `int?` outside -128 to 127 and every `double?` allocate.
  [Nullable values](/reference/subset/nullable-values)
- **`stackalloc` is a new array**, which the JVM allocates cheaply, where .NET takes the stack.
  [Spans](/reference/subset/spans#stackalloc)
- **A span returned with its array in a tuple** allocates the tuple at each call, where .NET returns the span in
  registers. A span passed as a parameter allocates nothing. [Spans](/reference/subset/spans)
- **A struct is an object.** A readonly struct allocates once for each struct made, and a struct that is not readonly
  allocates for each copy, where .NET copies the fields in place. [Records and structs](/reference/subset/records-and-structs)
- **A `byte`, `sbyte`, `short` or `ushort` is an `int` that each conversion wraps**, and an array of them is an
  `int[]`, of four bytes for each element. Java's own signed `byte` and `short` are not used.
  [Numbers](/reference/subset/numbers)
- **A `uint` divides, compares and widens by Java's unsigned methods**, a call each, which the JIT inlines. A `long` is
  Java's own, and costs nothing. [Numbers](/reference/subset/numbers)
