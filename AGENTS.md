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

Build output goes to `.artifacts/`. `dotnet pack InauguralSwim.slnx -c Release -o .artifacts/package` writes the five
packages, and `.github/workflows/release.yml` pushes them to nuget.org on a tag `v<version>`.

ReindeerRenderingKernel (RRK) and SplashTheMusical (STM) are the two test targets. Each is fetched from its own
repository at its own pin, and each has a folder of `tests` and a script.

`tests/rrk/run.sh` fetches RRK from `ipjohnson/ReindeerRenderingKernal` at the commit of `tests/rrk/commit.txt` into
`.artifacts/rrk`. It transpiles the four units of `tests/rrk/swim.json`, the engine's folders `Common` and `Rrk`, the
transpile samples and the probe. It type-checks the TypeScript with tsc, which npm installs at the version of the
package's package.json, analyzes the Dart with `dart analyze --fatal-infos`, and compares the probe of each target with
.NET's. `tests/rrk/run.sh <commit or branch>` runs
another commit, and `RRK_ROOT=<folder>` runs a checkout in place.

`tests/stm/run.sh` fetches STM from `ipjohnson/SplashTheMusical` at the commit of `tests/stm/commit.txt` into
`.artifacts/stm`, with only the folders of the projects it measures and of their probes. It measures two projects
of STM, each the unit of its own config with the units it uses: `layout`, `src/SplashTheMusical.Layout`, and `app`,
`src/SplashTheMusical`. STM's `src/SplashTheMusical.Layout.Sugiyama`, cli, Raster and IconPacks are not transpiled, and
nothing measures them. It runs `swim check` on each `tests/stm/<project>.swim.json` and counts the problems of each
project's own files by rule. A project that has problems has a refusals file, `tests/stm/<project>-refusals.txt`, whose
total is a ceiling. A project without one is held to 0 problems. A warning of `swim check` is printed apart and counts
for no rule. A config leaves out what the transpiler cannot compile, as the header of `tests/stm/run.sh` says, so that
no project has a problem of the rule `csharp`. `tests/stm/run.sh --write` writes the refusals files from a run at the
pin, and deletes the file of a project at 0. It writes the ceilings of `tests/stm/app-sizes.txt` too. `tests/stm/run.sh --app` measures one project, and each project has its
flag. `tests/stm/run.sh <commit or branch>` runs another commit, and `STM_ROOT=<folder>` runs a checkout in place.

Both projects reached 0 problems, so both are built and neither has a refusals file. Any problem of one fails the run.
STM's probe of the layout, `tests/SplashTheMusical.Tests/Transpile/Probe`, runs each layout on a small input.
`tests/stm/run.sh` builds the units of `tests/stm/layout-probe.swim.json` with `swim build`. It type-checks the
TypeScript with tsc, analyzes the Dart with `dart analyze --fatal-infos` and compiles the Java with
`javac -Xlint:all -Werror`. It runs the main of each target in `tests/stm/main`, which prints
`LayoutProbe.Lines()`, and compares its lines with those of `tests/stm/Expected`, which runs the probe in .NET on the
same checkout.

STM's probe of app, `tests/SplashTheMusical.Tests/Transpile/App`, renders a diagram of each type through
`Mermaid.Default.RenderSvg`, and each of its lines is one diagram's SVG. `tests/stm/run.sh` builds the units of
`tests/stm/app-probe.swim.json` to TypeScript and Dart, and app's Java is not built. It type-checks the TypeScript with
tsc and analyzes the Dart. It runs the main of each target in `tests/stm/app-main`, which prints `AppProbe.Lines()`, and
compares its lines with those of `tests/stm/AppExpected`, which runs the probe in .NET on STM's own build of its core
project. It runs the main of Dart with `dart run`, and again as the executable that `dart compile exe` builds, which is
the row `dart-exe` of the summary. node runs the JavaScript that tsc writes, because node's type stripping fails on a
file of app's size. Then it bundles a fixed set of pages from that JavaScript with esbuild, and writes their sizes to the
summary. At the pin a page over its ceiling of `tests/stm/app-sizes.txt` fails the run. At another commit the sizes are
only printed, because STM's own code grows them. A pull request that grows a page on purpose writes the ceilings with
`tests/stm/run.sh --write --app` and says what grew.

`tests/stm/render-bench.sh` times STM's whole render in TypeScript, Dart and native .NET against mermaid 13.0.0, on the
diagrams of STM's benchmark set, and prints each one's ratio to mermaid. TypeScript and mermaid run in the same headless
Chromium. The workflow `Render bench`, `.github/workflows/render-bench.yml`, runs it at STM's pin on each push to main, and
its job summary gives the ratios beside those of the run of main before it. A slower ratio does not fail it. A failed
build, a crash and an SVG that is not .NET's do. `tests/stm/render-bench.sh --quick` shows only that the script works.

Three runs hold the transpiler to RRK and STM, and each writes its result to the job summary:

- The CI job `rrk` runs on every pull request at RRK's pin. It holds every target to .NET's lines for the four units,
  and fails on an error of tsc in their TypeScript and on a diagnostic of dart analyze in their Dart.
- The CI job `stm` runs on every pull request at STM's pin. It fails on a problem of the layout or of app, on an error
  of tsc, dart analyze or javac in the layout's probe, on an error of tsc or dart analyze in app's probe, on an
  executable of app's Dart that does not compile or that crashes, on a page over its ceiling, and on a line of a target that differs from .NET's,
  which it names with the target and both values. A project that a move of the pin gives problems has a refusals file
  again, which `tests/stm/run.sh --write` writes at the pin and whose total is then a ceiling.
- The workflow `Mains`, `.github/workflows/mains.yml`, runs daily and on demand at the main of each repository. Its job
  `rrk-main` holds RRK's four units to .NET's lines there, and its job `stm-main` holds the layout, app and their
  probes to what the job `stm` holds them to. Each job's summary names its repository's commit, the first
  problems and the pin. A failing daily run means the transpiler or a pin is behind that main. It changes no file.
  Moving a pin is a pull request that edits `tests/rrk/commit.txt`, or `tests/stm/commit.txt`, the ceilings and any refusals file of
  `tests/stm`, which `tests/stm/run.sh --write` writes.

`tests/stm/bench.sh` times parts of STM in .NET and in each target. It is run by hand, and the workflow `Bench`,
`.github/workflows/bench.yml`, runs it on demand and on a pull request that changes the benchmark or the workflow. `Bench`
runs `tests/stm/bench.sh --rounds 9` twice on one machine, and `tests/stm/bench-compare.sh` compares the runs. It fails
when a part's ratio to .NET differs between them by more than a tenth, or when a target is missing. Its job summary holds
the figures of both runs. A change of the transpiler alone does not start it.

## Layout

| Path | Purpose |
|---|---|
| `src/InauguralSwim` | The library, namespace `InauguralSwim`, a package of its own. |
| `src/InauguralSwim/Transpiler.cs` | The public entry: `Transpiler`, `SourceFile`, `Unit` and `TranspileResult`. It checks the units, compiles and lowers them, and writes the files of the targets it is given. |
| `src/InauguralSwim/Compilations.cs` | `Compilations`, the Roslyn compilation of each unit and of the features of C#, and the semantic model of each syntax tree. |
| `src/InauguralSwim/Config.cs` | `Config`, which reads swim.json with System.Text.Json source generation. |
| `src/InauguralSwim/Target.cs`, `TypeScriptTarget.cs`, `DartTarget.cs`, `JavaTarget.cs` | The registry of targets, `Target.All`, and the type of each target, which gives its profile, its emitter, its file paths, its runtime and its options. |
| `src/InauguralSwim/Lowerer.cs`, `Lowerer.Expressions.cs`, `Lowerer.Values.cs` | The front end, which lowers C# into the tree of `Ir.cs` and reports each construct outside the subset as a `Problem`, and its parts for expressions and for values. |
| `src/InauguralSwim/Lowerer.Inheritance.cs` | The front end's part for interfaces and inheritance. |
| `src/InauguralSwim/Lowerer.Generics.cs` | The front end's part for generics and delegate types. |
| `src/InauguralSwim/Lowerer.Collections.cs` | The front end's part for lists and arrays as lists. |
| `src/InauguralSwim/Lowerer.Dictionaries.cs` | The front end's part for dictionaries and sets. |
| `src/InauguralSwim/Lowerer.Strings.cs` | The front end's part for strings and the members of `string` and `StringBuilder` that a binding cannot write. |
| `src/InauguralSwim/Lowerer.Flow.cs` | The front end's part for control flow: exceptions, `using`, local functions, and what lambdas and local functions capture. |
| `src/InauguralSwim/Lowerer.Queues.cs` | The front end's part for the types of .NET that a class of a feature of C# replaces, such as `Queue<T>` and `Stack<T>`. |
| `src/InauguralSwim/Lowerer.Sorted.cs` | The front end's part for `SortedSet<T>` and `SortedDictionary<TKey, TValue>`, which classes of features of C# replace. |
| `src/InauguralSwim/Lowerer.Concurrent.cs` | The front end's part for `ConcurrentDictionary<TKey, TValue>`, `ConditionalWeakTable<TKey, TValue>` and `IEqualityComparer<T>`, which classes and an interface of features of C# replace. |
| `src/InauguralSwim/Lowerer.Writers.cs` | The front end's part for the creation of `Utf8JsonWriter`, the object initializer of `JsonWriterOptions` and `ArrayPool<T>.Shared`. |
| `src/InauguralSwim/Lowerer.ReplacedStructs.cs` | The front end's part for the structs of .NET that a struct of a feature of C# replaces. |
| `src/InauguralSwim/Lowerer.Patterns.cs` | The front end's part for patterns. |
| `src/InauguralSwim/Lowerer.Threading.cs` | The front end's part for `Volatile`, `Interlocked` and `lock`. |
| `src/InauguralSwim/Lowerer.CharSpans.cs` | The front end's part for spans of chars. |
| `src/InauguralSwim/Lowerer.SpanKinds.cs` | The whole-run analysis of the kind of each span of chars: over strings, arrays or either. |
| `src/InauguralSwim/Lowerer.SpanBodies.cs` | The front end's part for the bodies per kind of a method whose spans receive both kinds, and their entry. |
| `src/InauguralSwim/Lowerer.SpanNames.cs` | The front end's part for the names that the bodies per kind may not take and the overloads that Java could call in the place of a method of either kind. |
| `src/InauguralSwim/Lowerer.SpanRoots.cs` | The front end's part for whether a caller may read a returned span's array from the field that the member sliced, and for a receiver that is read into a local. |
| `src/InauguralSwim/Lowerer.EscapeHatches.cs` | The front end's part for `[Native]`, `[DotNetOnly]` and `[TargetName]`. |
| `src/InauguralSwim/Lowerer.Framework.cs` | The front end's part for the members of .NET that no binding can bind, and the refusals of those the subset does not take. |
| `src/InauguralSwim/Lowerer.Numbers.cs` | The front end's part for the members of numbers and enums that no binding writes. |
| `src/InauguralSwim/Lowerer.Decimals.cs` | The front end's part for `decimal`, which a struct of a feature of C# replaces. |
| `src/InauguralSwim/Lowerer.Objects.cs` | The front end's part for `object` as a type and `MemberwiseClone`. |
| `src/InauguralSwim/Lowerer.Matrices.cs` | The front end's part for arrays of two dimensions, which classes of features of C# replace. |
| `src/InauguralSwim/OutputNames.cs` | `OutputNames`, which gives each type and member its name in one target after its passes. |
| `src/InauguralSwim/Lowerer.Bindings.cs`, `Bindings.cs` | The attribute Bind and the binding files: `Bindings`, the table of what a bound member or class is written as in each target, and the front end that fills it. |
| `src/InauguralSwim/BindingFile.cs`, `bindings.json` | `BindingFile`, which reads a binding file of swim.json, and the built-in binding file, whose keys are sorted in ordinal order. |
| `src/InauguralSwim/FeatureCalls.cs` | `FeatureCalls`, which makes each call whose binding calls a member of a feature of C# a call of that member, before the target's passes. |
| `src/InauguralSwim/Ir.cs` | The tree the front end lowers C# into, the passes rewrite and the emitters print. |
| `src/InauguralSwim/Profile.cs` | `Profile`, the capabilities of a target's language, which select its passes. |
| `src/InauguralSwim/Rewriter.cs` | `Rewriter`, which rebuilds a unit of the tree node by node. A pass overrides the nodes it changes. |
| `src/InauguralSwim/References.cs` | `References`, the types and the runtime nodes a file's tree writes after its target's passes, from which its emitter writes its imports. |
| `src/InauguralSwim/Pass.cs`, `Passes/` | `Pass` and `Pass.All`, and each pass in a file of its own. A target takes the units through the passes its profile selects. |
| `src/InauguralSwim/Emitter.cs` | What the three emitters share: statements, and the expressions every target writes the same way. |
| `src/InauguralSwim/TypeScriptEmitter.cs`, `DartEmitter.cs`, `JavaEmitter.cs` | The emitter of each target. |
| `src/InauguralSwim/Runtime` | The runtime, the part of each target beside the units: `features.json`, the manifest of the features, the files of each feature written by hand in `<target>/`, and the sources of each feature of C# in `csharp/`. |
| `src/InauguralSwim/Feature.cs` | `Feature`, a feature of the runtime with its files or its C# sources and its needs, and the closure of the features a build uses. |
| `src/InauguralSwim/RuntimeMode.cs` | `RuntimeMode`, the values of a target's key `runtime`, vendored or published, and the warning of a public member that names a type of the vendored runtime. |
| `src/InauguralSwim.Annotations` | The source-only package `InauguralSwim.Annotations`: `Annotations.cs`, the attributes of the escape hatches, which compile into the author's project. A pack whose reference of it has no `PrivateAssets="all"` fails. |
| `src/InauguralSwim.Portable` | The source-only package `InauguralSwim.Portable`: the files of the feature `js_math` of `Runtime/csharp`, linked, which compile into the author's project as the internal class `JsMath`. A pack whose reference of it has no `PrivateAssets="all"` fails. |
| `src/InauguralSwim.Cli` | The command `swim`: `swim build`, `swim check` and `swim runtime`. It packs as the .NET tool `InauguralSwim.Tool`. |
| `src/InauguralSwim.Build` | The package `InauguralSwim.Build`, which runs `swim check` after compile and `swim build` on the target `SwimBuild`. A pack whose reference of it has no `PrivateAssets="all"` fails. |
| `tests/rrk` | The run against ReindeerRenderingKernel: `commit.txt`, the pinned commit; `swim.json`, its units; `Expected`, the project that prints .NET's lines, outside InauguralSwim.slnx; `main`, the main of each target; and `run.sh`. |
| `tests/stm` | The run against SplashTheMusical's projects: `commit.txt`, the pin; each project's config; each probe's config, the project that prints it in .NET and its mains; and `run.sh`. |
| `tests/stm/app-main/sizes.mjs`, `tests/stm/app-sizes.txt` | The bundle of each of a fixed set of pages of app's TypeScript, and the most bytes each may have. |
| `tests/stm/bench.sh`, `tests/stm/bench` | The benchmark that times parts of SplashTheMusical in .NET and in each target: its script, and the parts with the main of each. |
| `tests/stm/bench-compare.sh` | The script that compares two runs of the benchmark, which the workflow `Bench` runs. |
| `tests/stm/render-bench.sh`, `tests/stm/render-bench` | The benchmark that times STM's whole render against mermaid: its script, the class and mains it times, the page and driver of Chromium, and what writes its table and job summary. |
| `.github/workflows/render-bench.yml` | The workflow that runs `tests/stm/render-bench.sh` on each push to main. |
| `tools/GenerateCharCategories.cs` | The program, run with `dotnet run tools/GenerateCharCategories.cs` from the root, that writes the table of the feature `char_category`. |
| `tools/GenerateGraphemeBreaks.cs` | The program, run with `dotnet run tools/GenerateGraphemeBreaks.cs` from the root, that writes the table of the feature `string_info`. |
| `samples/quickstart` | A small C# library in the subset with its swim.json, which `PackageTests` builds and packs from the packed packages. |
| `docs/subset.md`, `docs/subset/` | The rule of the subset of C#, and a document of each area of the subset with the lowering of each construct to every target. |
| `docs/config.md` | swim.json, the command and InauguralSwim.Build. |
| `docs/runtime.md` | The runtime: the three levels a member of .NET is written at, what a feature is, where each target writes it, and who trims in each target. |
| `docs/escape-hatches.md` | The attributes of InauguralSwim.Annotations, `[Bind]`, `[Native]`, `[DotNetOnly]` and `[TargetName]`: when to use each, what the transpiler checks and what each costs. |
| `docs/adding-a-target.md` | What a new target supplies. |
| `design/tree-shaking.md` | The design, for discussion, of small TypeScript packages of SplashTheMusical and what it does in the other targets. The site does not publish it. |
| `site` | The VitePress site published to GitHub Pages by `.github/workflows/site.yml`: its own pages, and `scripts/prepare.mjs`, which copies `docs/` in as its reference and transpiles `samples/quickstart` for its pages. |

## Rules

- The transpiler is the ban list. A construct is in the subset when the subset's documents give its lowering to every
  target and the transpiler emits it. [docs/subset.md](docs/subset.md) gives the rule and lists the document of each
  area in `docs/subset/`. The transpiler refuses every other construct. A pull request that widens the subset adds the
  lowering to the document of its area, the three emitters and a sample every target runs.
- A sample is a file of `tests/InauguralSwim.Tests/Samples`, and it holds its own probe: a public static method of no
  parameters that returns `int` and whose name starts with `Probe`, such as `Placed.Probe`. `TranspileTests` finds each
  probe by reflection and adds a class `Probes` of them to the probe unit, which each target's main loops over. Each
  line a main prints is a probe's name and its result, and the test compares it with .NET's line of the same name. A
  new sample adds to no shared list: the subset's documents name its probe, not a line, and the tests read the
  runtime's features from `features.json` and from the files a build writes.
- Lowerer keeps C#'s meaning and does not choose for a target. A difference of shape between targets is a capability
  of `Profile` and a `Pass` that it selects. An emitter's override is for different text only. A new language is a
  profile, an emitter and the passes it reuses, as [docs/adding-a-target.md](docs/adding-a-target.md) says.
- The sources of ReindeerRenderingKernel and SplashTheMusical are fetched for a test run and never committed. A change
  that breaks the job `rrk` or `stm` is fixed in the transpiler, not by moving the pin of `tests/rrk/commit.txt` or
  `tests/stm/commit.txt` back.
- A change adds a row to the Layout table only for a new file, and it does not lengthen an existing row. A row says
  what its file is for. The subset's documents and docs/runtime.md list the constructs and the members it lowers.
- A new row of the feature table of [docs/runtime.md](docs/runtime.md) and a new key of `bindings.json` or
  `features.json` go in their sorted place. `ManifestOrderTests` fails when a key of either file is out of ordinal
  order.
- Package versions live only in `Directory.Packages.props`. A `PackageReference` never carries a `Version`.
- An agent runs `dotnet test`, the binary `InauguralSwim.Tests`, `tests/stm/run.sh`, `tests/stm/bench.sh`,
  `tests/stm/render-bench.sh` and `tests/rrk/run.sh` only as a job of the driver, never in its own shell or in the
  background. It runs one of them at a time and waits for its end before it starts the next. Each starts
  `dotnet build`, `dotnet pack`, npm, Dart and Maven, and several at once on one host used all of its memory and stopped
  it on 2026-12-17. The tests that start those tools are in the schedule group `tools`, which runs one test at a time, and a
  test that starts another such tool joins it.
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
