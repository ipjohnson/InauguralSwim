# Adding a target

A target is a language the transpiler writes. Each target is one type in `src/InauguralSwim` that derives from
`Target`. Only that type, its emitter and the list `Target.All` name the target in code. The front end names a
language only in the text of a refusal, to say why the subset leaves a construct out. `Transpiler.Run` writes the
targets it is given, `swim.json` configures them, and `swim build --target` picks one, all by the target's name.

## What a target supplies

| What | Where | Example |
|---|---|---|
| Its name | `Target.Name`. The key of `targets` in swim.json and the value of `--target`. | `TypeScriptTarget.Name` is `ts`. |
| Its emitter | A class that derives from `Emitter` and writes one type's file from a `Module`. | `TypeScriptEmitter` |
| Its file paths | `Target.Files(LoweredUnit)` gives each file of a unit by its path under the out folder, with its text. A file per unit that imports the types, as TypeScript's index and Dart's library, comes from here too. | `DartTarget` writes `<unit>.dart` and `<unit>/<type>.dart`, or `lib/<unit>.dart` and `lib/src/<unit>/<type>.dart` in a package. |
| Its runtime | `Target.Runtime()` gives each hand-written file by its path under the out folder. The files live in `src/InauguralSwim/Runtime/<name>` and the assembly holds each as a resource named by its file name, which `RuntimeFile` reads. A runtime file's name is unique across the targets. | `swim_runtime.ts` |
| Its options | `Target.Configure(TargetOptions)` reads each option of its object in swim.json and gives the target with them. Each key it reads is an option, and every other key is refused with its name. `TargetOptions.Package` reads `name`, `version` and the other keys a package needs. | `JavaTarget` reads `package`, `name`, `version`, `groupId` and `artifactId`. |
| Its package | `Target.Manifest(units)` gives the manifest and the other files that make the output a package of its language, when swim.json gives the target a `name`. The files of the units and the runtime then go where the language's tools look for them. | `TypeScriptTarget` writes `package.json` and `tsconfig.json`, and the sources under `src`. |
| Its place in the registry | One entry in `Target.All`, which is the one list of the targets. | `new JavaTarget()` |

## What the pull request holds

The subset grows only by a lowering every target has, as [subset.md](subset.md) says, and a new target is held to
every construct the subset has today.

- The target's type, its emitter and its runtime, as above.
- A column for the target in each table of [subset.md](subset.md), with the cost of each lowering in it.
- Its options in [config.md](config.md).
- A test in `TranspileTests` that runs the target's output of the tests' units and compares it to .NET's, as
  `TypeScriptGivesDotNetsResults` does, and one that builds its package with the language's tools, as
  `TheTypeScriptPackageBuildsWithNpmAndTsc` does. Both skip when the tool is missing, and the tools are in CI.
- The target in the tests' `swim.json`, with an out folder under `.artifacts/transpile-tests` and a package name.
