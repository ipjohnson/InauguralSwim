# Refused

- A static field that changes, which is global mutable state.
- `MemoryMarshal`, `Unsafe`, pointers, and `ref` locals and returns.
- A `ref` parameter of a type that is not a ref struct, a `params` parameter of a type that is not an array, a span
  or a list, and a static constructor, with the rule `member`.
- Reflection, `dynamic` and regex. `System.Type`, as `GetType()` gives it, is refused with the rule `type`, because the targets keep neither
  .NET's types nor their names: TypeScript and Java erase a type argument, and an output name may differ from the C#
  one. Test the type with a pattern, or write the name as a string or with `nameof`.
- A cast of an object to a type parameter, as `(T)value`, with the rule `expression`, because Java and TypeScript erase
  a type argument and cannot check the cast as .NET does. Hold the value in a field or a local of the type parameter.
- An int, a long or another number but a double converted to `object`, with the rule `object`, because TypeScript
  holds every number as one, so an object's test tells only a double from the rest. Convert the number to a double, as
  `1.0`, or write its text.
- `Environment.ProcessorCount`, with the rule `member`, because it is the count of processors of the host, which .NET
  and each target's host count differently. Pass the count in, or use a constant.
- A double's text in a format other than the shortest one, a format of a hole of an interpolation, the text of a
  float, and a decimal in a string or in a format other than `G`, `0` and `0.00##`, with the rule `format`, and a culture other than the invariant one or a comparison other than the
  ordinal one, with the rule `culture`, as [Strings](strings.md) gives.
- A `Math` function whose results differ between engines, as [Numbers](numbers.md) lists them, with a text that points to
  a port in the subset. A binding file may bind one to each target's own, and a member with a binding may call one on
  .NET and the target's own in each target, as [escape-hatches.md](../escape-hatches.md) gives it.
- LINQ: the methods of `System.Linq` and query syntax. The owner decided on 2026-12-14: "we don't need to support linq
  it's out". The sources write loops. The transpiler refuses a call of a member of `System.Linq` and a query
  expression with the rule `linq`.
