# Escape hatches

An escape hatch keeps in C# what does not port, without losing the rest of the library. Four attributes mark it:

| Attribute | On | What the targets get |
|---|---|---|
| `[Bind(target, template)]` | a method or a getter | Each call written as the target's own expression, with its import. |
| `[Native]` | a class or a static class | The type from a file written by hand in each target's native folder. |
| `[DotNetOnly]` | a type or a member | Nothing. Transpiled code that uses it is refused. |
| `[TargetName("name")]` | a type or a member | The type or member under that name, in every target or in the one `Target` names. |

The attributes are in the package InauguralSwim.Annotations, in the namespace `InauguralSwim.Annotations`. It targets
netstandard2.0 and has no dependency, so any library references it:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Annotations" Version="0.1.0-alpha" />
</ItemGroup>
```

The transpiler finds the attributes by their full names, such as `InauguralSwim.Annotations.NativeAttribute`. It does
not reference the package. When the sources do not declare an attribute, the transpiler compiles its declaration from
the package's own source with them.

`tests/InauguralSwim.Tests/Samples/Bound.cs` binds members, and `FixedText.cs` and `PriceText.cs` use the other three.
Every target runs them in `TranspileTests`.

## Bind

`[Bind(target, template)]` on a static method, an instance method or a getter binds the member to a target's own
library. The C# body runs on .NET, and the transpiler does not lower it, so it may use anything. In the target, each call
of the member is written as the template.

**When to use it.** For a function that each language has in its own library and the subset has no lowering for, such
as a count of leading zero bits or an upper case of text, or for a library of the target's that the author depends on.

```csharp
using InauguralSwim.Annotations;

internal static class Trig
{
	[Bind("ts", "Math.sin({0})")]
	[Bind("dart", "math.sin({0})", Import = "dart:math as math")]
	[Bind("java", "Math.sin({0})")]
	public static double Sin(double x) => Math.Sin(x);
}
```

`Trig.Sin(angle * 2.0)` is `Math.sin(angle * 2.0)` in TypeScript and Java and `math.sin(angle * 2.0)` in Dart, whose
library imports `dart:math` as `math`. The class `Trig` is written with no member `sin`.

### The template

- **`{0}`, `{1}` and so on are the arguments**, by the parameter's position, after named and optional arguments are
  put in the order of the parameters, as [subset.md](subset.md#types-members-and-statements) gives it.
- **`{this}` is the receiver** of an instance member: the object the call is made on, or `this` when the call names no
  object.
- **`{{` and `}}` write a brace.**
- **A value is written in brackets unless it is one term or fills an argument**, so `({0} & 0xFFFFFFFF).bitLength` of
  `x >> 3` is `((x >> 3) & 0xFFFFFFFF).bitLength`, and `Math.sin({0})` of it is `Math.sin(x >> 3)`. A template that is
  more than one term, such as `32 - {0}`, is written in brackets inside another expression.
- **The template names a member of the output by its name there.** An auto-property `Text` is the field `text` in every
  target, as [subset.md](subset.md#types-members-and-statements) gives it, so a template reads it as `{this}.text`.

### What a file imports

`Import` of a binding is what a file that calls the member imports. Each file that calls it imports it once, however
many calls and bindings name it.

| Target | `Import` | What the file writes |
|---|---|---|
| `ts` | what TypeScript writes after `import`: `{ sin, cos } from 'mathjs'`, `* as m from 'mathjs'` or `m from 'mathjs'` | `import { cos, sin } from 'mathjs';` in the type's file. The names that bindings take from one module are one import of it. |
| `dart` | a library, `dart:name` or a path that ends in `.dart`, then `as` a prefix, or `show` or `hide` and names: `dart:math as math` | `import 'dart:math' as math;` in the unit's library, which its parts share. The library writes an import once, so a binding and an intrinsic that both import `dart:math` as `math` share one. |
| `java` | the full name of a class: `java.util.Locale` | `import java.util.Locale;` in the type's file. |

A file that calls no bound member does not import what the bindings import.

### Each value once and in C#'s order

C# evaluates the receiver and the arguments once each, in order. When every binding of the member writes them once
each and in that order, the output writes them in place. When a binding writes one twice, not at all, or out of order,
each one that is not a name or a constant is read into a local before the statement that holds the call, in C#'s order,
in every target. A name is a local, a parameter, `this` or a field of `this` or of a type. A constant is a literal or a
`const`.

```csharp
[Bind("ts", "{0} * {0}")]
[Bind("dart", "{0} * {0}")]
[Bind("java", "{0} * {0}")]
public static int Square(int value) => value * value;
```

`var squared = Bits.Square(label.Next());` is `let t1_b: number = label.next(); let squared: number = t1_b * t1_b;`
in TypeScript, and `Bits.Square(count)` is `count * count`.

The local is declared before the statement, so the statement evaluates the call once, and what it evaluates before the
call has no side effect. A call whose values need locals is refused with the rule `binding` in a loop's condition, in a
`for` statement's header, on the right of `&&`, `||` or `??`, in a branch of `?:`, in a lambda's expression, in an arm
of a switch expression, in an object initializer, in a field's initializer, in `: this(...)`, and after a value with a
side effect in its statement. Assign the values to locals first.

### What the transpiler checks

Each problem has the rule `binding`.

- **A member with a binding has one for each target listed.** A member bound for `ts` and `dart` is refused when
  swim.json lists `java`, with the text `Trig.Sin has a binding for dart and ts and none for java, which swim.json
  lists.`, at the line of the member's name. It transpiles when `java` is not listed. A member is refused for this when
  no code calls it, too.
- **A template is checked when it is read**, at the attribute's line: a placeholder other than `{this}` and an index,
  an index past the parameters, `{this}` of a static member, a brace without its pair, and an empty template.
- **The target is one of `ts`, `dart` and `java`**, and a member has one binding for each.
- **`Import` has the form of its target**, as the table above gives it, at the attribute's line.
- **The member is one the output can call**, at the line of its name: a method that is not generic, not an extension
  method, and not virtual, abstract or override, or a property with a getter and no setter. Each parameter is one value
  of a type of the subset, so not a span and not `ref`, `out`, `in` or `params`, and the return is a type of the subset
  and not a span.
- **The member is called.** A bound method made a delegate, as `Step step = Trig.Sin;`, is refused.
- **A binding is on the property**, not on its getter.

### What it costs

- **The transpiler does not check that a template gives .NET's results**, or that it compiles. The author's tests do,
  and the target's compiler, `tsc`, `dart analyze` or `javac`, refuses a template it cannot read. The functions of
  `Math` whose results IEEE 754 does not fix, such as `Math.Sin`, may give other bits in each engine, which is why
  [subset.md](subset.md#numbers) leaves them out.
- **A call costs what the template costs**, with no call of its own. A value read into a local costs the local.
- **A local is declared in every target** when one target's template needs it, because the targets share one tree.
- **A package the template imports is the author's to add** to the target's package. A binding that imports a module
  other than a platform's, such as `mathjs`, needs it in the package's dependencies.

`tests/InauguralSwim.Tests/Samples/Bound.cs` binds static methods, a static getter with an import in Dart, a template
that writes its argument twice, and an instance method with `{this}` and an import in Java. Every target runs it in
`TranspileTests` and gives .NET's results.

## Native

A type marked `[Native]` is compiled and runs on .NET as it is. The transpiler does not lower its body, so the body may
use anything. Each target takes the type from a file the author writes by hand in the target's native folder.

**When to use it.** For what the subset has no lowering for and each language has in its own library: the formatting
of numbers, a clock, a hash of the platform. Transpiled code calls the type as it calls a transpiled one.

### The native folder

`native` of a target in [swim.json](config.md#targets) names its native folder. The folder holds a folder per unit,
as the target's output does, and the file of each native type in its unit's folder:

| Target | The file of the type `FixedText` of the unit `samples` | Where `swim build` copies it |
|---|---|---|
| `ts` | `samples/FixedText.ts`, which exports the class `FixedText` | `src/samples/FixedText.ts`, beside the unit's types |
| `dart` | `samples/fixed_text.dart`, a library that declares the class `FixedText` | `lib/src/samples/fixed_text.dart`, beside the unit's parts |
| `java` | `samples/FixedText.java`, the public class `FixedText` of the package `<package>.samples` | `src/main/java/<package path>/samples/FixedText.java` |

- `swim build` copies the whole folder into the folder of the units: `src` or the out folder in TypeScript, `lib/src`
  or the out folder in Dart, and the folder of the root package in Java. A file that no native type names, such as a
  helper of the native files, is copied too. A file in a folder or of a name that starts with a dot is not.
- Transpiled code imports a native type from its file as it imports a transpiled type. The TypeScript module of the
  unit exports it. The Dart library of the unit imports it when the unit's parts name it, and exports it, so another
  unit that imports the library has it. A Java file of another unit imports it from the unit's package.
- A Dart native file is a library, not a part. It imports what it uses itself, the unit's library included.
- A Java native file declares the package of its unit, `<package>.<unit>`. The build refuses it otherwise.

### What the files give

A native type's files give what transpiled code calls, under the names the targets give each member:

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| a constructor `FixedText(int digits)` | `constructor(digits: number)` | `FixedText(int digits)` | `public FixedText(int digits)` |
| a method `Format` | `format(...)` | `format(...)` | `format(...)` |
| a property `Digits` | a getter `get digits()` | a getter or a final field `digits` | a method `digits()` |
| a field `Epoch` | a field `Epoch` | a field `Epoch` | a field `Epoch` |
| a static member | a static member | a static member | a static member |

The types are those of [subset.md](subset.md): an `int` is a `number`, a `char` a UTF-16 unit, and so on. A span
parameter is three parameters, its array, its offset and its length.

### What the transpiler checks

- **The members other types call take and give types of the subset.** These are the members that are public, internal
  or protected internal and not marked `[DotNetOnly]`. A member that takes or gives a type without a lowering is
  refused with the rule `native` at the member. So is one that returns a span, an overloaded method, a generic method,
  an indexer, an operator, an event, a `ref`, `out`, `in` or `params` parameter, a parameter with a default, and a
  second constructor, because TypeScript and Dart have one. A private member may be anything.
- **The type is a class that is not generic.** A record and a generic class are refused with the rule `native`. C#
  refuses the attribute on a struct, an enum or a delegate, with the rule `csharp`.
- **Each target's native folder holds the type's file.** A target whose native folder has no file for a native type,
  or that swim.json gives no native folder, fails `swim build` and `swim check` with the type's file and line and the
  rule `native`, and nothing is written. Each target listed is checked.
- **A native file is not in the place of a file the transpiler writes.** Such a file is refused with the rule `native`
  at the file.

### An example

```csharp
using System.Globalization;
using InauguralSwim.Annotations;

[Native]
internal sealed class FixedText
{
	private readonly string _format;

	public FixedText(int digits)
	{
		Digits = digits;
		_format = "F" + digits.ToString(CultureInfo.InvariantCulture);
	}

	public int Digits { get; }

	public string Format(double value) => value.ToString(_format, CultureInfo.InvariantCulture);
}
```

`tests/InauguralSwim.Tests/Native` holds its three files. The Java file is:

```java
package example.swim.samples;

import java.math.BigDecimal;
import java.math.RoundingMode;

public final class FixedText {
	private final int digits;

	public FixedText(int digits) {
		this.digits = digits;
	}

	public int digits() {
		return digits;
	}

	public String format(double value) {
		BigDecimal rounded = new BigDecimal(value).setScale(digits, RoundingMode.HALF_EVEN);
		String text = rounded.toPlainString();
		return rounded.signum() == 0 && Math.copySign(1.0, value) < 0 ? "-" + text : text;
	}
}
```

### What it costs

- **The transpiler does not check that the files give .NET's results.** The author's tests do. `FixedText` shows why:
  .NET's `F` format rounds an exact tie to even and writes the sign of a negative value that rounds to zero.
  TypeScript's `toFixed` and Dart's `toStringAsFixed` round a tie away from zero, `toFixed` writes `-0` as `0.00`, and a
  `BigDecimal` has no negative zero. Each file corrects for what its language does differently.
- **The type is written four times**, once in C# and once per target, and the four change together.
- **The transpiler checks the members' types, not that a file declares them.** A file that misses a member or takes
  another type fails in the target's own compiler, `tsc`, `dart analyze` or `javac`, or at run time in a target
  without types.

## DotNetOnly

A type or a member marked `[DotNetOnly]` is left out of every target. The transpiler does not lower it, so it may use
anything. A member of a type for .NET only is for .NET only too.

**When to use it.** For what only .NET callers need: an override of `ToString` for the debugger, a convenience method
over `string` or `List<T>`, an overload that takes a .NET type, logging, or a nested type that serves them.

- **Transpiled code that uses it is refused** with the rule `dotnet-only` at the line of the use: a call, a read of a
  field or a property, a constructor, a constant of an enum, or a type named in a signature or a local. A line that
  names a type for .NET only and its member holds one refusal.
- **A member for .NET only is not an overload of the others in the output.** A type may keep a method `Twice(int)` for
  every target and a method `Twice(long)` for .NET, and the targets without overloads write `twice` without naming it
  by its parameters.
- A native type's member for .NET only is not one the native files give.

### An example

```csharp
internal static class PriceText
{
	public static string ToString(int cents) => new FixedText(2).Format(cents / 100.0);

	[DotNetOnly]
	public static string LogLine(int cents) => $"{cents} cents are {ToString(cents)}";
}
```

No target has `LogLine`, and its string interpolation, which the subset refuses, is not lowered.

### What it costs

The library's API differs between .NET and the targets. A caller in a target cannot call what is for .NET only, and the
transpiled code of the library cannot either.

## TargetName

`[TargetName("name")]` gives a type or a member the name in the output. `[TargetName("name", Target = "dart")]` gives it
for one target, and a name for one target is taken over a name for every target. A symbol takes at most one name for
every target and one per target.

**When to use it.** When the name C# gives clashes in a target: with a member every object or function has there, with
a word the target reserves, or with the name a hand-written native file uses.

- **The name is written as given.** A method's name otherwise has its first letter lower case in every target, as
  [subset.md](subset.md#types-members-and-statements) says. A name given by TargetName is not changed.
- **A renamed type's files take the name**, such as `Ledger.ts` and `ledger.dart`, and every unit that names the type
  imports it by that name.
- The name is letters, digits and `_`, not starting with a digit. A name that is not, a target that is not `ts`, `dart`
  or `java`, two names for one target, a name on a span field and a name on an overloaded method are refused with the
  rule `target-name`. A target without overloads names each overload by its parameters, as [subset.md](subset.md)
  says. Two types of one name in a target's output are refused with the rule `type`.
- **An auto-property's name is its field's.** The targets write an auto-property as a field, and TargetName names
  that field.

### An example

Dart refuses a static member that has the name of an instance member of `Object`, as `toString` is, with
`conflicting_static_and_instance`. TypeScript and Java take it:

```csharp
[TargetName("textOf", Target = "dart")]
public static string ToString(int cents) => new FixedText(2).Format(cents / 100.0);
```

TypeScript writes `static toString(cents: number): string`, Java `public static String toString(int cents)`, and Dart
`static String textOf(int cents)`, with every call of it in Dart as `PriceText.textOf(cents)`.

### What it costs

A caller in each target uses the target's name, so the API differs between the targets where the names differ. The
transpiler does not check that a name is not a word a target reserves.

## A folder that is not transpiled

A unit's `exclude` in swim.json, `**/Platform/**` by default, leaves files out of the unit. An excluded file is not
compiled at all, so transpiled code cannot name its types, and the build of the unit's sources fails with the rule
`csharp` where it does. It is for code the library keeps beside its units that no transpiled code calls, such as the
.NET side of a platform that is written by hand in each language.

A native type and a type for .NET only are compiled with the unit, so transpiled code may name them. Transpiled code
calls a native type in every target, and is refused where it uses a type for .NET only.
