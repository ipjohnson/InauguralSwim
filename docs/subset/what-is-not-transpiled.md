# What is not transpiled

A folder named `Platform` in a unit's folders is skipped, because `**/Platform/**` is the default of a unit's
`exclude` in swim.json. A unit's `exclude` leaves out other files too. An excluded file is not compiled, so transpiled
code cannot name its types.

The escape hatches of [escape-hatches.md](../escape-hatches.md) keep a type or a member in the unit and out of the
lowering. A type marked `[Native]` is written by hand in each target's native folder, which swim.json names, and
transpiled code calls it. A type or a member marked `[DotNetOnly]` is in no target, and transpiled code that uses it is
refused with the rule `dotnet-only`. `[TargetName]` gives a type or a member another name in the output.

An escape hatch keeps a member in C# and writes something else in the targets. `[Bind(target, template)]` on a method or
a getter writes each call as the target's own expression, with its import, and the member's body runs on .NET only.
[escape-hatches.md](../escape-hatches.md) gives each hatch and the rule `binding`.

`src/InauguralSwim/Runtime` is the part of each target beside the units, in features: the empty arrays, the copy of a run
of an array, the copy of a string's UTF-16 units, a string of a run of chars, the arena that `stackalloc` lowers to,
TypeScript's `StringBuilder`, the exceptions of TypeScript and Dart, the helpers of lists, dictionaries and sets, and
`double.Parse` and `double.TryParse`, which are written by hand, and `Math.Clamp`, `Math.Round`, `Math.Truncate`,
`Math.ScaleB`, `Math.FusedMultiplyAdd`, `CompareTo`, the ASCII tests of a char, `string.CompareOrdinal`, `Trim`, `Split`,
`string.Join`, `int.Parse`, `int.TryParse`, `uint.Parse`, `uint.TryParse`, `TryFormat` and `ToString` of a format of
an integer, `BitOperations.PopCount`, `double.IsInteger`, `double.Equals`, `Convert.FromBase64String`, `Array.Sort`,
`Array.IndexOf`, `Array.BinarySearch`, the reads of `BinaryPrimitives` and the members of `List<T>` of `list_members`, which are C# of the subset that each
target transpiles. Each target writes the
features its units use in the folder `runtime` beside the units' folders, as `runtime/<feature>.ts`,
`runtime/<feature>.dart` and a class of the Java package `<package>.runtime`. [runtime.md](../runtime.md) gives the
features and where each target writes them.
