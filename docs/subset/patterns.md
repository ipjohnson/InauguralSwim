# Patterns

A pattern of `is`, of a switch statement's case and of a switch expression's arm is a test of the value, which reads it
once per test it makes. A switch statement holds its value in a local. The value of `is` is held in a local when it has
a side effect, as a call, or when a local of the pattern is the value and the value is not a local or a parameter that
does not change, as a property or a local that is assigned. The output declares the local before the statement, and the
test's first read assigns it, as `(t1_p = next()) > 3 && t1_p < 10`, so the value is read once, as C# reads it, and the
pattern's local keeps the value the test read. A test that reads the value once and declares no local of the value, as
`Next() is { } x` of an object, reads it in its place. A pattern that reads no part of the value, as
`Next() is var n`, assigns the local before the statement. The value of a switch expression is held by the same rule,
in a local declared from the value before the statement, or, where the statement cannot read it before, as in a
lambda's expression, assigned by the first arm's test.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `x is 3`, `x is > 0 and < 10`, `c is >= 'a' or 'z'` | `x === 3`, `(x > 0) && (x < 10)`, `(c >= 97) \|\| (c === 122)` | the same, with `==` | the same, with `==` |
| `x is not (> 0)` | `!(x > 0)` | the same | the same |
| `s is Circle`, `s is Circle c` | as [Interfaces and inheritance](interfaces-and-inheritance.md) gives them | the same | the same |
| `s is Rect { Width: > 2 } r` | `(r = s instanceof Rect ? s : null) !== null && r!.width > 2` | `(r = s is Rect ? s as Rect : null) != null && r!.width > 2` | `(r = s instanceof Rect ? (Rect) s : null) != null && r.width > 2` |
| `text is { Length: > 0 }` | `text !== null && text!.length > 0` | the same, with `!=` | `text != null && text.length() > 0` |
| `n is > 0 and var m`, `case var m when m > 3:` | `n > 0`, and `m` is `n` | the same | the same |
| `int? x is > 0` | `x !== null && x! > 0` | the same | `x != null && x.intValue() > 0` |
| `plot.X is { } x`, of a `double?` | `(t1_p = plot.x) !== null`, and `x` is `t1_p!` | the same, with `!=` | `(t1_p = plot.x) != null`, and `x` is `t1_p.doubleValue()` |
| `Next() is var n && n > 0` | `let t1_p = next();` before the statement, then `t1_p > 0` | the same | the same |
| `plot.Width switch { > 10 and var w => w * 2, _ => 0 }` | `let t1_s = plot.width;` before the statement, then `t1_s > 10 ? t1_s * 2 : 0` | the same | the same |
| `w is double.NaN or 0` | `Number.isNaN(w) \|\| w === 0.0` | `w.isNaN \|\| w == 0.0` | `Double.isNaN(w) \|\| w == 0.0` |
| `stage is Stage.Last`, a constant C# parses as a type | `stage === 2` | the same, with `==` | the same, with `==` |
| `case Circle c when c.Radius > 1:` | the pattern's test `&&` the condition | the same | the same |

- **A pattern is** a constant, a relational pattern of a constant, `and`, `or`, `not`, a type with or without a local,
  `var`, `_`, and a property pattern of one level, with or without a type and a local. A member of a property pattern
  is a field or a property of the sources, a property with a binding, as the `Count` of a list, the `Count` of a
  dictionary or a set, or the `Length` of a string or an array, and its pattern has no members of its own. A positional pattern, a list pattern and a property pattern of more than one level are refused with the
  rule `expression`.
- **A local of a pattern of an object is declared before the statement**, or at the start of a lambda's body for a
  pattern in a lambda's expression, null until the test assigns it, as the local of `out var` is. Two arms or sections
  that each declare a local of one name have a name each in the output, the second with `_2`. A local of a value, as
  `var m` or `int m` of an int, is the value the pattern tests, which the output reads in its place: the value itself
  when it is a local or a parameter that does not change, and otherwise the local that holds it. So the pattern's local
  does not change. `var` of an object is refused: name its type.
- **The local that holds a value is declared before the statement.** Where the test is on the right of `&&` or `||`
  and the statement reads that operand into locals before it, the operand's if statement assigns the local, which
  starts as its type's default. A lambda that captures a pattern's local of a value captures the local that holds it,
  which Java holds in an array of one element. A value with a side effect that a field's initializer tests is refused,
  because the initializer has no statement to declare the local before. A pattern that reads no part of a value with a
  side effect, where the statement cannot read the value before it, as a loop's condition, is refused too. Both are
  refused with the rule `expression`, and a switch expression's with the rule `switch`.
- **A property pattern reads each member once per test**, where C# reads it once. A getter with a body runs once for
  each.
- **A constant of NaN is `double.IsNaN`** of the value, as the built-in binding file writes it, because a pattern of
  NaN matches NaN and the output's `==` does not.
- **`x is E.Member`, which C# parses as a test of a type, is a constant pattern** when the name is a constant, as an
  enum's member.
- **A switch tests its cases in C#'s order**, with `default` last, so `when` runs only when its case's pattern matches.

`Flow.cs` holds relational and logical patterns, property patterns of a string, of a nullable value and of classes,
type patterns with and without locals, and `when` in switch statements and switch expressions.

`tests/InauguralSwim.Tests/Samples/PatternValues.cs` tests properties of nullable doubles that change after the test,
calls that count their calls with `var` and relational patterns, on the right of `&&` and in a loop's condition, a local
that changes after the test, a lambda that captures a pattern's local, switch expressions over a property, over a call
and in a lambda, patterns of NaN, `is` of an enum's member, a type test of the object of `Equals` and a type pattern in
a lambda's expression. Its probes `PatternValues.ProbePropertyValues`, `PatternValues.ProbeCountedCalls`,
`PatternValues.ProbeChangingLocal`, `PatternValues.ProbeSwitchValues`, `PatternValues.ProbeNaNAndConstants` and
`PatternValues.ProbeTypeTests` give .NET's results in every target.
