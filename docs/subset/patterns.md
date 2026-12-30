# Patterns

A switch statement holds its value in a local. An `is` pattern holds a call, a property read or a changing local when
the test needs several reads or a pattern local needs to keep the value. The output declares the local before the
statement, and the test's first read assigns it, as `(t1_p = next()) > 3 && t1_p < 10`. A test that reads the value
once and declares no local of the value, as
`Next() is { } x` of an object, reads it in its place. A pattern that reads no part of the value, as
`Next() is var n`, assigns the local as part of the test. A switch expression that returns an ordinary value assigns
its local in the first arm's test. A switch with only a discard arm evaluates its value before the statement when
that preserves evaluation order. A switch that returns a span follows
the restrictions in [Spans](spans.md).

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
| `Next() is var n && n > 0` | `((t1_p = next()) === t1_p \|\| true) && t1_p > 0` | `(identical(t1_p = next(), t1_p) \|\| true) && t1_p > 0` | the same as TypeScript, with `==` |
| `plot.Width switch { > 10 and var w => w * 2, _ => 0 }` | `(t1_s = plot.width) > 10 ? t1_s * 2 : 0` | the same | the same |
| `Cell(i) is var (column, row)`, of a `(double, double)?` | `(t1_p = cell(i)) !== null`, and `column` is `t1_p![0]` | `(t1_p = cell(i)) != null`, and `column` is `t1_p!.$1` | `(t1_p = cell(i)) != null`, and `column` is `t1_p.item1` |
| `w is double.NaN or 0` | `Number.isNaN(w) \|\| w === 0.0` | `w.isNaN \|\| w == 0.0` | `Double.isNaN(w) \|\| w == 0.0` |
| `stage is Stage.Last`, a constant C# parses as a type | `stage === 2` | the same, with `==` | the same, with `==` |
| `case Circle c when c.Radius > 1:` | the pattern's test `&&` the condition | the same | the same |
| `items is [var only]`, of a call's `List<Lane>` | `(t1_p = items()) !== null && t1_p.length === 1 && ((t2_p = t1_p[0]) === t2_p \|\| true)`, and `only` is `t2_p` | the same, with `!=`, `identical(t2_p = t1_p[0], t2_p)` | the same, with `!=`, `size()` and `get(0)` |
| `values is [1, .., var last]`, of an array | `values !== null && values.length >= 2 && values[0] === 1 && ...`, and `last` is `values[values.length - 1]` held | the same | the same |
| `text is ['(', .., ')']` | `text !== null && text.length >= 2 && text.charCodeAt(0) === 40 && text.charCodeAt(text.length - 1) === 41` | the same, with `codeUnitAt` | the same, with `charAt` |
| `hop is { Groups: [{ Lanes: [var a, var b] }] }` | each list read once into a local, then its count and its elements | the same | the same |
| `Word() is var text`, `case var written:` of a string | `((t1_p = word()) === t1_p \|\| true)`, and `text` is `t1_p` | `identical(t1_p = word(), t1_p) \|\| true` | the same as TypeScript, with `==` |

- **A pattern is** a constant, a relational pattern of a constant, `and`, `or`, `not`, a type with or without a local,
  `var` with one local or a tuple of locals, `_`, a property pattern, with or without a type and a local,
  and a list pattern. A member of a property pattern is a field or a property of the sources, a property with a
  binding, as the `Count` of a list, the `Count` of a dictionary or a set, or the `Length` of a string or an array. Its
  pattern may be a property pattern, as `node.Parent is { Element: { } owner } parent`, which reads the member into a
  temporary once and tests that, and a list pattern whose elements are property patterns. A positional pattern, and a
  member of a member named with a dot, as `{ A.B: 1 }`, are refused with the rule `expression`.
- **A list pattern tests an array, a list, a string or a span**: a `List<T>`, an `IList<T>`, an `IReadOnlyList<T>`,
  an `ImmutableArray<T>` or a `ReadOnlyCollection<T>`. The value is not null, its length is the number of its patterns,
  or at least that with `..`, and each element's pattern tests the element at its index from the start before the `..`
  and from the end after it. Each element is read once, as a property pattern reads a member, and an element's local of
  a value is the local that holds it, so it keeps the value the test read when the list changes after. A list
  pattern's local, as `[_, _] pair`, is declared before the statement, as a type pattern's local is. A slice `..` has
  no pattern of its own: `.. var rest` is refused with the rule `expression`, and the output reads the range after the
  test, as `items[1..]`. A list pattern of a span is the pattern of an `is` of a span, without a local, and a span of
  chars is tested as [Spans](spans.md#a-span-of-chars-in-a-pattern) gives. A list pattern of another type that has a
  `Count` and an indexer is refused with the rule `expression`.
- **A local of a pattern of an object is declared before the statement**, or at the start of a lambda's body for a
  pattern in a lambda's expression, null until the test assigns it, as the local of `out var` is. Two arms or sections
  that each declare a local of one name have a name each in the output, the second with `_2`. The local is in scope to
  the end of the block in the output, and C#'s ends with the statement, so the pass `NameLocals` gives a later local of
  the name in that block a name of its own, `rule_2`, as the second of two `while (rules.TryPop(out var rule))`. Java
  refuses a local that hides another, so there the pass gives one of an inner block a name of its own too, as that of
  `foreach (var plain in nested.Rules)` in a section of a switch with `case PlainRule plain`.
  `Samples/RepeatedLocals.cs` holds these, and its probes `RepeatedLocals.ProbeSwitch`,
  `RepeatedLocals.ProbeOutThenPattern` and `RepeatedLocals.ProbeOneBlock` give .NET's results in every target.
  A local of a value, as `var m` or `int m` of an int, is the value the pattern tests, which the output reads in
  its place: the value itself when it is a local or a parameter that does not change, and otherwise the local that holds
  it. So the pattern's local does not change. A local of `var` of an object, as `var text` of a string or `case var written:`, is the value too,
  because `var` matches null and assigns nothing the output must keep apart from the value.
- **`var (a, b)` of a tuple matches every tuple, and of a nullable tuple one that is not null**, as C# deconstructs a
  tuple there. Each local of a part is the element of the value, which the output reads in its place, as a local of a
  value is the value: an element of the local that holds the value, or the local of the element of a tuple local. So
  each part's local does not change. A part that has parts of its own, and `var` of the parts of what is not a tuple, as
  a `KeyValuePair` or a record, are refused with the rule `expression`. Because `var (a, b)` of a tuple always matches, a
  conditional or an `if` whose test is only that has a branch that Dart's analyzer reports as dead code, so such a test
  goes with another condition, as `t is var (a, b) && a < b`, or is a deconstruction. A lambda that
  captures a part's local of a value the output holds captures that local, which Java holds in `CapturedLocal<T>` of
  the feature captured_local, as [Local functions and lambdas](local-functions-and-lambdas.md) gives.
- **The local that holds a value is declared before the statement.** Where the test is on the right of `&&` or `||`
  and the statement reads that operand into locals before it, the operand's if statement assigns the local, which
  starts as its type's default. A lambda that captures a pattern's local of a value captures the local that holds it,
  which Java holds in an array of one element or in `CapturedLocal<T>`. Field initializers emitted in a constructor can declare the local
  there. Other field initializers that need a temporary are refused with the rule `expression`,
  or `switch` for a switch expression. A test that uses no part of the value evaluates its assignment in an identity
  comparison and ignores the comparison's result. This keeps the value evaluation inside a condition or loop.
- **A property pattern reads each member once per test**, where C# reads it once. A getter with a body runs once for
  each. A member test that needs several reads assigns a temporary while the enclosing property pattern tests that
  member, after the receiver and preceding members have matched.
- **A type test of a value already assignable to the tested type** uses its static type. A nullable value or a
  reference is tested for null. A non-nullable value matches unconditionally. Other runtime type tests follow
  [Interfaces and inheritance](interfaces-and-inheritance.md). A type pattern of a type parameter, of a generic class on an object, and of a
  number other than a double on an object is refused once with the rule `expression`, and the refusal says what to
  write instead, as [Types, members and statements](types-members-and-statements.md) gives for an object. A type pattern
  of a class of the sources on a list is refused too, because the output's list is the target's own.
- **A constant of NaN is `double.IsNaN`** of the value, as the built-in binding file writes it, because a pattern of
  NaN matches NaN and the output's `==` does not.
- **`x is E.Member`, which C# parses as a test of a type, is a constant pattern** when the name is a constant, as an
  enum's member.
- **A switch tests its cases in C#'s order**, with `default` last, so `when` runs only when its case's pattern matches.
- **A span of chars is tested by constant strings and list patterns of chars**, by `is`, by a switch statement and by a
  switch expression, as [Spans](spans.md#a-span-of-chars-in-a-pattern) gives.

`PatternValues.cs` holds property patterns inside property patterns, three levels down, with locals of a member and
of the member's member, over a getter that counts its reads, and its probe `PatternValues.ProbeNestedProperties` gives
.NET's result in every target.

`Flow.cs` holds relational and logical patterns, property patterns of a string, of a nullable value and of classes,
type patterns with and without locals, and `when` in switch statements and switch expressions.

`tests/InauguralSwim.Tests/Samples/PatternValues.cs` tests properties of nullable doubles that change after the test,
calls that count their calls with `var` and relational patterns, on the right of `&&` and in a loop's condition, a local
that changes after the test, a lambda that captures a pattern's local, switch expressions over a property, over a call
and in a lambda, patterns of NaN, `is` of an enum's member, a type test of the object of `Equals` and a type pattern in
a lambda's expression. Its probes `PatternValues.ProbePropertyValues`, `PatternValues.ProbeCountedCalls`,
`PatternValues.ProbeChangingLocal`, `PatternValues.ProbeSwitchValues`, `PatternValues.ProbeNaNAndConstants`,
`PatternValues.ProbeTypeTests` and `PatternValues.ProbeEvaluationOrder` give .NET's results in every target. `Samples/LayoutCalls.cs` tests `var (a, b)` of a call that gives a nullable tuple on the left of `&&`, in a switch
expression's arm and of a tuple local, and its probe `LayoutCalls.Probe` gives .NET's result in every target.

A member that may be null in the `when` clause of a case label, as `case Call call when IsBlank(call.Label):`, is read
as it is declared. Roslyn's semantic model gives every expression of such a clause the state not null, so the
transpiler reads the state from the same clause of an arm of a switch expression. A pattern after one that tests a
nullable value against null, as `>= 0` in `Number(text) is { } n and >= 0`, reads the value as not null.
`Samples/AppShapes.cs` holds both, and `foreach` over an enumerator of the sources whose `Current` is a tuple, which
declares a local of each element of the tuple.

`tests/InauguralSwim.Tests/Samples/ListPatterns.cs` tests list patterns as SplashTheMusical's app writes them: of a
call's list with one element named by var, of an array whose element a property pattern tests and names, nested in
property patterns two levels down, with a slice before and after an element, in a switch expression, of an
`IReadOnlyList<T>` whose element a relational pattern tests, of a span, of a string, with a local of the list, and an
element's local that keeps its value when the list changes and that a lambda captures. It tests var of a string in a
switch statement's last case, of a property in a property pattern, of a call's string that a lambda captures, of a range
of a string and of a list's element, and `var (a, b)` of nullable tuples of calls and of a parameter, with `is not`, with
4 elements, of a tuple and of a tuple local. Its probes `ListPatterns.ProbeListsOfObjects`,
`ListPatterns.ProbeListsOfValues`, `ListPatterns.ProbeVarOfObjects` and `ListPatterns.ProbeTupleVars` give .NET's
results in every target.
