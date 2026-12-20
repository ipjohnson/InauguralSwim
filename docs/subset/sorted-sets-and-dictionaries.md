# Sorted sets and dictionaries

`SortedSet<T>` is the class `SortedSet<T>` of the feature `sorted_set`, and `SortedDictionary<TKey, TValue>` the class
`SortedDictionary<TKey, TValue>` of the feature `sorted_dictionary`, C# of the subset in
`src/InauguralSwim/Runtime/csharp/SortedSet.cs` and `SortedDictionary.cs`, which every target writes as
`sorted_set.ts`, `sorted_set.dart` and `SortedSet.java`, and `sorted_dictionary.ts`, `sorted_dictionary.dart` and
`SortedDictionary.java`, in its runtime. `CSharpFeatureTests` holds them to .NET's classes. Each member is the class's
member of its name, and the indexer is the class's indexer, which [an indexer](types-members-and-statements.md) gives as
`getItem` and `setItem`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new SortedSet<int>()` | `new SortedSet<number>((a, b) => a < b ? -1 : a > b ? 1 : 0)` | `SortedSet<int>((a, b) => ...)` | `new SortedSet<Integer>((a, b) -> ((int) a) < ((int) b) ? -1 : ...)` |
| `new SortedDictionary<(int, int), int>()` | `new SortedDictionary<TupleIntInt, number>((a, b) => { ... })`, which orders the first elements and then the second | the same, with `(int, int)` | the same, with the class `TupleIntInt` |
| `s.Add(x)`, `s.Remove(x)`, `s.Contains(x)`, `s.Clear()` | `s.add(x)`, `s.remove(x)`, `s.contains(x)`, `s.clear()` | the same | the same |
| `d[k]`, `d[k] = v` | `d.getItem(k)`, `d.setItem(k, v)` | the same | the same |
| `d.Add(k, v)`, `d.ContainsKey(k)`, `d.Remove(k)`, `d.Clear()` | `d.add(k, v)`, `d.containsKey(k)`, `d.remove(k)`, `d.clear()` | the same | the same |
| `d.TryAdd(k, v)`, the extension method of `CollectionExtensions` | `d.tryAdd(k, v)` | the same | the same |
| `d.TryGetValue(k, out var v)` of ints | `d.tryGetValue(k, v, 0)`, with `v` a `number[]` | the same, with `v` a `List<int>` | the same, with `v` an `Integer[]` |
| `s.Count`, `d.Count` | `s.count`, `d.count` | the same | `s.count()`, `d.count()` |
| `foreach (var x in s)` | a `for` over an index, of `s.at(i)` | the same | the same |
| `foreach (var (k, v) in d)`, `foreach (var pair in d)` | a `for` over an index, of `d.keyAt(i)` and `d.valueAt(i)` | the same | the same |
| `foreach (var k in d.Keys)`, `foreach (var v in d.Values)` | a `for` over an index, of `d.keyAt(i)` or `d.valueAt(i)` | the same | the same |
| `[.. s]`, `[.. d.Keys]`, `[.. d.Values]` | `[...s.items]`, `[...d.keyItems]`, `[...d.valueItems]` | the same | `.addAll(s.items())` and so on, of the feature `list_spread` |

- **The order is .NET's default comparer's**, which the transpiler writes as a comparison of two keys that it passes to
  the class's constructor, because the subset has no comparer of a type parameter. A key is an `int`, a `short`, a
  `ushort`, a `byte`, a `uint`, a `long`, a `char`, a `double`, a `bool` or a `TimeSpan`, or a tuple of those, which is
  ordered by its first element that differs. A double is ordered as `double.CompareTo` orders it: NaN is equal to NaN
  and before every other value, and -0.0 is equal to 0.0. A bool is ordered false first. A TimeSpan is ordered by its
  ticks, with the `CompareTo` of the feature `time_span`. Java's comparator takes boxes, so the comparison of a number,
  a char or a bool that is not in a tuple unboxes it, as `(int) a`. `List<T>.Sort()` orders with the same comparison, as
  [Lists](lists.md) gives.
- **The class is a sorted list**, in which a binary search finds a key. **The cost** is that `Add`, a new key of the
  indexer and `Remove` move the elements after the place they change, where .NET's red-black tree takes a logarithmic
  time. Keys added in their order, as a font's tables hold them, go at the end. In Java each int is a box, as
  [Lists](lists.md) gives.
- **The indexer of a missing key throws `KeyNotFoundException`, and `Add` of a key the dictionary holds throws
  `ArgumentException`**, as .NET's do, and a catch of each catches it in every target. `TryAdd`, the extension method
  that C# calls on a sorted dictionary, adds a key the dictionary does not hold and gives whether it added it. `TryGetValue` of a missing key
  writes .NET's default of the value type, which the transpiler passes after the out value, as `TryDequeue` takes it.
- **A spread copies the elements in the order of the keys**: `[.. s]` of a sorted set reads the list the class holds
  its elements in, its `Items`, and `[.. d.Keys]` and `[.. d.Values]` of a sorted dictionary its `KeyItems` and
  `ValueItems`. The spread copies each element, so the class's list is not shared.
- **`foreach` reads the collection and its count once**, as a `for` over the feature's `At`, or its `KeyAt` and
  `ValueAt`, in the order of the keys. A loop over a sorted dictionary's `Keys` or `Values` reads only the key or the
  value at each index. `pair.Key` and `pair.Value` of a pair are the key and the value the loop reads,
  and a deconstruction of a pair, `var ((left, right), value)`, deconstructs a tuple key too, as of a dictionary. The
  body does not add or remove keys, as in .NET, which throws where it does. The output does not check it.
- **What stays refused.** With the rule `key`: a key of another type, such as a string, which .NET's default comparer
  orders by the current culture, an enum, a type of the sources, or a tuple of a tuple or of a string. With the rule
  `call`: a constructor other than `new()`, as one of a comparer or of a collection to copy, `Reverse`,
  `GetViewBetween`, `UnionWith` and the other operations of a set, and `CopyTo`. With the rule `member`: `Min` and
  `Max`. With the rule `type`: `Keys` and `Values` other than in a spread or a `foreach`. With the rule `initializer`: an initializer of either. With the rule `static-state`: a static field of either. With the rule
  `linq`: LINQ over either.

`tests/InauguralSwim.Tests/Samples/SortedWork.cs` fills a sorted set of ints out of order and walks it, reads the pairs
of a table into a sorted dictionary of tuple keys with the indexer, as STM's `OpenTypeKerning.KernTablePairs` does, and
walks it with a nested deconstruction, reads and writes a sorted dictionary with each member above and `foreach` over
`pair.Key` and `pair.Value`, throws from its indexer and from `Add`, and orders sets of doubles with NaN and -0.0, of
uints above `int.MaxValue`, of chars, of bools and of shorts, and a dictionary of tuples of a double and a bool. The
probe `SortedWork.ProbeSortedCollections` gives .NET's results in every target. `Samples/Gathering.cs` spreads a sorted
set of TimeSpans and a sorted dictionary's keys and values, and its probe `Gathering.ProbeGathering` gives .NET's results
in every target.
