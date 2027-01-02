# swim.json

`swim.json` lists the units of a C# library and the targets to write them in. `swim build` writes the targets, and
`swim check` prints what the transpiler refuses. Both read `swim.json` in the current folder unless `--config` names
another file.

## An example

A library of layout code keeps its C# in `src/Geometry` and `src/Layout`, and writes all three targets under `out`, each
as a package of its language:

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
    "ts": { "out": "out/ts", "name": "@example/layout", "version": "1.0.0" },
    "dart": { "out": "out/dart", "name": "example_layout", "version": "1.0.0" },
    "java": {
      "out": "out/java",
      "package": "com.example.layout",
      "name": "Example layout",
      "version": "1.0.0",
      "groupId": "com.example",
      "artifactId": "layout"
    }
  }
}
```

`swim build` then writes, among others:

- `out/ts/package.json`, `out/ts/tsconfig.json`, `out/ts/src/layout.ts`, `out/ts/src/layout/<Type>.ts` and
  `out/ts/src/runtime/<feature>.ts`.
- `out/dart/pubspec.yaml`, `out/dart/analysis_options.yaml`, `out/dart/lib/layout.dart`,
  `out/dart/lib/src/layout/<type>.dart` and `out/dart/lib/src/runtime/<feature>.dart`.
- `out/java/pom.xml`, `out/java/src/main/java/com/example/layout/layout/<Type>.java`, in the package
  `com.example.layout.layout`, and `out/java/src/main/java/com/example/layout/runtime/<Feature>.java`.

A `<feature>` is a feature of the [runtime](runtime.md) that the units use, and a build writes no other. A target whose
[runtime](#the-runtime) is published writes no `<feature>` file and imports the features from the runtime package.

Without `name`, a target writes the same files without the manifests, straight under its out folder:
`out/ts/layout.ts`, `out/dart/layout.dart` and `out/java/com/example/layout/layout/<Type>.java`.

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
gives `exclude` lists `**/Platform/**` too, unless it means to transpile that folder. An excluded file is not compiled,
so transpiled code cannot name its types. A type that transpiled code calls and each target writes by hand is
`[Native]` instead, as [escape-hatches.md](escape-hatches.md) says.

Each unit compiles on its own, as a project of .NET does: as an assembly named after the unit, which references the
units it uses, directly or through another, and the framework and the `references` of swim.json. A unit sees only its own
sources and the public types of those units. A unit grants each unit that uses it its internal types and members, as
`[assembly: InternalsVisibleTo("<unit>")]` does, so a library whose projects grant InternalsVisibleTo to the projects
that use them compiles as its units do. A unit does not see the internal members of a unit that it uses only through
another.

[subset/units.md](subset/units.md) says what a unit may hold and how the units are written in each target.

### `targets`

An object with a key per target to write. `swim build` writes every target it lists, and `swim build --target <name>`
writes only the one named. A target is an object with these keys:

| Target | Key | Value |
|---|---|---|
| every target | `out` | Required. The folder the target's files are written in, with its runtime. |
| every target | `native` | The target's native folder, which holds the file written by hand of each native type, in a folder per unit. `swim build` copies it into the folder of the units. [escape-hatches.md](escape-hatches.md#native) gives the file of each target. A target without it refuses a native type. |
| every target | `name` | The name of the package the target writes. Without it the target writes no manifest, and its files go straight under `out`. |
| every target | `version` | The version of the package. Required with `name`, and refused without it. |
| every target | `dependencies` | An object of the packages the target's package depends on, each name with its version as a string, which the manifest lists. Refused without `name`. Empty when left out. |
| `ts` | `name` | An npm package name: lower case letters, digits, `-`, `.`, `_` and `~`, not starting with `.` or `_`, and up to 214 characters. It may have a scope, as `@example/layout`. |
| `ts` | `version` | A semantic version, such as `1.2.0` or `1.2.0-beta.1`. |
| `dart` | `name` | A Dart package name: lower case letters, digits and `_`, not starting with a digit, and not a word Dart reserves. |
| `dart` | `version` | A semantic version, as for `ts`. |
| `java` | `package` | The root package. Each unit is the package `<package>.<unit>`, and the runtime is `<package>.runtime`. `swim` when left out. Lower case words of letters, digits and `_`, joined by dots, none of them a word Java reserves, and not under `java`. |
| `java` | `name` | The `<name>` of the pom, any text on one line. |
| `java` | `version` | A Maven version: letters, digits, `.`, `-`, `_` and `+`, starting with a letter or a digit, such as `1.0.0` or `1.0-SNAPSHOT`. |
| `java` | `groupId` | The Maven group: letters, digits, `.`, `-` and `_`. Required with `name`, and refused without it. |
| `java` | `artifactId` | The Maven artifact, of the same characters as `groupId`. Required with `name`, and refused without it. |
| `ts` | `dependencies` | Each name an npm package name, as `name` is. Each version anything npm takes but empty, with no quote, backslash or control character, such as `^2.8.1`. |
| `dart` | `dependencies` | Each name a Dart package name, as `name` is. Each version a constraint of pub, not empty and with no quote or control character, such as `^1.15.0` or `>=1.15.0 <2.0.0`. |
| `java` | `dependencies` | Each name `groupId:artifactId`, each of the characters of `groupId`. Each version a Maven version or a range, such as `1.0.0` or `[1.0,2.0)`. |
| every target | `runtime` | `vendored` or `published`, as [the runtime](#the-runtime) says. `vendored` when left out. |
| every target | `runtimePackage` | The runtime package of the runtime `published`, an object of strings. Required with `published`, and refused without it. |
| `ts`, `dart` | `runtimePackage` | `name` and `version`, which are a dependency's, as `{ "name": "inauguralswim-runtime", "version": "^0.6.0" }`. |
| `java` | `runtimePackage` | `groupId`, `artifactId` and `version`, which are a dependency's, as `{ "groupId": "inauguralswim", "artifactId": "inauguralswim-runtime", "version": "0.6.0-alpha" }`. |

A dependency is listed as each manifest lists one, sorted by name:

| Target | In the manifest |
|---|---|
| `ts` | `"dependencies"` of `package.json`, as `"tslib": "^2.8.1"`. |
| `dart` | `dependencies:` of `pubspec.yaml`, as `meta: '^1.15.0'`. |
| `java` | `<dependencies>` of `pom.xml`, a `<dependency>` with its `<groupId>`, `<artifactId>` and `<version>`, of the scope compile. |

A binding that imports a package of the target's registry, such as `mathjs`, needs the package in `dependencies`, as
[escape-hatches.md](escape-hatches.md#what-it-costs) says.

### The runtime

The key `runtime` of a target chooses where its files take the features of the [runtime](runtime.md#vendored-or-published)
from:

- `vendored`, the default, writes the file of each feature the units use in the runtime's folder of the target's output.
  A library built separately holds its own copy. `swim check` and `swim build` warn, with the rule `runtime`, of each
  public member whose signature names a type of the runtime, because another library's copy of that type is a
  different type.
- `published` writes no runtime file. The files import the same features from the runtime package that
  `runtimePackage` names, and the manifest lists it as a dependency. It needs `name`, because the manifest is where the
  dependency is listed. The runtime package is not one of `dependencies`. [`swim runtime`](#the-command) writes it.

```json
{
  "units": [{ "name": "layout", "folders": ["src/Layout"] }],
  "targets": {
    "ts": {
      "out": "out/ts",
      "name": "@example/layout",
      "version": "1.0.0",
      "runtime": "published",
      "runtimePackage": { "name": "@example/runtime", "version": "^1.0.0" }
    },
    "java": {
      "out": "out/java",
      "package": "com.example.layout",
      "name": "Example layout",
      "version": "1.0.0",
      "groupId": "com.example",
      "artifactId": "layout",
      "runtime": "published",
      "runtimePackage": { "groupId": "com.example", "artifactId": "runtime", "version": "1.0.0" }
    }
  }
}
```

Switching a target between the two changes only the import specifiers of the runtime, the manifest and the runtime's
files.

### `bindings` and `references`

`bindings` lists the [binding files](escape-hatches.md#binding-files), which bind members and classes that the
sources do not declare, such as those of .NET. `references` lists the assemblies, `.dll` files, that the sources
compile against beyond the framework, such as a library whose members a binding file binds. Each is a path, and
both are empty when left out. A path that does not exist is refused with its text.

```json
{
  "units": [{ "name": "layout", "folders": ["src/Layout"] }],
  "bindings": ["bindings/math.json", "bindings/vendor.json"],
  "references": ["lib/Vendor.dll"],
  "targets": {
    "ts": { "out": "out/ts", "name": "@example/layout", "version": "1.0.0", "dependencies": { "vendor": "^2.0.0" } }
  }
}
```

The built-in binding file binds the seven functions of `Math`, `Math.Clamp` and `double.IsNaN` before them, and an entry of theirs
replaces the built-in entry of its id. A binding file may list features of the runtime with their folder, which its
bindings need, as [escape-hatches.md](escape-hatches.md#features-of-a-binding-file) gives.

### The packages

A target with a `name` writes a package that its language's own tools build, and that another project depends on by
the package's name. The runtime is inside the package when it is vendored, and a dependency when it is published. The manifests are written on every `swim build`, so edit
`swim.json` instead of them.

| Target | Files | Build |
|---|---|---|
| `ts` | `package.json`, an ES module with `"sideEffects": false` and an export `./<unit>` per unit, which gives `dist/<unit>.js` and its types `dist/<unit>.d.ts`. It depends on TypeScript 7.0.2, for development, and on the `dependencies` of swim.json. `tsconfig.json` has `strict` and the other strict checks, compiles `src` to `dist` and leaves what is marked `@internal` out of the declarations. The sources are under `src`. | `npm install`, then `npx tsc` or `npm run build`. |
| `dart` | `pubspec.yaml`, for a Dart SDK of 3.0 or later. Each unit is the library `lib/<unit>.dart`, which another package imports as `package:<name>/<unit>.dart`. The parts of its types are under `lib/src/<unit>` and the runtime's features are under `lib/src/runtime`. `analysis_options.yaml` turns on the analyzer's strict casts, inference and raw types. | `dart pub get`, then `dart analyze`. |
| `java` | `pom.xml`, a jar for Java 17 or later. The sources are under `src/main/java`. Its compiler runs with `-Xlint:all -Werror`. | `mvn package`, which writes `target/<artifactId>-<version>.jar`. |

## The command

`dotnet tool install --global InauguralSwim.Tool --prerelease` installs the command `swim`, which needs the .NET 10
SDK or a later one. A project that references [InauguralSwim.Build](#inauguralswimbuild) runs the same command from
the package, with no tool installed.

```text
swim build [--config <path>] [--target <name>] [--format text|msbuild]
swim check [--config <path>] [--format text|msbuild]
swim runtime --target <name> --out <folder> [--name <name>] [--version <version>] [--config <path>]
```

- `swim build` writes the files of each target to its `out` folder and prints the path of each file it wrote. It does
  not delete what is already there.
- `swim check` writes nothing. It checks the units for each target `swim.json` lists, because a target may refuse
  what another writes, and with no targets it checks only what every target refuses. It prints nothing when the units
  are in the subset.
- A run prints the problems of the front end, which lowers the C#, and those of each target's passes together. The
  passes take the units when the front end refuses a construct, which it lowers as an int, so a pass may refuse a
  member beside a refused one, or a member that holds a refused construct. A source that does not compile, a binding
  file's problem and a unit's problem stop the run before the front end, and it prints only those. A target's native
  folder is checked only when nothing else is refused.
- On a problem both print each one as `file:line: rule: text` and exit with 1, and `swim build` writes nothing. A
  problem of `swim.json` has the rule `config`, and the line 0 unless the file is not JSON. A problem has no column, so
  two problems of one line and rule print the same line, which is printed once.
- `--format msbuild` prints each problem as MSBuild's canonical error, `file(line): error SWIM<rule>: text`, with the
  full path of the file. A problem of a unit or of a type's name has no file of its own, so it is at `swim.json`, and a
  line of 0 is left out. `text`, the default, is the format above.
- A run without a problem prints each warning as `file:line: warning: rule: text`, or with `--format msbuild` as
  MSBuild's canonical warning, `file(line): warning SWIM<rule>: text`, and exits with 0. The one warning is of the rule
  `runtime`, as [the runtime](#the-runtime) says.
- Wrong arguments, a `--target` that is not a target, and a `--target` that `swim.json` does not list exit with 2.
- `swim runtime` writes the runtime package of the target `--target` names in the folder `--out` names, and prints the
  path of each file it wrote. `--name` and `--version` are the package's name and version, `groupId:artifactId` as the
  name for `java`, and `--config` adds the features of the binding files of a swim.json. A name or a version the target
  does not take exits with 2. [runtime.md](runtime.md#the-runtime-package) gives the files and the defaults.

From the repository, `dotnet run --project src/InauguralSwim.Cli -- build --config <path>` runs the command.

## InauguralSwim.Build

The package InauguralSwim.Build is the whole install of the transpiler. It runs `swim check --format msbuild` after
compile, when the folder of the project that references it holds `swim.json`. MSBuild logs each problem as an error at
its file and line, so `dotnet build` fails and an editor shows the error at that line. `dotnet build -t:SwimBuild` runs
`swim build --format msbuild`, which writes the targets of `swim.json`.

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Build" Version="0.6.0-alpha" PrivateAssets="all" />
</ItemGroup>
```

`dotnet add package InauguralSwim.Build --prerelease` writes the reference with `PrivateAssets` too. A library that uses
the escape hatches references InauguralSwim.Annotations as well, as
[escape-hatches.md](escape-hatches.md) gives.

- The package carries the command under `tools/swim`, so the project needs no tool installed, and the version of the
  transpiler is the version of the reference. It runs the command with the `dotnet` that runs MSBuild, or the one on
  the path.
- MSBuild logs each warning of the command as a warning at its file and line.
- The check runs again when a `Compile` item, `swim.json` or the package changes, and not on a build that changes
  none of them. A unit's folders outside the project are not `Compile` items, so a change there alone does not run it.
- `<SwimCheck>false</SwimCheck>` in the project, or `-p:SwimCheck=false` on the command line, turns the check off.
- `-t:SwimBuild` runs only the target SwimBuild, which does not compile the project. `-t:Build;SwimBuild` does both.
  `-p:SwimTarget=ts` writes the one target named, as `--target` does. SwimBuild fails when the project's folder holds no
  `swim.json`.
- It is a development dependency, and `PrivateAssets="all"` keeps it out of the library's package. A pack of a project
  whose reference has no `PrivateAssets="all"` fails with an error that says so.
