# InauguralSwim

InauguralSwim writes a TypeScript, a Dart and a Java package from a C# library, and each package gives .NET's results.

## What it is for

It is for libraries of logic and algorithms that must behave the same in several languages, such as parsers, layout
code, checksums and numeric routines. The C# stays the one source. It keeps its speed, because spans and `stackalloc`
are in the subset, and the TypeScript it writes allocates nothing per call.

An author lists the library's folders in `swim.json` and runs `swim build`, which writes each target the file lists as
a package that the language's own tools build: npm and `tsc`, `dart pub`, and Maven.

## What it refuses

It is not a general port of C#. It accepts a documented subset and refuses every other construct with its file, its
line and a rule, and then writes nothing. It does not carry the .NET base class library over.

It refuses reflection, `dynamic`, regex, async code, LINQ, pointers, `Unsafe`, `MemoryMarshal`, a static field that
changes, and a `Math` function whose result IEEE 754 does not fix. Generics, interfaces, inheritance, `List<T>`,
`Dictionary<TKey, TValue>`, `long`, string formatting, `?.` and `??` are refused until the subset gives them a lowering.
[docs/subset.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/subset.md) gives the subset and the lowering
of each construct to every target.

What does not port stays in C# behind an escape hatch. A member marked `[Bind]` is written as each target's own
expression, a class marked `[Native]` is written by hand in each target, a type or a member marked `[DotNetOnly]` is left
out of every target, and `[TargetName]` gives a type or a member another name in the output.

## Install

The packages need the .NET 10 SDK.

| Package | What it is |
|---|---|
| `InauguralSwim.Tool` | The command `swim`, a .NET tool: `dotnet tool install --global InauguralSwim.Tool --prerelease`. |
| `InauguralSwim.Build` | MSBuild targets that run `swim check` after compile when the project's folder holds `swim.json`, so a construct outside the subset fails `dotnet build` with an error at its file and line. |
| `InauguralSwim.Annotations` | The attributes of the escape hatches: `[Bind]`, `[Native]`, `[DotNetOnly]` and `[TargetName]`. netstandard2.0, with no dependency. |
| `InauguralSwim` | The library the command runs, for a program that transpiles without the command. |

A library references InauguralSwim.Build in its project file:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Build" Version="0.1.0-alpha" />
</ItemGroup>
```

`<SwimCheck>false</SwimCheck>` in the project turns the check off.

## Quickstart

[samples/quickstart](https://github.com/ipjohnson/InauguralSwim/tree/main/samples/quickstart) is a small C# library
with a `swim.json` for the three targets. From its folder:

```bash
dotnet build
swim build
```

`dotnet build` compiles the library and checks it against the subset. `swim build` writes `out/ts`, `out/dart` and
`out/java`, each a package. `swim check` prints the problems and writes nothing. The sample's README shows one type's
output in each language.

## Documents

- [docs/subset.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/subset.md): the subset of C#, and the
  lowering of each construct to TypeScript, Dart and Java.
- [docs/config.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/config.md): `swim.json`, the command and
  InauguralSwim.Build.
- [docs/escape-hatches.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/escape-hatches.md): the
  attributes that bind a member to a target's own library, write a type by hand per target, keep a member for .NET
  only and name a member in the output.
- [docs/adding-a-target.md](https://github.com/ipjohnson/InauguralSwim/blob/main/docs/adding-a-target.md): what a new
  target language supplies.

## Testing

[SplashTheMusical](https://github.com/ipjohnson/SplashTheMusical) is the test target, and CI transpiles its units at a
pinned commit and runs them on every target against .NET. `tests/stm/run.sh` does the same run on a laptop, and
`tests/stm/run.sh <commit or branch>` runs another commit than the pin.

The library is MIT licensed.
