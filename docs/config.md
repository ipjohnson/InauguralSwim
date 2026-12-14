# swim.json

`swim.json` lists the units of a C# library and the targets to write them in. `swim build` writes the targets, and
`swim check` prints what the transpiler refuses. Both read `swim.json` in the current folder unless `--config` names
another file.

## An example

A library of layout code keeps its C# in `src/Geometry` and `src/Layout`, and writes all three targets under `out`:

```json
{
  "units": [
    {
      "name": "geometry",
      "folders": ["src/Geometry"]
    },
    {
      "name": "layout",
      "uses": ["geometry"],
      "folders": ["src/Layout", "src/LayoutRules"],
      "exclude": ["**/Platform/**", "src/Layout/Debug/**"]
    }
  ],
  "targets": {
    "ts": { "out": "out/ts" },
    "dart": { "out": "out/dart" },
    "java": { "out": "out/java/src/main/java", "package": "com.example.layout" }
  }
}
```

`swim build` then writes, among others:

- `out/ts/layout.ts`, `out/ts/layout/<Type>.ts` and `out/ts/swim_runtime.ts`.
- `out/dart/layout.dart`, `out/dart/layout/<type>.dart` and `out/dart/swim_runtime.dart`.
- `out/java/src/main/java/com/example/layout/layout/<Type>.java`, in the package `com.example.layout.layout`, and
  `out/java/src/main/java/com/example/layout/runtime/SwimRuntime.java`.

## The keys

Every path is relative to the folder of `swim.json`. A key that this page does not list is an error that names the key,
and so is a target that is not one of `ts`, `dart` and `java`. Names are case-sensitive.

### `units`

The units, in any order. At least one. A unit is an object with these keys:

| Key | Value |
|---|---|
| `name` | Required. Lower case letters. Every target takes it as a file and a package name, and `runtime` is taken. |
| `uses` | The names of the units it takes types from. Empty when left out. Two units do not use each other. |
| `folders` | Required. The folders of its C# files, read in place with their subfolders. `bin` and `obj` are skipped. |
| `exclude` | Globs of C# files the unit leaves out. `["**/Platform/**"]` when left out. |

A glob of `exclude` matches the path of a file relative to the folder of `swim.json`, written with `/`. `**/` matches any
number of folders, `**` anything, `*` any run of characters within a name, and `?` one character of a name.

`exclude` replaces its default. A folder named `Platform` holds what is written by hand in each language, so a unit that
gives `exclude` lists `**/Platform/**` too, unless it means to transpile that folder.

[subset.md](subset.md) says what a unit may hold and how the units are written in each target.

### `targets`

An object with a key per target to write. `swim build` writes every target it lists, and `swim build --target <name>`
writes only the one named. A target is an object with these keys:

| Target | Key | Value |
|---|---|---|
| every target | `out` | Required. The folder the target's files are written in, with its runtime. |
| `java` | `package` | The root package. Each unit is the package `<package>.<unit>`, and the runtime is `<package>.runtime`. `swim` when left out. Lower case words of letters, digits and `_`, joined by dots, none of them a word Java reserves, and not under `java`. |

## The command

```text
swim build [--config <path>] [--target <name>]
swim check [--config <path>]
```

- `swim build` writes the files of each target to its `out` folder and prints the path of each file it wrote. It does
  not delete what is already there.
- `swim check` writes nothing. It checks the units for each target `swim.json` lists, because a target may refuse
  what another writes, and with no targets it checks only what every target refuses. It prints nothing when the units
  are in the subset.
- On a problem both print each one as `file:line: rule: text` and exit with 1, and `swim build` writes nothing. A
  problem of `swim.json` has the rule `config`, and the line 0 unless the file is not JSON.
- Wrong arguments, a `--target` that is not a target, and a `--target` that `swim.json` does not list exit with 2.

From the repository, `dotnet run --project src/InauguralSwim.Cli -- build --config <path>` runs the command.
