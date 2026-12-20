# Nullable values

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int?`, `double?`, `bool?` | `number \| null`, `boolean \| null` | `int?`, `double?`, `bool?` | `Integer`, `Double`, `Boolean` |
| `char?`, `uint?` | `number \| null` | `int?` | `Character`, `Integer` |
| `c.Value` of a `char?` | `c!` | `c!` | `c.charValue()` |
| `x.HasValue`, `x is null` | `x !== null`, `x === null` | `x != null`, `x == null` | `x != null`, `x == null` |
| `x.Value`, `(int)x` | `x!` | `x!` | `x.intValue()` |
| `x ?? y`, `x.GetValueOrDefault(y)` | `x ?? y` | `x ?? y` | `(x != null) ? x.intValue() : y` |
| `F() ?? G()` in a statement | `F() ?? G()` | the same | `Integer t1_coalesce;` before the statement, `((t1_coalesce = F()) != null) ? t1_coalesce.intValue() : G()` |
| `F() ?? G()` in a field's initializer or the arguments of `: this(...)` | `F() ?? G()` | the same | `java.util.Optional.ofNullable(F()).orElseGet(() -> G())` |
| `x ??= y`, `(list ??= []).Add(v)` | `x = x ?? y`, `(list = list ?? []).push(v)` | the same | `x = (x != null) ? x : y` and so on |
| `c ? null : 1.5` | `c ? null : 1.5` | the same | `c ? null : Double.valueOf(1.5)` |
| `x * w + 1` of a `double? x` | `(x === null) ? null : ((x! * w) + 1)` | the same, with `==` | `(x == null) ? null : Double.valueOf((x.doubleValue() * w) + 1)` |
| `x < y` of `double? x`, `double? y` | `(x !== null) && ((y !== null) && (x! < y!))` | the same, with `!=` | `(x != null) && ((y != null) && (x.doubleValue() < y.doubleValue()))` |
| `k == Kind.Arrow`, `k != Kind.Id` of a `Kind? k` | `(k !== null) && (k! === 1)`, `(k === null) \|\| (k! !== 0)` | the same, with `==` and `!=` | `(k != null) && (k.intValue() == 1)`, `(k == null) \|\| (k.intValue() != 0)` |
| `a == b`, `a != b` of `int? a`, `int? b` | `(a === null) ? (b === null) : ((b !== null) && (a! === b!))`, `(a === null) ? (b !== null) : ((b === null) \|\| (a! !== b!))` | the same, with `==` and `!=` | the same, with `a.intValue()` and `b.intValue()` |
| `Side?` of an enum | `number \| null` | `int?` | `Integer` |
| `Rect?` of a struct, a record struct or a readonly struct of the sources | `Rect \| null` | `Rect?` | `Rect` |
| `r.Value`, `r.Value.Width`, `r?.Width ?? 0` | `r!`, `r!.width`, `r === null ? 0 : r!.width` | the same, with `==` | `r`, `r.width()`, `(r == null) ? 0 : r.width()` |
| `r.GetValueOrDefault()` of a struct without constructors | `r ?? new Rect()` | `r ?? Rect()` | `(r != null) ? r : new Rect()` |
| `(int Q, int R)? M() => b == 0 ? null : (a, b);` | `[number, number] \| null`, `b === 0 ? null : [a, b]` | `(int, int)?`, `b == 0 ? null : (a, b)` | `SamplesTupleIntInt`, `(b == 0) ? null : new SamplesTupleIntInt(a, b)` |
| `t.Value.Q`, `t?.Q ?? 0`, `var (q, r) = t.Value;` | `t![0]`, `t === null ? 0 : t![0]`, `let t1_t = t!; let q = t1_t[0];` | `t!.$1` and so on | `t.item1` and so on |

- **A nullable value is tested against null and read** with `Value`, `GetValueOrDefault` or `??`. Its conversion to a
  nullable of another type is refused with the rule `nullable`.
- **`+`, `-`, `*`, `/`, `%`, `<`, `<=`, `>` and `>=` of an `int?` or a `double?` are lifted as C# lifts them.** Arithmetic
  gives null when an operand is null, and an ordering gives false. The output tests each operand that may be null, then
  computes with the values, so arithmetic over lifted arithmetic, as `(x * w + y) / n`, tests `x` and `y` once in one
  conditional. Each such operand is read twice, so one with a side effect is refused with the rule `nullable`, and so are
  a unary operator and a compound assignment of one. **The cost**
  is a test against null for each operand that may be null, as .NET's lifted operator does. A `char?` and a `uint?` are tested against null and read as an `int?` is, and Java holds them as a `Character` and an `Integer`, of the uint's bits. Their operators but `==` and `!=` are refused with the rule `nullable`. A nullable of another type, such as `long?`, is refused with the rule `type`. A nullable enum is a
  nullable int, as its enum is an int, and a switch over a nullable value tests null before it reads the value.
- **`==` and `!=` of an `int?`, a `uint?`, a `char?`, a `double?`, a `bool?` or a nullable enum with a value or
  another nullable value are lifted as C# lifts them**: two nulls are equal, and null is not equal to a value. The
  output tests each operand that may be null before it compares the values, because Java's `==` of an `Integer` and
  an int unboxes null and throws, and its `==` of two `Integer`s compares references. So such an operand is read
  twice, and one with a side effect is read into a local before the statement, or refused with the rule `expression`
  where that would change what runs first. A test against null is not lifted and stays `x == null`. **The cost** is a
  test against null for each operand that may be null, as .NET's lifted operator does.
- **A nullable struct is the struct's object or null**, in every target, as a reference that may be null is. The struct
  is one of the sources: a struct, a record struct or a readonly struct that is not a ref struct. `HasValue`, `Value`,
  `??`, `?.`, a test against null and a pattern read it as they read a reference. `Value` of a struct that is not
  readonly is copied where C# copies it, as [Records and structs](records-and-structs.md) gives, so `kept = tally` keeps
  a copy. `GetValueOrDefault()` gives the struct's zero, which a struct with constructors has not, so it is refused for
  one with the rule `struct`. `a == b` of two nullable records is refused with the rule `record`, as a record compared
  with null is. **The cost** is nothing more than the struct's own object, because the output allocates one for each
  struct already.
- **A nullable tuple is the tuple's one object or null**: an array in TypeScript, a record in Dart and the class of its
  shape in Java, as a tuple object is in [Tuples](tuples.md). So it is a local, a parameter, a field or a method's
  return, where a tuple local is a local for each element. A tuple literal or a tuple local converted to one, as in `c ? (a, b) : null`,
  is a new tuple, and a call's tuple is the one the call gives. `Value` and a pattern's local read its elements, and a
  deconstruction of its `Value` holds it in a local first. Where no unit shares the shape, as [Tuples](tuples.md) gives,
  Java's class is each unit's, so a call of a method of another unit that returns a nullable tuple, and a tuple of a call
  of another unit converted to one, are refused with the rule `tuple`. `GetValueOrDefault()` of a nullable tuple is
  refused with the rule `tuple`. **The cost** is one allocation for each tuple made, as for a
  tuple a method returns.
- **`Value` of null throws in .NET, Dart and Java**, and TypeScript's `x!` gives null. Java's `Value` of a nullable
  struct or tuple is the reference itself, so it throws only where the code reads a member of it. As with an index,
  .NET's tests hold it.
- **Java boxes a nullable value.** A conditional whose value is one boxes its branches, so Java does not unbox the
  other branch to meet a primitive. **The cost** is an allocation for each value that Java does not cache: an int
  outside -128 to 127, and every double. TypeScript allocates nothing, and Dart's VM may box a double that may be null.
  That was not measured.
- **`??` evaluates its right only when its left is null**, of a nullable value and of a reference alike. TypeScript
  and Dart write `??`, which reads the left once. Java has no `??`, so `CoalesceAsConditional` writes a conditional that
  reads the left twice, `(x != null) ? x : y`, where `x` is a local, a parameter, `this`, a constant, a field, a property,
  a length or an element of those, or a `?.` of those. Another left is written once. With a right that is such a value
  and is not null, as in `Next() ?? 0`, it is `java.util.Objects.requireNonNullElse(x, y)`. Any other `??` in a
  statement is `((t1_coalesce = x) != null) ? t1_coalesce : y`, with the local `t1_coalesce` declared before the
  statement, inside a lambda's body for a `??` of the lambda. The local is named by a count of the run, so it shadows no
  other local. A `??` outside a statement, in a field's initializer or in the arguments of `: this(...)` or
  `: base(...)`, is `java.util.Optional.ofNullable(x).orElseGet(() -> y)`, whose lambda gives `y` only when `x` is
  null, and may give null. A Java lambda neither assigns a local nor reads one that changes, so such a `y` that assigns
  a local or a parameter, or reads one that the constructor assigns, is refused with the rule `coalesce` when `java` is
  a target. A `?.` on the left of `??` whose member is not null, as `r?.Width` of an `int`, is one conditional with it,
  and one whose member may be null, as `r?.Padding` of a `double?`, is the left of the `??`, as [Strings](strings.md)
  gives. **The cost** in Java
  is a local for each such `??` in a statement, and a lambda and an `Optional` for each outside one.
- **`x ??= y` is `x = x ?? y`**, whose value is the value assigned, as C#'s is. It writes `x` again when `x` is not null,
  with the value it holds. So `x` is a local, a parameter, a field, an auto-property or an element of an array or a
  list, and it has no side effect, or the rule `expression` refuses it. A dictionary's entry is refused with the rule
  `expression`, because its indexer throws for a missing key in .NET before `??=` could add it. Java writes an element of
  a list with `set`, so `??=` of one is a statement of its own there. A statement `x ??= y;` whose `y` reads values into
  locals before the statement, as `id ??= Plain(Rest(text));`, is `if (x == null) { ...; x = x ?? y; }`, so `y`'s
  locals are read only when C# evaluates `y`.

`tests/InauguralSwim.Tests/Samples/Optionals.cs` holds a nullable record struct, a nullable struct that is not
readonly, a nullable enum, a switch over one, a nullable tuple a conditional gives, a nullable tuple local and its
deconstruction, `?.` of each, and the bits of doubles, and the probe `TranspileProbe.ProbeOptional` gives .NET's results in every target.
`tests/InauguralSwim.Tests/Samples/TokenKinds.cs` compares a nullable enum of an out value, null and set, with a value
on either side, two `int?` of each of null and values with `==` and `!=`, and a `bool?` with `true` and `false`, and the
probe `TokenKinds.ProbeNumberMembers` gives .NET's results in every target.
`tests/InauguralSwim.Tests/Samples/Coalescing.cs` evaluates `??` whose left and right are calls that count their calls
and log their order, in a declaration, an assignment, a discard, a return, a loop's test, a branch without a block, a
lambda, a chain of `??`, a property's initializer, the call of another constructor and a static field's initializer, and
the probe `Coalescing.ProbeCoalescing` gives .NET's results in every target.
