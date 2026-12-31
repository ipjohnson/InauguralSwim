# Adding a target

A target is a language the transpiler writes. Each target is one type in `src/InauguralSwim` that derives from
`Target`. Only that type, its emitter and the list `Target.All` name the target in code. The front end and the passes
name a language only in the text of a refusal, to say why the subset leaves a construct out. `Transpiler.Run` writes the
targets it is given, `swim.json` configures them, and `swim build --target` picks one, all by the target's name.

## One tree, profiles and passes

The owner decided on 2026-12-14 that the languages share one tree and differ by profiles and passes. A run goes:

1. `Lowerer` lowers C# into the tree of `Ir.cs` once for every target. It keeps C#'s meaning and does not choose for a
   target. A type's several constructors stay as C# has them, each with its `Signature`, and a `New` names the
   constructor it calls by that signature.
2. Each target makes each call whose binding for it calls a member of a feature of C# a call of that member, with
   `FeatureCalls`. The binding chooses this per target, as it chooses a template. The units of the features of C# the
   build uses go through the steps that follow with the author's units, and so does a feature that `Pass.Features` of a
   pass of the target names, because the pass calls it in place of another.
3. Each target takes the units through the passes of `Pass.All` that its `Profile` selects, in that order. A pass is one
   class in `src/InauguralSwim/Passes` with one job, a `Name`, and `Selects`, which reads the capability that selects
   it. A pass derives a `Rewriter` that overrides only the nodes it changes, and it may refuse what its targets cannot
   write. Its refusal is reported only when a target that takes it is listed.
4. `OutputNames` gives each type and member its name in the target: the name of a `[TargetName]` for the target or for
   every target, and otherwise the C# name, with a method's first letter lower case. The emitters write the names as
   it gives them.
5. The target's emitter prints the rewritten units, and the target copies its native folder beside them. It prints
   the class of each feature of C# as the feature's file in its runtime.

The rule for where a difference between languages goes:

- **A difference of shape is a capability and a pass.** When a target needs another construct, not other words, add a
  capability to `Profile` with a comment that says what it means, and a pass that it selects. Add a capability only
  when a pass reads it.
- **An emitter's override is for different text only.** It prints the node it is given in its language's words, and
  does not change the shape of the tree.
- **A new language is a profile, an emitter and the passes it reuses.** It sets each capability of `Profile`, and so
  takes the passes that the other targets with the same capability take.

`NameConstructors` is the example. Java has `Overloads`, and TypeScript and Dart do not. `NameConstructors` and
`NameMethods` are selected without it and name each constructor of a type with several, such as `ofIntArrayInt`, and
each overload of a method, such as `scaleDouble`. `MarkConstructors` is selected with it and gives a constructor that
takes an earlier constructor's types in the output a last parameter `$overload`. `CheckOverloads` is selected with it
too and refuses two overloads of a method that take the same types in the output.

The other capabilities are `Properties`, which TypeScript and Dart have and Java does not, and `ConstructorCalls`,
which TypeScript and Java have and Dart does not. `NameSetters` is selected without `Properties` and makes each setter
a method, `setValue`. `SplitConstructorCalls` is selected without `ConstructorCalls` and moves the body of a
constructor that another calls into a method that both call.

`InterfaceTypes` and `BaseImportCycles` are what Dart and Java have and TypeScript does not. `InterfaceTestsAsMarks` is
selected without `InterfaceTypes`, because TypeScript erases an interface, and gives each class that implements an
interface that a type test or `as` names a getter that the test reads.
`DerivedInBaseFiles` is selected without `BaseImportCycles`, because a TypeScript module runs its imports first, and
gives a class whose base names it, directly or through the types it names, its base's file, where it is written after
its base.

`Tuples`, which TypeScript and Dart have and Java does not, selects `TuplesAsClasses` without it, which makes each shape
of tuple a unit's methods return a class of the unit. `Coalesce`, which TypeScript and Dart have and Java does not,
selects `CoalesceAsConditional` without it, which writes `a ?? b` as a conditional and refuses a left with a side
effect. `MutableCaptures`, which TypeScript and Dart have and Java does not, selects `HoldCapturedLocals` without it,
which holds each local or parameter that a lambda or a local function captures and that changes in an array of one
element or in the class of the feature captured_local.
`Shadowing`, which TypeScript and Dart have and Java does not, selects one of the two forms of `NameLocals`. Each gives a
local whose block already declares its name another, `rule_2`. Without the capability, a local or a lambda's parameter
that has the name of a local in scope around it takes another too.
`LocalFunctions`, which TypeScript and Dart have and Java does not, selects `LocalFunctionsAsMethods` without it,
which makes each local function a method of its class that takes what it captures as parameters.

`ListIndexer`, which TypeScript and Dart have and Java does not, selects `ListElementsAsCalls` without it, which writes
an assignment to an element of a list as a call of `set` and refuses one whose value is read.

`BoolOperators`, which Dart and Java have and TypeScript does not, selects `BoolOperatorsAsLogical` without it, which
writes `&`, `|` and `^` of bools and their compound assignments with `&&`, `||`, `!==` and a conditional, and refuses a
compound assignment whose target's object or index has a side effect.

`KeyEquality`, which Dart and Java have and TypeScript does not, selects `ValueKeysAsFeature` without it, which makes a
new map or set whose keys C# compares by value, a tuple, a record, a readonly struct or an object of a class that
overrides `Equals` and `GetHashCode`, a `ValueMap` or a `ValueSet` of the feature `value_keys`.

`GenericArrays`, which TypeScript and Dart have and Java does not, selects `GenericArraysAsFeature` without it, which
makes each new array of a type parameter or of a generic type, with a count, with its elements or by `ToArray`, an
intrinsic that the emitter writes with `GenericArray.of` of the feature `generic_array`.

`ValueStatements`, which TypeScript and Dart have and Java does not, selects `ReadsAsLocals` without it, which makes a
statement that only reads a value, as `_ = box.Size;` gives, the declaration of a local that holds the value.

`Threads`, which Java has and TypeScript and Dart do not, selects `AtomicsAsPlain` without it, which writes each
`Volatile` and `Interlocked` of a field or an element as plain reads and writes and each `lock` as its body, because the
code of one worker or isolate runs on one thread. A target with it writes each in its own synchronization, as Java's
emitter writes `Atomics` of the feature `atomics` and `synchronized`.

`LazyStaticFields`, which Dart and Java have and TypeScript does not, selects `StaticFieldsAsGetters` without it, which
makes a static field whose value names another type of its unit a static getter that makes the value on its first
read, because a TypeScript module that the class's module imports may not have run when the class is defined.

`LargeStaticValues`, which TypeScript and Dart have and Java does not, selects `TablesAsMethods` without it, which makes
each static array and list of a class with more than 4,096 elements in all in a private static method of its own,
`makeAdvances0()`, because the JVM makes every static field of a class in one method of at most 64 KB.

`OutCells`, which TypeScript has and Dart and Java do not, selects `OutsAsCells` with it, which passes an out or ref
argument of a local through a static scratch cell that the callee writes before each return and the caller reads right
after the call, where it keeps C#'s meaning. It runs after `StaticFieldsAsGetters`, so a cell is a plain static field.
Dart's AOT compiler and Java's C2 remove the array of a callee they inline, and Java's threads would share a cell.

`PackedSpans`, which Dart and Java have and TypeScript does not, selects `SlicesAsReads` without it, which writes the
offset and the length of a member that only slices what it reads at each call, and passes those of a member that does
more through static scratch cells, because TypeScript's packed number is a double that each caller divides. It runs
before `OutsAsCells`, after the passes that name overloads.

`ByteArrays`, which TypeScript, Dart and Java have, selects `BytesAsInts` without it, which writes each `byte[]`, span
of bytes and stackalloc of bytes as an array of ints. With it they are the language's own array of bytes, as
TypeScript's `Uint8Array`, Dart's `Uint8List` and Java's `byte[]`. It runs first, so no other pass sees an array of
bytes in such a target.

`SignedBytes`, which Java has, selects `BytesAsSigned` with `ByteArrays`, which masks each read of an element of an
array of bytes with `& 0xFF` and casts each write with `(byte)`, because Java's byte is signed. It runs last, so it sees
each read and write that the other passes leave, and whether an assignment is a statement, which Java writes without
the mask.

`InPlacePrefixes`, which TypeScript and Dart have and Java does not, selects `PrefixesInPlace` with it, which writes
`StartsWith` of a span of chars and a literal of up to 8 chars as a test of the length and one compare per char. The
compares took less time than the call in Node and in Dart's AOT code, and as long or longer on the JVM, as
[Spans](subset/spans.md#startswith-of-a-literal) gives. It runs after `SpanBodies` and before `NameMethods`, so it reads
the feature's methods by their C# names.

`SetTables`, which TypeScript, Dart and Java have, selects `SetsAsSearchValues` with it, which makes a constant
set of more than 3 chars given to `IndexOfAny` a static `SearchValues` of the feature `search_values`, as
[Spans](subset/spans.md#indexofany-of-a-constant-set) gives with its figures.

Every target takes `TextBodies` after those two passes, which drops each body of a feature over a string that no call of
the target reaches.

`InlineHints`, which no target has now, selects `MarkInlined` with it, which marks each small member, and Dart's emitter
writes `@pragma('vm:prefer-inline')` on a marked one. Dart has it off since 2026-12-31, because an executable of
`dart compile exe` with the pragmas crashed. V8 and the JVM inline by the calls they see run, so TypeScript and Java
need no hint. `MarkInlined` runs last, so it measures the bodies that the emitter writes.
[What was measured](subset/what-was-measured-and-what-was-not.md#small-members-that-dart-inlined) gives the rule, its
figures and the crash.

## What a target supplies

| What | Where | Example |
|---|---|---|
| Its profile | `Target.Profile`, a `Profile` with each capability set. It selects the passes the target takes. | `JavaTarget` has `Overloads`, `ConstructorCalls`, `InterfaceTypes` and `BaseImportCycles`. |
| Its name | `Target.Name`. The key of `targets` in swim.json and the value of `--target`. | `TypeScriptTarget.Name` is `ts`. |
| Its emitter | A class that derives from `Emitter` and writes one type's file from a `Module`. Its `Header` writes the file's imports from `References.Of`, the walk of the file's tree after the passes, so a file imports only the types and the runtime names it writes. Its `Features` gives the feature of the runtime each intrinsic and stack allocation needs as it writes them, from `References.Features`, and its `FeatureImport` forms the import of a feature. | `TypeScriptEmitter` |
| Its file paths | `Target.Files(LoweredUnit, features)` gives each file of a unit by its path under the out folder, with its text. A file per unit that imports the types, as TypeScript's index and Dart's library, comes from here too. | `DartTarget` writes `<unit>.dart` and `<unit>/<type>.dart`, or `lib/<unit>.dart` and `lib/src/<unit>/<type>.dart` in a package. |
| Its native files | `Target.NativeFile(unit, type)` gives the path of a native type's file under the native folder, and `UnitsFolder` the folder under the out folder that the native folder is copied into, which holds the folder of each unit. `NativeProblem` may refuse a native file. A file of the target that names a native type imports it from there, and the unit's index exports it. | `DartTarget` takes `<unit>/<type in snake case>.dart`, which the unit's library imports and exports. `JavaTarget` refuses a file that does not declare its unit's package. |
| Its runtime | A file in `src/InauguralSwim/Runtime/<name>` for each feature of `features.json` written by hand that the target does not write with its own API, which the assembly holds as the resource `runtime/<file name>`. `Target.FeatureFile(feature)` gives a feature's file name, which is unique across the targets, `FeatureSource` the file of a feature of C# as its emitter writes it, a library of its own that imports another feature from beside it, `RuntimeFolder` the folder the features are written in, `Target.Features(References)` the features a tree uses, and `FeatureProblem` and `FeatureText` may refuse and rewrite a feature's file. [runtime.md](runtime.md) gives what a feature is. | `TypeScriptTarget` writes `src/runtime/array_empty.ts`. |
| Its runtime package | Its `FeatureImport` forms the import of a feature from `Target.Published`, the runtime package, when the runtime is published. `DefaultRuntimeName` and `RuntimePackageProblem` give and check the name and the version that `swim runtime` takes, `RuntimePackageFolder` the folder of the features' files in the runtime package, and `RuntimeManifest` its manifest. `RuntimePackageKeys` gives the keys of `runtimePackage` in swim.json, and `CheckDependency` checks it as a dependency. [runtime.md](runtime.md#vendored-or-published) gives the two modes. | `DartTarget` imports `package:<name>/array_empty.dart`, and writes `lib/array_empty.dart` in the runtime package. |
| Its bindings' imports | `Target.ImportProblem(string)` gives the problem with the `Import` of a binding for the target, or null when the target takes it. Its emitter writes the import in each file that calls the member, from `References.BindingImports`, once. [escape-hatches.md](escape-hatches.md#bind) gives the form each target takes. | `JavaTarget` takes the full name of a class, such as `java.util.Locale`. |
| Its options | `Target.Configure(TargetOptions)` reads each option of its object in swim.json and gives the target with them. Each key it reads is an option, and every other key is refused with its name. `TargetOptions.Package` reads `name`, `version` and the other keys a package needs. | `JavaTarget` reads `package`, `name`, `version`, `groupId` and `artifactId`. |
| Its package | `Target.Manifest(units)` gives the manifest and the other files that make the output a package of its language, when swim.json gives the target a `name`. The files of the units and the runtime then go where the language's tools look for them. | `TypeScriptTarget` writes `package.json` and `tsconfig.json`, and the sources under `src`. |
| Its place in the registry | One entry in `Target.All`, which is the one list of the targets. | `new JavaTarget()` |

## What the pull request holds

The subset grows only by a lowering every target has, as [subset.md](subset.md) says, and a new target is held to
every construct the subset has today.

- The target's type, its profile, its emitter and its runtime, as above, and any pass it needs that no target has yet.
- A column for the target in each table of the documents that [subset.md](subset.md#the-documents) lists, with the cost
  of each lowering in it.
- Its options in [config.md](config.md), and the form of a binding's `Import` in
  [escape-hatches.md](escape-hatches.md#what-a-file-imports).
- A test in `TranspileTests` that runs the target's output of the tests' units and compares it to .NET's, as
  `TypeScriptGivesDotNetsResults` does. Its main loops over the `Probes.Count` probes of the class `Probes` that the test
  adds to the probe unit, and prints `Probes.Name(i)` and `Probes.Run(i)` on a line, in the target's names of them. A sample adds its
  probe in its own file, as a public static method of no parameters that returns `int` and whose name starts with
  `Probe`, so the main lists no probe. The target also needs a test that builds its package with the language's tools, as
  `TheTypeScriptPackageBuildsWithNpmAndTsc` does, and one that runs it against the runtime package `swim runtime`
  writes, as `TypeScriptGivesDotNetsResultsWithThePublishedRuntime` does. Each skips when the tool is missing, and the
  tools are in CI.
- The target in the tests' `swim.json`, with an out folder under `.artifacts/transpile-tests` and a package name.
