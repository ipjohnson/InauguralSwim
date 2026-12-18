# Running it

`swim build` writes each target that [swim.json](../config.md) lists, with its runtime, under the target's out folder, and
prints the path of each file it wrote. `swim check` writes nothing. When the transpiler refuses a construct, both print
each problem as `file:line: rule: text` and exit with 1, and `swim build` writes nothing. From the repository,
`dotnet run --project src/InauguralSwim.Cli -- build --config <path>` runs it.

`TranspileTests` runs each target and skips one whose tools are missing: a `node` of 22.6 or later, the Dart SDK, and
a JDK on the path or in `JAVA_HOME`. Its units, its Java package `example.swim` and a package name in each target come
from `tests/InauguralSwim.Tests/swim.json`, whose out folders are under `.artifacts/transpile-tests`. It compiles the
Java with `javac -Xlint:all -Werror`. It also builds each package with its own tools, in
`.artifacts/transpile-tests/packages`: `npm install` and `npx tsc`, then a module that imports the built package by
its name; `dart pub get` and `dart analyze --fatal-infos`; and `mvn -q package`. These need npm and Maven too. With
the environment variable `INAUGURALSWIM_REQUIRE_TARGETS` set to `true`, a missing tool fails the test instead. CI sets
it.
