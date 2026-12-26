![InauguralSwim logo](https://raw.githubusercontent.com/ipjohnson/InauguralSwim/main/docs/images/inaugural-swim.png)

InauguralSwim writes a TypeScript, a Dart and a Java package from a C# library, and each package gives .NET's results.

The site, https://ipjohnson.github.io/InauguralSwim/, has a guide and the documents of `docs/` as a searchable
reference.

## What it is for

It is for libraries of logic and algorithms that must behave the same in several languages, such as parsers, layout
code, checksums and numeric routines. The C# stays the one source. It keeps its speed, because spans and `stackalloc`
are in the subset, and the TypeScript it writes allocates nothing per call.

An author lists the library's folders in `swim.json` and runs `dotnet build -t:SwimBuild`, which writes each target the
file lists as a package that the language's own tools build: npm and `tsc`, `dart pub`, and Maven.

## What it refuses

It is not a general port of C#. It accepts a documented subset and refuses every other construct with its file, its
line and a rule, and then writes nothing. It does not carry the .NET base class library over.

It refuses reflection, `dynamic`, regex, async code, LINQ, pointers, `Unsafe`, `MemoryMarshal`, a static field that
changes, and a `Math` function whose result IEEE 754 does not fix, whose port `JsMath` the package InauguralSwim.Portable
ships. `ulong`, string formatting, and the collections of
.NET other than `List<T>`, `Dictionary<TKey, TValue>` and `HashSet<T>` are refused until the subset gives them a lowering.
[docs/subset.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/subset.md) gives the subset, and the
documents it lists give the lowering of each construct to every target.

What does not port stays in C# behind an escape hatch. A member marked `[Bind]` is written as each target's own
expression, a class marked `[Native]` is written by hand in each target, a type or a member marked `[DotNetOnly]` is left
out of every target, and `[TargetName]` gives a type or a member another name in the output.

## Install

The packages need the .NET 10 SDK. A library installs InauguralSwim with one package reference, or two when it uses the
escape hatches:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Build" Version="0.5.0-alpha" PrivateAssets="all" />
  <PackageReference Include="InauguralSwim.Annotations" Version="0.5.0-alpha" PrivateAssets="all" />
</ItemGroup>
```

| Package | What it is |
|---|---|
| `InauguralSwim.Build` | MSBuild targets and the transpiler under `tools/swim`. `dotnet build` runs `swim check` after compile when the project's folder holds `swim.json`, so a construct outside the subset fails the build with an error at its file and line. `dotnet build -t:SwimBuild` writes the packages. It needs no tool installed. |
| `InauguralSwim.Annotations` | The attributes of the escape hatches, `[Bind]`, `[Native]`, `[DotNetOnly]` and `[TargetName]` in the namespace `InauguralSwim`, as one source file of internal classes. |
| `InauguralSwim.Portable` | `JsMath`, the `Math` functions of V8 such as `Sin`, `Atan2`, `Log10` and `Pow`, in the namespace `InauguralSwim`, as source files of an internal class. Each call gives the same double in .NET and in every target. |
| `InauguralSwim.Tool` | The command `swim`, a .NET tool: `dotnet tool install --global InauguralSwim.Tool --prerelease`. |
| `InauguralSwim` | The library the command runs, for a program that transpiles without the command. |

Nothing of InauguralSwim.Build, InauguralSwim.Annotations or InauguralSwim.Portable ships with the library. They are
development dependencies, and `PrivateAssets="all"` keeps them out of its package, which `dotnet add package` writes too. A pack without it fails.
The attributes are marked `[Conditional]`, so the compiler writes no use of them into the library's assembly.
[docs/escape-hatches.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/escape-hatches.md) gives the
details.

`<SwimCheck>false</SwimCheck>` in the project turns the check off.

## Quickstart

[samples/quickstart](https://github.com/ipjohnson/InauguralSwim/tree/main/samples/quickstart) is a small C# library
with a `swim.json` for the three targets. From its folder:

```bash
dotnet build
dotnet build -t:SwimBuild
```

`dotnet build` compiles the library and checks it against the subset. `dotnet build -t:SwimBuild` writes `out/ts`,
`out/dart` and `out/java`, each a package. The sample's README shows one type's output in each language.

## Documents

- [docs/subset.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/subset.md): the subset of C#, and the
  documents of the lowering of each construct to TypeScript, Dart and Java.
- [docs/config.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/config.md): `swim.json`, the command and
  InauguralSwim.Build.
- [docs/escape-hatches.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/escape-hatches.md): the
  attributes that bind a member to a target's own library, write a type by hand per target, keep a member for .NET
  only and name a member in the output.
- [docs/adding-a-target.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/adding-a-target.md): what a new
  target language supplies.

## Testing

[ReindeerRenderingKernel](https://github.com/ipjohnson/ReindeerRenderingKernal) and
[SplashTheMusical](https://github.com/ipjohnson/SplashTheMusical) are the two test targets. CI fetches each from its own
repository at its own pinned commit. It transpiles ReindeerRenderingKernel's layout engine, samples and probe,
type-checks the TypeScript with tsc, and runs the probe on every target against .NET. It transpiles SplashTheMusical's
layout project and its probe, checks each target with tsc, dart analyze and javac, and runs the probe on every target
against .NET. It transpiles SplashTheMusical's main project and a probe that renders a diagram of each type, checks
the TypeScript with tsc and the Dart with dart analyze, and holds each SVG that node and Dart give to .NET's.
`tests/rrk/run.sh` and `tests/stm/run.sh` do the same runs on a laptop, and each takes a commit or a branch to run
another commit than its pin.

The library is MIT licensed.
