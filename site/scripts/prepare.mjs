// Writes the site's source folder, site/.generated, which .vitepress/config.mjs takes as its srcDir:
// - the site's own pages from site/pages,
// - docs/ under reference/, with each link to a file of the repository outside docs/ pointed at GitHub,
// - the logo, the mark and the icons from docs/images under public/,
// - the TypeScript, Dart and Java that the transpiler writes for samples/quickstart, under examples/quickstart,
// - home.json, the code and the version that the home page shows.
import { spawnSync } from 'node:child_process'
import fs from 'node:fs'
import os from 'node:os'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { createMarkdownRenderer } from 'vitepress'
import { logoImages } from './logo.mjs'

export const site = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
export const repo = path.dirname(site)
export const generated = path.join(site, '.generated')
export const pages = path.join(site, 'pages')
export const docs = path.join(repo, 'docs')
export const github = 'https://github.com/ipjohnson/InauguralSwim'
const quickstart = path.join(repo, 'samples', 'quickstart', 'swim.json')
const examples = path.join(generated, 'examples', 'quickstart')
const cli = path.join(repo, 'src', 'InauguralSwim.Cli')
// The type of the quickstart that the home page shows beside its output.
const sample = 'Luhn'

/** Copies a folder's files into another, each file through `write`, which writes it and may change it. */
function copyTree(from, to, write) {
	for (const entry of fs.readdirSync(from, { withFileTypes: true })) {
		const source = path.join(from, entry.name)
		const target = path.join(to, entry.name)
		if (entry.isDirectory()) {
			copyTree(source, target, write)
			continue
		}
		fs.mkdirSync(to, { recursive: true })
		write(source, target)
	}
}

/** The site's own pages, as they are. */
export function copyPages() {
	copyTree(pages, generated, (source, target) => fs.copyFileSync(source, target))
}

/**
 * A link of a document of docs/ as the site writes it. A link to a file of docs/ stays relative, so VitePress checks
 * it and makes it a page's link. A link to another file of the repository goes to that file on GitHub.
 */
export function rewriteLink(url, file) {
	if (/^([a-z][a-z0-9+.-]*:|#)/i.test(url)) return url
	const [pathname, ...anchor] = url.split('#')
	const resolved = pathname.startsWith('/')
		? path.join(repo, pathname)
		: path.resolve(path.dirname(file), decodeURIComponent(pathname))
	const relative = path.relative(repo, resolved).split(path.sep).join('/')
	if (relative === 'docs' || relative.startsWith('docs/') || relative.startsWith('../')) return url
	const kind = fs.existsSync(resolved) && fs.statSync(resolved).isDirectory() ? 'tree' : 'blob'
	return `${github}/${kind}/main/${relative}${anchor.length ? '#' + anchor.join('#') : ''}`
}

/** A document's Markdown with its links rewritten outside its fenced code. */
export function rewriteDocument(markdown, file) {
	return markdown
		.split(/(^ {0,3}(?:```|~~~)[^\n]*\n[\s\S]*?^ {0,3}(?:```|~~~)[ \t]*$)/m)
		.map((part, i) =>
			i % 2
				? part
				: part
						.replace(/(\]\()(<[^>]*>|[^\s)]+)/g, (_, open, url) =>
							open + (url.startsWith('<') ? '<' + rewriteLink(url.slice(1, -1), file) + '>' : rewriteLink(url, file)),
						)
						.replace(/^( {0,3}\[[^\]]+\]:[ \t]*)(\S+)/gm, (_, open, url) => open + rewriteLink(url, file))
						.replace(/(\b(?:href|src)=["'])([^"']+)/g, (_, open, url) => open + rewriteLink(url, file)),
		)
		.join('')
}

/** docs/ under reference/, each Markdown file with its links rewritten. */
export function copyDocs() {
	copyTree(docs, path.join(generated, 'reference'), (source, target) => {
		if (source.endsWith('.md')) fs.writeFileSync(target, rewriteDocument(fs.readFileSync(source, 'utf8'), source))
		else fs.copyFileSync(source, target)
	})
}

/** The logo with its ink as alpha, the mark cropped from it and the icons, under public/. */
function writeImages() {
	const logo = path.join(docs, 'images', 'inaugural-swim.png')
	const folder = path.join(generated, 'public')
	fs.mkdirSync(folder, { recursive: true })
	for (const [name, png] of Object.entries(logoImages(fs.readFileSync(logo), logo))) {
		fs.writeFileSync(path.join(folder, name), png)
	}
}

function fail(message) {
	console.error(`prepare.mjs: ${message}`)
	process.exit(1)
}

/**
 * samples/quickstart/swim.json with each path made absolute, so a copy of it runs from a temporary folder, and with each
 * target's out under `out`. A key whose path it does not make absolute fails the build rather than run with a wrong path.
 */
function quickstartConfig(out) {
	const folder = path.dirname(quickstart)
	const config = JSON.parse(fs.readFileSync(quickstart, 'utf8'))
	const absolute = (relative) => path.resolve(folder, relative)
	for (const key of Object.keys(config)) {
		if (!['units', 'targets', 'bindings', 'references'].includes(key)) fail(`${quickstart} has the key ${key}, which prepare.mjs does not rewrite.`)
	}
	for (const unit of config.units ?? []) {
		if (unit.exclude) fail(`The unit ${unit.name} of ${quickstart} has exclude, whose globs prepare.mjs cannot rewrite.`)
		unit.folders = (unit.folders ?? []).map(absolute)
	}
	config.bindings = (config.bindings ?? []).map(absolute)
	config.references = (config.references ?? []).map(absolute)
	for (const [name, target] of Object.entries(config.targets ?? {})) {
		target.out = path.join(out, name)
		if (target.native) target.native = absolute(target.native)
	}
	return config
}

/**
 * Runs the command swim of src/InauguralSwim.Cli from source with `args` in a temporary folder. `config` gives the
 * swim.json written there from the folder's path, and `files` maps a path in the folder to the file copied to it.
 */
function swim(args, config, files = {}) {
	const temporary = fs.realpathSync(fs.mkdtempSync(path.join(os.tmpdir(), 'inauguralswim-site-')))
	let run
	try {
		fs.writeFileSync(path.join(temporary, 'swim.json'), JSON.stringify(config(temporary), null, 2))
		for (const [name, source] of Object.entries(files)) {
			fs.mkdirSync(path.dirname(path.join(temporary, name)), { recursive: true })
			fs.copyFileSync(source, path.join(temporary, name))
		}
		run = spawnSync('dotnet', ['run', '--project', cli, ...args, '--config', path.join(temporary, 'swim.json')], {
			cwd: repo,
			encoding: 'utf8',
			env: { ...process.env, DOTNET_NOLOGO: 'true', DOTNET_CLI_TELEMETRY_OPTOUT: 'true' },
		})
	} finally {
		fs.rmSync(temporary, { recursive: true, force: true })
	}
	if (run.error?.code === 'ENOENT') {
		fail('The site runs the transpiler from source with dotnet, which is not on PATH. Install the .NET SDK that global.json names.')
	}
	if (run.error) fail(`dotnet did not run: ${run.error.message}`)
	return { ...run, temporary }
}

/** Runs the transpiler from source on samples/quickstart/swim.json, with each target's out under examples/quickstart/<target>. */
function transpileQuickstart() {
	console.log(`prepare.mjs: transpiling ${path.relative(repo, quickstart)} with ${path.relative(repo, cli)}`)
	const run = swim(['--', 'build'], () => quickstartConfig(examples))
	if (run.status !== 0) {
		fail(
			`swim build of ${path.relative(repo, quickstart)} exited with ${run.status}, so the site has no output of the quickstart.\n` +
				`${run.stdout}${run.stderr}`.trim(),
		)
	}
	for (const name of Object.keys(quickstartConfig(examples).targets ?? {})) {
		const written = path.join(examples, name)
		if (!fs.existsSync(written) || fs.readdirSync(written).length === 0) fail(`swim build wrote nothing to ${written}.`)
	}
}

/**
 * The problems that `swim check` prints for scripts/refused/Laps.cs as the one file of the quickstart's unit, each with
 * its path relative to the folder of the run's swim.json. The build fails when the file is not refused.
 */
function refuse() {
	const file = path.join(site, 'scripts', 'refused', 'Laps.cs')
	const relative = 'src/Laps.cs'
	const run = swim(
		['--no-build', '--', 'check'],
		(folder) => ({ ...quickstartConfig(path.join(folder, 'out')), units: [{ name: 'logic', folders: [path.join(folder, 'src')] }] }),
		{ [relative]: file },
	)
	const lines = `${run.stdout}${run.stderr}`.trim().split('\n')
	const problems = lines.map((line) => line.match(/^(.+?):(\d+): ([a-z_]+): (.+)$/))
	if (run.status !== 1 || problems.some((problem) => !problem || problem[1] !== path.join(run.temporary, relative))) {
		fail(`swim check of ${path.relative(repo, file)} exited with ${run.status} and did not print its problems:\n${lines.join('\n')}`)
	}
	return {
		path: relative,
		source: fs.readFileSync(file, 'utf8'),
		problems: problems.map(([, , line, rule, text]) => ({ at: `${relative}:${line}`, rule, text })),
	}
}

/** The version the repository builds, from VersionPrefix and VersionSuffix of Directory.Build.props. */
function version() {
	const props = fs.readFileSync(path.join(repo, 'Directory.Build.props'), 'utf8')
	const prefix = props.match(/<VersionPrefix>([^<]+)<\/VersionPrefix>/)?.[1]
	const suffix = props.match(/<VersionSuffix>([^<]*)<\/VersionSuffix>/)?.[1]
	if (!prefix) fail('Directory.Build.props has no VersionPrefix.')
	return suffix ? `${prefix}-${suffix}` : prefix
}

/** The file of a target's output that holds the type `type`, as the target names its file. */
function outputOf(target, type) {
	const folder = path.join(examples, target)
	const walk = (at) =>
		fs.readdirSync(at, { withFileTypes: true }).flatMap((entry) => (entry.isDirectory() ? walk(path.join(at, entry.name)) : [path.join(at, entry.name)]))
	const found = walk(folder).filter((file) => path.basename(file, path.extname(file)).replaceAll('_', '').toLowerCase() === type.toLowerCase())
	if (found.length !== 1) fail(`swim build wrote ${found.length} files of the type ${type} to ${folder}, and the home page shows one.`)
	return found[0]
}

/**
 * home.json, which .vitepress/theme/SwimHome.vue reads: the C# of the quickstart's Luhn beside what each target wrote
 * from it, a refusal of `swim check`, and the version of the install snippet. The code is highlighted here by
 * VitePress's own Markdown renderer, so the page carries no highlighter.
 */
async function writeHome(refusal) {
	const md = await createMarkdownRenderer(generated)
	const block = (language, code) => md.render('```' + language + '\n' + code.replace(/\n$/, '') + '\n```\n').replaceAll(' v-pre=""', '').trim()
	const pre = (language, code) => block(language, code).match(/<pre[\s\S]*<\/pre>/)[0]
	const languages = { ts: ['TypeScript', 'ts'], dart: ['Dart', 'dart'], java: ['Java', 'java'] }
	const config = JSON.parse(fs.readFileSync(quickstart, 'utf8'))
	const source = path.join(path.dirname(quickstart), 'src', `${sample}.cs`)
	const outputs = Object.entries(config.targets).map(([target, { out }]) => {
		if (!languages[target]) fail(`${quickstart} has the target ${target}, which the home page has no language for.`)
		const [name, language] = languages[target]
		const file = outputOf(target, sample)
		return {
			name,
			path: path.posix.join(out, path.relative(path.join(examples, target), file).split(path.sep).join('/')),
			html: pre(language, fs.readFileSync(file, 'utf8')),
		}
	})
	const references = ['InauguralSwim.Build', 'InauguralSwim.Annotations']
		.map((id) => `  <PackageReference Include="${id}" Version="${version()}" PrivateAssets="all" />`)
		.join('\n')
	const home = {
		version: version(),
		sample: {
			name: 'C#',
			path: path.relative(repo, source).split(path.sep).join('/'),
			html: pre('cs', fs.readFileSync(source, 'utf8')),
		},
		outputs,
		refusal: { path: refusal.path, html: pre('cs', refusal.source), problems: refusal.problems },
		install: block('xml', `<ItemGroup>\n${references}\n</ItemGroup>`),
	}
	fs.writeFileSync(path.join(generated, 'home.json'), JSON.stringify(home, null, '\t') + '\n')
}

export async function prepare() {
	fs.rmSync(generated, { recursive: true, force: true })
	fs.mkdirSync(generated, { recursive: true })
	copyPages()
	copyDocs()
	writeImages()
	transpileQuickstart()
	await writeHome(refuse())
	console.log(`prepare.mjs: wrote ${path.relative(repo, generated)}`)
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) await prepare()
