# Patterns

A pattern of `is`, of a switch statement's case and of a switch expression's arm is a test of the value, which reads it
once per test it makes. A switch statement holds its value in a local. A value of `is` with a side effect, as a call, is
held in a local that the output declares before the statement and that the test's first read assigns, as
`(t1_p = next()) > 3 && t1_p < 10`. A test that reads the value once, as `Next() is { } x`, reads it in its place. A
switch expression's value has no side effect.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `x is 3`, `x is > 0 and < 10`, `c is >= 'a' or 'z'` | `x === 3`, `(x > 0) && (x < 10)`, `(c >= 97) \|\| (c === 122)` | the same, with `==` | the same, with `==` |
| `x is not (> 0)` | `!(x > 0)` | the same | the same |
| `s is Circle`, `s is Circle c` | as [Interfaces and inheritance](interfaces-and-inheritance.md) gives them | the same | the same |
| `s is Rect { Width: > 2 } r` | `(r = s instanceof Rect ? s : null) !== null && r!.width > 2` | `(r = s is Rect ? s as Rect : null) != null && r!.width > 2` | `(r = s instanceof Rect ? (Rect) s : null) != null && r.width > 2` |
| `text is { Length: > 0 }` | `text !== null && text!.length > 0` | the same, with `!=` | `text != null && text.length() > 0` |
| `n is > 0 and var m`, `case var m when m > 3:` | `n > 0`, and `m` is `n` | the same | the same |
| `int? x is > 0` | `x !== null && x! > 0` | the same | `x != null && x.intValue() > 0` |
| `case Circle c when c.Radius > 1:` | the pattern's test `&&` the condition | the same | the same |

- **A pattern is** a constant, a relational pattern of a constant, `and`, `or`, `not`, a type with or without a local,
  `var`, `_`, and a property pattern of one level, with or without a type and a local. A member of a property pattern
  is a field or a property of the sources, a property with a binding, as the `Count` of a list, the `Count` of a
  dictionary or a set, or the `Length` of a string or an array, and its pattern has no members of its own. A positional pattern, a list pattern and a property pattern of more than one level are refused with the
  rule `expression`.
- **A local of a pattern of an object is declared before the statement**, null until the test assigns it, as the local
  of `out var` is. Two arms or sections that each declare a local of one name have a name each in the output, the
  second with `_2`. A local of a value, as `var m` or `int m` of an int, is the value the pattern tests, which the
  output reads in its place. So it does not change, and the value is a local the output holds or a local or a
  parameter that does not change. `var` of an object is refused: name its type.
- **A property pattern reads each member once per test**, where C# reads it once. A getter with a body runs once for
  each.
- **A constant of NaN is refused**, because a pattern of NaN matches NaN and the output's `==` does not. Test with
  `double.IsNaN`.
- **A switch tests its cases in C#'s order**, with `default` last, so `when` runs only when its case's pattern matches.
- **A span of chars is tested by constant strings and list patterns of chars**, by `is`, by a switch statement and by a
  switch expression, as [Spans](spans.md#a-span-of-chars-in-a-pattern) gives.

`Flow.cs` holds relational and logical patterns, property patterns of a string, of a nullable value and of classes,
type patterns with and without locals, and `when` in switch statements and switch expressions.
