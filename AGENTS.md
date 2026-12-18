# Agent configuration

## Project

InauguralSwim writes TypeScript, Dart and Java from a documented subset of C#. It serves a C# library of logic and
algorithms that must give the same results in those languages. It is not a general port of C#: a construct outside
the subset is refused with its file, line and rule.

The code started as `tools/SplashTheMusical.Transpile` of [SplashTheMusical](https://github.com/ipjohnson/SplashTheMusical),
which is MIT and has the same owner. Copy nothing from [ReindeerRenderingKernel](https://github.com/ipjohnson/ReindeerRenderingKernal),
which is under `EPL-2.0 OR GPL-3.0-or-later`, and do not read its `tools/Transpile`, which is not InauguralSwim. Copy
nothing either from the folder `src/SplashTheMusical.ReindeerRenderingKernel` of SplashTheMusical's older commits. This
repository is MIT.

## Build and test

`global.json` pins the .NET 10 SDK and selects Microsoft.Testing.Platform for `dotnet test`.

```bash
dotnet build InauguralSwim.slnx
dotnet test --solution InauguralSwim.slnx
dotnet format InauguralSwim.slnx --verify-no-changes
```

Build output goes to `.artifacts/`. `dotnet pack InauguralSwim.slnx -c Release -o .artifacts/package` writes the four
packages, and `.github/workflows/release.yml` pushes them to nuget.org on a tag `v<version>`.

ReindeerRenderingKernel (RRK) and SplashTheMusical (STM) are the two test targets. Each is fetched from its own
repository at its own pin, and each has a folder of `tests` and a script.

`tests/rrk/run.sh` fetches RRK from `ipjohnson/ReindeerRenderingKernal` at the commit of `tests/rrk/commit.txt` into
`.artifacts/rrk`. It transpiles the four units of `tests/rrk/swim.json`, the engine's folders `Common` and `Rrk`, the
transpile samples and the probe. It type-checks the TypeScript with tsc, which npm installs at the version of the
package's package.json, and compares the probe of each target with .NET's. `tests/rrk/run.sh <commit or branch>` runs
another commit, and `RRK_ROOT=<folder>` runs a checkout in place.

`tests/stm/run.sh` fetches STM from `ipjohnson/SplashTheMusical` at the commit of `tests/stm/commit.txt` into
`.artifacts/stm`, with only the folders of the projects it measures. It measures three projects of STM, each the unit
of its own config with the units it uses: `layout`, `src/SplashTheMusical.Layout`; `app`, `src/SplashTheMusical`; and
`cli`, `src/SplashTheMusical.Cli`. STM's `src/SplashTheMusical.Layout.Sugiyama` is not transpiled, and nothing measures
it. It runs `swim check` on each `tests/stm/<project>.swim.json` and compares the problems of the project's own files by
rule with `tests/stm/<project>-refusals.txt`, whose total is a ceiling. A config leaves out what the transpiler cannot
compile, as the header of `tests/stm/run.sh` says, so that no project has a problem of the rule `csharp`.
`tests/stm/run.sh --write` writes the refusals files from a run at the pin. `tests/stm/run.sh --app` measures one
project, and each project has its flag. `tests/stm/run.sh <commit or branch>` runs another commit, and
`STM_ROOT=<folder>` runs a checkout in place.

Three runs hold the transpiler to RRK and STM, and each writes its result to the job summary:

- The CI job `rrk` runs on every pull request at RRK's pin. It holds every target to .NET's lines for the four units,
  and fails on an error of tsc in their TypeScript.
- The CI job `stm` runs on every pull request at STM's pin. It fails only when a project's total is over its line in
  the project's refusals file. A total under its line passes, and the summary says the line can be lowered. A rule's
  count over or under its line is shown and does not fail, because a lowering can uncover problems of another rule. A
  pull request that widens the subset need not edit the refusals files. One that chooses to lower the lines runs
  `tests/stm/run.sh --write` at the pin. When a project's total reaches 0, `tests/stm/run.sh` can build it with
  `swim build`, and its file is deleted.
- The workflow `Mains`, `.github/workflows/mains.yml`, runs daily and on demand at the main of each repository. Its job
  `rrk-main` holds RRK's four units to .NET's lines there, and its job `stm-main` holds the totals of STM's three
  projects to the lines of their refusals files. Each job's summary names its repository's commit, the first problems
  and the pin. A failing daily run means the transpiler or a pin is behind that main. It changes no file. Moving a pin
  is a pull request that edits `tests/rrk/commit.txt`, or `tests/stm/commit.txt` and the counts of the refusals files
  of `tests/stm`, which `tests/stm/run.sh --write` writes.

## Layout

| Path | Purpose |
|---|---|
| `src/InauguralSwim` | The library, namespace `InauguralSwim`, a package of its own. |
| `src/InauguralSwim/Transpiler.cs` | The public entry: `Transpiler`, `SourceFile`, `Unit` and `TranspileResult`. It checks the units, compiles each with Roslyn over the units it uses and writes the files of the targets it is given. |
| `src/InauguralSwim/Compilations.cs` | `Compilations`, the Roslyn compilation of each unit and of the features of C#, and the semantic model of each syntax tree from the compilation that holds it. |
| `src/InauguralSwim/Config.cs` | `Config`, which reads swim.json with System.Text.Json source generation. |
| `src/InauguralSwim/Target.cs`, `TypeScriptTarget.cs`, `DartTarget.cs`, `JavaTarget.cs` | The registry of targets, `Target.All`, and the type of each target, which gives its profile, its emitter, its file paths, its runtime and its options. |
| `src/InauguralSwim/Lowerer.cs`, `Lowerer.Expressions.cs`, `Lowerer.Values.cs` | The front end, which lowers C# into the tree of `Ir.cs` and reports each construct outside the subset as a `Problem`. `Lowerer.Values.cs` is its part for tuples, nullable values, the equality and copy of records and readonly structs, the copies of a struct that is not readonly, and the widening of numbers. |
| `src/InauguralSwim/Lowerer.Inheritance.cs` | The front end's part for interfaces and inheritance: what a type extends and implements, the members a derived type may declare, `IEquatable<T>` of the type itself, the call of a base constructor, and `is`, `as` and casts. |
| `src/InauguralSwim/Lowerer.Generics.cs` | The front end's part for generics: type parameters and their constraints, `Func`, `Action`, `Predicate` and `Comparison`, the values Java holds boxed, and the refusals of what a target erases or has no variance for. |
| `src/InauguralSwim/Lowerer.Collections.cs` | The front end's part for lists: `List<T>`, the interfaces of it the subset takes, `ImmutableArray<T>` and `ReadOnlyCollection<T>`, their creation, collection initializer, indexer, `foreach` and `ToArray`, collection expressions with spreads, `foreach` over a string and the deconstructed elements of a list or an array, an array converted to a list type and a list converted by variance, and the refusals of what makes a list of another value or of a member whose binding its element type does not suit. |
| `src/InauguralSwim/Lowerer.Dictionaries.cs` | The front end's part for dictionaries and sets: `Dictionary<TKey, TValue>`, `IReadOnlyDictionary<TKey, TValue>`, `OrderedDictionary<TKey, TValue>`, `HashSet<T>`, `FrozenDictionary<TKey, TValue>` and `FrozenSet<T>`, the keys they take, tuples as keys, the overrides of `Equals` and `GetHashCode` of a class, their creation with a capacity, a copy or an initializer and with or without the ordinal comparer of string keys or the reference comparer, the indexer that throws for a missing key, `Count`, `TryGetValue`, `GetValueOrDefault`, `Remove` with an out value, `IndexOf` and `GetAt` of an `OrderedDictionary`, `KeyValuePair` as a tuple of two, `foreach` over keys, values and pairs, spreads of a dictionary's pairs, keys and values, `FrozenSet.Create` and `ToFrozenDictionary`, and the alternate lookups of a dictionary or a set by a span of chars, which are the collection found by the span's text. |
| `src/InauguralSwim/Lowerer.Strings.cs` | The front end's part for strings: `+` and interpolation, `?.`, `?[]`, `??`, `new string`, a double's text, `ToString` and `TryFormat`, which call the feature `double_to_string`, and the members of `string`, `StringBuilder` and `StringComparer` that a binding cannot write: comparisons with `OrdinalIgnoreCase`, `string.Create` of an interpolation, `Split` with options, `Trim` of a span of chars, `string.Join` of a list, `Append` of a span, the indexer of a bound type and `StringComparer.Ordinal.GetHashCode`. |
| `src/InauguralSwim/Lowerer.Flow.cs` | The front end's part for control flow: exceptions, `throw`, `try`, `using`, local functions, and what lambdas and local functions capture. |
| `src/InauguralSwim/Lowerer.Queues.cs` | The front end's part for `Queue<T>`, `Stack<T>`, `ArrayBufferWriter<byte>`, `Encoding` and `UTF8Encoding`, and `Ascii`, which the classes of the features `queue`, `stack`, `array_buffer_writer`, `utf8_encoding` and `ascii`, C# of the subset, replace: their types, their creation, their members, matched by their parameters where a class declares overloads, `TryDequeue`, `TryPop` and `TryPeek` with the default of the element type, `foreach` over a queue or a stack, and `BuffersExtensions.Write` of a buffer writer. |
| `src/InauguralSwim/Lowerer.Sorted.cs` | The front end's part for `SortedSet<T>` and `SortedDictionary<TKey, TValue>`, which the classes of the features `sorted_set` and `sorted_dictionary`, C# of the subset, replace: the keys they take, their creation with the comparison of .NET's default comparer of the key type, which the lowerer writes as a lambda, and `foreach` over the pairs of a sorted dictionary. |
| `src/InauguralSwim/Lowerer.ReplacedStructs.cs` | The front end's part for `System.TimeSpan`, `System.Text.Rune`, `System.HashCode` and `ReadOnlyMemory<char>`, which the structs of the features `time_span`, `rune`, `hash_code` and `char_memory`, C# of the subset, replace: their type, their zero, `new T[n]`, their members of the same names and parameters, `Add` of a HashCode with the hash of its value, `AsMemory` of a string as the constructor of a CharMemory, `ToString` as `ToUtf16String`, and their operators, which are the struct's static methods named after them. |
| `src/InauguralSwim/Lowerer.Patterns.cs` | The front end's part for the patterns of `is`, of a switch's case and of a switch expression's arm. |
| `src/InauguralSwim/Lowerer.CharSpans.cs` | The front end's part for spans of chars: a string as a span anywhere a span is, and the members of `MemoryExtensions` of a span of chars, which call the feature `char_span`, ordinal or ignoring case, its `Trim`, which returns a slice, its `TryWrite` and its `Overlaps`, `foreach` over its `Split` and `SplitAny`, `foreach` over `EnumerateRunes` of a string, and `SearchValues<char>`, which the class of the feature `search_values`, C# of the subset, replaces. |
| `src/InauguralSwim/Lowerer.EscapeHatches.cs` | The front end's part for `[Native]`, `[DotNetOnly]` and `[TargetName]`, found by their full names. |
| `src/InauguralSwim/Lowerer.Framework.cs` | The front end's part for the members of .NET that no binding can bind: `Array.Resize`, `Clone`, `Empty`, `IndexOf`, `BinarySearch` and `Sort`, the refusal of `Array.AsReadOnly`, `IndexOf`, `Contains`, `StartsWith`, `EndsWith` and `SequenceEqual` of a span, the refusal of `AsMemory` of an array, `ToArray` of a span, `ArgumentNullException.ThrowIfNull`, the ThrowIf methods of `ArgumentException` and `ArgumentOutOfRangeException`, `object.ReferenceEquals`, `HashCode.Combine` and the reads of `BinaryPrimitives`, and the refusal of the functions of `Math` whose results differ between engines. |
| `src/InauguralSwim/Lowerer.Numbers.cs` | The front end's part for the members of numbers and enums that no binding writes: `Parse` and `TryParse` of an int or a uint with a style or of a span, which call the feature `int_parse`, `TryFormat` of an int, a uint or a long and `ToString` of an int with `D` or `X`, which call `number_format`, `Math.Round` with a `MidpointRounding`, and `ToString` and `GetHashCode` of an enum. |
| `src/InauguralSwim/OutputNames.cs` | `OutputNames`, which gives each type and member its name in one target after its passes. |
| `src/InauguralSwim/Lowerer.Bindings.cs`, `Bindings.cs` | The attribute Bind and the binding files: `Bindings`, the table of what a call of a bound member is written as and what a bound class is, by the symbol and the target, and the front end that fills it and lowers each call to a `BoundCall`. |
| `src/InauguralSwim/BindingFile.cs`, `bindings.json` | `BindingFile`, which reads a binding file of swim.json into its entries by documentation comment id and the features of the runtime it lists with their folder, and the built-in binding file of the functions of `Math` whose results IEEE 754 fixes, the tests of `double` and of an ASCII `char`, `CompareTo` of `int`, `double`, `short` and `ushort`, `Math.Round` with digits, `Math.Min` and `Math.Max` of the other integers, `BitOperations.PopCount`, `double.IsInteger` and `Equals`, `Convert.FromBase64String`, the members of strings, `StringBuilder` and its indexer, lists, dictionaries and sets, and `ArgumentException`, `InvalidOperationException`, `IndexOutOfRangeException`, `KeyNotFoundException`, `DecoderFallbackException`, `EncoderFallbackException`, `FormatException` and `InvalidDataException`. |
| `src/InauguralSwim/FeatureCalls.cs` | `FeatureCalls`, which makes each call whose binding for a target calls a member of a feature of C# a call of that member, before the target's passes. |
| `src/InauguralSwim/Ir.cs` | The tree the front end lowers C# into, the passes rewrite and the emitters print. |
| `src/InauguralSwim/Profile.cs` | `Profile`, the capabilities of a target's language, which select its passes. |
| `src/InauguralSwim/Rewriter.cs` | `Rewriter`, which rebuilds a unit of the tree node by node. A pass overrides the nodes it changes. |
| `src/InauguralSwim/References.cs` | `References`, the types and the runtime nodes a file's tree writes after its target's passes, from which its emitter writes its imports. |
| `src/InauguralSwim/Pass.cs`, `Passes/` | `Pass` and `Pass.All`, and each pass in a file of its own. A target takes the units through the passes its profile selects. |
| `src/InauguralSwim/Emitter.cs` | What the three emitters share: statements, and the expressions every target writes the same way. |
| `src/InauguralSwim/TypeScriptEmitter.cs`, `DartEmitter.cs`, `JavaEmitter.cs` | The emitter of each target. |
| `src/InauguralSwim/Runtime` | The runtime, the part of each target beside the units: `features.json`, the manifest of the features, their needs and the C# sources of a feature of C#, the file of each feature written by hand in `<target>/`, and the sources of each feature of C# in `csharp/`. The transpiler writes the features the units use. |
| `src/InauguralSwim/Feature.cs` | `Feature`, a feature of the runtime with its files or its C# sources and its needs: the built-in features of the manifest and the closure of the features a build uses. |
| `src/InauguralSwim/RuntimeMode.cs` | `RuntimeMode`, the values of a target's key `runtime`, vendored or published, and the rule of the warning of a public member that names a type of the vendored runtime. |
| `src/InauguralSwim.Annotations` | The source-only package `InauguralSwim.Annotations`: `Annotations.cs`, the attributes of the escape hatches as internal classes in the namespace `InauguralSwim`, each `[Conditional]`, which compiles into the author's project and in C# 7.3. The transpiler compiles the same file with the sources and finds the attributes by full name. A pack whose reference of it has no `PrivateAssets="all"` fails. |
| `src/InauguralSwim.Cli` | The command `swim`: `swim build [--config <path>] [--target <name>]`, `swim check [--config <path>]` and `swim runtime --target <name> --out <folder>`, which writes a target's runtime package. It packs as the .NET tool `InauguralSwim.Tool`. |
| `src/InauguralSwim.Build` | The package `InauguralSwim.Build`: `build/InauguralSwim.Build.targets`, which runs `swim check --format msbuild` after compile and `swim build` on the target `SwimBuild`, and the command under `tools/swim`. A pack whose reference of it has no `PrivateAssets="all"` fails. |
| `tests/rrk` | The run against ReindeerRenderingKernel: `commit.txt`, the pinned commit; `swim.json`, its units; `Expected`, the project that prints .NET's lines, outside InauguralSwim.slnx; `main`, the main of each target; and `run.sh`. |
| `tests/stm` | The run against SplashTheMusical's projects: `commit.txt`, the pinned commit; `layout.swim.json`, `app.swim.json` and `cli.swim.json`, the config of each project with the units it uses; `layout-refusals.txt`, `app-refusals.txt` and `cli-refusals.txt`, the problems of each project by rule, whose total is a ceiling; and `run.sh`. |
| `tools/GenerateCharCategories.cs` | The program, run with `dotnet run tools/GenerateCharCategories.cs` from the root, that writes the table of the feature `char_category`, `Runtime/csharp/CharCategory.Table.cs`, from the categories of .NET's `CharUnicodeInfo`. |
| `samples/quickstart` | A small C# library in the subset with its swim.json. `PackageTests` builds it from the packed packages, and packs it to check that its package and assembly carry nothing of InauguralSwim. |
| `docs/subset.md` | The subset of C#, with the lowering of each construct to every target. |
| `docs/config.md` | swim.json, the command and InauguralSwim.Build. |
| `docs/runtime.md` | The runtime: the three levels a member of .NET is written at, what a feature is, where each target writes it, and who trims in each target. |
| `docs/escape-hatches.md` | The attributes of InauguralSwim.Annotations and what of them ships, `[Bind]`, `[Native]`, `[DotNetOnly]` and `[TargetName]`: when to use each, what the transpiler checks and what each costs. |
| `docs/adding-a-target.md` | What a new target supplies. |

## Rules

- The transpiler is the ban list. A construct is in the subset when [docs/subset.md](docs/subset.md) gives its lowering
  to every target and the transpiler emits it. The transpiler refuses every other construct. A pull request that widens
  the subset adds the lowering to the document, the three emitters and a sample every target runs.
- A sample is a file of `tests/InauguralSwim.Tests/Samples`, and it holds its own probe: a public static method of no
  parameters that returns `int` and whose name starts with `Probe`, such as `Placed.Probe`. `TranspileTests` finds each
  probe by reflection and adds a class `Probes` of them to the probe unit, which each target's main loops over. Each
  line a main prints is a probe's name and its result, and the test compares it with .NET's line of the same name. A
  new sample adds to no shared list: docs/subset.md names its probe, not a line, and the tests read the runtime's
  features from `features.json` and from the files a build writes.
- Lowerer keeps C#'s meaning and does not choose for a target. A difference of shape between targets is a capability
  of `Profile` and a `Pass` that it selects. An emitter's override is for different text only. A new language is a
  profile, an emitter and the passes it reuses, as [docs/adding-a-target.md](docs/adding-a-target.md) says.
- The sources of ReindeerRenderingKernel and SplashTheMusical are fetched for a test run and never committed. A change
  that breaks the job `rrk` or `stm` is fixed in the transpiler, not by moving the pin of `tests/rrk/commit.txt` or
  `tests/stm/commit.txt` back.
- Package versions live only in `Directory.Packages.props`. A `PackageReference` never carries a `Version`.
- An agent runs `dotnet test`, the binary `InauguralSwim.Tests`, `tests/stm/run.sh` and `tests/rrk/run.sh` only as a
  job of the driver, never in its own shell or in the background. It runs one of them at a time and waits for its end
  before it starts the next. Each starts `dotnet build`, `dotnet pack`, npm, Dart and Maven, and several at once on one
  host used all of its memory and stopped it on 2026-12-17. The tests that start those tools are in the schedule group
  `tools`, which runs one test at a time, and a test that starts another such tool joins it.
- A new member of the runtime goes in a feature's file, which the binding or the emitter that needs it names, as
  [docs/runtime.md](docs/runtime.md) says. A member that makes state at load is a feature of its own.
- A new feature of the runtime is C# of the subset in `src/InauguralSwim/Runtime/csharp`, which every target transpiles,
  unless it must call a target's own API that the subset has no lowering for. Then it is written by hand per target.
  `CSharpFeatureTests` holds a feature of C# to the member of .NET it replaces, and a sample every target runs calls it.
- Work is filed as an issue of ipjohnson/InauguralSwim before it is queued. The issue gives the work's goal, and the
  Task that builds it names the issue, so each pull request of the Task names it and the issue closes when the Task is
  done.

## Conventions

- .NET 10 (`net10.0`), C# latest, nullable enabled, implicit usings, warnings as errors.
- Tabs, Allman braces, file-scoped namespaces and `var`. `.editorconfig` holds the full rules, and
  `dotnet format InauguralSwim.slnx --verify-no-changes` enforces them.
- `_camelCase` private instance fields, PascalCase static and constant fields.
- VerificationGlue.Tests for tests and VerificationGlue for assertions. A test is a `[VerifyTest]` method, and its rows
  are `[Row]` or `[RowSource]`. A test of more than 10 rows takes them from a `[RowSource]` member below it. Its rows
  give only what each case tests, with a helper for the text they share, and a source or a JSON file over more than one
  line is a raw string literal over as many lines.
