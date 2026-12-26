# Site

The documentation site, built with VitePress 1.6.4 and published to https://ipjohnson.github.io/InauguralSwim/ by
`.github/workflows/site.yml`. It needs Node 22 and the .NET SDK that `global.json` names.

```bash
cd site
npm ci
npm run dev      # serve the site at http://localhost:5173/InauguralSwim/
npm run build    # build it into .vitepress/dist
npm run preview  # serve the build
npm test         # test the theme's script of the language tabs
```

`SITE_BASE` sets the base path, which is `/InauguralSwim/` when it is not set.

## What prepare.mjs writes

`npm run dev` and `npm run build` run `scripts/prepare.mjs` first, and `npm run prepare-site` runs it alone. It writes
`.generated`, which git ignores and VitePress takes as its source folder:

| Path | What it is |
|---|---|
| `index.md`, `guide/`, `contributing/` | The site's own pages, copied from `pages/`. |
| `reference/` | `docs/`, the only copy of the reference text. Each link to a file of the repository outside `docs/` is pointed at that file on GitHub. A link to a document of `docs/` stays relative, so a dead one fails the build. |
| `public/` | `logo.png`, the logo of `docs/images` with its ink as alpha, `mark.png`, the swimmer above its word, and `favicon.png` and `apple-touch-icon.png`, the mark on white. `scripts/logo.mjs` writes them. |
| `examples/quickstart/ts`, `dart`, `java` | What the transpiler writes for `samples/quickstart/swim.json`. `prepare.mjs` runs `src/InauguralSwim.Cli` with `dotnet run` on a copy of that `swim.json` whose paths are absolute and whose targets write here. A problem of the transpiler, or no dotnet, fails the build. A page shows this output rather than code typed by hand. |
| `home.json` | What the home page shows, highlighted by VitePress's Markdown renderer: `samples/quickstart/src/Luhn.cs` and the file each target wrote from it, `scripts/refused/Laps.cs` with the problems that `swim check` prints for it, and the install snippet with the version of `Directory.Build.props`. The build fails when `swim check` does not refuse `Laps.cs`. |

`npm run dev` copies `pages/` and `docs/` again when a file of either changes. A change of `samples/quickstart`, of
`scripts/refused` or of the transpiler needs `npm run prepare-site`.

## The sidebar

`.vitepress/config.mjs` lists the areas of the subset in the order of "The documents" of `docs/subset.md`, which it
reads. The build fails when a document of `docs/` has no link in the sidebar, or when a link of the reference names no
document. A new document of `docs/subset` needs only its line in `docs/subset.md`. Another new document of `docs/`
needs its entry in `sidebar`.

## Language tabs

A sample in several languages is a `::: code-group` with a block per language, titled `C#`, `TypeScript`, `Dart` and
`Java` in that order. A language that has nothing to show has no block. A block of the transpiler's output is the file
that `prepare.mjs` writes, included with `<<<`, and a block of the C# is the file of `samples/quickstart`:

````md
::: code-group

<<< ../../../samples/quickstart/src/Luhn.cs [C#]

<<< @/examples/quickstart/ts/src/logic/Luhn.ts [TypeScript]

<<< @/examples/quickstart/dart/lib/src/logic/luhn.dart [Dart]

<<< @/examples/quickstart/java/src/main/java/com/example/quickstart/logic/Luhn.java [Java]

:::
````

`@` is `.generated`, and a relative path is from the page, which is as deep in `.generated` as in `pages`.

`theme/code-groups.js` holds every group of the site on the language the reader picked last. A pick of a tab titled
`C#`, `TypeScript`, `Dart` or `Java` stores the title in localStorage under `inauguralswim-code-language` and switches
every group of the page. Each page applies the pick when its content mounts, on the first load and after each
client-side route change. A group without the language shows its first tab. A group of other titles, such as shells,
behaves as VitePress's own. A browser that refuses storage keeps the pick until the page reloads.
`theme/code-groups.css` frames a group's tabs and block as one. `npm test` runs `tests/code-groups.test.mjs`, which
tests the script against a stub of the markup, and the workflow runs it before the build.

## Theme

`.vitepress/theme/style.css` gives the colours and fonts: deep navy ink, pool-tile aqua as the brand colour and white
paper, with lane lines as the one decorative motif. Dark mode keeps the same hierarchy and inverts the logo.

`pages/index.md` is the home page, `.vitepress/theme/SwimHome.vue` with its styles in `.vitepress/theme/home.css`. It
reads `home.json`, so it holds no code or version typed by hand. Its code windows are navy in both modes.
