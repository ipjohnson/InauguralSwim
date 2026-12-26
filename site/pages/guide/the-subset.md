# The subset

InauguralSwim takes a documented subset of C#, not all of it. It refuses every other construct with its file, its line
and a rule, and then writes nothing. This page is how to think about the subset and what to do when the transpiler
refuses your code. [The subset of C#](/reference/subset) in the reference gives the rule, and its documents give the
lowering of each construct to every target.

## How to think about it

**A construct is in the subset when it has a lowering.** The subset's documents give its lowering to TypeScript, Dart
and Java with its cost in each, and the transpiler emits it. Whether each language can say the construct does not
decide it. None of the three has a span, and all of them run what a span lowers to: an array, an offset and a length.

**The C# is never written slower for a target.** Spans, `stackalloc` and structs stay in the source, because .NET's
speed rests on them. Where a target cannot match .NET, the cost is the target's, and the subset's documents name it.
The pages of [TypeScript](/guide/typescript), [Dart](/guide/dart) and [Java](/guide/java) gather the costs of each.

**The transpiler is the ban list.** No second list has to agree with it, and you do not need to learn one. Write the
C# as you would, run `dotnet build`, and read what it refuses. A construct that one target cannot write is refused
only when `swim.json` lists that target.

**The sources compile as in their project**, with the implicit usings of an SDK project. A unit compiles on its own,
so it sees only its own sources and the units it uses.

**The subset grows by a lowering.** A construct that is refused today is in the subset once a pull request gives its
lowering to every target, in the document of its area, and a sample that every target runs.

## What is in

The reference has a document for each area of the subset. These are the areas a library of logic reaches first:

- [Numbers](/reference/subset/numbers): `int`, `uint`, `long`, `ulong`, `double`, `char` and the rest, with .NET's
  overflow, division and conversions in every target.
- [Strings](/reference/subset/strings): `string` and `StringBuilder`, interpolation, and ordinal comparison and search.
- [Spans](/reference/subset/spans): `Span<T>`, `ReadOnlySpan<T>`, slices and `stackalloc`.
- [Types, members and statements](/reference/subset/types-members-and-statements): classes, enums, properties,
  overloads and the statements of C#.
- [Records and structs](/reference/subset/records-and-structs), [Tuples](/reference/subset/tuples) and
  [Generics](/reference/subset/generics).
- [Lists](/reference/subset/lists), [Dictionaries and sets](/reference/subset/dictionaries-and-sets),
  [Queues and stacks](/reference/subset/queues-and-stacks) and
  [Sorted sets and dictionaries](/reference/subset/sorted-sets-and-dictionaries).
- [Patterns](/reference/subset/patterns), [Exceptions](/reference/subset/exceptions) and
  [Local functions and lambdas](/reference/subset/local-functions-and-lambdas).

[The subset of C#](/reference/subset#the-documents) lists every area.

## What is out

[Refused](/reference/subset/refused) lists what the subset leaves out on purpose. Among it:

- Reflection, `dynamic` and regex.
- LINQ, with the rule `linq`. The sources write loops.
- An async method and the declaration of an extension method, with the rule `member`.
- Pointers, `Unsafe`, `MemoryMarshal`, and `ref` locals and returns.
- A static field that changes, which is global mutable state, with the rule `static-state`.
- A `Math` function whose result IEEE 754 does not fix, such as `Math.Sin` or `Math.Atan2`, because each engine
  computes it its own way. `JsMath` of InauguralSwim.Portable gives the same double in .NET and in every target.
- A culture other than the invariant one and a comparison other than the ordinal one, with the rule `culture`.

## A refusal

`swim check` prints each problem as `file:line: rule: text`, and exits with 1. In a build, InauguralSwim.Build runs it
with `--format msbuild`, so MSBuild logs each problem as an error at its file and line. This class has two:

```csharp
namespace Quickstart;

public static class Totals
{
	private static int _calls;

	public static double Sum(List<double> values)
	{
		_calls++;
		return values.Sum();
	}
}
```

```text
src/Totals.cs:5: static-state: A static field that changes is global mutable state.
src/Totals.cs:10: linq: Enumerable.Sum is LINQ, which is not in the subset. Write a loop.
```

The rule names the area, and the text says what is refused and often what to write instead. A construct is refused
once, at the line that holds it.

## What to do about one

**Change the code**, when the subset has another way to write it. That is the usual answer, and it keeps one source
that every target runs. The text of a refusal often names the way, as "Write a loop." does:

```csharp
namespace Quickstart;

public static class Totals
{
	public static double Sum(List<double> values)
	{
		var sum = 0.0;
		foreach (var value in values)
			sum += value;
		return sum;
	}
}
```

The count of calls was state shared by every caller. A library of logic passes such state in, or keeps it in an
object the caller holds.

**Use an escape hatch**, when the code cannot be written in the subset and each language has what it needs in its own
library, or when only .NET callers need it. [Escape hatches](/guide/escape-hatches) gives the four attributes and when
to use each: `[Bind]` writes a call as each target's own expression, `[Native]` takes a class from a file written by
hand in each target, `[DotNetOnly]` keeps a member out of every target, and `[TargetName]` names a member in the output.

**Leave it out of the unit**, when no transpiled code calls it. A unit's `exclude` in [swim.json](/reference/config#units)
leaves files out, and a folder named `Platform` is left out by default.
