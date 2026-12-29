# Tuples

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `(int Q, string R) M()`, `return (a, b);` | `[number, string]`, `return [a, b];` | `(int, String)`, `return (a, b);` | `SamplesTupleIntString`, a class of the shape's unit, `return new SamplesTupleIntString(a, b);` |
| `var (q, r) = M();` | `let t1_t = m(); let q = t1_t[0]; let r = t1_t[1];` | `t1_t.$1`, `t1_t.$2` | `t1_t.item1`, `t1_t.item2` |
| `M().R` | `m()[1]` | `m().$2` | `m().item2` |
| `var t = (1, x); t.Item1++;` | `let t_1 = 1; let t_2 = x; t_1++;` | the same | the same |
| `(a, b) = (b, a);` | `let t1_d = b; let t2_d = a; a = t1_d; b = t2_d;` | the same | the same |
| `var (_, p) = Search(v => ids[i].Length, x);` of a `string[] ids` | `let t1_t = search((v: number): number => ids[i]!.length, x);` | the same, with `ids[i]!` | `ids[i].length()` |
| `(double X, double Y) p`, a parameter | `p: [number, number]` | `(double, double) p` | `SamplesTupleDoubleDouble p` |
| `(int Low, int High) _bounds;`, a field | `_bounds: [number, number] = [0, 0];` | `(int, int) _bounds = (0, 0);` | `SamplesTupleIntInt _bounds = new SamplesTupleIntInt(0, 0);` |
| `List<(int From, int To)>`, `Func<int, (int, int)>` | `([number, number])[]`, `(arg0: number) => [number, number]` | `List<(int, int)>`, `(int, int) Function(int)` | `java.util.List<SamplesTupleIntInt>`, `java.util.function.Function<Integer, SamplesTupleIntInt>` |
| `edges.Add((v, w));`, `_bounds = (v, _bounds.High);` | `edges.push([v, w]);`, `this._bounds = [v, this._bounds[1]];` | `edges.add((v, w));`, `this._bounds = (v, this._bounds.$2);` | `edges.add(new SamplesTupleIntInt(v, w));` and so on |
| `edges[i].To`, `p.X` | `edges[i][1]`, `p[0]` | `edges[i].$2`, `p.$1` | `edges.get(i).item2`, `p.item1` |
| `var (from, _) = edges[i];` | `let t1_t = edges[i]; let from = t1_t[0];` | `t1_t.$1` | `t1_t.item1` |
| `foreach (var (a, b) in edges)`, `foreach (var e in edges)` of a list | a `for` over the indexes, then `let t1_e = t2_l[t3_i]; let a = t1_e[0];` | `t1_e.$1` | `t1_e.item1` |
| `t == (a, 1)`, `t != u` | `t[0] === a && t[1] === 1`, `!(t[0] === u[0] && t[1] === u[1])` | `t.$1 == a && t.$2 == 1` and so on | `t.item1 == a && t.item2 == 1` and so on |
| `bool Split(out (string H, string T) p)`, `p = (a, b);`, `Split(out var p)`, `p.T` | `p: ([string, string] \| null)[]`, `p[0] = [a, b];`, `p[0]![1]` | `List<(String, String)?> p`, `p[0] = (a, b);`, `p[0]!.$2` | `SamplesTupleStringString[] p`, `p[0] = new SamplesTupleStringString(a, b);`, `p[0].item2` |
| `ranges.TryGetValue(k, out var r)` of `(double, double)` values | `dictionaryTryGetValue(ranges, k, r, [0.0, 0.0])` | `dictionaryTryGetValue<String, (double, double)>(ranges, k, r, (0.0, 0.0))` | `DictionaryTryGetValue.tryGetValue(ranges, k, r, new SamplesTupleDoubleDouble(0.0, 0.0))` |
| `(double X, long Y) w = pair;` of `(int, int)` | `let w_1: number = pair_1; let w_2: bigint = BigInt(pair_2);` | `double w_1 = pair_1.toDouble(); int w_2 = pair_2;` | `double w_1 = (double) pair_1; long w_2 = (long) pair_2;` |
| `var (s, e) = new Stretch(3, 7);` of a positional record | `let t1_r = new Stretch(3, 7); let s = t1_r.start; let e = t1_r.end;` | the same | the same |
| `(Memo(k).Count, Memo(k).Unit) = (4, "ms");` | `let t1_p = memo(k); let t2_p = memo(k); t1_p.count = 4; t2_p.unit = "ms";` | the same | the same |
| `default` of `(int, double)`, `c ? Margin : default`, `t != default` | `[0, 0.0]`, `c ? margin : [0, 0.0]`, each element against the zero's, `!(t[0] === [0, 0.0][0] && t[1] === [0, 0.0][1])` | `(0, 0.0)` and so on | `new SamplesTupleIntDouble(0, 0.0)` and so on |

- **A tuple local is a local for each element**, `t_1`, `t_2` and on, so it allocates nothing in any target, and a copy
  of it copies its elements, as C#'s does. A whole tuple local is assigned, deconstructed, returned or read as one value,
  and its elements are read and written. A tuple local without a value declares its elements' locals without one, as C#
  assigns every element before it reads one. `foreach` over a list of tuples gives each as a tuple local or
  deconstructs it.
- **A tuple anywhere else is one object**: an array in TypeScript, a record in Dart and an object of the class of its
  shape in Java. That is a method's return, a parameter, a field, a property, an element of a list or a value of a
  dictionary, and a lambda's parameter or return. A tuple literal or a tuple local read as one value is a new object,
  and a conditional of tuples is the object of its branch. **The output writes no element of a tuple object**, so a copy
  of one is the object itself, and C#'s copy on assignment holds without a copy. An element of a tuple object is read,
  and the tuple is assigned whole, so writing an element of a parameter, a field or an element of a list is refused with
  the rule `tuple`. A struct that is not readonly is written through its fields, as `p.C.X = 5`, so a tuple object has
  no element of one or of a nullable one, and such a tuple or nullable tuple outside a local is refused with the rule
  `tuple`. A tuple local of one copies the struct, as [Records and structs](records-and-structs.md) gives. **The cost**
  is one allocation for each tuple made, where .NET holds the tuple in place. A JIT may remove the allocation of a tuple
  that does not leave its method. That was not measured. Dart's VM may hold a record without allocating, and that was
  not measured either.
- **A deconstruction reads every value before it writes any place**, as C# does, so `(a, b) = (b, a)` swaps. It is a
  statement, or the body of a member that returns nothing, as `void Move(Point p) => (X, Y) = (p.X, p.Y);`. It
  declares locals, or writes a local, a parameter, a field, a property, an element of a tuple local, or an element of an
  array or a list. C# finds each place before it reads the values, so the object of a member and the array and the
  index of an element are read into locals, `t1_p`, in order before the values, unless they are constants, or names
  when the values assign nothing, as in `(list[i], list[i + 1]) = (list[i + 1], list[i])`. So `(v[i], v[0]) = (v[0],
  i++)` writes `v` at `i` before the increment, as C# does. The object of a member is not null there, because C# throws
  before it writes a member of null. A discard reads its value and keeps none. A
  tuple object is held in a local, `t1_t`, and then each element is read from it. A local it declares of a tuple, as
  `p0` and `p1` of `var (p0, p1) = (points[i], points[i + 1]);`, is a local of each element of the tuple object, which
  is held in a local first, as a tuple local of a tuple object is.
- **A value of the right side of a deconstruction is asserted with `!` where C# knows it is not null**, as a reference
  anywhere else is, and so is a value in a lambda there. Roslyn's semantic model gives no nullable state to an
  expression of the right side, so the front end reads it from the right side as the value of a local,
  `var t = right;`, where the deconstruction starts. A test before the deconstruction or in its right side makes a
  value not null there, as `label` of `if (label != null) { (n, s) = Join(i => label + ids[i], 3); }`.
  A value of a struct is never null, so `var (a, b) = (points[i], points[i + 1]);` of an array of a readonly struct,
  which holds null until it is written as [Types, members and statements](types-members-and-statements.md) gives,
  declares `let a: PathPoint = points[i]!;` in TypeScript and `PathPoint a = points[i]!;` in Dart.
- **A deconstruction of a positional record of the sources reads its properties**, as `var (start, end) = stretch;`,
  which C#'s Deconstruct of a positional record writes. The record is held in a local, `t1_r`, and each value is the
  property of its parameter. The Deconstruct that a type declares is refused with the rule `tuple`.
- **An out tuple is in an array of one element of the tuple object**, as [Types, members and
  statements](types-members-and-statements.md) gives for other values: `([string, string] | null)[]` in TypeScript,
  `List<(String, String)?>` in Dart and an array of the tuple's class in Java. A local passed as out is that array for
  its whole life, so it is one object and not a local for each element, and a lambda captures it. A method writes the
  parameter whole, and its elements are read from the object. `TryGetValue` of a dictionary whose values are tuples
  writes a tuple of each element's zero when the key is not found, as .NET's default of the tuple, or null when an
  element is a reference that is not null, as a tuple field's zero is. **The cost** is the array of one element and the
  tuple object.
- **A tuple converts to a tuple of other element types element by element**, as C# converts it: a tuple local's locals
  and a tuple object's elements are read, each converted to the element type it becomes, and a new tuple is made of them
  where one object is needed. An element converts when C# converts it implicitly to the same type, to a base or an
  interface, to a nullable value or struct, or to a wider number, as `(double X, long Y) w = pair;` of `(int, int)` does.
  Another conversion of an element is refused with the rule `tuple`.
- **A field of a tuple holds .NET's zero, a tuple of each element's zero, until it is assigned.** A tuple with an element
  of a reference that is not null has no zero in Dart, so a field of one holds nothing until it is assigned, as a field
  of such a reference does.
- **Java has no tuples**, so `TuplesAsClasses` makes each shape of tuple a class of one unit, which every unit that
  names the shape uses or is, so the units share it. A shape whose elements hold types of the sources, through their type
  arguments and arrays too, is a class of the unit of those types that uses the units of the others. Any other shape is
  a class of the unit that every other unit of the run uses, such as `helpers` of the tests, which writes the class
  though it may not name the shape. Its name is that unit's, `Tuple` and the element types, such as
  `SamplesTupleIntString`, and its fields are `item1` and on. An element of a generic type adds the words of its type
  arguments, so `(List<int>, List<int>)` is `HelpersTupleListIntListInt` and `(List<string>, List<string>)` is
  `HelpersTupleListStringListString`, and two shapes whose elements differ only in their type arguments are classes of
  their own. The tuple of a returned span over an array of references is one generic class for all of them, as
  [Spans](spans.md#a-span-that-a-method-returns) gives. So a unit reads a tuple, a nullable tuple and a member
  whose type holds a tuple of a unit it uses as its own. When no unit is shared so, as for two units that use neither
  each other nor a unit below both, the shape is a class of each unit that names it, and a member of another unit whose
  type holds such a tuple, other than a method that returns one, and such a tuple of another unit's method read as one
  value, are refused with the rule `tuple`, because the two units' classes differ. A feature of C# keeps its own
  classes. A tuple that a type argument gives a method's value, as `Dequeue` of a `Queue<(int X, int Y)>` does, is a
  shape of the caller's units as above, and not a class of the feature or the unit that declares the method.
- **`==` and `!=` of two tuples compare their elements in order**, as C# does. Each side is a tuple literal, a tuple local
  or a tuple object without a side effect, and each element is a number, a char, a bool, a string or an enum. Another
  comparison of tuples is refused with the rule `tuple`. `Contains` and `IndexOf` of a list of tuples are refused with
  the rule `call`, because TypeScript compares an array by its reference.
- **A with expression of a tuple makes a new tuple**, as `spans[i] = spans[i] with { Right = r, Left = l };` does. The
  tuple is read into a local, then each value of the initializer into a local in its order, as C# evaluates them, and
  the new tuple holds those values and the other elements of the tuple read. It is where a with expression of a record
  is, as [Types, members and statements](types-members-and-statements.md) gives an object with an initializer. **The
  cost** is the new tuple, where .NET writes the elements of a copy on the stack.
- **A tuple has 2 to 7 elements, none a tuple, a span or a type parameter.** A nullable tuple is one object, as
  [Nullable values](nullable-values.md) gives. A nested tuple or deconstruction is refused with the rule `tuple`. An
  array of tuples is in the subset, as [Types, members and statements](types-members-and-statements.md) gives.
- **A record or a readonly struct compares a tuple field by its elements**, as .NET's tuple compares them with each
  element's default comparer. TypeScript compares each element of the array, and a double as the record compares one,
  so NaN equals itself. Dart compares each element of the record too, because a record's `==` finds NaN unequal to
  itself, and Java calls `equals` of the tuple's class. A nullable tuple field is null in both, or its elements are
  equal. A `KeyValuePair` field is a tuple of two.
- **A `KeyValuePair<TKey, TValue>` is a tuple object of its key and its value**, as
  [Dictionaries and sets](dictionaries-and-sets.md) gives.
- **A tuple is one value as a key of a dictionary or an element of a set**, as [Dictionaries and sets](dictionaries-and-sets.md)
  gives. Java's class of a tuple has `equals` and `hashCode`, which compare and hash its elements.

`tests/InauguralSwim.Tests/Samples/Pairs.cs` holds tuples that methods return, and `Placed.cs` holds tuples as
parameters, fields, a property, elements of a list and values of a dictionary, a lambda's return and parameters, their
whole assignments and deconstructions, a copy of a tuple field written apart from it, `==` and `!=` of tuples, and swaps
of two properties of a local and of two elements of an array. The probes `TranspileProbe.ProbeTuples` and `Placed.Probe` give .NET's results in every
target. `Samples/TuplePlaces.cs` reads tuples and nullable tuples from `TryGetValue`, found, not found and in a lambda's
expression, passes out tuples and nullable tuples of a method on, reads, deconstructs and captures them, passes elements
of an array and of spans and fields as out arguments, reads tuple members of the unit `helpers`, compares records and a
readonly struct with tuple fields that hold NaN, converts tuples element by element, deconstructs a record, into fields
of a call's object and an element at a call's index, and with values that change an index, and calls local functions
that return tuples. Its probes `TuplePlaces.ProbeTupleRanges`, `ProbeTupleOutParts`, `ProbeOutElements`,
`ProbeOutSpanElements`, `ProbeSharedTuples`, `ProbeTupleFields`, `ProbeTupleConversions`, `ProbeDeconstructions`,
`ProbeDeconstructionOrder` and `ProbeLocalTupleReturns` give .NET's results in every target. `Samples/TupleShapes.cs` returns
tuples of dictionaries and of lists whose shapes differ only in their elements' type arguments, and its probe
`TupleShapes.ProbeTupleShapes` gives .NET's result in every target. `Samples/ListPatterns.cs` moves and swaps two
properties in the expression bodies of void methods, and its probe `ListPatterns.ProbeDeconstructionBodies` gives
.NET's result in every target. `Samples/DeconstructedLambdas.cs` reads elements of a `string[]`, a local of an indexer of the sources and
strings that a test makes not null or that are null in the right sides of deconstructions, in lambdas there and in the
expression body of a void method, and its probe `DeconstructedLambdas.ProbeDeconstructedLambdas` gives .NET's result
in every target. `Samples/ElementWrites.cs` copies tuples of a list and a tuple local with a with
expression whose values are not in the tuple's order, and its probe `ElementWrites.ProbeWith` gives .NET's result in
every target. `Samples/StructElementTuples.cs` reads elements of an array and of a list of a readonly
record struct into locals, deconstructs them from tuple literals into new locals and into locals it has, and passes them
on. Its probes `StructElementTuples.ProbeStructElementTuples` and `ProbeFilledStructElements` give .NET's results in
every target.
