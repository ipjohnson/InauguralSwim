# Escape hatches

An escape hatch keeps in C# what the subset has no lowering for, without losing the rest of the library. An attribute
marks it:

| Attribute | On | What the targets get |
|---|---|---|
| `[Bind(target, template)]` | a method or a getter | Each call written as the target's own expression, with its import. |

The attributes are in the package InauguralSwim.Annotations, in the namespace `InauguralSwim.Annotations`. It targets
netstandard2.0 and has no dependency, so any library references it:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Annotations" Version="0.1.0-alpha" />
</ItemGroup>
```

The transpiler finds an attribute by its full name, such as `InauguralSwim.Annotations.BindAttribute`. It does not
reference the package. When the sources do not declare an attribute, the transpiler compiles its declaration from the
package's own source with them.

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
