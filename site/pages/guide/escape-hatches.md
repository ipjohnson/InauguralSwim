# Escape hatches

An escape hatch keeps in C# what does not port, and the rest of the library still transpiles. Reach for one when the
[subset](/guide/the-subset) has no way to write the code, and change the code when it has. Four attributes mark one,
and the package InauguralSwim.Annotations adds them, in the namespace `InauguralSwim`:

| Attribute | When to use it |
|---|---|
| `[Bind]` | Each language has the function in its own library, and the subset has no lowering for it. |
| `[Native]` | A class needs what only each platform has, such as a clock or the formatting of numbers. |
| `[DotNetOnly]` | Only .NET callers need the member, such as an overload over `IEnumerable<T>` or a `ToString` for the debugger. |
| `[TargetName]` | A target's callers should see another name than the one the transpiler gives. |

[Escape hatches](/reference/escape-hatches) in the reference gives each one in full: what the transpiler checks and
what each costs.

## Bind

`[Bind(target, template)]` on a method or a getter writes each call of it as the target's own expression. The C# body
runs on .NET, and the transpiler does not lower it, so it may use anything:

```csharp
using System.Numerics;
using InauguralSwim;

namespace Quickstart;

public static class Bits
{
	[Bind("ts", "Math.clz32({0})")]
	[Bind("dart", "32 - {0}.toUnsigned(32).bitLength")]
	[Bind("java", "Integer.numberOfLeadingZeros({0})")]
	public static int LeadingZeros(int value) => BitOperations.LeadingZeroCount((uint)value);

	public static int Width(int value) => 32 - LeadingZeros(value);
}
```

`{0}` is the first argument. `Width` is `32 - Math.clz32(value)` in TypeScript and
`32 - Integer.numberOfLeadingZeros(value)` in Java, and no target has a member `leadingZeros`. A member needs a
binding for each target that `swim.json` lists, and the transpiler does not check that a template gives .NET's results.
A binding file binds members of .NET and of other libraries in the same way, without an attribute.

## Native

`[Native]` on a class takes the class from a file written by hand in each target's native folder. The C# runs on
.NET, and transpiled code calls the class as it calls any other:

::: code-group

```csharp [C#]
using InauguralSwim;

namespace Quickstart;

[Native]
public static class UnixClock
{
	public static double Milliseconds() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
```

```ts [TypeScript]
// native/ts/logic/UnixClock.ts
export class UnixClock {
	static milliseconds(): number {
		return Date.now();
	}
}
```

```dart [Dart]
// native/dart/logic/unix_clock.dart
abstract final class UnixClock {
  static double milliseconds() => DateTime.now().millisecondsSinceEpoch.toDouble();
}
```

```java [Java]
// native/java/logic/UnixClock.java
package com.example.quickstart.logic;

public final class UnixClock {
	private UnixClock() {
	}

	public static double milliseconds() {
		return (double) System.currentTimeMillis();
	}
}
```

:::

The key `native` of each target in `swim.json` names its folder, as `"native": "native/ts"`, which holds a folder for
each unit. `swim build` copies the files beside the unit's types. A target whose folder has no file for the class fails
the build. The transpiler checks the types of the members that other types call, not that a file declares them, so the
type is written four times, and the four change together.

## DotNetOnly

`[DotNetOnly]` on a type or a member leaves it out of every target. The transpiler does not lower it, so it may use
anything. The quickstart keeps two members of `RunningStats` for .NET callers in a file of their own:

<<< ../../../samples/quickstart/src/RunningStats.DotNet.cs

No target has `AddRange` or this `ToString`. Transpiled code that calls a member for .NET only is refused with the rule
`dotnet-only`, so the library's API in .NET is wider than in the targets.

## TargetName

`[TargetName("name")]` gives a type or a member a name in the output, in every target or in the one `Target` names. The
transpiler writes a name that clashes in a target with a `_` after it, such as a static `toString`, which Dart's
`Object` has as an instance member:

```csharp
using InauguralSwim;

namespace Quickstart;

public static class Temperature
{
	[TargetName("textOf", Target = "dart")]
	public static string ToString(int degrees) => degrees + " degrees";
}
```

TypeScript and Java write `toString`. Dart would write `toString_`, and with the attribute writes `textOf`. The name is
written as it is given, and the transpiler does not check that it is not a word the target reserves.
