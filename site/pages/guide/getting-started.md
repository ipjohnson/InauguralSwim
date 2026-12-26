# Getting started

InauguralSwim needs the .NET 10 SDK. A library installs it with one package, InauguralSwim.Build, which holds the
transpiler and the MSBuild targets that run it:

```bash
dotnet add package InauguralSwim.Build --prerelease
```

The package is a development dependency, so `dotnet add package` writes its reference with `PrivateAssets="all"`, and
nothing of InauguralSwim ships with the library.

## Transpile a library

`swim.json` in the project's folder lists the library's folders as units, and the targets to write.
[swim.json](/reference/config) gives its keys.

```bash
dotnet build
dotnet build -t:SwimBuild
```

`dotnet build` compiles the library and checks it against [the subset](/reference/subset). A construct outside the
subset fails the build with an error at its file and line. `dotnet build -t:SwimBuild` writes each target as a package.

[samples/quickstart](https://github.com/ipjohnson/InauguralSwim/tree/main/samples/quickstart) is a small library with a
`swim.json` for the three targets.
