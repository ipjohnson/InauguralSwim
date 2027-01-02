# Small TypeScript packages from InauguralSwim: a design for discussion

Status: a draft by the Program Manager, 2026-12-31, last changed 2027-01-01. What the owner decided is under
"Decided". Everything else is a proposal. The numbers are from a spike that is not committed.

## What a user gets when this is done

- A page that draws only pie charts does not download the flowchart, the mockup type, the animation reader or nine
  unused themes.
- A page that names the diagram types it draws pays for the core and for those types.
- A page that draws any type can load the core first and each type on its first use.
- `import { renderSvg } from 'splash-the-musical'` keeps working and keeps drawing every type.
- The .NET package stays one package with one `Mermaid` class. A .NET host that publishes with AOT can also leave
  diagram types out, which it cannot do today. A pie-only executable measured 3.94 MB against 11.11 MB.
- A Flutter app that names the types it draws carries only those. Dart's compiler needs no other change.
- Every pull request of STM and of InauguralSwim shows the bytes of a fixed set of pages, and CI fails when one grows
  past its ceiling.

## What was measured

The tree is STM at `532ea1303f` (2026-12-31, one commit off main) written by InauguralSwim at `41ea9ed`, the units
`layout`, `splashthemusical` and `viewer` of `tools/swim/stm.swim.json`. It is 2,234 TypeScript files and 12 MB of
source. Each row is one esbuild 0.25.12 bundle, minified, ES2022, with `"sideEffects": false`. KB is 1,024 bytes and
gzip is level 9.

| Page | Files kept | Minified | Gzipped |
|---|---:|---:|---:|
| Every export of the package | 2,211 | 5,187 KB | 1,297 KB |
| `renderSvg` through `Mermaid.default_`, as the package's entry does | 1,905 | 4,947 KB | 1,231 KB |
| The same with the list of `Mermaid.BuildCoreModules` cut to the flowchart | 977 | 3,082 KB | 742 KB |
| The same cut to pie | 891 | 2,811 KB | 663 KB |
| The same cut to no module at all | 869 | 2,775 KB | 653 KB |
| `InfoModule.instance` alone, with no `Mermaid` | 636 | 1,966 KB | 442 KB |

A page that only renders keeps 95% of the package. Removing all 41 modules still leaves 56% of it. The smallest module,
with no `Mermaid` at all, reaches 1.97 MB. So a list of modules that a host picks from would not, by itself, make a small
package. Three things hold the rest.

## Why almost nothing is dropped

### 1. A static method is a member of a class, and a bundler keeps a whole class

InauguralSwim writes a C# static method as a `static` member of a TypeScript class. esbuild, Rollup and webpack drop an
unused export of a module. None of them drops an unused member of a class they keep. So one call of one static method
keeps every method of its class, and everything those methods call.

The chains show it. `InfoModule` extends `DiagramModuleBase`, which calls `AnimationScope.None`. That keeps the class
`AnimationScope`, whose other static methods build the scope of a class diagram and of a sequence diagram. They call
`ClassLayoutStep.RelationId` and `SequenceLayoutStep.IsSignal`, which keep those two classes, which keep
`FlowchartElk`, `FlowchartDagre`, the DeathRattleDazzle layout and the hand-drawn shapes. Chains of this kind hold
963 KB of the page with no module, as the spike below shows.

The written TypeScript has 6,307 static methods and 235 static getters. The runtime's own document already states the rule for
its features: "A helper function is one function, which a bundler or a compiler drops when nothing calls it"
(`docs/runtime.md`). The written types do not follow it yet.

### 2. `Mermaid` names every optional part

- Its constructor always starts from `CoreModules`, so no `Mermaid` exists without all 41 modules. The `modules`
  parameter only adds to them.
- `Mermaid.cs` names `MockupModule` outside the list of modules. The mockup type is 355 KB of the page with no
  module.
- `Mermaid` names `AnimationReader`. Animations are 318 KB of that page.
- The default parts are named in the constructor: `MermaidThemes.Default`, `TextMeasurer.Default` with its font tables
  (151 KB), `IconRegistry.Default`, `MermaidJsLook.Default` and `StmLook.All`.

This also holds for .NET. An AOT publish trims what nothing reaches, and `new Mermaid()` reaches all of it. So AOT does
not leave a diagram type out today either. "The other targets" below measures it.

### 3. The core looks things up by name inside itself

`Theme.Variables(name)` picks a theme with a chain of `name == "dark" ? new DarkTheme() : ...`. The eleven themes are
one file of 272 KB, and `MermaidValue`'s default theme variables reach it, so every page holds every theme.
`MermaidConfig` holds a property of each diagram type's config class, and the generated config classes are 108 KB
together. A lookup by name inside the core keeps every answer.

### 4. Two smaller costs

- A static field with a value is made when its module loads. Its value's code is kept whether or not the field is
  read, and it runs at load.
- No bundler shortens a property name, because it cannot prove the name is not used elsewhere. The package declares
  11,634 member names, 12 characters on average, such as `renderSvgCharSpanRenderOptionsCancellationToken`.

## Where the 2,775 KB of the page with no module are

The page with no module is not a core. It holds over half of the library, because of the three causes above.

| Part | Minified | Why the page holds it |
|---|---:|---|
| Diagram types, their layouts and unused static methods | 963 KB | Cause 1. Static members as functions drop them. It is the difference between the two bundles. |
| The mockup type | 355 KB | `Mermaid` names `MockupModule`. |
| Animations | 318 KB | `Mermaid` names `AnimationReader`, which is 145 KB in one file. |
| The eleven themes | 250 KB | A lookup by name. A theme is code, calls such as `Set("primaryColor", ...)`, with 8,854 string literals in the eleven. |
| The font tables | 151 KB | Advances and kerning of two families in four faces, for `TextMeasurer.Default`. |
| `Rendering`: the SVG writer, CSS and shared shapes | 157 KB | Every diagram draws through it. |
| The runtime | 125 KB | `js_math` is 21 KB, `char_category` 13 KB and `decimal` 9 KB. |
| `Parsing`: YAML, front matter, directives, HTML | 101 KB | Every source may have front matter. |
| `Config` | 101 KB | `MermaidConfig` holds each diagram type's config. |
| `Mermaid`, looks, parts of dagre and of the rough drawing, icons | 254 KB | |

The transpiler is not what makes it large. The core and the layout project are 881 C# files and 6.9 MB of source
without comment lines. The bundle of every module is 4.9 MB minified, about 70% of that. What the output's shape adds
was measured on the page with no module:

- 22% of it, 607 KB, is string literals, and 155 KB is tables of numbers.
- A `const string` is written again at each use. The two stylesheets of `MockupPresets`, 17 KB each, are written three
  times. The extra copies are 73 KB. A long constant should be one binding of its module.
- A method whose span receives both a string and an array is written once per kind, as `skipSpaceOnText` and
  `skipSpaceOnChars`. The second copies are about 47 KB of this page and about 189 KB of the page of every module.
- Null-argument checks are 13 KB and `copy()` members are 15 KB.
- Member names cost 18% before gzip and 8% after.

## The design

STM becomes a core and libraries a host adds. `Mermaid` takes any library through one kind of value, so a new library
adds no parameter and no property. The instance that has everything belongs to the entry that names everything.
InauguralSwim writes a static member as a function, which is what lets a bundler drop what a page does not call.

### The libraries

The owner's words, 2026-12-31. On the split: a core of "Parsing, Config, Runtime, Small font table (with the option to
add separate package), Small set of themes", and separate libraries for diagrams, mockup, data with OpenAPI and "all
the new types were adding", animation, extended themes and an expanded font table. Then, on animation and levels:
"What if we put animation and levels in core. I think they should be able to apply to most diagrams, types etc."

On 2027-01-01 the owner chose: "Let's have levels in core and do row 2 'Contract in the core, machinery an
extension'". So levels are in the core. What a diagram gives an animation stays in the core, and the reader of an
animation is the library `animation`.

The sizes are sums of folders from the spike's bundle with static members as functions. They are not builds.

| Library | Holds | Minified, about |
|---|---|---:|
| `core` | `Mermaid`, `Parsing`, `Config`, `Rendering`, looks, levels, the animation contract, the default and dark themes, the regular and bold faces of Liberation Sans, and the runtime it uses | 860 KB, of which a pie page keeps 765 KB |
| `animation` | `AnimationReader` and what it lowers: states, messages, moves, sweeps and bars | 200 KB |
| `diagrams` | The 38 Mermaid diagram modules and the layout engines they use | 2,600 KB, of which a page keeps what it names |
| `mockup` | `Mockups`, the rough drawing, PickwickTriplets and the HTML reader | 420 KB |
| `data` | `DataModule`, `OpenApiModule`, and the types of the plan Schema documents | 155 KB today |
| `themes` | The other nine themes, 19 to 26 KB each | 200 KB |
| `fonts` | The faces the core leaves out, Liberation Mono among them. Not measured per face. | 100 KB |

**The animation contract.** It is what the modules reach today: the members of `DiagramModuleBase`, `AnimationScope`,
`AnimationOrder`, `AnimationStylesheet`, `AttentionDrawing`, `StateDrawing` and the properties of the document, the
context and the result. Its shape does not change. The parts of `AnimationScope` that name one diagram type, such as
its calls of `ClassLayoutStep` and `SequenceDb`, move to that type's folder, because the core may not name
`diagrams`. All 41 modules together reach 129 KB of the contract, a pie module 37 KB and the flowchart 57 KB.

**The machinery.** 55 files of `Animations` are reached only from `Mermaid`, 191 KB minified, and `AnimationReader` is
145 KB of them. `Mermaid.cs` calls it in three places: `AnimationReader.Read` twice at lines 430 and 431, and
`AnimationReader.Expand` at line 465. Those calls go through one interface of the core, which the extension
`Animation.Extension` puts in a slot. The reader and what only it names become the unit `animation`.

A source with an `animation` block on a `Mermaid` without the extension is a problem of the animation, which
`AnimationOptions.OnProblem` already decides. Under `Drop` the diagram draws still and the diagnostic names the
extension to add. Under `Refuse` the parse fails with it. That behaviour is the Program Manager's proposal.

What a module itself needs is small. With static members as functions and no `Mermaid`, a module with everything it
parses, lays out and draws was built and measured:

| Module alone | Minified | Gzipped |
|---|---:|---:|
| `InfoModule` | 61 KB | 19 KB |
| `PieModule` | 196 KB | 62 KB |
| `SequenceModule` | 579 KB | 144 KB |
| `FlowchartModule`, with its three layouts | 1,383 KB | 392 KB |
| `DataModule` | 264 KB | 71 KB |
| `OpenApiModule` | 273 KB | 80 KB |
| `MockupModule` | 1,248 KB | 269 KB |

One `diagrams` library keeps the helpers the types share where they are. 31 types import `FlowchartText`, 21
`FlowchartLabels`, 10 `StateLexer` and 8 `PieWriter`, so a library per type would have to move those first.

Each library is a unit of `swim.json`. A unit compiles on its own, and a type of a unit it does not use is refused
with the rule `unit`, so `swim check` fails when the core names a diagram again. A unit is a list of folders read in
place, so the one C# project can be several units and stay one assembly and one NuGet package.

### Extending `Mermaid` without a new member each time

Today each kind of part is a parameter. The constructor of `Mermaid` has ten: options, modules, a text measurer, icons,
layout engines, themes, a style cache, a buffer pool, looks and an ELK engine. `MermaidParts` in the TypeScript entry
repeats them, and so does `Services.AddSplashTheMusical`. The plan Math in labels adds a typesetter, and the plan
Schema documents adds a list `SchemaModules`. Mockups reach `Mermaid` through `ParseOptions` and a partial file of the
class.

The proposal is three things in the core.

**An extension is one value a library exports.** It adds what the library has to a builder. An extension may add other
extensions, so the whole of a library is one value too.

```csharp
public interface IMermaidExtension
{
	void AddTo(MermaidBuilder builder);
}

var mermaid = Mermaid.Create(Diagrams.Flowchart, Diagrams.Sequence, Themes.All, Mockup.Extension);
```

```ts
import { createMermaid } from 'splash-the-musical/core';
import { flowchart, sequence } from 'splash-the-musical/diagrams';
import { mockup } from 'splash-the-musical/mockup';

const mermaid = createMermaid(flowchart, sequence, mockup);
```

`MermaidBuilder` has an `Add` for each kind the core runs: `IDiagramModule`, `IDiagramLook`, `IThemeProvider`,
`ILayoutEngine`, `IIconProvider` and `ITextMeasurer`. Those interfaces exist today.

**A slot holds what the core has no kind for.** A library declares a key, `MermaidSlot<T>`, sets a value under it in
the builder and reads it back from the `Mermaid`. The math typesetter, the ELK engine and a mockup's files are slots.
The key is an object, not a name and not a type looked up by reflection, so it is the same in every target.
`ParseOptions` and `RenderOptions` take slots the same way, so the core's options name no library.

```csharp
public static class MathTypesetting
{
	public static readonly MermaidSlot<IMathTypesetter> Slot = new();
}

builder.Set(MathTypesetting.Slot, new KatexTypesetter());
var typesetter = mermaid.Get(MathTypesetting.Slot);
```

**`RenderSvg` is the one way to render, and a library adds no method for it.** `mermaid.RenderSvg(source)` draws any
source whose type an extension gave. A mockup is a diagram type like the others: `MockupModule` is an `IDiagramModule`
today, so `Mockup.Extension` adds it to the builder and the same call draws it.

```csharp
var mermaid = Mermaid.Create(Diagrams.Flowchart, Mockup.Extension);
var chart = mermaid.RenderSvg("flowchart TD\n  A --> B");
var screen = mermaid.RenderSvg("mockup\nbody:\n  - button: Save");

// The extension, in the mockup library.
internal sealed class MockupExtension : IMermaidExtension
{
	public void AddTo(MermaidBuilder builder) => builder.Add(MockupModule.Instance);
}
```

The one place the core names mockups today is the registry of a call. `ParseOptions` and `RenderOptions` have a
property `MockupRegistry`, and `Mermaid.TryParseCore` tests `module is Mockups.MockupModule` to pass it on. With slots
the options carry it under the library's key, `DiagramParseContext` gives the module the call's slots, and the test
in the core goes.

```csharp
// The caller. WithMockupRegistry is an extension method of the mockup library over options.Set(Mockup.Registry, ...).
var svg = mermaid.RenderSvg(source, new RenderOptions().WithMockupRegistry(registry));

// MockupModule.ParseDocument, in the mockup library.
var files = context.Get(Mockup.Registry)?.Files ?? _files;
```

**An operation beside rendering is a function of its library.** `Mockup.FromHtml` and `Mockup.Reference` are static
members of `Mockup` today and stay there. One that needs a `Mermaid` takes it as a parameter: an extension method in
C#, and a function of the library's entry in TypeScript. A unit grants its internal members to the units that use it,
so a library reaches what it needs of the core.

A new library then adds an extension value, its own slots and its own functions. It adds no parameter to the
constructor, no property to `MermaidParts` and no file to `Mermaid`.

What this avoids is a library that registers itself when it loads. That needs global state, which STM's rules forbid,
and a module that acts at load cannot be dropped by a bundler.

The detector stays in the core, so a source of a type no extension gave is refused with the name of the extension to
add. The plan Schema documents asks for that message already.

The constructor of ten parameters can stay in .NET, built on the builder, so no .NET caller changes.

### A feature that crosses every diagram, without a member for it

This section is the record of the choice the owner made on 2027-01-01. The second row of its table was chosen. The
third, facets and steps, is not planned.

The module's base class has the same problem as `Mermaid`. `DiagramModuleBase` has 6 abstract members that every
diagram needs, and 24 virtual ones that features added: 18 for animation, 1 for levels, 2 for strict styling, 2 for
data and 1 for states. 34 of the 41 modules override the animation members. Animation also has two properties on
`MermaidDocument`, four on `DiagramRenderContext` and one on `RenderedSvg`.

The generic answer is the slot again, on every object a feature needs to reach, and two registrations.

- **A slot on five carriers.** `Mermaid`, the options of a call, `MermaidDocument`, `DiagramRenderContext` and
  `RenderedSvg` each take and give a value by a `MermaidSlot<T>`. A feature's data travels in its own slot, so
  `document.Get(Animation.Document)` replaces the property `MermaidDocument.Animation`.
- **A facet of a module.** A feature declares an interface for what it asks of a diagram, and a module gives it
  through one member, `Facet(slot)`, which gives null when the diagram has none. The 18 animation members become
  `IAnimatedDiagram`, declared by the animation library. The base class keeps its 6 members and `Facet`.
- **A step of the pipeline.** The core calls the steps an extension added at fixed points: when the front matter has
  a key the extension named, after a document is parsed, before and after a diagram is drawn, and when the result is
  made. Animation's reader is the step of the front matter key `animation`. The core already keeps that block
  unread, as `MermaidDocument.FrontMatterAnimation`.

```csharp
// The animation library declares what it asks of a diagram and where its data travels.
public interface IAnimatedDiagram
{
	AnimationScope Scope(MermaidDocument document);
	AnimationOrder NaturalOrder(MermaidDocument document, AnimationScope scope, string? from);
	// ... the other members DiagramModuleBase has today
}

public static class Animation
{
	public static readonly MermaidSlot<IAnimatedDiagram> Facet = new();
	public static readonly MermaidSlot<DiagramAnimation> Document = new();
	public static readonly IMermaidExtension Extension = new AnimationExtension();
}

// The core, at the front matter key a step named. It names no feature.
foreach (var step in _frontMatterSteps[key]) step.Read(block, document, module);

// The animation library's step.
var animated = module.Facet(Animation.Facet);
if (animated is not null) document.Set(Animation.Document, AnimationReader.Read(block, animated.Scope(document)));
```

The units then are `core`, then `animation`, then `diagrams`, which uses `animation` for the interface its modules
implement. A page that adds no animation extension keeps a module's facet, because it is part of the module's class,
and drops the machinery. That was measured on the tree with static members as functions: all 41 modules together,
with no `Mermaid`, reach 129 KB of the 332 KB of `Animations`. A pie module reaches 37 KB and the flowchart 57 KB. The
other 204 KB, the reader first, are reached only from `Mermaid`.

Three ways to place animation, then:

| | Every page pays | Change in STM | The next such feature |
|---|---:|---|---|
| All in the core | 332 KB | None. | Adds members to the base class, the document, the context and the result again. |
| The contract in the core, the machinery an extension | the facets of its diagrams, 37 to 57 KB | Small. `Mermaid.cs` calls `AnimationReader` in 3 places, and they go through one interface in a slot. | The same as above. |
| Facets, slots and steps | the same 37 to 57 KB | Large. 34 modules move their animation members to a facet, and the document, the context and the result lose their animation properties. | Adds an extension and nothing to the core. |

The second row gets the bytes for the least work, and it is the one chosen. The third gets the same bytes and is the
only one that stops the base class from growing. The interface the second puts in a slot would be the first step of
the third's pipeline, so the second does not close the way to it.

The cost of the third is a lookup where there is a field today. A slot read in a loop of a render is read once into a
local. `tests/stm/bench.sh` would hold it. That was not measured.

### `Mermaid.Default`

`Mermaid.Default` is the one-line path, and it shares one style cache and one buffer pool. It is named 3 times in STM's
`src`, 1,411 times in its tests and 69 times in its documents, site, viewers and samples.

It cannot stay a member the core compiles, because it names every library. The rule proposed: the instance that has
everything belongs to the entry that names everything.

- **TypeScript.** The root `splash-the-musical` keeps `renderSvg(source)` and holds an instance of everything, made on
  its first use. The entry `core` has no default, and its functions take a `Mermaid`.
- **.NET, one assembly.** `Mermaid.Default` keeps its spelling and its meaning. Its declaration moves to a file that
  the unit `core` leaves out. No .NET caller changes.
- **.NET, if it ever splits into assemblies.** A C# 14 extension member in the top assembly,
  `extension(Mermaid) { public static Mermaid Default => ...; }`, keeps the spelling `Mermaid.Default`.
- **`CoreModules` and `CoreLooks`** go the same way. Their content is the extension `Diagrams.All` and the looks of
  the core.
- **AOT.** A host that wants a small binary calls `Mermaid.Create` with what it draws, and never names `Default`.

Two alternatives were set aside. A `Default` of the core alone would make `Mermaid.Default.RenderSvg("flowchart ...")`
fail. A `Default` that libraries add themselves to at load is the global state above.

### InauguralSwim: a static member is a function of its module

This is not a code mod of STM, and STM's C# does not change. The 6,307 methods are static in C# already. The change is
in how the target `ts` writes them, so it is a pass of InauguralSwim that runs on every build.

What the pass is, in the transpiler's own terms:

- **A capability of `Profile`**, false for `ts` and true for `dart` and `java`, whose compilers drop an unused static
  member already or are trimmed by R8.
- **A `Pass` the capability selects.** It moves each static `MethodDecl` of a `ClassDecl`, getters included, out of
  the class into functions of the class's file. The tree has what it needs: a `Call` with no `Target` is a static call
  and names its `Owner` and `Method`, and `MethodDecl` has `IsStatic` and `IsPrivate`. `MethodDecl.IsDirect` already
  marks the methods that only direct calls of the run's sources reach, which are the ones whose move changes no API.
- **The emitter's text.** `Emitter.cs:690` writes a static call as the owner's name, a dot and the method. For `ts` it
  writes the function's name. `References` gives a file its imports from the types it names, and it adds the functions
  a file calls. `<unit>.ts` exports them.
- **The runtime's features of C#** are written by the same emitter, so `StringTrim.trimString` becomes a function too.

It goes in two steps. The first moves the members that are not public and changes no API. The second moves public
static members, which question 1 decides.

The spike's script `hoist.mjs` does the same rewrite on the written TypeScript in about 120 lines. It is the measuring
tool and the oracle: the pass's bundles should match its numbers. It cannot be the product. `tsc` refuses its output,
because a function outside a class may not read a `private` member, its declarations are wrong, and every user of
`swim` would have to run it.

The bundle of the spike draws the same SVG as today's for a flowchart, a sequence, a pie, a class, a gantt and a state
diagram.

| Page | Today | Static members as functions | Change |
|---|---:|---:|---:|
| Every module | 4,947 KB | 4,556 KB | -8% |
| Flowchart only | 3,082 KB | 2,578 KB | -16% |
| Pie only | 2,811 KB | 1,852 KB | -34% |
| No module | 2,775 KB | 1,812 KB | -35% |
| No module, gzipped | 653 KB | 419 KB | -36% |
| A pie module alone, with no `Mermaid` | 2,073 KB | 196 KB | -91% |

Three things the pass must handle, which the spike found or skipped:

- A static field whose value calls a static method of its own class fails at load once the method is a function,
  because the function reads the class before the class exists. 59 classes have such a field. They are assigned after
  the class, or made on first read as below.
- The pass writes the members a moved function reads without `private`, and hides them from the declarations with
  `@internal`.
- A public static member is API. `MermaidValue.fromString(x)` would become a function.

An instance method that reads nothing of its object could be static too. STM sets every analyzer diagnostic to a
warning in `.editorconfig`, which should hold CA1822, the rule that asks for it. That was not checked with a build.

### InauguralSwim: the smaller changes

- **A size report with a ceiling.** `tests/stm/run.sh` bundles a fixed set of pages from the app probe's TypeScript
  and writes their bytes to the job summary. A file of ceilings fails the job when a page grows, as the refusals files
  did for problems. STM gets the same task for its package. This comes first, so every later step is held to a number.
- **A long constant is written once.** A `const string` is written again at each use, and the extra copies are 73 KB
  of the page with no module. A constant over some length becomes one binding of its module.
- **A static field is a binding of its module.** A literal table stays a `const` marked `/* @__PURE__ */`, which a
  bundler drops when nothing reads it. A value that calls code is made on its first read, as `StaticFieldsAsGetters`
  does today for a field that names another type of its unit. A lazy read costs a check, so `tests/stm/bench.sh`
  decides which fields may be lazy. Not measured.
- **Short names for members that are not public, as an option.** 18% less minified and 8% less gzipped on the bundle
  of every module, which still drew the same six SVGs. A stack trace needs a map then, so it is last and off by
  default.
- **Not proposed: trimming in the transpiler.** A library's roots are its whole public API, and the page's bundler is
  the one that knows what the page calls.
- **What stays kept.** No tool drops an unused instance method of a class it keeps.

### How a page imports the npm package

```ts
// 1. Everything, as today. One import, every type, synchronous.
import { renderSvg } from 'splash-the-musical';

// 2. Picked. The page holds the core and what it names.
import { createMermaid, renderSvg } from 'splash-the-musical/core';
import { pie } from 'splash-the-musical/diagrams';
const svg = renderSvg(source, createMermaid(pie));

// 3. Lazy. The page holds the core, and import() loads a library on its first use.
import { renderSvg } from 'splash-the-musical/lazy';
const svg = await renderSvg(source);
```

The third is written by hand over the second. It is asynchronous, which is why it is a separate entry. `<stm-diagram>`
would use it.

### Units of one package, or packages

A package boundary costs a bundle nothing, and saves it nothing that an entry of one package does not. The spike wrote
the same TypeScript as separate npm packages, with the unit `layout` imported through its barrel. All three columns
drew the same six SVGs.

| Page, minified | One package | `layout` and the runtime as packages | `layout` as a package with its own runtime |
|---|---:|---:|---:|
| No module | 2,774.5 KB | 2,774.5 KB | 2,834.3 KB |
| Pie only | 2,811.4 KB | 2,811.4 KB | 2,871.2 KB |
| Every module | 4,946.7 KB | 4,946.7 KB | 5,023.2 KB |

What separate packages cost is elsewhere:

- **InauguralSwim cannot write them yet.** One `swim.json` writes one package that holds all of its units.
- **The runtime becomes a package too.** A copy in each package repeats 77 KB minified for `layout`, and the copies
  are different types. `swim check` warns of 130 public members of STM whose signatures name a type of the runtime.
- **Each npm package is published by hand once**, before its trusted publisher is added. STM publishes five today.
- **Two versions can meet in one page.** A page with two versions of the core holds it twice, and a module of one does
  not extend the `DiagramModule` of the other.

The recommendation is units of one npm package first. A unit can become a package of its own later without moving
code. A package of its own stays right for what has other dependencies, another licence or its own release: the
icons, the command, the viewers, the planned SplashTheMusical.Math and an ELK engine.

## The other targets

The extension is the change that every target needs, and it is the only one that .NET and Dart need. Their compilers
already drop an unused static member, so the pass for static members, the lazy static fields and the entries of the
npm package are for TypeScript alone.

### What was measured

Each row is one program that renders a pie through `Mermaid.Default`, with the list of `Mermaid.BuildCoreModules` cut
as in the TypeScript table. MB is 1,048,576 bytes.

| Module list | .NET native AOT | Dart native | Dart to JavaScript, minified | Gzipped |
|---|---:|---:|---:|---:|
| Every module | 11.11 MB | 20.01 MB | 4,882 KB | 1,451 KB |
| Flowchart | 6.25 MB | 12.54 MB | 2,474 KB | 698 KB |
| Pie | 3.94 MB | 9.05 MB | 1,377 KB | 357 KB |
| No module | 3.85 MB | 6.22 MB | 510 KB | 155 KB |
| A program of one line, for the target's own runtime | 1.05 MB | 5.45 MB | 5 KB | |

- **.NET** is STM main at `3bf12d72`, published with `PublishAot` and `InvariantGlobalization` for `osx-arm64` by the
  SDK 10.0.403. The executables of every module and of pie both ran and printed the same pie.
- **Dart** is STM at `23bc95ad9d` written by InauguralSwim at `bbb43a3`, an older tree than the TypeScript one, compiled
  by Dart 3.14.0 with `dart compile exe` and `dart compile js -O2` on macOS arm64. The native executable of every
  module ran and printed the pie.
- **The JavaScript column does not run.** `dart compile js` refuses the package as written, for integer literals that
  JavaScript cannot hold, which ipjohnson/SplashTheMusical#939 records. The column is from a copy with those literals
  made smaller, and its output throws "Int64 accessor not supported by dart2js" at its first render. It shows what
  Dart's compiler keeps, and nothing else.

What the rows show:

- **AOT trims as soon as the host gives the list.** The .NET executable for pie is 3.94 MB against 11.11 MB, 65% less,
  with no other change. Today no host can get it, because `new Mermaid()` names all 41 modules.
- **Dart's compiler does the work of the pass for static members.** Cutting the list alone takes Dart's JavaScript for
  pie to 1,377 KB. The same cut in TypeScript gives 2,811 KB today and 1,852 KB with static members as functions.
- **What is left is what no compiler can drop.** Of the 1,333 KB of functions and fields in Dart's output for pie,
  `Themes` is 320 KB, `Animations` is 266 KB and the font tables of `Text/Generated` are 148 KB. `Mockups` is 0 KB,
  because nothing constructs a `MockupModule`. The themes are read by name, the animation reader runs on every render
  and the default measurer names every face. Those are the three libraries of this design that a cut list does not
  reach, and they are 55% of that output.
- The row of no module is smaller in Dart than in .NET because Dart's compiler proves that a `Mermaid` with no module
  draws nothing. It is not a page anyone ships.

### What each change does in each target

| Change | TypeScript | Dart | .NET | Java |
|---|---|---|---|---|
| `Mermaid.Create` with extensions, and `Default` above the libraries | Needed | Needed, measured above | Needed for AOT and for a trimmed publish, measured above | Needed before a shrinker can drop a type |
| Themes, the animation reader and the fonts behind slots | Needed | Needed, 55% of the pie output | Needed. The 2.8 MB that the row of no module keeps was not broken down | The same |
| Static members as functions | Needed | No. The compiler drops an unused static member | No. AOT and the trimmer drop one | No |
| Lazy static fields | Needed | No. A static field of Dart is made on its first read | No. A type's static fields are made on its first use | No. A class's are made on its first use |
| The units `core`, `diagrams` and the others | An entry each of the npm package | A library each, `package:splash_the_musical/<unit>.dart`, of one pub package | One assembly. The units are a check | A Java package each |
| An entry that loads a type on its first use | Needed for a page | No | No | No |

The builder, `IMermaidExtension` and `MermaidSlot<T>` are C# of the subset, so the transpiler writes the same API in
every target, such as `Mermaid.create([Pie.extension])` in Dart. No target gets an API of its own.

### The units outside TypeScript

- **In .NET the units are the only check of the boundary.** The core project stays one assembly, so the C# compiler
  lets a file of the core name a flowchart type. `swim check` does not, because it compiles the unit `core` with only
  the units it uses. One such name puts the flowchart back in every AOT executable, so that check is what keeps the
  .NET result.
- **In Dart a unit is a library of the one pub package**, as `lib/layout.dart` and `lib/splashthemusical.dart` are
  today. An app imports the libraries it draws with. The units change no byte of a Dart build.
- **Java is not built.** `tools/swim/stm.swim.json` has the targets `ts` and `dart`, and InauguralSwim builds Java
  only for the layout's probe. A unit is a Java package there, and the JVM loads a class on its first use. A jar
  would shrink only under R8 or ProGuard, and only after the list is the host's.

### What the other targets need of their own

- **The Flutter viewer.** `StmRendering` of `viewers/flutter` calls `createMermaid` with
  `[Mockup.module, ...?parts.modules]`, which adds to all 41 modules. `StmRendererParts` would take extensions in
  their place. STM is then 3.6 MB of native code in an app that draws pie, against 14.6 MB for every type, on macOS
  arm64. A phone's numbers were not measured.
- **Dart on the web stays out.** It does not compile today, and the npm package is STM's package for the web.
- **The site's playground**, `site/wasm`, is .NET in the browser and draws every type, so it keeps every library.

## What to expect

These are estimates by subtraction from the spike's bundles, at the ratio of the measured bundles. They are not builds.

| Page | Today, gzipped | Expected, about |
|---|---:|---:|
| Pie only | 1,231 KB | 195 KB |
| Flowchart only | 1,231 KB | 385 KB |
| Every type, lazy, before the first diagram | 1,231 KB | 185 KB |
| Every type, all at once | 1,231 KB | 1,174 KB, measured with static members as functions alone |

## Order

1. Done on 2027-01-02. The size report and its ceilings, `tests/stm/app-main/sizes.mjs` and `tests/stm/app-sizes.txt`.
2. Done on 2027-01-02. The pass for static members that are not public, `StaticMethodsAsFunctions`, in InauguralSwim. It
   also marks the value of a static field `/* @__PURE__ */`, a part of step 5, because a module's `Instance` kept its
   class without the mark. At STM's commit `9193303009`, minified, `InfoModule` alone went from 5,856 KB to 99 KB,
   `PieModule` to 255 KB, `SequenceModule` to 1,303 KB and `FlowchartModule` to 1,947 KB. `renderSvg` went from 5,856 KB
   to 5,537 KB, and steps 3 and 4 are what make it smaller. Rendering took 5% less time in Node over 15 diagrams.
3. In STM: `IMermaidExtension`, `MermaidBuilder` and `MermaidSlot<T>`, with the constructor built on them.
4. In STM: the interface for the animation reader, then the units `core`, `animation`, `diagrams`, `mockup`, `data`,
   `themes` and `fonts`, their entries, `Default` at the top, and the lazy entry.
5. Long constants, static fields, public static members and short names, each held to the report.

Steps 2 and 3 do not use each other's result and can run together. Step 4 uses both. Steps 3 and 4 are the ones that
.NET and Dart gain from. Steps 2 and 5 change only the TypeScript.

## Work that overlaps

- The draft plan "Schema documents" on the Plans screen adds `SchemaModules` in its phase 4, with the rule that
  nothing the core always runs may name them. An extension is the same idea for every library, so its shape should be
  settled before that phase runs.
- The paused draft plan "Math in labels" adds a hook for a math typesetter to the core, "registered as an
  ILayoutEngine is". A slot would hold it.
- ipjohnson/SplashTheMusical#456, open, asks for a static `Mermaid` instance per look, such as `Mermaid.Calm`. Each
  would be a member of the core that names a look. With `Default` at the top they belong there too.
- No issue of either repository asks for tree shaking or a size ceiling. This design would be filed as one issue in
  each repository before any step is queued.

## Decided

- 2026-12-31, the owner, on the split: a core of "Parsing, Config, Runtime, Small font table (with the option to add
  separate package), Small set of themes", and separate libraries for diagrams, mockup, data, animation, extended
  themes and an expanded font table.
- 2027-01-01, the owner: "Let's have levels in core and do row 2 'Contract in the core, machinery an extension'".

## Questions for the discussion


1. **May a public static member become a function in the TypeScript API?** `MermaidValue.fromString(x)` would be an
   imported function. Recommendation: yes. The package's entry already wraps the API in functions such as `renderSvg`
   and `mermaidValue`, and the API may change before 1.0.
2. **Is the extension the only way in, or does the constructor of ten parameters stay public in .NET?**
   Recommendation: it stays, built on the builder, and new kinds are added only as extensions and slots.
3. **Does `Mermaid.Default` keep its spelling in .NET?** Recommendation: yes, declared outside the unit `core`.
4. **Which themes and faces are in the core?** Recommendation: the default and dark themes, and the regular and bold
   faces of Liberation Sans.
5. **Are the libraries units of one npm package, or packages?** Recommendation: units of one package.
6. **Is there a target number?** Recommendation: set the ceilings from the report after step 2.

## What was not measured

- Load time and first render. The host was running other jobs and three runs gave 175 to 756 ms for the same file.
- Rollup and webpack. Only esbuild was run. Both follow the same rule for classes.
- Java, which STM does not build. Dart and .NET on a phone, and .NET in the browser.
- Dart at the commit of the TypeScript tree. Its numbers are from an older tree, so the two are not compared byte for
  byte.
- What the .NET executable with no module still holds, by folder.
- Node without a bundler, which loads every file an entry imports.
- The share of the 6,307 static methods that are public.
- Whether `MermaidSlot<T>` and a builder are inside InauguralSwim's subset as written here.
- The size of each font face, and the cost of a lazy static field in a hot loop.
- A split into packages other than `layout`, and what a second version of the core in one page does.
- The libraries. Their sizes are sums of folders, and code shared between a library and the core would stay.
