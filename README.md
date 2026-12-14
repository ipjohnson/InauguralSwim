# InauguralSwim

InauguralSwim writes a TypeScript, a Dart and a Java package from a C# library, and each package gives .NET's results.

It is for libraries of logic and algorithms that must behave the same in several languages, such as parsers, layout
code and numeric routines. The C# stays the one source and keeps its speed.

It is not a general port of C#. It accepts a documented subset of the language and refuses every other construct with
its file, line and rule. It does not carry the .NET base class library over as a whole, and it refuses reflection,
`dynamic`, regex and async code.

An author lists the library's folders in `swim.json` and runs `swim build`, which writes each target the file lists.
`swim check` prints what the transpiler refuses and writes nothing. [docs/config.md](docs/config.md) documents both, and
[docs/subset.md](docs/subset.md) gives the subset.

The library is MIT licensed.
