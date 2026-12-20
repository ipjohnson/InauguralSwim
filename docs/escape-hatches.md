# Escape hatches

An escape hatch keeps in C# what does not port, without losing the rest of the library. Four attributes mark it:

| Attribute | On | What the targets get |
|---|---|---|
| `[Bind(target, template)]` | a method or a getter | Each call written as the target's own expression, with its import. |
| A [binding file](#binding-files) of swim.json | a method, a constructor, a getter or a class of another assembly | The same as Bind, and a class written as the target's own type, with its import. |
| `[Native]` | a class or a static class | The type from a file written by hand in each target's native folder. |
| `[DotNetOnly]` | a type or a member | Nothing. Transpiled code that uses it is refused. |
| `[TargetName("name")]` | a type or a member | The type or member under that name, in every target or in the one `Target` names. |

The attributes are in the package InauguralSwim.Annotations, in the namespace `InauguralSwim`. The package is one source
file, `Annotations.cs`, which compiles into the project as four internal classes. It has no assembly and no dependency,
and the file compiles in C# 7.3 and later, so any library references it:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Annotations" Version="0.2.0-alpha" PrivateAssets="all" />
</ItemGroup>
```

`dotnet add package InauguralSwim.Annotations --prerelease` writes the reference with `PrivateAssets` too. The package
InauguralSwim.Portable is source files in the same way, of the class `JsMath`, which every target writes as the feature
`js_math`, as [runtime.md](runtime.md#jsmath-of-inauguralswimportable) gives.

Nothing of the package ships with the library:

- **No dependency.** The package is a development dependency, and `PrivateAssets="all"` keeps it out of the library's
  package. A pack of a project whose reference of InauguralSwim.Annotations or InauguralSwim.Build has no
  `PrivateAssets="all"` fails with an error that says so.
- **No attribute.** Each attribute is marked `[Conditional("INAUGURALSWIM_ANNOTATIONS")]`, so the compiler writes no use
  of it into the assembly. The assembly holds the four classes, which are internal, and no type or member carries one.
  A project that defines `INAUGURALSWIM_ANNOTATIONS` keeps the uses.
- **Internal classes.** Two assemblies that both reference the package each have their own copy. When one sees the
  other's internals, by `InternalsVisibleTo`, it gets the warning CS0436 for each attribute it uses.

The transpiler reads the unit's folders, not the project, so it does not see the package's file. It compiles the same
file, which it carries, with the sources, and finds the attributes by their full names, such as
`InauguralSwim.NativeAttribute`. A source that declares a type of one of those names is refused with the rule `csharp`
at the type.

`tests/InauguralSwim.Tests/Samples/Bound.cs` binds members, and `FixedText.cs` and `PriceText.cs` use the other three.
Every target runs them in `TranspileTests`.

## Bind

`[Bind(target, template)]` on a static method, an instance method or a getter binds the member to a target's own
library. The C# body runs on .NET, and the transpiler does not lower it, so it may use anything. In the target, each call
of the member is written as the template.

**When to use it.** For a function that each language has in its own library and the subset has no lowering for, such
as a count of leading zero bits or an upper case of text, or for a library of the target's that the author depends on.

```csharp
using InauguralSwim;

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
  put in the order of the parameters, as [subset/types-members-and-statements.md](subset/types-members-and-statements.md) gives it.
- **`{this}` is the receiver** of an instance member: the object the call is made on, or `this` when the call names no
  object.
- **`{{` and `}}` write a brace.**
- **A value is written in brackets unless it is one term or fills an argument**, so `({0} & 0xFFFFFFFF).bitLength` of
  `x >> 3` is `((x >> 3) & 0xFFFFFFFF).bitLength`, and `Math.sin({0})` of it is `Math.sin(x >> 3)`. A template that is
  more than one term, such as `32 - {0}`, is written in brackets inside another expression.
- **The template names a member of the output by its name there.** An auto-property `Text` is the field `text` in every
  target, as [subset/types-members-and-statements.md](subset/types-members-and-statements.md) gives it, so a template reads it as `{this}.text`.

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
call has no side effect, or is `AsSpan` of such a value, or is a call of the sources that returns a span, which is read
into locals before the statement in its turn. The collection of a `foreach` is evaluated once before the loop, so a
call there is read so too.

On the right of `&&` or `||` and in a branch of `?:`, where the operator itself could be read before the statement, the
operator is written as statements before it. `a && Bits.Square(label.Next()) > 0` is
`let t2_b: boolean = a; if (t2_b) { let t1_b: number = label.next(); t2_b = t1_b * t1_b > 0; }`, and the statement
reads `t2_b`. A conditional is a local that an `if` assigns from the branch C# takes, after that branch's locals. So
the call runs only when C# runs it.

A call whose values need locals is refused with the rule `binding` in a loop's condition, in a `for` statement's
header, on the right of `??`, in a lambda's expression, in an arm of a switch expression, in an object initializer after
a member that is not a field or an auto-property or whose value has a side effect, in a field's initializer, in
`: this(...)`, and after a value with a side effect in its statement. Assign the values to locals first.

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
  of a type of the subset, so not a span and not `ref`, `out` or `in`, and the return is a type of the subset and not a
  span. A `params` array is passed whole, and a call that gives its elements one by one is refused with the rule
  `call`.
- **The member is called.** A bound method made a delegate, as `Step step = Trig.Sin;`, is refused.
- **A binding is on the property**, not on its getter.

### What it costs

- **The transpiler does not check that a template gives .NET's results**, or that it compiles. The author's tests do,
  and the target's compiler, `tsc`, `dart analyze` or `javac`, refuses a template it cannot read. The functions of
  `Math` whose results IEEE 754 does not fix, such as `Math.Sin`, may give other bits in each engine, which is why
  [subset/numbers.md](subset/numbers.md) leaves them out.
- **A call costs what the template costs**, with no call of its own. A value read into a local costs the local.
- **A local is declared in every target** when one target's template needs it, because the targets share one tree.
- **A package the template imports is the author's to add** to the target's package. A binding that imports a module
  other than a platform's, such as `mathjs`, needs it in the `dependencies` of its target in
  [swim.json](config.md#targets), which the target's manifest lists.

`tests/InauguralSwim.Tests/Samples/Bound.cs` binds static methods, a static getter with an import in Dart, a template
that writes its argument twice, and an instance method with `{this}` and an import in Java. Every target runs it in
`TranspileTests` and gives .NET's results.

## Binding files

A binding file binds members and classes that the sources do not declare, such as those of .NET or of a library the
sources reference. It is JSON, and swim.json lists it in [`bindings`](config.md#bindings-and-references). Each key is
the documentation comment id of what it binds, as the C# compiler writes it in a documentation file, and its value
has a key for each target.

**When to use it.** For a member of .NET or of another assembly that has a function of the target's own library, where
the author cannot put Bind on the member.

```json
{
  "M:System.Math.Log(System.Double)": {
    "ts": { "template": "Math.log({0})" },
    "dart": { "template": "math.log({0})", "import": "dart:math as math" },
    "java": { "template": "Math.log({0})" }
  }
}
```

`Math.Log(value)` is `Math.log(value)` in TypeScript, `math.log(value)` in Dart and `Math.log(value)` in Java. The
transpiler refuses `Math.Log` without a binding, because each engine computes it its own way. A library that takes each
engine's bits binds it so.

### What an id binds

| Id | What it binds | Keys of a target |
|---|---|---|
| `M:Namespace.Type.Method(Type,Type)` | a method, or one overload of it | `template`, `import` and `feature`, or `feature` alone of a feature of C# |
| `M:Namespace.Type.#ctor(Type)` | a constructor, whose call `new Type(...)` is the template | `template`, `import` and `feature` |
| `P:Namespace.Type.Property` | the getter of a property | `template`, `import` and `feature` |
| `T:Namespace.Type` | a class, which a field, a parameter, a return or a local is written as | `type`, `import` and `feature` |

- **A template is the template of [Bind](#the-template)**, with `{this}` the receiver of an instance member, and an
  import has the form of [its target](#what-a-file-imports). A constructor has no `{this}`.
- **A `StringComparison`, an `IFormatProvider` and a `StringSplitOptions` are not numbered.** A call passes
  `StringComparison.Ordinal`, `CultureInfo.InvariantCulture` and `StringSplitOptions.None` for them, the transpiler checks
  it, and the output leaves them out. So `{0}` of `M:System.String.StartsWith(System.String,System.StringComparison)` is
  the string. Another comparison or culture is refused at the call with the rule `culture`, another option with the rule
  `call`, as [subset/strings.md](subset/strings.md) gives.
- **A property of .NET may have a setter.** Its binding is of the getter, and an assignment to it is refused at the
  assignment with the rule `binding`, as `StringBuilder.Length = 0` is.
- **The type of a class is what the target writes** for a field, a parameter, a return or a local of the class, such
  as `string[]`, `StringBuffer` or `StringBuilder`. A file that writes the type imports its `import`, and a file that
  only calls a member of the class does not. A member of the class that returns it or takes it is in the subset once
  the class is bound.
- **Each value once and in C#'s order** holds as for Bind.
- **`feature` names the feature of the runtime the binding needs**, a built-in one or one the file lists, as
  [Features of a binding file](#features-of-a-binding-file) gives. A binding whose template is the target's own API
  names none.
- **`feature` alone, of a feature of C#, calls the feature's member.** The binding has no template and no import, and
  each call is a call of the static method of the feature's class with the bound method's name, parameters and return,
  as [runtime.md](runtime.md#a-feature-of-c) gives. `{ "feature": "math_clamp" }` of
  `M:System.Math.Clamp(System.Double,System.Double,System.Double)` calls `MathClamp.Clamp(double, double, double)`.
  The method of an instance member takes the receiver first, as `StringTrim.Trim(string)` of `string.Trim()`. A
  binding whose every target calls a feature of C# may have an out parameter, which the feature's method takes as its
  own, as `int.TryParse(string, out int)` does. Only a method of .NET is bound this way.

The built-in binding file binds `StringBuilder`, its constructor, three overloads of `Append`, `Length` and `ToString`.
TypeScript takes the class of the feature `string_builder`, and Dart and Java their own:

```json
{
  "T:System.Text.StringBuilder": {
    "ts": { "type": "StringBuilder", "feature": "string_builder" },
    "dart": { "type": "StringBuffer" },
    "java": { "type": "StringBuilder" }
  },
  "M:System.Text.StringBuilder.#ctor": {
    "ts": { "template": "new StringBuilder()", "feature": "string_builder" },
    "dart": { "template": "StringBuffer()" },
    "java": { "template": "new StringBuilder()" }
  },
  "M:System.Text.StringBuilder.Append(System.Char)": {
    "ts": { "template": "{this}.append(String.fromCharCode({0}))" },
    "dart": { "template": "({this}..writeCharCode({0}))" },
    "java": { "template": "{this}.append({0})" }
  }
}
```

`var text = new StringBuilder();` is `let text: StringBuilder = new StringBuilder();` in TypeScript, `StringBuffer text =
StringBuffer();` in Dart and `StringBuilder text = new StringBuilder();` in Java. Each `Append` gives the builder, so
Dart writes a cascade and calls chain. `Samples/Framework.cs` and `Samples/CsvText.cs` use them, and every target runs
them in `TranspileTests` and gives .NET's results.

### Features of a binding file

A binding file may list features of the runtime of its own, with their files, so it is a pack:
[runtime.md](runtime.md#a-pack) gives what a feature is and how its files are written. The key `features` lists them
in the form of `src/InauguralSwim/Runtime/features.json`, each with the features it needs. The key `featureFolder` is
the path of their folder, relative to the binding file. It holds a folder per target, and each feature's file in it is
named as the target writes it: `ts/<feature>.ts`, `dart/<feature>.dart` and `java/<Feature>.java`.

```json
{
  "features": {
    "round_digits": { "needs": [] }
  },
  "featureFolder": "Features",
  "M:System.Math.Round(System.Double,System.Int32)": {
    "ts": { "template": "roundDigits({0}, {1})", "feature": "round_digits" },
    "dart": { "template": "roundDigits({0}, {1})", "feature": "round_digits" },
    "java": { "template": "RoundDigits.round({0}, {1})", "feature": "round_digits" }
  }
}
```

A file that calls `Math.Round(value, 2)` writes `roundDigits(value, 2)` and imports `roundDigits` from
`../runtime/round_digits.ts` in TypeScript, its unit's library imports `runtime/round_digits.dart` in Dart, and it imports
`<package>.runtime.RoundDigits` in Java. The transpiler writes the feature's file only in a build that calls the member.
The tests' `bindings.json` is this pack, and every target runs it and gives .NET's results. The built-in binding file
binds `Math.Round(System.Double,System.Int32)` too, to the feature `math_round`, and the pack's entry replaces it, as
an author's entry does.

### The built-in binding file

`src/InauguralSwim/bindings.json` ships with the transpiler. It binds the seven functions of `Math` of
[subset/numbers.md](subset/numbers.md), of `int` and `double`, `Math.Clamp` and `double.IsNaN`, with the templates and the
feature `math_clamp` of C# that table gives, `Math.Round` with digits, `Math.Min` and `Math.Max` of the other integers,
`BitOperations.PopCount`, `double.IsInteger`, `double.Equals` and `Convert.FromBase64String`, and the members of
strings, `StringBuilder`, `int.ToString`, `long.ToString`, `uint.ToString`, `int.Parse`, `int.TryParse` and
`char.ToString` of [subset/strings.md](subset/strings.md). An
author's entry for one of its ids replaces the built-in entry, all of its targets with it:

```json
{
  "M:System.Math.Abs(System.Int32)": {
    "ts": { "template": "abs32({0})", "import": "{ abs32 } from './abs.ts'" },
    "dart": { "template": "{0}.abs()" },
    "java": { "template": "StrictMath.abs({0})" }
  }
}
```

### What the transpiler checks

Each problem has the rule `binding`, at the file and the line of the id, or of the target for a template, a type or an
import.

- **The checks of Bind**: a member or a class has a binding for each target swim.json lists, a template and an import
  are read as Bind reads them, and the member is one the output can call. An override is taken when its class or the
  member is sealed, as `StringBuilder.ToString` is, because every call of it is of that class.
- **An id matches a symbol of the compilation**, the sources with the framework and the assemblies of `references`.
  An id that matches none is refused with its text, as `M:System.Math.Nope matches no symbol of the compilation.`
- **An id is not of a symbol of the sources**, which Bind binds.
- **An id starts with `M:`, `P:` or `T:`**, and names a method, a constructor, a property, an indexer of .NET, or a
  class that is not generic or static. A getter is bound by the id of its property, and an indexer by the id of its
  property `Item`, as `P:System.Text.StringBuilder.Item(System.Int32)`, whose template writes a read of an element: an
  element that is written is refused. The keys `features` and `featureFolder` are not ids.
- **A target is one of `ts`, `dart` and `java`**, with the keys of the table above and no other, each a string.
- **An id is bound once.** A file that binds an id twice, and two files of swim.json that bind one id, are refused at
  the second.
- **The file is a JSON object.** A file that is not JSON is refused at the line of its error.
- **A binding's feature is a feature with a file for the binding's target**, refused at the target's line. A feature
  of C# has one in every target.
- **A binding of a feature of C# names no template and no import**, and a binding of a feature written by hand has a
  template. A bound type takes a feature written by hand. A target's entry with neither a template nor a feature is
  refused. Each is refused at the target's line.
- **The member that a binding of a feature of C# calls exists.** The bound member is a static method, and the feature's
  class has a static method of its name, its types of parameters and its return. Each is refused at the target's line.
- **A feature's name is lower case letters, digits and `_`, starting with a letter**, and is not the name of a
  built-in feature or of a feature another binding file lists. Its only key is `needs`, the names of features. Each is
  refused at the feature's line.
- **A feature has a file in the feature folder for one target at least**, and a target takes the file: a Java file
  declares `package swim.runtime;`. Each is refused at the feature's line.
- **`features` and `featureFolder` go together, and the folder exists.** A file of the folder that is no feature's file is
  refused at the line of `featureFolder`.

### What it costs

What Bind costs, a binding file costs. And:

- **A bound class is the target's type with the target's behaviour.** The transpiler does not check that its members
  behave as .NET's, and the author's tests do. A class's value is a reference in every target, as an object of the
  sources is. An array of a bound class has no lowering.
- **An assembly of `references` is compiled against, not transpiled.** Its members that the sources call need a
  binding each, and a call of one without a binding is refused with the rule `call` or `type`, as any member of .NET
  is.
- **A feature of a binding file is written by hand per target**, as a native type is. The transpiler does not check
  that its files give .NET's results or declare the names the templates write, and the author's tests and the
  targets' compilers do.
- **The names a feature exports share the scope of the files that use it.** In TypeScript and Dart a local or a
  parameter of the C# with one of those names hides it in the member that declares it.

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

The types are those of [subset/numbers.md](subset/numbers.md): an `int` is a `number`, a `char` a UTF-16 unit, and so on. A span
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
using InauguralSwim;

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
- **A member that a call through its base or its interface reaches is in every target.** A virtual or abstract member,
  an override of a member of the sources, an interface's member and a member that implements one are refused with the
  rule `dotnet-only` when they are for .NET only. An override of a member of .NET, such as `ToString`, may be.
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
  [subset/types-members-and-statements.md](subset/types-members-and-statements.md) says. A name given by TargetName is not changed.
- **A renamed type's files take the name**, such as `Ledger.ts` and `ledger.dart`, and every unit that names the type
  imports it by that name.
- The name is letters, digits and `_`, not starting with a digit. A name that is not, a target that is not `ts`, `dart`
  or `java`, two names for one target, a name on a span field, a name on an overloaded method and a name on a member
  that a call through its base or its interface reaches, a virtual, abstract or overriding one, an interface's or one
  that implements it, are refused with the rule `target-name`. A target without overloads names each overload by its parameters, as
  [subset/types-members-and-statements.md](subset/types-members-and-statements.md) says. Two types of one name in a target's output are refused with the rule `type`.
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
