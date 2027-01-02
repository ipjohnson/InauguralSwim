# Lists

`List<T>` is each target's own list: an array in TypeScript, a `List` in Dart and a `java.util.List` in Java, which
`new` makes as a `java.util.ArrayList`. `IList<T>`, `IReadOnlyList<T>`, `ICollection<T>`, `IReadOnlyCollection<T>` and
`IEnumerable<T>` are the same type in the output, because a value of them is a list in the subset: C# converts a list or
an array to them, and the transpiler takes nothing else. An array converted to one is the array, or a view of it, as the table gives. `ImmutableArray<T>`
is the same type too: a list that no member of the subset changes. So is `ReadOnlyCollection<T>`, which is the list
it wraps. The members are bindings of the built-in
binding file, `src/InauguralSwim/bindings.json`, and the table below is its templates, except the creation, the
indexer, `foreach`, a collection expression and `ToArray`, which no template can say.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `List<int>`, `IList<Racer>`, `IReadOnlyList<string>`, `IEnumerable<int>`, `ICollection<int>`, `IReadOnlyCollection<int>` | `number[]`, `Racer[]`, `string[]`, `number[]` | `List<int>`, `List<Racer>`, `List<String>`, `List<int>` | `java.util.List<Integer>`, `java.util.List<Racer>` and so on |
| `List<Racer?>` | `(Racer \| null)[]` | `List<Racer?>` | `java.util.List<Racer>` |
| `IReadOnlyList<int> l = ints;` of an `int[]`, as of a `double[]`, a `long[]` or a `char[]` | `ints as unknown as number[]` | `ints` | `ListViews.of(ints)` of the feature `list_views` |
| `IList<byte> l = bytes;` of a `byte[]` | `bytes as unknown as number[]` | `bytes` | `ListViews.of(bytes)`, whose elements are Integers from 0 to 255 |
| `IReadOnlyList<bool> l = flags;`, `IList<Spot> l = spots;` of an array of structs | `flags`, `spots` | `flags`, `spots` | `ListViews.of(flags)`, `ListViews.<Spot>of(spots)` |
| `IEnumerable<Racer> l = racers;` of a `Racer[]`, as of a `string[]` | `racers as unknown as Racer[]` | `racers.cast<Racer>()` | `ListViews.<Racer>of(racers)` |
| `IReadOnlyList<Shape> l = circles;` of a `List<Circle>` | `circles` | `circles` | `ListViews.<Shape>readOnly(circles)` |
| `new List<int>()`, `List<int> l = [];` | `[]` | `<int>[]` | `new java.util.ArrayList<Integer>()` |
| `new List<int>(n)` | `[]` | `<int>[]` | `new java.util.ArrayList<Integer>(n)` |
| `var l = new List<int>(Size());` | `Owner.size();`, then `let l: number[] = [];` | `int t1_c = Owner.size();`, then `List<int> l = <int>[];` | `int t1_c = Owner.size();`, then `new java.util.ArrayList<Integer>(t1_c)` |
| `l.Capacity = n` | `ListMembers.setCapacity<number>(l, n)` of the feature `list_members` | the same | `ListMembers.<Integer>setCapacity(l, n)` |
| `List<int> l = [1, x];` | `[1, x]` | `<int>[1, x]` | `new java.util.ArrayList<Integer>(java.util.Arrays.<Integer>asList(1, x))` |
| `new List<int> { 1, x }`, `new List<int>(n) { 1, x }` | `[1, x]` | `<int>[1, x]` | as `[1, x]` |
| `List<int> l = [0, .. a, 4, .. b];` of a list, a set or an array | `[0, ...a, 4, ...b]` | `<int>[0, ...a, 4, ...b]` | `new ListSpread<Integer>().add(0).addAll(a).add(4).addAll(b).toList()` of the feature `list_spread` |
| `List<int> l = [.. s];` of a span | `[...s_a.slice(s_o, s_o + s_n)]` | `<int>[...s_a.sublist(s_o, s_o + s_n)]` | `new ListSpread<Integer>().addAll(java.util.Arrays.copyOfRange(s_a, s_o, s_o + s_n)).toList()` |
| `List<TimeSpan> l = [.. times];` of a `SortedSet<TimeSpan>`, `[.. lanes.Values]` of a `SortedDictionary<int, Lane>` | `[...times.items]`, `[...lanes.valueItems]` | the same | `.addAll(times.items())`, `.addAll(lanes.valueItems())` |
| `int[] c = [.. l, 1];`, `Racer[] r = [.. l];` | `Int32Array.from([...l, 1])`, `[...l].slice()` | `Int32List.fromList(<int>[...l, 1])`, `List<Racer?>.of(<Racer?>[...l], growable: false)` | as `ToArray` of the `ListSpread`'s list |
| `List<byte> l = [.. bytes, 129];`, `byte[] b = [.. l, 7];`, `l.ToArray()` | `[...bytes, 129]`, `Uint8Array.from([...l, 7])`, `Uint8Array.from(l)` | `<int>[...bytes, 129]`, `Uint8List.fromList(<int>[...l, 7])`, `Uint8List.fromList(l)` | `new ListSpread<Integer>().addAll(bytes).add(129).toList()`, which adds Integers from 0 to 255, `ByteList.toArray(new ListSpread<Integer>().addAll(l).add(7).toList())` and `ByteList.toArray(l)` of the feature `byte_list` |
| `new List<int>(other)` | `Array.from(other)` | `List.of(other)` | `new java.util.ArrayList<>(other)` |
| `new List<int>(other) { 1, x }` | `[...other, 1, x]` | `<int>[...other, 1, x]` | `new ListSpread<Integer>().addAll(other).add(1).add(x).toList()` |
| `l.Count` | `l.length` | `l.length` | `l.size()` |
| `ImmutableArray<int> a = [1, x];`, `a.Length`, `a.IsEmpty` | `[1, x]`, `a.length`, `a.length === 0` | `<int>[1, x]`, `a.length`, `a.isEmpty` | as a list, `a.size()`, `a.isEmpty()` |
| `var b = ImmutableArray.CreateBuilder<int>();`, `CreateBuilder<int>(n)`, `b.Add(v)`, `b.Count`, `b.Clear()`, `b.ToImmutable()` | `let b: number[] = [];`, `[]`, `b.push(v)`, `b.length`, `b.length = 0`, `Array.from(b)` | `List<int> b = <int>[];`, `<int>[]`, `b.add(v)`, `b.length`, `b.clear()`, `List.of(b)` | `java.util.List<Integer> b = new java.util.ArrayList<Integer>();`, `new java.util.ArrayList<Integer>(n)`, `b.add(v)`, `b.size()`, `b.clear()`, `new java.util.ArrayList<>(b)` |
| `l[i]`, `l[i] = v` | `l[i]`, `l[i] = v` | the same | `(int) l.get(i)`, `l.set(i, v)` |
| `l[i..j]`, `l[..^1]` of a `List<T>` | `ListMembers.getRange<number>(l, i, j - i)`, `getRange(l, 0, l.length - 1)` of the feature `list_members` | the same | `ListMembers.<Integer>getRange(l, i, j - i)` and so on |
| `int[,] m = new int[r, c];`, `double[,]` | `let m: IntMatrix = new IntMatrix(r, c)`, `DoubleMatrix`, of the features `int_matrix` and `double_matrix` | `IntMatrix m = IntMatrix(r, c)` | `IntMatrix m = new IntMatrix(r, c)` |
| `m[i, j]`, `m[i, j] = v;`, `m[i, j] += v;`, `m.Length`, `m.Rank`, `m.GetLength(0)` | `m.getItem(i, j)`, `m.setItem(i, j, v)`, `m.setItem(i, j, m.getItem(i, j) + v)`, `m.length`, `m.rank`, `m.getLength(0)` | the same | `m.getItem(i, j)` and so on, `m.length()`, `m.rank()` |
| `l[^1]`, `a[^n]`, `text[^1]` | `l[l.length - 1]`, `a[a.length - n]`, `text.charCodeAt(text.length - 1)` | `l[l.length - 1]` and so on | `(int) l.get(l.size() - 1)`, `a[a.length - n]`, `text.charAt(text.length() - 1)` |
| `l[i] += v`, `l[i]++` | `l[i] += v`, `l[i]++` | the same | `l.set(i, l.get(i) + v)`, `l.set(i, l.get(i) + 1)` |
| `l.Add(v)`, `l.AddRange(m)` | `l.push(v)`, `listAddRange(l, m)` of the feature `list_add_range` | `l.add(v)`, `listAddRange(l, m)` | `l.add(v)`, `l.addAll(m)` |
| `l.AddRange(s)` of a span, a statement | `let t1_a = s_a; ...; for (let t4_i = 0; t4_i < t3_n; t4_i++) { l.push(t1_a[t2_o + t4_i]); }` | the same, with `add` | the same, with `add` |
| `c.Add(v)`, `c.Count`, `c.Contains(v)`, `c.Clear()` of an `ICollection<Racer>` | `c.push(v)`, `c.length`, `c.includes(v)`, `c.length = 0` | `c.add(v)`, `c.length`, `c.contains(v)`, `c.clear()` | `c.add(v)`, `c.size()`, `c.contains(v)`, `c.clear()` |
| `items is ICollection<string> c` of an `IReadOnlyCollection<string>` | `(c = items) !== null` | the same, with `!=` | the same, with `!=` |
| `Array.AsReadOnly(ints)` | `ints as unknown as number[]` | `ints` | `ListViews.of(ints)` |
| `l.Insert(i, v)`, `l.RemoveAt(i)`, `l.Clear()` | `l.splice(i, 0, v)`, `l.splice(i, 1)`, `l.length = 0` | `l.insert(i, v)`, `l.removeAt(i)`, `l.clear()` | `l.add(i, v)`, `l.remove(i)`, `l.clear()` |
| `l.Contains(v)`, `l.IndexOf(v)` | `l.includes(v)`, `l.indexOf(v)` | `l.contains(v)`, `l.indexOf(v)` | `l.contains(v)`, `l.indexOf(v)` |
| `l.Reverse()` | `l.reverse()` | `listReverse(l)` of the feature `list_reverse` | `java.util.Collections.reverse(l)` |
| `l.Sort((a, b) => a - b)`, `l.Sort(Compare)` | `l.sort((a: number, b: number): number => a - b)`, `l.sort(Owner.compare)` | `l.sort(...)` | `l.sort(...)`, `l.sort(Owner::compare)` |
| `l.Sort()` of ints | `l.sort((a, b) => a - b)` | `l.sort()` | `l.sort(null)` |
| `l.Sort()` of TimeSpans, longs, chars, bools or tuples of those and ints | `l.sort((a: TimeSpan, b: TimeSpan): number => a.compareTo(b))`, of a tuple the order of its first element that differs | the same | the same |
| `names.Sort(StringComparer.Ordinal)` | `names.sort((a: string, b: string): number => StringCompareOrdinal.compareOrdinal(a, b))` of the feature `string_compare_ordinal` | the same | the same |
| `l.Exists(p)`, `l.TrueForAll(p)` | `l.some(p)`, `l.every(p)` | `l.any(p)`, `l.every(p)` | `l.stream().anyMatch(p)`, `l.stream().allMatch(p)` |
| `l.FindIndex(p)` | `l.findIndex(p)` | `l.indexWhere(p)` | `ListMembers.<Integer>findIndex(l, p)` of the feature `list_members` |
| `l.FindLastIndex(p)`, `l.ForEach(a)` | `ListMembers.findLastIndex<number>(l, p)`, `ListMembers.forEach<Racer>(l, a)` | the same | `ListMembers.<Integer>findLastIndex(l, p)`, `ListMembers.<Racer>forEach(l, a)` |
| `l.FindAll(p)` | `l.filter(p)` | `l.where(p).toList()` | `l.stream().filter(p).collect(java.util.stream.Collectors.toCollection(java.util.ArrayList::new))` |
| `l.ConvertAll(c)` | `l.map(c)` | `l.map(c).toList()` | `l.stream().map(c).collect(...)`, as `FindAll` |
| `l.Remove(v)` | `ListMembers.remove<number>(l, v)` | `l.remove(v)` | `ListMembers.<Integer>remove(l, v)` |
| `l.FindLast(p)` | `ListMembers.findLast<Racer>(l, p)` | the same | `ListMembers.<Racer>findLast(l, p)` |
| `ints.Find(p)`, `spots.FindLast(p)` of a `List<int>` and of readonly structs | `ListMembers.findOr<number>(ints, p, 0)`, `ListMembers.findLastOr<Spot>(spots, p, new Spot())` | the same | `ListMembers.<Integer>findOr(ints, p, 0)` and so on |
| `ranked.Find(p)` of a `List<(int, string?)>`, `pairs.Find(p)` of a `List<KeyValuePair<int, string?>>` | `ListMembers.findOr<[number, string \| null]>(ranked, p, [0, null])` | the same, with `(0, null)` | the same, with the tuple's class |
| `d.Contains(v)`, `d.IndexOf(v)`, `d.Remove(v)` of a `List<double>` | `ListMembers.indexOfDouble(d, v) >= 0`, `ListMembers.indexOfDouble(d, v)`, `ListMembers.removeDouble(d, v)` | the same | the same |
| `l.CopyTo(s)` of a span, a statement | `let t1_c = l.length; if (t1_c > s_n) throw ...; for (let t2_i = 0; t2_i < t1_c; t2_i++) { s_a[s_o + t2_i] = l[t2_i]; }` | the same | the same, with `get` |
| `(List<string>)members` of an `IReadOnlyList<string>` | `members` | `members` | `members` |
| `new List<string>(map.Keys)`, `new HashSet<string>(map.Values, StringComparer.Ordinal)`, `new List<int>(set)`, `l.AddRange(set)` | `Array.from([...map.keys()])` and so on, the copy of a spread | the same, with `List.of` | `new java.util.ArrayList<>(new ListSpread<String>().addAll(...).toList())` and so on |
| `Array.Exists(a, p)`, `Array.TrueForAll(a, p)`, `Array.Reverse(a)`, `Array.Reverse(a, i, n)` | `(a as unknown as number[]).some(p)` and so on, of the array as a list | `a.any(p)` and so on | `ListViews.of(a).stream().anyMatch(p)`, `java.util.Collections.reverse(ListViews.of(a))` and so on |
| `l.AsReadOnly()`, `new ReadOnlyCollection<Racer>(l)`, `r.Count`, `r.Contains(x)`, `r.IndexOf(x)` of a `ReadOnlyCollection<Racer>` | `l`, `r.length`, `r.includes(x)`, `r.indexOf(x)` | `l`, `r.length`, `r.contains(x)`, `r.indexOf(x)` | `l`, `r.size()`, `r.contains(x)`, `r.indexOf(x)` |
| `l.Find(p)`, `l.RemoveAll(p)`, `l.GetRange(i, n)`, `l.RemoveRange(i, n)`, `l.InsertRange(i, m)`, `l.Reverse(i, n)` | `ListMembers.find<Racer>(l, p)` and so on | the same | `ListMembers.<Racer>find(l, p)` and so on |
| `l.ToArray()` of ints, doubles | `Int32Array.from(l)`, `Float64Array.from(l)` | `Int32List.fromList(l)`, `Float64List.fromList(l)` | `l.stream().mapToInt(Integer::intValue).toArray()`, `mapToDouble` |
| `l.ToArray()` of strings, objects | `l.slice()` | `List<Racer?>.of(l, growable: false)` | `l.toArray(new Racer[0])` |
| `l.ToArray()` of chars, bools, longs, `char[] c = [.. l, 'z'];` | `ListMembers.toCharArray(l)`, `toBoolArray`, `toLongArray` of the feature `list_members`, which copy in a loop | the same | the same |
| `foreach (var x in l)` | a `for` over an index | the same | the same, with `get` |
| `foreach (var (name, length) in legs)` of positional records | a `for` over an index, then `let name: string = t4_e.name;` | the same | the same, with `get` |
| `l is { Count: > 2 }` | `l !== null && l!.length > 2` | the same, with `!=` | `l != null && l.size() > 2` |

- **Java holds a list's elements boxed**, as [Generics](generics.md) gives for a type argument: `List<int>` is
  `ArrayList<Integer>`. Java reads an element of an int, a double, a char or a bool as its value, as `(int) l.get(i)`, so
  two elements compare as numbers. **The cost** is Java's: an allocation for each int outside -128 to 127, each double
  and each char above 127 that is stored, which was not measured. TypeScript holds numbers in an array of numbers, and
  Dart's VM holds a `List<int>` unboxed where it can, which was not measured either.
- **Java writes an element with `set`**, which gives the element it replaced, so an assignment to an element of a list is
  a statement of its own, or a part of a for statement's header. `ListElementsAsCalls` writes a compound assignment and
  `++` of one as `set` of `get`, so the list and the index are locals, parameters, fields, constants, elements of
  arrays at those there, as an `out` local or a local that a lambda changes is in Java, an array of one element, or a
  length, a sum or a difference of those, as the index of `lines[^1]++` is. The element is not a char, whose arithmetic
  gives an int in Java. When `java` is a target, anything else is refused with the rule `list`.
- **An array converted to a list type is the array, or a view of it, and is not copied.** C# converts an array to
  `IList<T>`, `IReadOnlyList<T>` and `IEnumerable<T>` where it passes, returns, assigns or holds one, and the list it
  gives reads and writes the array's elements. So a write to an element of the array after is read through the list,
  and a write through an `IList<T>` is read from the array, in every target. TypeScript's array and Dart's `List` are
  their list already. TypeScript asserts the type of a typed array, as `Int32Array` is, and of an array whose elements
  may be null, whose methods of the subset a typed array has too. Dart's typed lists are a `List`, and Dart casts an
  array whose elements may be null with `cast`, a view that checks each element it reads. Java's list type is
  `java.util.List`, so a view is a list: `ListViews.of` of the feature `list_views` is `java.util.Arrays.asList` of an
  array of objects and strings, and a class of its own of an array of ints, longs, doubles, chars or bools, which boxes each
  element it reads. A null array is a null list. An array of a derived class is a list of its base by the covariance of
  arrays, as `IReadOnlyList<Shape>` of a `Circle[]`. An array of structs that are not readonly gives copies, as a list
  of them does. The list has the array's length, so `Add`, `Insert`, `RemoveAt` and `Clear` of it throw
  `NotSupportedException` in .NET. The output does not hold to that: TypeScript adds to an array of objects or strings,
  and the other targets throw their own exception. **The cost** in Java is a view of each conversion and a box of each
  element of a primitive type that is read, and in Dart a check of each element read through a cast, which was not
  measured.
- **A list converts by variance to a list of a base type or an interface of its elements**, as `List<Circle>` to
  `IEnumerable<Shape>` or `IReadOnlyList<IPriced>`, and a list of lists to a list of read-only lists. TypeScript's arrays and
  Dart's lists are covariant, so the list is itself. Java's generics are not, so `ListViews.readOnly` of the feature
  `list_views` is `java.util.Collections.unmodifiableList`, a read-only view that sees the list's later changes. C#
  converts by variance only to `IEnumerable<T>` and `IReadOnlyList<T>`, which have no member that changes the list. A
  list of tuples converts to a list of the same tuples whose elements C# names otherwise, as `List<(int, string)>` to
  `IReadOnlyList<(int Rank, string Name)>`, which is the list itself in every target, because the output does not
  write the names.
- **A view is another object** in Java, and the cast of Dart is too, so a list made of an array, or by variance, in Java
  and of an array whose elements may be null in Dart is not the same reference as another made of the same array or
  list. So `==` of two such lists, and the equality of two records that hold them, is false there, where .NET's is
  true. TypeScript's list is the array itself. Code that compares lists by reference converts the array once and keeps the list.
- **`foreach` over a list reads the list and its count once**, as a `for` over its indexes, and allocates nothing. The
  body does not add or remove elements, as in .NET, which throws where it does. The output does not check it.
- **`Sort` is the target's own sort, and no sort is stable in every target.** .NET's `List.Sort` is an introsort, which is
  not stable. TypeScript's `sort` and Java's `List.sort`, a TimSort, are stable. Dart's `sort` is an insertion sort up to
  32 elements and a quicksort above, which is not stable. So elements that the comparison finds equal may end in another
  order in each target. A comparison that orders every two elements that differ, as by a key and then by a unique
  number, gives one order everywhere. Code that needs one order of equal elements on every target sorts with a sort
  written in the subset, as `tests/InauguralSwim.Tests/Helpers/StableSort.cs` is. Java's sort may throw for a comparison
  that is not consistent, where .NET does not.
- **`Contains`, `IndexOf` and `Remove` compare as .NET's `Equals` does** for ints, longs, chars, bools, strings by their
  characters, and objects of classes by their references. Of a list of doubles they are `IndexOfDouble` and
  `RemoveDouble` of the feature `list_members`, which find NaN where NaN is and 0.0 where -0.0 is, as `double.Equals`
  does: TypeScript's `includes` would agree, but Dart's `contains` does not find NaN, and Java's does not find 0.0 at
  -0.0. The list may be the object of `?.`, as `d?.Contains(v)`, and the value may be named. Another form of the three
  of a list of doubles, as `Remove` of an `ImmutableArray<double>`, is refused with the rule `call`. `Contains` and
  `IndexOf` of a list of records, readonly
  structs or classes that override `Equals` compare each element with the record's `equals`, as
  `ListMembers.findIndex<Weighed>(list, (e: Weighed): boolean => e.equals(v)) >= 0` of the feature `list_members`, where
  `v` is a local before the statement when the value has a side effect, and an element that is null is skipped. The
  value is not null, because the output calls `equals` on the element with it, and a value that may be null is refused
  with the rule `call`. `Remove` of such a list, and the three of a list of tuples or of other value types, are refused with the rule
  `call`, because TypeScript compares an object by its reference. Search those with `==` in a loop. `Samples/Enumerables.cs` finds records in a list and an `IList<T>` with `Contains` and
  `IndexOf`, and its probe `Enumerables.ProbeEnumerables` gives .NET's result in every target.
- **`AddRange` takes a list**, as every `IEnumerable<T>` of the subset is, the list itself included. TypeScript and Dart
  write the feature `list_add_range`, a loop over the count read once: `push` of a spread passes each element as an
  argument, and a call takes a bounded number of them, and Dart's `addAll` throws when a list adds itself. Java's
  `addAll` copies its argument first. Dart writes the feature `list_reverse`, because Dart's `reversed` is a view that a copy would allocate.
- **`AddRange` of a span adds each of its elements with the list's `Add`**, in a loop over the span's array from its
  offset, as `CollectionExtensions.AddRange` does. The list, the span's array, its offset and its length are read into
  locals once, before the first `Add`, so the call is a statement of its own. After `?.`, as
  `period?.Events.AddRange(span);`, the loop is in an `if` of the object not being null, which is read twice, so it has
  no side effect. One of a struct that is not readonly is refused with the rule `struct-copy`, because C# copies the
  structs into the list.
- **A collection initializer is a collection expression**: `new List<int> { a, b }` adds its values in order, as
  `[a, b]` does, so it is written as `[a, b]` is. An element that is itself an initializer, as `{ { a } }`, is refused
  with the rule `initializer`.
- **A spread adds the elements of a list, a set or an array in order**, of the collection's element type, or of a list
  type of it, as `List<T>` in `IReadOnlyList<T>`. The elements may be tuples that C# names otherwise, as
  `(string, string)` in a collection of `(string Name, string Value)`, and objects of a class of the sources that
  derives from the collection's element type or implements it, as rods in a `List<IMeasured>`, because each is the same
  value in the collection, as it is in a list that C# converts to a list of the element type. A span is spread as a copy of its range, as
  `ToArray` copies it. A sorted set, and the keys and the values of a sorted dictionary, are spread from the list the
  feature's class holds them in, in the order of the keys, as [Sorted sets and dictionaries](sorted-sets-and-dictionaries.md)
  gives. TypeScript and Dart write their own spread. TypeScript asserts the type of a list literal of tuples that a
  spread or the copy of an array reads, as `([["refX", "9"], ...common] as [string, string][]).slice()`, because there
  it has no type to give each tuple, and would widen it to an array. Java has none, so the
  feature `list_spread` adds each element and copies each collection where Java evaluates it, and boxes the elements
  of an array of ints, longs, doubles, chars or bools. C# leaves it open whether a spread is read before or after
  the elements after it are evaluated, and the output reads it in its place. An array of strings or objects holds null
  in the output's type, so its spread into a collection whose elements are not null is the array's view as a list of
  them, as `...(words as unknown as string[])`, `...words.cast<String>()` and `.addAll(ListViews.<String>of(words))`,
  which holds a null the array holds as C# does. A
  struct that is not readonly is copied in C#, so a spread of one is refused with the rule `struct-copy`. An array of
  longs, chars or bools made with a spread is made as a list, then copied by `ToCharArray`, `ToBoolArray` or `ToLongArray` of the feature `list_members`,
  because Java has no stream of chars or bools.
  **The cost**: Java's `ListSpread` holds a list that a set or an array then copies, and an array is made as a list in
  every target, then copied, which was not measured.
- **A predicate is called as .NET calls it**: `Exists`, `TrueForAll`, `Find` and `FindIndex` call it on each element
  from the first until one decides, `FindLast` on each from the last until one matches, and `FindAll`, `ConvertAll` and `RemoveAll` once on each element in order. The
  feature `list_members` is C# of the subset, generic in the list's element type, which `CSharpFeatureTests` holds to
  `List<T>`: `RemoveAll` keeps the elements that do not match in their order and gives how many it removed, and
  `GetRange`, `RemoveRange` and `Reverse` throw `ArgumentOutOfRangeException` or `ArgumentException` where .NET does.
  `InsertRange` copies what it inserts first, so a list may insert itself. **The cost** in Java is a stream for each
  `Exists`, `TrueForAll`, `FindAll` and `ConvertAll`, which was not measured.
- **`Sort()` without a comparison orders as .NET's default comparer does.** A list of ints is the target's own sort. A
  list of shorts, ushorts, bytes, uints, longs, chars, bools or TimeSpans, or of tuples of those and ints, is `Sort`
  with the comparison of .NET's default comparer, the one a [sorted set](sorted-sets-and-dictionaries.md) orders by: -1,
  0 or 1 of a number or a char, false before true, a TimeSpan by its ticks, and a tuple by its first element that
  differs. Each of these comparisons finds two elements equal only when they are the same value. So the order .NET's
  introsort, which is not stable, gives elements that compare equal cannot be seen, and the target's own sort gives
  .NET's list. A double is refused with the rule `call`, because -0.0 equals 0.0 and NaN equals NaN, which the targets
  do not move as .NET does. A string is refused, because .NET's default comparer of strings is the current culture's, so
  no string's order is known before it runs. `Sort(StringComparer.Ordinal)` of strings is `Sort` with the comparison of
  `CompareOrdinal`, which orders by UTF-16 units and finds two strings equal only when they are the same. A list of
  strings that may be null and another comparer are refused with the rule `call`, an `IComparer<T>` of the sources too,
  because it may find two elements equal that the target's own sort orders otherwise than .NET's. `Array.Sort` takes
  one, as [Spans](spans.md#sort-indexof-resize-clone-and-empty) gives.
- **`Find` and `FindLast` of a list of values give .NET's default where nothing matches**, as `FindOr` and
  `FindLastOr` of the feature `list_members`, which take the default: 0, false, `'\0'`, the zero of a struct, or a tuple
  or a KeyValuePair of each element's default. Of a list of objects the default is null, as `Find` gives it. A tuple or a
  KeyValuePair with an element of a reference that is not null, as `(IReadOnlyList<string> Sets, List<Lane> Lanes)` or
  `KeyValuePair<string, object?>`, holds null there in .NET's default, which Dart's tuple type does not hold, so it is
  refused with the rule `call`: search with `FindIndex` or `FindLastIndex`, and read the element where the index is
  not -1. `FindLastIndex` calls its predicate on each element from the last until one matches. `Find`, `FindLast`,
  `FindAll`, `GetRange`, `InsertRange` and `ConvertAll` of a list of structs that are not readonly are refused with the rule `struct-copy`, because C# copies the structs into what they give and the output
  would share them.
- **`Count` is read in a property pattern**, as `points is not { Count: >= 2 } pts`, by its binding. A property pattern
  reads any property with a binding so, and the `Count` of a dictionary or a set as its size.
- **`ForEach` calls its action on each element in order**, as `ForEach` of the feature `list_members`. An action that
  adds or removes an element throws `InvalidOperationException` after its call, as .NET's does. An action that replaces
  an element, which .NET also throws for, does not throw in the output, because a target's list keeps no version.
- **`CopyTo` of a span copies the list into it**, as `CollectionExtensions.CopyTo` does. The list, the span's array,
  its offset and its length are read into locals once, and so is the list's count. A span shorter than the list throws
  `ArgumentException` before anything is copied, as in .NET. Then a loop writes each element to the span's array from its
  offset, so the call is a statement of its own. After `?.`, as `join?.Points.CopyTo(old)`, the loop is in an `if` of
  the object not being null, as `AddRange` of a span is. One of a struct that is not readonly is refused with the rule
  `struct-copy`, because C# copies the structs into the span.
- **A cast of a list interface to `List<T>` is the value itself**, as `((List<string>)members).Add(id)` of an
  `IReadOnlyList<string>` that holds a `List<string>`, because every target writes `List<T>` and its interfaces as one
  type. **The difference**: where the value is an array, an `ImmutableArray<T>` or a `ReadOnlyCollection<T>`, .NET
  throws `InvalidCastException`, and the output does not check it.
- **A set, or the keys, the values or the pairs of a dictionary, is copied into a list where a constructor copies it**:
  the first argument of `new List<T>(collection)`, of a `HashSet<T>` constructor and of `AddRange` of a list is a new
  list of a spread of it, in the collection's order, which the call copies. .NET copies it there too, so the copy is not
  seen. Anywhere else such a collection that becomes a list type, as `IEnumerable<string> Names => map.Keys`, is a view
  in .NET that sees the collection's later changes, and is refused with the rule `type`: make a `List<T>` of it where
  it is read. **The cost** is the list of the spread, which the call copies again, which was not measured.
- **`Array.Exists`, `Array.TrueForAll` and `Array.Reverse` are the list's members on the array's view as a list**, which
  `Array.AsReadOnly` gives, so `Reverse` reverses the array, `Reverse(a, i, n)` throws as `List<T>.Reverse(i, n)` and
  .NET's `Array.Reverse` do, and each predicate is called as the list's is. A named argument is refused with the rule `call`.
  `Array.IndexOf` and `Array.LastIndexOf` are features of C#, as [Spans](spans.md#sort-indexof-resize-clone-and-empty)
  gives. **The cost** in Java is the view, and a box of each element of a primitive type that is read.
- **`foreach` deconstructs the elements of a list or an array** of positional records, each local read from the
  property of its parameter, as `foreach (var (name, length) in legs)`, and of tuples, as a set's are. A deconstruction is not nested, and
  a record's own `Deconstruct` that C# did not write is refused with the rule `statement`.
- **A capacity is Java's only**, so TypeScript and Dart leave it out. A capacity with a side effect, as
  `new List<int>(Size())` or `new List<int>(show ? 9 : 0)`, is read into a local before the statement, where it runs
  before the rest of the statement, as in C#, and Java makes the list with the local. TypeScript does not declare the
  local, which nothing it writes reads, and evaluates the capacity as a statement of its own. Where a local before the
  statement would change what runs first, as in a loop's condition, the rule `expression` refuses it.
  `new List<T>(other)` copies the list. `new List<T>(other) { a, b }` copies it and then adds the initializer's
  values, as the collection expression `[.. other, a, b]` does, under its rules of a spread.
- **`Capacity` is set and never read.** `l.Capacity = n` calls `SetCapacity` of the feature `list_members`, which
  keeps nothing, because no target's list has a capacity, and throws `ArgumentOutOfRangeException` where .NET's setter
  does, below the count. A read of the `Capacity` of a list, a dictionary, a set or a `StringBuilder`, a compound
  assignment of one, and a write of one that is not a list's, is refused with the rule `member`: it is the room .NET has allocated, which grows by .NET's own
  steps, so no target gives .NET's value. Count what it holds instead, as `Count` or `Length`, or leave the code that
  reads it out of the targets with `[DotNetOnly]`.
- **`^n` of an index is the length less n**, of a list, an array, a string or a span, and of the start or the end of a
  range of a span, an array or a string, as `span[1..^1]`. A conditional of a `System.Index`, as `a[c ? 0 : ^1]`, is the
  conditional of each branch's position, `a[c ? 0 : a.length - 1]`. The output reads the collection twice, so it has no
  side effect, or the rule `expression` refuses it. `a![^1]` has none when `a` has none. Another `System.Index` value, as
  a local of the type, is the feature's struct that [Index and Range](index-and-range.md) gives, and as an index its
  position is its `GetOffset` of the collection's length, as `a[last.getOffset(a.length)]`. As with any index, the
  output does not check it.
- **An array of two dimensions of int or double is the class of the feature `int_matrix` or `double_matrix`**, C# of
  the subset in `src/InauguralSwim/Runtime/csharp/IntMatrix.cs` and `DoubleMatrix.cs`, which holds the elements in one
  array, row after row, as `CSharpFeatureTests` holds it to .NET's arrays. It is made with its two lengths, which throw
  `OverflowException` when one is negative, and its element is the class's indexer, which every target writes as the
  methods of an indexer of the sources, so `+=`, `++` and the other writes of an element read it and write it, as of an
  indexer. Unlike a one-dimensional array's, its indexes are checked: one outside its dimension throws
  `IndexOutOfRangeException` in every target, as in .NET, and so does `GetLength` of a dimension other than 0 and 1.
  An array of two dimensions of another element, one of more dimensions and one made with elements are refused with
  the rule `type` or `expression`, and `foreach` over one with the rule `statement`. **The cost** is a call for each
  element and a multiplication of the row by the length of a row. The sample `Grids.Probe` holds it.
- **The output does not check an index**, where .NET throws: an index past the end reads `undefined` in TypeScript, and
  `splice` takes an index past the end. Dart and Java throw. As with an array, .NET's tests hold it.
- **`ImmutableArray<T>` is made by a collection expression**, and read with `Length`, `IsEmpty`, the indexer, `Contains`,
  `IndexOf` and `foreach`, as a list's are. A static field or property may hold one, because no member of the subset
  changes it. Its `default`, whose array is null in .NET, is null in the output. A member that makes a new one, as `Add`,
  and `ImmutableArray.Create` are refused with the rule `call`, by their names.
- **`ImmutableArray<T>.Builder` is the target's list**, which `ImmutableArray.CreateBuilder<T>()` makes empty, and
  `CreateBuilder<T>(capacity)` makes as `new List<T>(capacity)` does. Its `Add`, `Count` and `Clear` are a list's, and
  `ToImmutable` copies the list, as .NET copies the builder's elements, so an `Add` after it does not change the array it
  gave. Its other members, as the indexer, `MoveToImmutable` and `AddRange`, `foreach` over it and a builder converted to
  a list interface are refused, with the rule `member`, `statement` or `type`.
- **A `ReadOnlyCollection<T>` is the list it wraps.** `AsReadOnly()` of a list and `new ReadOnlyCollection<T>(list)`
  give the list, which .NET wraps without a copy, so each sees what the list gains after, as in .NET. Its `Count`,
  indexer, `Contains`, `IndexOf` and `foreach` are the list's. **The difference** is the identity: the output's
  collection is the list itself, so `object.ReferenceEquals` or `==` of the two through `IReadOnlyList<T>` is true where
  .NET's is false. The output does not check it.
- **A class that extends `ReadOnlyCollection<T>` extends the class `ReadOnlyList` of the feature `read_only_list`**,
  written by hand for each target: an `Array` in TypeScript whose length and elements a `Proxy` reads from the list it
  wraps, a `ListBase` in Dart and a `java.util.AbstractList` in Java, each a view of the list that its base call gives,
  as .NET's is. So the class is the target's list: it converts to `IReadOnlyList<T>` and the other list types of its
  element type as the value it is, a type test of such a list finds it, and `Count`, `Contains`, `IndexOf` and
  `foreach` through the list type read the wrapped list, and see what it gains after. Its own properties are fields of
  the object, as of any class. Writing an element through the view throws in each target, where C# does not compile
  one. The base call gives one list, and another argument is refused with the rule `call`. **The cost** in TypeScript
  is a trap of the `Proxy` for each read of an element or the length, and an array method that makes a new array, as
  `map`, makes an `Array`. It was not measured.
- **`Array.AsReadOnly` is the array as a list**, as C# converts an array to `IReadOnlyList<T>`: the array itself in
  TypeScript and Dart and a view of it in Java. So it sees what the array is written after, as .NET's collection does.
  A static field may hold one, as it may hold an `ImmutableArray<T>`, because no member of the subset changes it.
- **A type pattern of a list interface on a list is a test of null**, as `items is ICollection<string> c` of an
  `IReadOnlyCollection<string>`, when the two have one element type. A value of a list type in the subset is a
  `List<T>`, an array, an `ImmutableArray<T>` or a `ReadOnlyCollection<T>`, and each implements every list interface of
  its element type.
- **A list is compared by its reference** in every target, with `==` and as a field of a record. C# compares two
  ImmutableArrays by their arrays' references, so a record that holds one compares it as it compares a list. Java's `ArrayList` compares
  its elements in `equals`, so a record's equality compares a list field with `==` and hashes it with
  `System.identityHashCode` there.
- **What stays refused.** With the rule `type`: a string where C# converts it to a list type, because the
  output's value would not be a list; an array of arrays or a list of arrays converted to a list of lists, as `int[][]`
  to `IEnumerable<IEnumerable<int>>`, because each target's inner array is not its list; a set or a dictionary
  converted to `ICollection<T>` or `IReadOnlyCollection<T>`, which the output writes as its list; and the other
  collections of .NET. With the rule `call`: a member without a binding, by its name, such as
  `BinarySearch`, `Sort(IComparer<T>)` of a comparer other than `StringComparer.Ordinal`, `Sort()` of doubles, strings and
  other elements that `Sort()` does not take, `Find` of a tuple or a pair of a reference that is not null, and `ToArray`
  of a list of another type than char, bool and long whose Java stream has no array, as an enum of long. With the rule `initializer`: a list's initializer of an indexer, as
  `new List<int> { [0] = 1 }`. With the rule `static-state`: a static field of a list type other than
  `ImmutableArray<T>` and `ReadOnlyCollection<T>`, which is global mutable state. With the rule `expression`: a spread of
  another type, as of a dictionary's pairs into a list of tuples or of a list of ints into a list of longs, a collection
  expression with a spread of another collection than a list, a set, an array, a span, a sorted set or the keys or the
  values of a dictionary, and a capacity with a side effect where a local before the statement would change what runs
  first. With the rule `member`: a read of `Capacity`. With the rule
  `linq`: LINQ over a list, as [Refused](refused.md) gives.

`tests/InauguralSwim.Tests/Samples/ListWork.cs` fills, sorts with a comparison, searches and enumerates lists of ints and
of a class of the sources through `List<T>`, `IList<T>`, `IReadOnlyList<T>` and `IEnumerable<T>`, with arrays of arrays,
and the probe `TranspileProbe.ProbeFrameworkLists` gives .NET's results in every target. `Samples/ListCalls.cs` calls each member above that takes
a predicate, a converter or a range, reads `Count` in property patterns, and runs `foreach` over struct and class
enumerators of the sources, strings and the deconstructed records of a list and an array, and the probe `TranspileProbe.ProbeListMembers` gives
.NET's results in every target.
`Samples/ArraysAsLists.cs` passes, holds and returns arrays of ints, strings, records, structs, doubles, longs, chars,
bools, lists and arrays as `IReadOnlyList<T>`, `IList<T>` and `IEnumerable<T>`, writes each array after and reads the
list, writes through an `IList<T>` and reads the array, copies such a list, converts lists and arrays of a derived class
to lists of its base and of an interface, and converts a list of tuples to lists of tuples named otherwise, and the probe `ArraysAsLists.Probe` gives .NET's results in every target.
`Samples/ReadOnlyViews.cs` holds a class that extends `ReadOnlyCollection<T>` with properties of its own as an
`IReadOnlyList<T>`, as STM's `LayoutEngines` does, finds it again with type tests, reads it after its wrapped list
gains an element, and holds a class that extends `ReadOnlyDictionary<TKey, TValue>` as an `IReadOnlyDictionary`, as
STM's `ElkOptions` does, in static fields too, and the probe `ReadOnlyViews.Probe` gives .NET's results in every target.
`Samples/Caches.cs` builds ImmutableArrays with `ImmutableArray.CreateBuilder`, `Add` and `ToImmutable`, and its probe
`Caches.Probe` gives .NET's results in every target.
`Samples/ListLookups.cs` calls `FindLastIndex`, `ForEach` and its throw, `Find` and `FindLast` of ints, doubles,
readonly structs, tuples and pairs, `Contains`, `IndexOf` and `Remove` of doubles with NaN and -0.0, `CopyTo` of spans
with `?.` and its throw, a cast of `IReadOnlyList<string>` to `List<string>`, `Array.Reverse`, `Exists`, `TrueForAll`,
`IndexOf` of bools and objects and `LastIndexOf`, arrays of chars, bools and longs made with spreads and `ToArray`, and
lists and sets made of a dictionary's keys and values and of a set, and its probe `ListLookups.Probe` gives .NET's
results in every target.
`Samples/CollectionViews.cs` passes lists as `ICollection<T>` and `IReadOnlyCollection<T>`, tests one as the other,
reads arrays through `Array.AsReadOnly` in a local and a static field, and adds spans of strings, ints and records to
lists with `AddRange`, and the probe `CollectionViews.Probe` gives .NET's results in every target.
`Samples/StackWork.cs` reads a static ImmutableArray, ones
of a switch expression and records that hold one, and the probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `tests/InauguralSwim.Tests/Samples/Gathered.cs` makes
lists, sets and arrays with spreads of lists, sets and arrays, with collection initializers of lists, sets and
dictionaries, assigns objects with initializers to elements of an array, a list and a dictionary and from a
conditional's branches, and makes spans of collection expressions, constant strings and static tables, and the
probe `TranspileProbe.ProbeGatherings` gives .NET's results in every target. `Samples/Gathering.cs` makes lists,
dictionaries and sets with capacities that log when they run, sets `Capacity` and catches its throw, spreads tuples
named otherwise, rods into a list of their interface, spans of ints, rods and strings, a sorted set of TimeSpans and a
sorted dictionary's keys and values, and sorts lists of TimeSpans, tuples, longs and chars with `Sort()` and of strings
with `Sort(StringComparer.Ordinal)`, and its probe `Gathering.ProbeGathering` gives .NET's results in every target.
