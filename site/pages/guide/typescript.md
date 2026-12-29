# TypeScript

The target `ts` writes an npm package: an ES module with its types, which `tsc` compiles and any program that imports
ES modules runs. This page uses the quickstart's package, which [Getting started](/guide/getting-started) writes.

## The package

A `ts` target with a `name` and a `version` in `swim.json` writes a package under its `out` folder:

- `package.json`, an ES module with `"sideEffects": false` and an export `./<unit>` for each unit, which gives
  `dist/<unit>.js` and its types `dist/<unit>.d.ts`. It depends on TypeScript 7.0.2 for development, and on the
  `dependencies` of the target in `swim.json`.
- `tsconfig.json`, with `strict` and the other strict checks, which compiles `src` to `dist`.
- `src/<unit>.ts`, which exports each type of the unit, and `src/<unit>/<Type>.ts`, a file for each type.
- `src/runtime/<feature>.ts`, a file for each feature of the runtime that the units use.

The quickstart's `package.json`:

<<< @/examples/quickstart/ts/package.json

Without a `name`, the target writes the same sources with no manifest, straight under its `out` folder.
[The packages](/reference/config#the-packages) gives the files of each target.

## Build it

```bash
cd out/ts
npm install
npx tsc
```

`npm run build` runs `tsc` too. `tsc` writes `dist`, which is what the package's exports point at.

## Use it from another project

A project depends on the package by its name, from a path or from a registry you publish it to:

```bash
npm install ../quickstart/out/ts
```

A project whose TypeScript resolves the exports of a package, as `"module": "nodenext"` does, imports each unit by its
export:

```ts
import { Bearing, Luhn, RunningStats } from 'quickstart/logic';

// A span parameter takes a string or an array of UTF-16 units, an offset and a length.
const number = '79927398713';
const units = new Uint16Array(number.length);
for (let i = 0; i < number.length; i++) units[i] = number.charCodeAt(i);
console.log(Luhn.isValid(units, 0, units.length));

const stats = new RunningStats();
for (const value of [2, 4, 4, 4, 5, 5, 7, 9]) stats.add(value);
console.log(stats.mean, stats.standardDeviation);

console.log(Bearing.degrees(0, 0, -1, -1));
```

It prints `true`, then `5 2.138089935299395`, then `225`, as .NET does.

## How the C# reads in TypeScript

| C# | TypeScript |
|---|---|
| a class, a static class | an exported class, with static members |
| a method `IsValid`, a property `Mean` | a method `isValid`, a getter `mean` |
| `int`, `uint`, `double` | `number` |
| `long`, `ulong` | `bigint` |
| `char` | `number`, a UTF-16 unit |
| a parameter `ReadOnlySpan<char> s` of a public method | three parameters, `s_a: string \| Uint16Array`, `s_o` and `s_n` |

[Types, members and statements](/reference/subset/types-members-and-statements), [Numbers](/reference/subset/numbers)
and [Spans](/reference/subset/spans) give the whole lowering.

This is `RunningStats` and `Bearing` of the quickstart, as `swim build` writes them:

<<< @/examples/quickstart/ts/src/logic/RunningStats.ts

<<< @/examples/quickstart/ts/src/logic/Bearing.ts

## The runtime

The key `runtime` of the target chooses where the files take the features of the [runtime](/reference/runtime) from.

- **Vendored**, the default, writes the file of each feature the units use under `src/runtime`, and a file imports it
  as `'../runtime/js_math.ts'`. Two libraries built separately each hold their own copy, so `swim check` and
  `swim build` warn of each public member whose signature names a type of the runtime.
- **Published** writes no runtime file. A file imports the feature from the runtime package, as
  `'<runtime package>/js_math'`, and `package.json` lists the package as a dependency. The target names the package in
  `runtimePackage`, as `{ "name": "inauguralswim-runtime", "version": "^0.5.0" }`.
  `swim runtime --target ts --out <folder>` writes it, with every feature.

The bundler of a program that imports the package, such as esbuild, drops the types, functions and modules the program
does not reach, because the package has `"sideEffects": false`. [Vendored or published](/reference/runtime#vendored-or-published)
and [Who trims](/reference/runtime#who-trims) give the details.

## What it costs

The TypeScript that the transpiler writes allocates nothing per call, measured on Node 22 once warm over a workload of
trimming, slicing, hashing, formatting, parsing and sorting.
[What was measured](/reference/subset/what-was-measured-and-what-was-not) says what was and what was not. The subset's
documents name these costs in TypeScript:

- **A `long` is a `bigint`**, whose arithmetic is exact, and V8 may allocate a bigint for an operation whose value
  passes what it holds inline. That was not measured. [Numbers](/reference/subset/numbers)
- **A `byte`, `sbyte`, `short` or `ushort` is a number that each conversion wraps**, and an array of them is an
  `Int32Array`, of four bytes for each element. [Numbers](/reference/subset/numbers)
- **A span returned with its array in a tuple** allocates the tuple at each call, where .NET returns the span in
  registers. A span passed as a parameter allocates nothing. [Spans](/reference/subset/spans)
- **`stackalloc` of chars, ints or doubles takes a run of an arena** of the runtime, and allocates nothing. Another
  `stackalloc` is a new array. [Spans](/reference/subset/spans#stackalloc)
- **A struct is an object.** A readonly struct allocates once for each struct made, and a struct that is not readonly
  allocates for each copy, where .NET copies the fields in place. [Records and structs](/reference/subset/records-and-structs)
- **A static field whose value names another type of its unit is a getter**, which tests a bool on each read, because
  the files of a unit load in the order of their imports. [Units](/reference/subset/units)
