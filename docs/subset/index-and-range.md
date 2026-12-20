# Index and Range

`System.Index` and `System.Range` as values are the readonly structs `Index` and `Range` of the features `index` and
`range`, C# of the subset in `src/InauguralSwim/Runtime/csharp/Index.cs` and `Range.cs`, which every target writes as
`index.ts` and `range.ts`, `index.dart` and `range.dart`, and `Index.java` and `Range.java` in its runtime, as
`CSharpFeatureTests` holds them to .NET's. An Index holds its value in an int, or the complement of its value from the
end, as .NET's does, and a Range holds its two Index values. Each member is the struct's member of its name and
parameters, as of [TimeSpan](timespan.md). A range or an index from the end that is the index of an element access,
as `a[1..^1]` and `a[^1]`, is not a value, and [Lists](lists.md), [Strings](strings.md) and [Spans](spans.md) give it.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Range`, `Range?`, `List<Range>`, `Range[]`, `out Range r` | `Range`, `Range \| null`, `(Range \| null)[]` and so on | `Range`, `Range?` and so on | `Range` and so on |
| `i..j`, `..j`, `i..`, `..`, `^i..^j` as a value | `new Range().ofIndexIndex(new Index().ofIntBool(i, false), new Index().ofIntBool(j, false))`, with `0` and `false` for a bound left out at the start and `0` and `true` at the end, and `true` for `^` | `Range.ofIndexIndex(Index.ofIntBool(i, false), ...)` | `new Range(new Index(i, false), new Index(j, false))` and so on |
| `^i` as a value, `Index x = 3;` | `new Index().ofIntBool(i, true)`, `new Index().ofIntBool(3, false)` | `Index.ofIntBool(i, true)` and so on | `new Index(i, true)` and so on |
| `new Range(a, b)`, `new Index(3)`, `new Index(3, true)` | `new Range().ofIndexIndex(a, b)`, `new Index().ofIntBool(3, false)`, `new Index().ofIntBool(3, true)` | `Range.ofIndexIndex(a, b)` and so on | `new Range(a, b)` and so on |
| `Range.All`, `Range.StartAt(i)`, `Range.EndAt(j)`, `Index.Start`, `Index.End`, `Index.FromStart(3)`, `Index.FromEnd(1)` | `Range.all`, `Range.startAt(i)`, `Range.endAt(j)`, `Index.start`, `Index.end`, `Index.fromStart(3)`, `Index.fromEnd(1)` | the same | `Range.all()`, `Range.startAt(i)` and so on |
| `r.Start`, `r.End`, `x.Value`, `x.IsFromEnd`, `x.GetOffset(n)` | `r.start`, `r.end`, `x.value`, `x.isFromEnd`, `x.getOffset(n)` | the same | `r.start()`, `r.end()`, `x.value()`, `x.isFromEnd()`, `x.getOffset(n)` |
| `r.ToString()`, `x.ToString()` | `r.toUtf16String()`, `x.toUtf16String()` | the same | the same |
| `text[r]` of a string and a Range that is a value | `r.sliceOf(text)` | the same | the same |
| `text.AsMemory(r)` | `r.memoryOf(text)`, a `CharMemory` of the feature `char_memory` | the same | the same |
| `default`, `new Range[n]` | `new Range().of()`, `Range.newArray(n)` | `Range.of()`, `Range.newArray(n)` | `new Range()`, `Range.newArray(n)` |

- **A Range and an Index are readonly structs of the sources**, as [Records and structs](records-and-structs.md) gives:
  one object, shared where .NET copies it, so each is a local, a parameter, an out value, a field, an element of a list,
  an array and a span, and a nullable value. The zero of a Range is `0..0`, and of an Index the index 0 from the start,
  as .NET's `default` is. **The cost** is an allocation for each Range and each Index made, two Index objects and a
  Range for each `a..b` written as a value.
- **Each result and each exception is .NET's.** An Index of a negative value throws `ArgumentOutOfRangeException`, and
  so does a Range that is not inside the string of `text[r]` or `text.AsMemory(r)`, or whose start is past its end, as
  .NET's `GetOffsetAndLength` checks it. Each is thrown as `ArgumentException`, as
  [Exceptions](exceptions.md) gives. `GetOffset` does not check the length, as .NET's does not.
- **The output evaluates the range before the string** in `text[r]` and `text.AsMemory(r)`, where C# evaluates the
  string first, so the string and the range do not both have a side effect, or the rule `expression` refuses it.
- **`GetOffsetAndLength`, `Equals`, `GetHashCode` and the comparison of two values** are refused as members of .NET
  the structs do not declare. A span sliced by a Range that is a value, as `span[r]`, is refused with the rule `span`,
  and so is `MemoryExtensions.Split` of a span into a span of ranges.

The sample `RangeValues.Probe` makes ranges of each form, returns them, passes them out, holds them in a list, an array
and a field, reads their members and their text, slices strings and makes their memory with them, and throws for a
range outside a string and a negative index.
