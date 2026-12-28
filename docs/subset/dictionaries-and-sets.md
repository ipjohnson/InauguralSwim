# Dictionaries and sets

`Dictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>` and `OrderedDictionary<TKey, TValue>` are each target's
own map, and `HashSet<T>` is its own set: a `Map` and a `Set` in TypeScript and Dart, and a `java.util.LinkedHashMap`
and a `java.util.LinkedHashSet` in Java. `FrozenDictionary<TKey, TValue>` and `FrozenSet<T>` are the same map and set,
made once and never written. `IReadOnlySet<T>` is the same set too, because the subset converts only a `HashSet<T>` or a
`FrozenSet<T>` to it. Each of them enumerates in the order of insertion. The members are bindings of the built-in binding file,
`src/InauguralSwim/bindings.json`, and the table below is its templates, except the creation, the indexer, `Count`,
`TryGetValue`, `foreach` and a collection expression, which no template can say.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Dictionary<string, int>`, `IReadOnlyDictionary<int, Racer>` | `Map<string, number>`, `Map<number, Racer>` | `Map<String, int>`, `Map<int, Racer>` | `java.util.LinkedHashMap<String, Integer>`, `java.util.LinkedHashMap<Integer, Racer>` |
| `HashSet<int>` | `Set<number>` | `Set<int>` | `java.util.LinkedHashSet<Integer>` |
| `new Dictionary<string, int>()`, `Dictionary<string, int> d = [];` | `new Map<string, number>()` | `<String, int>{}` | `new java.util.LinkedHashMap<String, Integer>()` |
| `new HashSet<int>()`, `HashSet<int> s = [1, x];` | `new Set<number>()`, `new Set<number>([1, x])` | `<int>{}`, `<int>{1, x}` | `new java.util.LinkedHashSet<Integer>()`, `new java.util.LinkedHashSet<Integer>(java.util.Arrays.<Integer>asList(1, x))` |
| `new HashSet<int> { 1, x }`, `HashSet<int> s = [1, .. list];` | `new Set<number>([1, x])`, `new Set<number>([1, ...list])` | `<int>{1, x}`, `<int>{1, ...list}` | as `[1, x]`, `new java.util.LinkedHashSet<Integer>(new ListSpread<Integer>().add(1).addAll(list).toList())` |
| `var d = new Dictionary<string, int> { ["a"] = 1, [k] = v };` | `let d = new Map<string, number>(); d.set("a", 1); d.set(k, v);` | `d["a"] = 1;` and so on | `d.put("a", 1);` and so on |
| `new HashSet<int>(list)` | `new Set(list)` | `Set.of(list)` | `new java.util.LinkedHashSet<>(list)` |
| `new Dictionary<string, int>(other)`, `new OrderedDictionary<string, int>(readOnly, StringComparer.Ordinal)` of a dictionary or an `IReadOnlyDictionary` | `new Map(other)` | `Map<String, int>.of(other)` | `new java.util.LinkedHashMap<String, Integer>(other)` |
| `new Dictionary<string, int>(n)`, `new HashSet<int>(n)` | `new Map<string, number>()`, `new Set<number>()` | `<String, int>{}`, `<int>{}` | `new java.util.LinkedHashMap<String, Integer>()`, `new java.util.LinkedHashSet<Integer>()` |
| `new Dictionary<Node, int>(ReferenceEqualityComparer.Instance)` of a class compared by reference | `new Map<Node, number>()` | `<Node, int>{}` | `new java.util.LinkedHashMap<Node, Integer>()` |
| `new OrderedDictionary<string, int>()`, `new Dictionary<string, int>(StringComparer.Ordinal)`, `new HashSet<string>(StringComparer.Ordinal)` | `new Map<string, number>()`, `new Set<string>()` | `<String, int>{}`, `<String>{}` | `new java.util.LinkedHashMap<String, Integer>()`, `new java.util.LinkedHashSet<String>()` |
| `d[k]` | `dictionaryGet(d, k)` of the feature `dictionary_get` | `dictionaryGet<String, int>(d, k)`, whose type arguments Dart would otherwise infer from the context | `DictionaryGet.get(d, k)`, as `(int) DictionaryGet.get(d, k)` where it is compared |
| `d[k] = v;` | `d.set(k, v);` | `d[k] = v;` | `d.put(k, v);` |
| `d[k] += v;`, `d[k]++;` | `d.set(k, dictionaryGet(d, k) + v);`, `d.set(k, dictionaryGet(d, k) + 1);` | `d[k] = dictionaryGet<String, int>(d, k) + v;`, and the same for `++` | `d.put(k, DictionaryGet.get(d, k) + v);`, and the same for `++` |
| `d.Count`, `s.Count` | `d.size` | `d.length` | `d.size()` |
| `d.ContainsKey(k)` | `d.has(k)` | `d.containsKey(k)` | `d.containsKey(k)` |
| `d.Add(k, v)` | `dictionaryAdd(d, k, v)` of the feature `dictionary_add` | `dictionaryAdd(d, k, v)` | `DictionaryAdd.add(d, k, v)` |
| `d.TryAdd(k, v)` | `dictionaryTryAdd(d, k, v)` of the feature `dictionary_add` | `dictionaryTryAdd(d, k, v)` | `DictionaryAdd.tryAdd(d, k, v)` |
| `d.GetValueOrDefault(k)` of ints, of lists | `dictionaryGetValueOrDefault(d, k, 0)` of the feature `dictionary_get_value_or_default`, `dictionaryGetOrNull(d, k)` | `dictionaryGetValueOrDefault<String, int>(d, k, 0)`, `d[k]` | `d.getOrDefault(k, 0)`, `d.get(k)` |
| `d.GetValueOrDefault(k, v)` | `dictionaryGetValueOrDefault(d, k, v)` | `dictionaryGetValueOrDefault<String, int>(d, k, v)` | `d.getOrDefault(k, v)` |
| `d.Remove(k)` | `d.delete(k)` | `dictionaryRemove(d, k)` of the feature `dictionary_remove` | `d.keySet().remove(k)` |
| `d.Remove(k, out var v)` of ints | `dictionaryTryGetValue(d, k, v, 0) && d.delete(k)` | `dictionaryTryGetValue<String, int>(d, k, v, 0) && dictionaryRemove(d, k)` | `DictionaryTryGetValue.tryGetValue(d, k, v) && d.keySet().remove(k)` |
| `o.IndexOf(k)` of an `OrderedDictionary` | `orderedDictionaryIndexOf(o, k)` of the feature `ordered_dictionary` | `orderedDictionaryIndexOf<String, int>(o, k)` | `OrderedDictionary.indexOf(o, k)` |
| `o.GetAt(i)` of an `OrderedDictionary` | `orderedDictionaryGetAt(o, i)`, an array of the key and the value | `orderedDictionaryGetAt<String, int>(o, i)`, a record | `OrderedDictionary.getAt(o, i, SamplesTupleStringInt::new)` |
| `d.TryGetValue(k, out var v)` of ints | `dictionaryTryGetValue(d, k, v, 0)` of the feature `dictionary_try_get_value` | `dictionaryTryGetValue<String, int>(d, k, v, 0)` | `DictionaryTryGetValue.tryGetValue(d, k, v)` |
| `d.Clear()`, `s.Clear()` | `d.clear()` | `d.clear()` | `d.clear()` |
| `s.Add(x)` | `hashSetAdd(s, x)` of the feature `hash_set_add` | `s.add(x)` | `s.add(x)` |
| `s.Remove(x)`, `s.Contains(x)` | `s.delete(x)`, `s.has(x)` | `s.remove(x)`, `s.contains(x)` | `s.remove(x)`, `s.contains(x)` |
| `s.UnionWith(list)` | `list.forEach(s.add, s)` | `s.addAll(list)` | `s.addAll(list)` |
| `IReadOnlySet<string> r = s;`, `r.Count`, `r.Contains(x)` | `r = s`, `r.size`, `r.has(x)` | `r = s`, `r.length`, `r.contains(x)` | `r = s`, `r.size()`, `r.contains(x)` |
| `foreach (var k in d.Keys)`, `d.Values` | `for (const k of d.keys())`, `d.values()` | `for (final String k in d.keys)`, `d.values` | `for (String k : d.keySet())`, `d.values()` |
| `foreach (var (k, v) in d)`, and `foreach (var p in d)` that reads `p.Key` and `p.Value` | `for (const [k, v] of d)` | `for (final MapEntry(key: k, value: v) in d.entries)` | `for (java.util.Map.Entry<String, Integer> e : d.entrySet())`, then `String k = e.getKey();` and `int v = e.getValue();` |
| `foreach (var x in s)` | `for (const x of s)` | `for (final int x in s)` | `for (int x : s)` |
| `KeyValuePair<string, int>`, `KeyValuePair.Create(k, v)`, `new KeyValuePair<string, int>(k, v)`, `p.Key`, `p.Value` | `[string, number]`, `[k, v]`, `p[0]`, `p[1]` | `(String, int)`, `(k, v)`, `p.$1`, `p.$2` | `SamplesTupleStringInt`, `new SamplesTupleStringInt(k, v)`, `p.item1`, `p.item2` |
| `List<KeyValuePair<string, int>> l = [.. d];` | `[...d]` | `<(String, int)>[...dictionaryPairs<String, int>(d)]` of the feature `dictionary_pairs` | `new ListSpread<SamplesTupleStringInt>().addAll(DictionaryPairs.pairs(d, SamplesTupleStringInt::new)).toList()` |
| `List<string> l = [.. d.Keys];`, `[.. d.Values]` | `[...d.keys()]`, `[...d.values()]` | `<String>[...d.keys]`, `[...d.values]` | `new ListSpread<String>().addAll(d.keySet()).toList()`, `d.values()` |
| `new List<string>(d.Keys)`, `new HashSet<string>(d.Values, StringComparer.Ordinal)`, as [Lists](lists.md) gives | `Array.from([...d.keys()])`, `new Set([...d.values()])` | `List.of(<String>[...d.keys])`, `Set.of(<String>[...d.values])` | `new java.util.ArrayList<>(new ListSpread<String>().addAll(d.keySet()).toList())`, and so on |
| `IReadOnlyCollection<string> Sizes => frozen.Keys;`, `frozen.Values` | `[...frozen.keys()]`, `[...frozen.values()]` | `<String>[...frozen.keys]`, `[...frozen.values]` | `new ListSpread<String>().addAll(frozen.keySet()).toList()`, and so on |
| `d.Keys.Count`, `d.Values.Count` | `d.size` | `d.length` | `d.size()` |
| `d.Keys.CopyTo(a, i)`, `d.Values.CopyTo(a, i)` | `let t1_i = i; DictionaryCopyTo.check(a.length, t1_i, d.size); for (const t2_k of d.keys()) { a[t1_i] = t2_k; t1_i++; }` of the feature `dictionary_copy_to` | the same with `for (final String t2_k in d.keys)` | the same with `for (String t2_k : d.keySet())` |
| `d.ContainsValue(v)` | `[...d.values()].includes(v)` | `d.containsValue(v)` | `d.containsValue(v)` |
| `s.SetEquals(items)` of a `HashSet<string>` | `SetMembers.setEquals<string>(s, new Set(items))` of the feature `set_members` | `SetMembers.setEquals<String>(s, Set.of(items))` | `SetMembers.<String>setEquals(s, new java.util.LinkedHashSet<>(items))` |
| `Dictionary<long, string>`, `Dictionary<uint, int>`, `HashSet<bool>` | `Map<bigint, string>`, `Map<number, number>`, `Set<boolean>` | `Map<int, String>`, `Map<int, int>`, `Set<bool>` | `java.util.LinkedHashMap<Long, String>`, `java.util.LinkedHashMap<Integer, Integer>`, `java.util.LinkedHashSet<Boolean>` |
| `KeyNotFoundException` | `KeyNotFoundException` of the feature `exceptions` | `KeyNotFoundException` of the feature `exceptions` | `java.util.NoSuchElementException` |
| `DecoderFallbackException`, `EncoderFallbackException` | the class of each of the feature `exceptions`, which extends `ArgumentException` | the same, which extends `ArgumentError` | `Exceptions.DecoderFallbackException` and `Exceptions.EncoderFallbackException` of the feature `exceptions`, which extend `IllegalArgumentException` |
| `HashSet<(int, int)>`, `Dictionary<Cell, int>` of a record | `Set<[number, number]>`, `Map<Cell, number>` | `Set<(int, int)>`, `Map<Cell, int>` | `java.util.LinkedHashSet<SamplesTupleIntInt>`, `java.util.LinkedHashMap<Cell, Integer>` |
| `new HashSet<(int, int)>()`, `new Dictionary<Cell, int>()` | `new ValueSet<[number, number]>()`, `new ValueMap<Cell, number>()` of the feature `value_keys` | `<(int, int)>{}`, `<Cell, int>{}` | `new java.util.LinkedHashSet<SamplesTupleIntInt>()`, `new java.util.LinkedHashMap<Cell, Integer>()` |
| `s.Add((v, w))`, `d[(name, side)]` | `hashSetAdd(s, [v, w])`, `dictionaryGet(d, [name, side])` | `s.add((v, w))`, `dictionaryGet<(String, int), int>(d, (name, side))` | `s.add(new SamplesTupleIntInt(v, w))`, `DictionaryGet.get(d, new SamplesTupleStringSide(name, side))` |
| `foreach (var (a, b) in s)`, `foreach (var t in s)` of tuples | `for (const t1_e of s)`, then `let a: number = t1_e[0];` | `for (final (int, int) t1_e in s)`, then `int a = t1_e.$1;` | `for (SamplesTupleIntInt t1_e : s)`, then `int a = t1_e.item1;` |
| `FrozenSet<string>`, `FrozenDictionary<string, int>` | `Set<string>`, `Map<string, number>` | `Set<String>`, `Map<String, int>` | `java.util.LinkedHashSet<String>`, `java.util.LinkedHashMap<String, Integer>` |
| `FrozenSet.Create(StringComparer.Ordinal, "a", x)`, `FrozenSet.Create(["a", x])` | `new Set<string>(["a", x])` | `<String>{"a", x}` | `new java.util.LinkedHashSet<String>(java.util.Arrays.<String>asList("a", x))` |
| `FrozenSet.Create(StringComparer.Ordinal, [.. names, "g"])` | `new Set<string>([...names, "g"])` | `<String>{...names, "g"}` | `new java.util.LinkedHashSet<String>(new ListSpread<String>().addAll(names).add("g").toList())` |
| `d.ToFrozenDictionary()`, `d.ToFrozenDictionary(StringComparer.Ordinal)` | `new Map(d)` | `Map<String, int>.of(d)` | `new java.util.LinkedHashMap<String, Integer>(d)` |
| `f.Contains(x)`, `fd.ContainsKey(k)` | `f.has(x)`, `fd.has(k)` | `f.contains(x)`, `fd.containsKey(k)` | `f.contains(x)`, `fd.containsKey(k)` |
| `Dictionary<string, int>.AlternateLookup<ReadOnlySpan<char>>`, `d.GetAlternateLookup<ReadOnlySpan<char>>()` | `Map<string, number>`, `d` | `Map<String, int>`, `d` | `java.util.LinkedHashMap<String, Integer>`, `d` |
| `l.TryGetValue(span, out var v)`, `l[span]`, `l.ContainsKey(span)`, `l.Contains(span)` of a span of a string | `dictionaryTryGetValue(l, stringFromChars(a, o, n), v, 0)` of the feature `string_from_chars`, `dictionaryGet(l, …)`, `l.has(…)`, `l.has(…)` | the same with `String.fromCharCodes(a, o, o + n)` | the same with `new String(a, o, n)` |
| `l.TryGetValue(span, out var actual, out var v)` of a dictionary, `l.TryGetValue(span, out var actual)` of a set | `let t1_f: boolean = dictionaryTryGetValue(l, k, v, 0); actual[0] = t1_f ? k : null;` before the statement, and `t1_f` | the same | the same |
| `HashCode.Combine(x, name)` | `HashCodeCombine.combineIntInt(x, HashCodeCombine.hashString(name))` of the feature `hash_code_combine` | the same | `HashCodeCombine.combine(x, HashCodeCombine.hash(name))` |
| `HashCode.Combine(colors, radius)` of a `record Colors(string Back, string Fore)` and a `double?` | `HashCodeCombine.combineIntInt(HashCodeCombine.combineIntInt(HashCodeCombine.hashString(colors.back), HashCodeCombine.hashString(colors.fore)), (radius === null) ? 0 : HashCodeCombine.hashDouble(radius!))` | the same | the same, with `combine` and `hash` |
| `var h = new HashCode();`, `HashCode h = default;` | `let h: HashCode = new HashCode();` of the feature `hash_code` | `HashCode h = HashCode();` | `HashCode h = new HashCode();` |
| `h.Add(x)`, `h.Add(name, StringComparer.Ordinal)`, `h.ToHashCode()` | `h.add(x)`, `h.add(HashCodeCombine.hashString(name))`, `h.toHashCode()` | the same | `h.add(x)`, `h.add(HashCodeCombine.hash(name))`, `h.toHashCode()` |
| `Add(ref h, v)`, `var c = h;` | `add(h, v)`, `let c: HashCode = h.copy();` | the same | the same |
| `class Tile : IEquatable<Tile>` with `Equals(Tile? other)` and `override Equals(object? obj)` | `equalsTile(other)` and `equals(obj)` | the same, and `operator ==` | `equals(Tile other)` and `equals(Object obj)` |

- **A key is a string, an int, a long, a uint, a char, a bool, an enum, an object of a class of the sources, a record, a
  readonly struct, a tuple or a type parameter.** Each target compares those as .NET's default comparer does. A string,
  an int, a long, a uint, a char and a bool are compared by their values and an enum as its int, in each target's own
  map and set. A long is a `bigint` in TypeScript, whose map compares it by its value, and a `Long` in Java, so an int
  that C# converts to a long key is written as a long there, as `positions.containsKey((long) three)`. An object of a class that keeps object's `Equals` and
  `GetHashCode` is compared by its reference, which every target's own map and set do too. A record, a record struct
  and a readonly struct are compared by their fields, a class that overrides both `Equals(object)` and `GetHashCode` by
  those, and a tuple by its elements. The owner decided on 2026-12-14 that these keys are compared by value in every
  target, with a hash of the transpiler's own. An element of a set takes the same types.
- **A tuple key has 2 to 7 elements**, each of them a key other than a type parameter, a double, or a string, a record
  or an object of a class that may be null, or an int, a double or a bool that may be null, or an array. .NET compares an
  array in a tuple by its reference, and so does every target: TypeScript's `ValueMap` compares an object without
  `equals` by its reference, Dart's record compares a list with `==`, and Java's class of the tuple's shape compares the
  element with `java.util.Objects.equals`. A tuple key is an object of its
  shape's class, as [Tuples](tuples.md) gives, so where no unit shares the shape a call of another unit's method that
  returns a tuple is read into a local first, with the rule `tuple`. `foreach` over a set of tuples, over a dictionary's
  `Keys` of tuples or over its pairs gives each tuple as a local of its own elements, as a tuple local is, or
  deconstructs it, as `foreach (var (a, b) in s)` and `foreach (var ((name, side), count) in d)`. `pair.Key.Item1` reads
  an element of a pair's key.
- **Each target compares these keys by value its own way.** Dart's `Map` and `Set` call `==` and `hashCode`, which a
  Dart record has, which the output gives a record and a readonly struct, and which call a class's overrides of `Equals`
  and `GetHashCode`. Java's `LinkedHashMap` and `LinkedHashSet` call `equals` and `hashCode`, which `TuplesAsClasses`
  gives each class of a tuple too, so a tuple key is a new object of its shape's class. TypeScript's `Map` and `Set`
  compare an object by its reference, so `ValueKeysAsFeature` makes a map or a set of such keys a `ValueMap` or a
  `ValueSet` of the feature `value_keys`, which extend `Map` and `Set`. They find a key by its hash among the keys they
  hold, and hold the key they found, so they enumerate in the order of insertion and every helper of a dictionary takes
  them. A record's hash there is of its fields, and an object's of its `hashCode`. **The cost** is an allocation for
  each tuple key that is passed, in TypeScript an array and in Java an object, where .NET passes the tuple in place.
  Each lookup in TypeScript hashes the key in the feature's code, a string by each of its units, and keeps a second map
  of the hashes, and a record that holds an object other than a record hashes that object as 0. None of it was
  measured.
- **Dart compares a double of a tuple key with `==`**, so a NaN element of a tuple does not equal itself there, where
  .NET's tuple equals it. A record and a readonly struct compare a NaN field as .NET does in every target. A tuple key
  of a NaN therefore finds no entry in Dart. The output does not check it.
- **A class that overrides `Equals(object)` and `GetHashCode`** is a key, and so is a class that derives from one. Its
  `Equals` takes the `object` it compares, which is `unknown` in TypeScript and `Object` in Dart and Java, and tests it
  with `is` or `as`, as [Types, members and statements](types-members-and-statements.md) gives an `object`. Each target names it `equals`, so the class declares no other
  `Equals` but the `Equals(T)` of its `IEquatable<T>` of itself, with the rule `member`. `GetHashCode` is `hashCode` in TypeScript and Java and `getHashCode` in Dart, whose
  `hashCode` is a getter of every object. Dart's class gets `operator ==` and the getter `hashCode`, which call them.
  `==` of two of its objects compares their references, as in C#, and is `identical` in Dart. `Contains` and `IndexOf`
  of a list of them are refused with the rule `call`, as for a record. A class that overrides one of the two, or that
  implements `IEquatable<T>`, is refused as a key.
- **A class or a struct may implement `IEquatable<T>` of itself.** Its `Equals(T)` is a method of the type, which a call
  of `Equals` with a `T` reaches, as in C#, so the output writes no interface. TypeScript and Dart name it as an
  overload, as `equalsTile`, and the override of `Equals(object)` keeps the name `equals`, which their maps and sets and
  Dart's `==` call, as does each call of it. Java keeps both as overloads of `equals`. What .NET reaches through the
  interface the subset refuses: a key, as above, and `IEquatable<T>` as a type or a constraint, with the rule `type`.
  `IEquatable<T>` of another type is an interface of .NET, refused with the rule `type`. A readonly struct and a record
  declare no `Equals`, as [Records and structs](records-and-structs.md) gives. It costs nothing.
- **`HashCode.Combine` gives the same value in every target and on .NET** through the feature `hash_code_combine`, of
  one to eight values. .NET's own `HashCode` takes a seed at random for each process, so its values differ from run to
  run and from the targets'. The transpiler hashes each value to an int and mixes the ints in as xxHash32 mixes the
  last words of a short input, from the seed 0. An int, a char and an enum are their own hash, a bool 1 or 0, and a uint its bits. A string is hashed by its
  UTF-16 units and is 0 when it is null, a long as .NET's `GetHashCode` of a long, and a double as an odd integer times a
  power of 2, which is the same for -0.0 and 0.0 and for every NaN. An object of a class of the sources that overrides
  `GetHashCode` is its `GetHashCode`. A record, a readonly struct and a readonly record struct of the sources are
  `Combine` of the hash of each field their equality compares, eight at a time, from the first base record on, so values
  that are equal hash alike: each field is a public or internal field or auto-property, read by that member, and a
  value of these kinds. An object of a sealed class of the sources that keeps object's `GetHashCode` is hashed by its
  identity, as `RuntimeHelpers.GetHashCode` is in [Types, members and statements](types-members-and-statements.md),
  which is object's `GetHashCode` in .NET. Its hash differs between the targets and from run to run, as .NET's does, so
  only such a hash is not the same in every target. A value that may be null hashes to 0 when it is null, as .NET's
  does, so it is read twice and is a value without a side effect, as a local, a parameter or a member of one. A struct
  that is not readonly, an object of a class that keeps object's `GetHashCode` and that a class may extend, an
  interface, a type parameter, a record or a readonly struct with a private field, a getter with a body or its own
  `GetHashCode`, a record that holds itself, and a value that may be null and has a side effect are refused with the
  rule `hash`, because their hash is the target's own. **The cost** is a call of the feature for each value that is not an int, and a loop over a
  string's units or over a double's powers of 2. `GetHashCode` of a record and a struct is refused with the rule `record`.
- **`HashCode` as a value is the struct `HashCode` of the feature `hash_code`**, C# of the subset in
  `src/InauguralSwim/Runtime/csharp/HashCode.cs`, which every target writes as `hash_code.ts`, `hash_code.dart` and
  `HashCode.java`. `h.Add(x)` hashes `x` to an int as `HashCode.Combine` does, with the rule `hash` for the same values,
  and calls the struct's `Add` with it, and `h.ToHashCode()` gives what `HashCode.Combine` of the same values gives, as
  .NET's do, which `CSharpFeatureTests` holds. `h.Add(text, StringComparer.Ordinal)` of a string is `h.Add(text)`,
  because .NET's ordinal hash of a string is its own. Another comparer is refused with the rule `call`, and so is a
  member the struct does not declare, as `AddBytes`. The struct is not readonly, so it is copied where C# copies it and
  a `ref` parameter of it passes the object, as [Records and structs](records-and-structs.md) gives. `default` and
  `new HashCode()` make an empty one. **The cost** is an allocation for each HashCode made and each copy, where .NET
  allocates none.
- **A struct that is not readonly, a double, an interface and a key that may be null are refused** with the rule `key`,
  once for each type. Java's `LinkedHashMap` takes a struct by its reference where C# copies it. The targets compare a
  double otherwise than .NET does: Dart's map finds no NaN, Java's `Double` tells -0.0 from 0.0, and TypeScript's map
  holds 0 for a key of -0.0. So a double is a key as the field of a `readonly record struct`, which every target
  compares as .NET does, as the message of the refusal says.
- **A type parameter is a key where a dictionary or a set of it is passed in**, as `Bound<TKey, TValue>(Dictionary<TKey,
  TValue> cache)`, because the dictionary compares its keys as the code that made it chose, in each target's map or
  `ValueMap`. Making one, as `new HashSet<T>()`, `[]` or a copy, is refused with the rule `key` unless the type parameter
  has a base class that is a key, because the type parameter may be a double or a type the targets compare otherwise,
  and each target's map is chosen where it is made. The subset refuses a base class as a constraint today, with the
  rule `type` of [Generics](generics.md), so a dictionary of a type parameter is made where its key type is known.
  TypeScript makes a map or a set of a type parameter a `ValueMap` or a `ValueSet`, which compares every key as .NET
  does. It costs nothing where the dictionary is passed in.
- **`OrderedDictionary<TKey, TValue>` is the same map**, because each target's map keeps its keys in the order
  OrderedDictionary does: a new key goes last, a removal keeps the order of the others, and an assignment to a key it
  holds keeps the key's place. Its creation, indexer, `Count`, `ContainsKey`, `Add`, `Remove`, `Clear`, `TryGetValue`,
  and `foreach` over it, its `Keys` and its `Values` are those of a dictionary.
- **`IndexOf` and `GetAt` of an OrderedDictionary walk the map from its first key**, through the feature
  `ordered_dictionary`, because no target's map has an index. `IndexOf` gives the index of a key in the order of
  insertion, or -1. `GetAt` gives a new `KeyValuePair` of the key and the value at an index, and throws .NET's
  `ArgumentOutOfRangeException` as the target's `ArgumentException` for an index outside the dictionary, which a catch of
  `ArgumentException` catches. `IndexOf` of a key that .NET compares by value, a tuple, a record, a readonly struct or an
  object of a class that overrides `Equals`, is refused with the rule `call`, because TypeScript's `ValueMap` holds an
  object equal to the key and the feature compares keys by reference there. **The cost** is a walk of the keys up to the
  index, where .NET reads its array of entries, so a loop of `GetAt` over every index walks the map once for each
  index. It was not measured. `SetAt`, `Insert`, `RemoveAt` and the other members by index are refused with the rule
  `call`, because a target's map would be rebuilt to write one.
- **`Remove(key, out value)` is `TryGetValue` and then `Remove`** of the key when it is found, of a dictionary and an
  OrderedDictionary, so it writes the value or .NET's default of the value's type and gives whether it removed the key,
  as .NET does. The output reads the dictionary and the key twice, so they have no side effect, or the rule `expression`
  refuses it.
- **A `ConcurrentDictionary<TKey, TValue>` is the class of the feature `concurrent_dictionary`**, C# of the subset in
  `src/InauguralSwim/Runtime/csharp/ConcurrentDictionary.cs`, which `CSharpFeatureTests` holds to .NET's. Every target
  runs one thread, so the class keeps .NET's result of each member for each order of calls, without .NET's locks. Made
  with `new()`, with `StringComparer.Ordinal` of string keys or with `ReferenceEqualityComparer.Instance` of keys of a
  class compared by reference, it holds a new map of the target, which the transpiler makes where C# makes the dictionary,
  so its keys are those of a dictionary and the rule `key` refuses the same keys. Made with an `IEqualityComparer<TKey>`
  of the sources, it holds its keys in buckets by the comparer's `GetHashCode`, which its `Equals` searches. Its indexer
  read and written, `Count`, `IsEmpty`, `ContainsKey`, `TryGetValue`, `TryAdd`, `TryRemove(key, out value)`,
  `GetOrAdd` of a factory and of a value, `AddOrUpdate` of a factory or a value to add and a factory to update, and
  `Clear` are the class's. `TryGetValue` and `TryRemove` write .NET's default of the value type when the key is
  missing, which the transpiler gives, and a missing key's indexer throws `KeyNotFoundException`. `GetOrAdd` calls its
  factory once for a missing key, as .NET does on one thread, and adds nothing when the factory throws.
- **`foreach` over a ConcurrentDictionary reads copies of its keys and its values**, which the class's `KeyItems` and
  `ValueItems` make before the loop, so the body may add and remove keys, as .NET's enumerator lets it, and the loop sees
  the pairs the dictionary held when it started. `pair.Key` and `pair.Value` read them, and the loop copies only those
  the body reads. **The difference** is the order: the targets enumerate in the order the keys were added, and .NET in
  the order of its buckets, which .NET does not define. So code that depends on the order does not give .NET's result,
  and the output does not check it. **The cost** of a dictionary with a comparer is a walk of the bucket of a key's hash
  for each lookup, and two copies for each `foreach`. It was not measured.
- **`IEqualityComparer<T>` is the interface of the feature `key_comparer`**, which a class of the sources
  implements with its own `Equals(T, T)` and `GetHashCode(T)`, and which a value, a field, a property and a parameter
  may be. Its type argument is a class, an interface, a string or a record, because Java would box an int.
  `EqualityComparer<T>.Default.Equals(a, b)` of a record, a readonly struct or a class of the sources that overrides
  `Equals` is the equality of `object.Equals(a, b)`, and of a class of the sources that keeps object's `Equals` the
  reference equality. `EqualityComparer<T>.Default` as a value, and of another type, is refused.
- **A `ConditionalWeakTable<TKey, TValue>` is the class of the feature `conditional_weak_table`**, which holds a
  ConcurrentDictionary made with two lambdas that the transpiler writes for the key type: the reference equality and
  the identity hash of `RuntimeHelpers.GetHashCode`. So it tells apart two keys that are equal by value, as .NET's table
  does. A key is an object of a class, an interface, a delegate, an array or a list, and a string, an object and a type
  parameter are refused with the rule `key`, because some target does not keep their identity. Its `GetValue` with a
  lambda or a method of the key, which the output writes as a `Func`, `TryGetValue`, `Add`, `TryAdd`, `AddOrUpdate`,
  `Remove` and `Clear` are the class's. **The difference** is that its entries are not weak: an entry lives as long as
  the table, where .NET drops one once nothing else holds its key, and no result of the subset can see that.
  `foreach` over a table is refused with the rule `statement`.
- **A class that extends `ReadOnlyDictionary<TKey, TValue>` extends the class `ReadOnlyMap` of the feature
  `read_only_map`**, written by hand for each target: a `Map` in TypeScript, a `MapBase` in Dart and a
  `java.util.LinkedHashMap` in Java, which is Java's type of a dictionary, each of which reads the map that its base
  call gives, as .NET's view does. So the class is the target's map: it converts to `IReadOnlyDictionary<TKey, TValue>`
  as the value it is, a type test finds it, and the indexer, `Count`, `ContainsKey`, `TryGetValue` and `foreach` read
  the wrapped map. Its key is a key of a dictionary. Writing a key through the view throws in each target. The base call
  gives one dictionary, and another argument is refused with the rule `call`.
- **A `KeyValuePair<TKey, TValue>` is a tuple of the key and the value**, as [Tuples](tuples.md) gives one held outside a
  local: an array in TypeScript, a record in Dart and an object of the class of the tuple's shape in Java, whose first
  element is `Key` and second `Value`. `KeyValuePair.Create(key, value)`, `new KeyValuePair<TKey, TValue>(key, value)` and
  `new(key, value)` make a new one. It is a local, a parameter, a field, a property, an element of a list or what a
  method returns, it is read with `Key` and `Value`, and `var (key, value) = pair` and `foreach (var (key, value) in
  pairs)` deconstruct it. No member writes a KeyValuePair, so the output shares one where C# copies it, as it shares a
  tuple. Its key and value are a tuple's elements, so neither is a tuple, a span or a type parameter. `Equals`,
  `ToString` and `Deconstruct` called by name have no binding and are refused with the rule `call`, a KeyValuePair as a
  key with the rule `key`, and a nullable one with the rule `type`.
- **A spread of a dictionary adds its pairs, its `Keys` or its `Values` in its order**, to a list, a set or an array of
  the KeyValuePair, the key or the value type, as `[.. d]`, `[.. d.Keys]` and `[.. d.Values]`. Each is a copy in .NET
  too. TypeScript spreads its map's entries, which are its tuples, Dart writes the feature `dictionary_pairs`, a record
  of each entry, and Java the feature `dictionary_pairs`, which makes an object of the class of the tuple's shape of each
  entry with its constructor.
- **`Keys` and `Values` of a frozen dictionary are read as a list**, as `IReadOnlyCollection<string> Names =>
  _icons.Keys`: a copy of them in the dictionary's order, as `[.. d.Keys]` makes. They are `ImmutableArray<T>`s in .NET,
  copies of a dictionary that never changes, so the copy is the same value. **The cost** is the copy for each read, where
  .NET gives the array it made once. The `Keys` and the `Values` of another dictionary, a set, and a dictionary as its
  pairs are copied where `new List<T>(collection)`, a `HashSet<T>` constructor or `AddRange` copies them at once, as
  [Lists](lists.md) gives, and `SetEquals` takes them too. Elsewhere they are a view in .NET that sees the collection's
  later changes, which a copy would not see, so they are refused with the rule `type` or `member`: make a `List<T>` of
  them where they are read. `d.Keys.Count` and `d.Values.Count` are the dictionary's `Count`.
- **`d.Keys.CopyTo(array, index)` and `d.Values.CopyTo(array, index)` write each key or value from the index on**, as a
  statement or the body of a method that returns nothing. The dictionary, the array and the index are read in that
  order into locals, and `Check` of the feature `dictionary_copy_to` throws `ArgumentOutOfRangeException` for an index
  outside the array and `ArgumentException` for an array without room for every key, as .NET does, before any is
  written. Then a loop over the keys or the values writes them.
- **`ContainsValue` searches the values in their order** with each target's own equality: TypeScript's `includes`, and
  Dart's and Java's `containsValue`. They compare a string, a number other than a double, a char, a bool and an enum by
  value and an object by its reference, as .NET's default comparer does for those. A dictionary of values of a double, a
  record, a struct, a tuple or a class that overrides `Equals` is refused with the rule `call`. **The cost** in
  TypeScript is an array of the values for each search.
- **`SetEquals` of a `HashSet` is `SetEquals` of the feature `set_members`**, C# of the subset in
  `src/InauguralSwim/Runtime/csharp/SetMembers.cs`. The other collection is made a new set of the same type, as `new
  HashSet<T>(items)` is, so a list's duplicates count once and its elements are compared as the set compares them, in a
  `ValueSet` in TypeScript where the keys are compared by value. The feature compares the counts and finds each element
  of the new set in the set. The other collection is a list, a set, or the `Keys` or the `Values` of a dictionary, which
  the new set copies at once. **The cost** is the new set, where .NET walks the other collection.
- **A dictionary read as an `IReadOnlyDictionary` is copied by the constructor of a dictionary**, as `new
  OrderedDictionary<string, V>(value.Entries, StringComparer.Ordinal)`, where C# converts it to an
  `IEnumerable<KeyValuePair<TKey, TValue>>`: the copy is the map's, as of any dictionary.
- **A frozen set or dictionary is made once and read after**, as a dictionary or a set is read: `Count`, `Contains`,
  `ContainsKey`, the indexer, which throws for a missing key, `TryGetValue`, `GetValueOrDefault` and `foreach` over it,
  its `Keys` and its `Values`. C# has no member that writes one, so the output writes none. A static field or property may
  hold one, as it may an `ImmutableArray<T>`. `FrozenSet.Create` makes a set of the elements it is given one by one or as
  a collection expression, whose spreads add the elements of a list, a set or an array, as a set's collection expression
  does. `ToFrozenDictionary` copies a dictionary, as `new Dictionary<TKey, TValue>(other)` does. Each takes no comparer,
  or one that compares keys as the target's own map and set do, as a dictionary and a set take.
- **An alternate lookup by a span of chars is its collection, and finds a key by the span's text.**
  `GetAlternateLookup<ReadOnlySpan<char>>()` of a `Dictionary`, a `HashSet`, a `FrozenDictionary` or a `FrozenSet` of
  string keys gives the collection itself, and its type `AlternateLookup<ReadOnlySpan<char>>` is the collection's type,
  so a lookup held in a field finds a key added to the dictionary after it was made, as in .NET. Its members are those
  of the collection with the span's text as the key: `TryGetValue`, `ContainsKey`, `Contains`, the indexer, which
  throws for a missing key and writes a key, `TryAdd`, `Add` and `Remove`, and `Dictionary` and `Set`, which give the
  collection. The text is the string a span of a string is, as `AsSpan` gives its `Substring`, the substring of a span
  parameter or local that holds a string, as [Spans](spans.md#a-string-as-a-span) gives, or a new string of the span's
  chars. Every target compares a string by its UTF-16 units, as the ordinal comparer the subset takes does, so
  each finds what .NET finds. `TryGetValue` of a dictionary with the actual key, `TryGetValue(span, out actualKey, out
  value)`, and of a set, `TryGetValue(span, out actualValue)`, write the text as the actual key, or null when it is
  missing. They are read into locals before their statement, as a call that returns a span is, and refused with the rule
  `call` where that would change what runs first. The text equals the key the collection holds, and is another string
  in Java, where `==` of two strings compares their texts too. **The cost** is a new string for each lookup by a span
  that is not a whole string or its `AsSpan`, where .NET allocates nothing. It was not measured. Another alternate key,
  a collection of other keys, `TryGetAlternateLookup` and the `Remove` that gives the actual key and the value are
  refused with the rule `type` or `call`.
- **.NET does not give the order a frozen set or dictionary enumerates in**, and it is not the order of insertion. Each
  target enumerates it in the order of insertion, which is one order .NET allows. So a loop whose result depends on the
  order gives another result in .NET, and the output does not check it. Code that enumerates a frozen collection sums,
  counts or tests what it reads, or sorts it first.
- **`StringComparer.Ordinal` is the comparer of a dictionary or a set of string keys**, as `new()` with no comparer is:
  every target compares a string by its UTF-16 units. Another comparer is refused with the rule `call`. So is
  `StringComparer.OrdinalIgnoreCase` of a frozen set or dictionary, by design: each target's set and map compare a string
  by its UTF-16 units, and a set that ignores case would hash each key by .NET's own case mapping in a feature of each
  target. Code that needs it keeps its keys in lower case and lowers what it looks up, as `ToLowerInvariant` does.
- **Each target enumerates in the order of insertion, and .NET does until a key is removed**, for every key above. .NET's `Dictionary` and
  `HashSet` put the next new key in the place of the last key removed. So after `Remove` and then `Add`, .NET enumerates
  the new key where the removed one was, and each target enumerates it last. The output does not check it. A removal
  that no add follows gives the same order everywhere. Code that enumerates after it removes and adds sorts what it
  enumerates.
- **A missing key throws.** `d[k]` throws .NET's `KeyNotFoundException` in each target, through the feature
  `dictionary_get`, which reads the value and tests the key when the value is undefined or null. TypeScript's `get`,
  Dart's `[]` and Java's `get` give undefined or null instead. A catch of `KeyNotFoundException` catches it in each
  target: TypeScript's and Dart's are classes of the feature `exceptions`, and Java's is `NoSuchElementException`. Its
  message is the target's, and `Message` of an exception of .NET is refused, as [Exceptions](exceptions.md) gives. **The
  cost** is a call for each read, and a second lookup for a missing key or a value that is null.
- **`GetValueOrDefault` gives the default for a missing key only**, and a value of null that the dictionary holds for
  a key it has, as .NET does. Without a default, it gives .NET's default of the value's type, as `TryGetValue` writes:
  0, false, `'\0'`, the zero of a struct, or null. Dart and Java read a default of null with their own map's lookup,
  which gives null for a missing key. Java's `getOrDefault` gives another default for a missing key only, and TypeScript
  and Dart write the feature `dictionary_get_value_or_default`, which reads the key once. The call is the extension method of a dictionary, as
  `d.GetValueOrDefault(k)`, with its arguments in order.
- **A dictionary and a set are made with a capacity, a collection to copy, or neither**, and with or without a
  comparer that compares keys as the target's own map and set do: `StringComparer.Ordinal` of string keys, and
  `ReferenceEqualityComparer.Instance` of keys of a class of the sources that keeps object's `Equals` and `GetHashCode`.
  `ReferenceEqualityComparer.Instance` of keys that .NET's default comparer compares by value, as a record, is refused
  with the rule `call`, because Java's `LinkedHashMap` and `LinkedHashSet` compare a key with its `equals` and Java has
  no map in the order of insertion that compares by reference. Code that needs one keys by an object of a class that keeps
  object's `Equals`, or by an index or an id the value holds. The targets make it without its capacity. A capacity with a side effect, as `new Dictionary<string, Route>(Count(graph),
  StringComparer.Ordinal)`, is read into a local before the statement, as a list's is in [Lists](lists.md), and the rule
  `expression` refuses one where that would change what runs first. A
  dictionary copies a dictionary, in its order, and a set copies a list, an array or a set. TypeScript copies a
  dictionary of keys compared by value into a `ValueMap`.
- **`Add` throws `ArgumentException` for a key the dictionary holds**, through the feature `dictionary_add`, and `TryAdd`
  gives false for one and adds nothing.
  `HashSet<T>.Add` gives whether it added, which TypeScript's `add` does not, so TypeScript writes the feature
  `hash_set_add`. Dart's `remove` of a map gives the value, so Dart writes the feature `dictionary_remove`, and Java's
  `keySet().remove` gives whether it removed.
- **An assignment to an entry is a statement of its own**, a part of a for statement's header, or the body of a member
  that returns nothing, because TypeScript's `set` and Java's `put` do not give the value assigned. A simple assignment
  whose value is used, as `return seen[key] = true;`, writes the entry before its statement, where a call of a binding
  reads its values, and gives the value: a name or a constant as it is, and another value read into a local first. That
  local is read before the dictionary and the key, so they have no side effect then. A compound assignment
  and `++` read the entry, which throws when it is missing as in .NET, and write it. So the dictionary and the key have
  no side effect, and the value is an int, a long or a double, or a string that `+=` appends to. When one of those does
  not hold, the rule `dictionary` or `expression` refuses it.
- **A dictionary's initializer sets each key in order after the dictionary is made**, as statements, as an object
  initializer assigns members: `[k] = v` is the indexer, which keeps the last value of a key. The dictionary is made
  into a local before its statement, where an object with an initializer is, and refused with the rule `initializer`
  elsewhere. A set's collection initializer is its collection expression, as a list's is.
- **`TryGetValue` writes its out value as an out argument of the sources does**, an array of one element of any type
  that [an out parameter](types-members-and-statements.md) takes. A missing key writes .NET's default of the value's type:
  0, false, `'\0'`, the zero of a struct, or null. A struct with constructors has no zero in the output, so a dictionary
  of it has no `TryGetValue`, which the rule `struct` refuses. In TypeScript a discard and a local that takes a scratch
  cell, as [an out parameter](types-members-and-statements.md) gives, pass the array `dictionaryValueCell` that the
  feature exports, which the caller reads right after the call, so the call allocates nothing.
- **`foreach` runs over a set, over a dictionary's `Keys` or `Values`, or over a dictionary's pairs**, as the target's own
  loop. A pair is read as `pair.Key` and `pair.Value` or deconstructed as `var (key, value)`, and the output declares only
  what the body reads. A pair the body reads whole, as `list.Add(pair)`, is a new KeyValuePair of the entry's key and
  value, declared at the start of the body. The body does not add or remove, as .NET requires of a set and of an add to a dictionary. .NET lets a loop over a dictionary remove, where Dart
  and Java throw and TypeScript goes on, so the body does not remove either. The output does not check it. **The cost** is
  TypeScript's array of two for each pair, which was not measured.
- **Java holds keys and values boxed**, as a list's elements, and reads a value of an int, a double, a char or a bool as
  its value, as `(int) DictionaryGet.get(d, k)`. The cost is the one [Lists](lists.md) gives.
- **A dictionary and a set are compared by their reference** in every target, with `==` and as a field of a record.
  Java's maps and sets compare their entries in `equals`, so a record's equality compares such a field with `==` and
  hashes it with `System.identityHashCode` there.
- **`UnionWith` adds each element of a list in its order** with the set's own `add`, so a set of value keys adds as its
  class of the feature `value_keys` does. Its argument is a list, as every `IEnumerable<T>` of the subset is.
- **What stays refused.** With the rule `type`: `IDictionary<TKey, TValue>`, `ISet<T>`, a value other than a
  `HashSet<T>` or a `FrozenSet<T>` converted to `IReadOnlySet<T>`, as a `SortedSet<T>`, `EqualityComparer<T>` as a value, and the other collections of .NET but those of [Queues and stacks](queues-and-stacks.md) and
  [Sorted sets and dictionaries](sorted-sets-and-dictionaries.md), and a dictionary, a set or the `Keys` or the `Values` of a dictionary that is not frozen
  where C# converts it to a list type outside a constructor that copies it, as [Lists](lists.md) gives. With the rule
  `member`: the `Keys` and the `Values` of such a dictionary as a value outside such a constructor. With the rule `call`: a member without a binding, such as
  `IntersectWith`, `ExceptWith` and the other operations of a set, `SetAt`, `Insert`, `RemoveAt` and `IndexOf` of a key compared by value of an OrderedDictionary,
  `GetValueOrDefault` called as a static method or with named arguments, a constructor with another comparer or of
  other arguments, `ReferenceEqualityComparer.Instance` of keys compared by value, `ContainsValue` of values compared by
  value or of doubles, `SetEquals` and `CopyTo` of a dictionary's `Keys` with named arguments, `FrozenSet.Create` of a span or with named arguments, `ToFrozenSet`, `ToFrozenDictionary` of anything
  but a dictionary or with a selector of its keys, `TryGetValue` of a frozen set by a string, and an alternate lookup by
  another key than a span of chars, `TryGetAlternateLookup` and `Remove(span, out actualKey, out value)` of one, a
  ConcurrentDictionary made with a capacity, a concurrency level, a collection or another comparer, its members not
  listed above, as `TryUpdate`, `Keys`, `ToArray` and `GetOrAdd` with a factory's argument, and a ConditionalWeakTable's
  `GetOrCreateValue`. With the rule `initializer`: a dictionary's initializer of Add, as
  `new Dictionary<string, int> { { "a", 1 } }`, and a set's initializer where the set copies a collection. With the rule `static-state`: a static field of a dictionary or a set
  that is not frozen, which is global mutable state. With the rule `linq`: LINQ over a dictionary or a set.

`tests/InauguralSwim.Tests/Samples/CollectionViews.cs` reads a `HashSet<string>` as an `IReadOnlySet<string>` that may
be null and adds lists to it and to a `HashSet<(int, int)>` with `UnionWith`, and the probe `CollectionViews.Probe`
gives .NET's results in every target. `tests/InauguralSwim.Tests/Samples/DictionaryWork.cs` fills, reads, writes and enumerates dictionaries of strings, chars,
an enum and a class of the sources and sets of ints, strings and a class of the sources, reads a missing key and catches
the `KeyNotFoundException`, adds a key twice and catches the `ArgumentException`, and the probe `TranspileProbe.ProbeDictionaries` gives .NET's
results in every target. `tests/InauguralSwim.Tests/Samples/ValueKeys.cs` fills a `HashSet<(int, int)>`, dictionaries
keyed by a record, by tuples of a string and an enum, of doubles and of a string that may be null, and by a class that
overrides `Equals` and `GetHashCode`, and a set of a readonly record struct with NaN and -0.0. It finds each by an equal
new key and enumerates each, and the probe `TranspileProbe.ProbeValueKeyed` gives .NET's results in every target. Its `Hashes` calls
`HashCode.Combine` of each kind of value, and the probe `TranspileProbe.ProbeValueKeyHashes` gives the feature's results on .NET in every target.
`Samples/StructArguments.cs` combines two records, one with a nullable double and a record that may be null, and its
probe `StructArguments.Probe` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Lookups.cs` reads dictionaries with `GetValueOrDefault` with and without a default,
of ints, of lists, of strings that may be null and of tuple keys, adds with `TryAdd`, makes dictionaries and sets with a
capacity, a copy, the ordinal comparer and `ReferenceEqualityComparer.Instance`, writes `??=` of a local, a field and an
element, reads `^n` of an array, a list, a string and a span and a span's range, and tests the values of calls with
patterns. The probe `TranspileProbe.ProbeLayoutIdioms` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/DictionaryViews.cs` reads the `Keys` and the `Values` of dictionaries, ordered
dictionaries and a frozen dictionary as STM's app does: copied by the constructor of a list or a set, the frozen one's
returned as an `IReadOnlyCollection<T>`, counted, and copied with `CopyTo` of long keys and of double values, at an index
and into an array without room. It copies a set and the pairs of a dictionary and of an ordered dictionary into lists,
searches values with `ContainsValue`, compares sets of strings and of a class that overrides `Equals` with `SetEquals`
of lists with duplicates, of a set and of a dictionary's values, adds to a sorted dictionary with
`TryAdd` and walks its `Keys` and `Values`, keys dictionaries and sets by long, uint and bool, passes a set and a
dictionary to methods of a type parameter, and finds a tuple key that holds an array by the same array and not by an
equal one. The probe `DictionaryViews.ProbeDictionaryViews` gives .NET's results in every target.

`tests/InauguralSwim.Tests/Samples/AlternateLookups.cs` finds keys of a dictionary, a set, a frozen set and a frozen
dictionary of strings by slices of strings and of a stackalloc span through their alternate lookups: in a field made
before the dictionary is filled, in a local that caches strings as STM's `AttributeStyles` does, with `TryGetValue` of
the actual key as STM's `SvgWriter` does, and with `ContainsKey`, the indexer read and written, `TryAdd`, `Add`,
`Remove` and `Dictionary`. The probe `AlternateLookups.ProbeAlternateLookups` gives .NET's results in every target.
`tests/InauguralSwim.Tests/Samples/OrderedPairs.cs` reads an OrderedDictionary by index with `IndexOf` and `GetAt`,
past its end too, removes keys with their values, walks it and a list of its pairs as KeyValuePairs that it makes,
deconstructs and returns, copies a dictionary read as an `IReadOnlyDictionary`, spreads a dictionary's pairs, keys and
values, binary searches arrays of ints, shorts, ushorts and strings, whole and in runs, finds the last match in a list
and reads lists through `ReadOnlyCollection`, and the probe `OrderedPairs.ProbeOrderedPairs` gives .NET's results in
every target.

`tests/InauguralSwim.Tests/Samples/FrozenLookups.cs` makes frozen sets of strings and ints with `FrozenSet.Create` of
elements, of a collection expression with spreads and of the ordinal comparer, and frozen dictionaries of strings with
`ToFrozenDictionary` of a dictionary, holds them in static and instance fields, reads them with `Contains`,
`ContainsKey`, `Count`, the indexer and its `KeyNotFoundException`, `TryGetValue` and `GetValueOrDefault`, and sums what
`foreach` over a set, over pairs, over `Keys` and over `Values` reads. The probe `FrozenLookups.ProbeFrozenLookups` gives
.NET's results in every target.

`tests/InauguralSwim.Tests/Samples/Caches.cs` caches styles in ConcurrentDictionaries by a record key with `GetOrAdd`
and evicts the key used longest ago through `foreach` and `TryRemove`, as STM's `MermaidStyleCache` does, caches looks in
one made with an `IEqualityComparer<T>` of the sources, as STM's `ResolvedLookCache` does, calls the other members of a
dictionary of strings and removes its keys in a `foreach`, keeps styles by theme in a ConditionalWeakTable whose keys are
equal by value, as STM's `ConfigSite` does, builds ImmutableArrays with `ImmutableArray.CreateBuilder`, as STM's
`IconContent` does, and compares with `EqualityComparer<T>.Default.Equals`. The probe `Caches.Probe` gives .NET's results
in every target.

`tests/InauguralSwim.Tests/Samples/QueueWork.cs` fills, reads, removes from and enumerates OrderedDictionaries of ints and
of lists made with the ordinal comparer, with a dictionary and a set of that comparer, and the probe `TranspileProbe.ProbeOutsAndQueues` gives
.NET's results in every target.
