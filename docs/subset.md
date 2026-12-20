# The transpiled subset of C#

A library's C# is the one source of a TypeScript, a Dart and a Java package. `src/InauguralSwim` reads C# with
Roslyn and writes the three, as [swim.json](config.md) lists them. This document is the rule for what that C# may use.
The documents of `docs/subset`, which [The documents](#the-documents) lists, give the lowering of each construct. The
owner set the direction on 2026-12-10: C# stays the source and keeps its speed, and `Span` and `stackalloc` are in the
subset.

`tests/InauguralSwim.Tests/Samples` holds span code in the shape of a parser and a sample of each construct. The
transpiler lowers all of them, and each target gives .NET's results.

## The rule

A construct is in the subset when the subset's documents give its lowering to TypeScript, Dart and Java with its cost in
each, and the transpiler emits it.

- **A construct is not judged by whether the three languages can say it.** None of them has a span. All of them can
  run what a span lowers to.
- **C# is never written slower for a target.** What .NET's speed rests on stays in the source: spans, `stackalloc` and
  structs. Where a target cannot match .NET, the cost is the target's, and the subset's documents name it.
- **The transpiler is the ban list.** It refuses a construct it has no lowering for, with the file, the line and a
  rule, and then writes nothing. No second list has to agree with it. A construct that one target cannot write is
  refused only when that target is listed, as [adding-a-target.md](adding-a-target.md) says.
- **A construct is refused once.** What is done with a value whose type has no lowering, such as `cents.Count` of a
  `Queue<int>`, is refused with the rule `type` at its line, and one line holds one refusal of a type. A `var` local
  whose value is refused is not refused for its type too.
- **The sources compile as in their project.** The transpiler compiles them with the implicit usings of an SDK
  project: `System`, `System.Collections.Generic`, `System.IO`, `System.Linq`, `System.Net.Http`, `System.Threading`
  and `System.Threading.Tasks`.
- **The subset grows by a lowering.** A pull request that needs a construct adds its lowering to the document of its area, its
  emitting to the three emitters, and a sample that every target runs.

`TranspileTests` holds this. The sources of the subset lower without a problem, each refusal names its line and rule,
and the output of each target equals .NET's.

## The documents

Each area of the subset has its document, which gives the lowering of its constructs to every target. A construct goes
in the document of its area, and a new document is a new area.

- [Units](subset/units.md)
- [What is not transpiled](subset/what-is-not-transpiled.md)
- [Spans](subset/spans.md)
- [Numbers](subset/numbers.md)
- [Strings](subset/strings.md)
- [Types, members and statements](subset/types-members-and-statements.md)
- [Lists](subset/lists.md)
- [Dictionaries and sets](subset/dictionaries-and-sets.md)
- [Queues and stacks](subset/queues-and-stacks.md)
- [Sorted sets and dictionaries](subset/sorted-sets-and-dictionaries.md)
- [TimeSpan](subset/timespan.md)
- [Index and Range](subset/index-and-range.md)
- [Cancellation, threads and time](subset/threading.md)
- [Buffer writers](subset/buffer-writers.md)
- [Writers, streams and pools](subset/writers-and-streams.md)
- [UTF-8, Ascii and Rune](subset/utf-8-ascii-and-rune.md)
- [JSON](subset/json.md)
- [Interfaces and inheritance](subset/interfaces-and-inheritance.md)
- [Generics](subset/generics.md)
- [Records and structs](subset/records-and-structs.md)
- [Tuples](subset/tuples.md)
- [Nullable values](subset/nullable-values.md)
- [Local functions and lambdas](subset/local-functions-and-lambdas.md)
- [Patterns](subset/patterns.md)
- [Exceptions](subset/exceptions.md)
- [Allowed by the rule and not emitted yet](subset/allowed-by-the-rule-and-not-emitted-yet.md)
- [Refused](subset/refused.md)
- [What was measured, and what was not](subset/what-was-measured-and-what-was-not.md)
- [Running it](subset/running-it.md)
