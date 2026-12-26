// Writes the site's source folder, site/.generated, which .vitepress/config.mjs takes as its srcDir:
// - the site's own pages from site/pages,
// - docs/ under reference/, with each link to a file of the repository outside docs/ pointed at GitHub,
// - the logo, the mark and the icons from docs/images under public/,
// - the TypeScript, Dart and Java that the transpiler writes for samples/quickstart, under examples/quickstart.
import { spawnSync } from 'node:child_process'
import fs from 'node:fs'
import os from 'node:os'
import path from 'node:path'
import { fileURLToPath, pathToFileURL } from 'node:url'
import { logoImages } from './logo.mjs'

export const site = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..')
export const repo = path.dirname(site)
export const generated = path.join(site, '.generated')
export const pages = path.join(site, 'pages')
export const docs = path.join(repo, 'docs')
export const github = 'https://github.com/ipjohnson/InauguralSwim'
const quickstart = path.join(repo, 'samples', 'quickstart', 'swim.json')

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
 * Runs the transpiler from source on samples/quickstart/swim.json, with each target's out under
 * examples/quickstart/<target>. The copy of swim.json it runs lives in a temporary folder, so each path in it is
 * made absolute. A key whose path it does not make absolute fails the build rather than run with a wrong path.
 */
function transpileQuickstart() {
	const folder = path.dirname(quickstart)
	const config = JSON.parse(fs.readFileSync(quickstart, 'utf8'))
	const absolute = (relative) => path.resolve(folder, relative)
	const out = path.join(generated, 'examples', 'quickstart')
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

	const temporary = fs.mkdtempSync(path.join(os.tmpdir(), 'inauguralswim-site-'))
	const copy = path.join(temporary, 'swim.json')
	fs.writeFileSync(copy, JSON.stringify(config, null, 2))
	const cli = path.join(repo, 'src', 'InauguralSwim.Cli')
	console.log(`prepare.mjs: transpiling ${path.relative(repo, quickstart)} with ${path.relative(repo, cli)}`)
	const run = spawnSync('dotnet', ['run', '--project', cli, '--', 'build', '--config', copy], {
		cwd: repo,
		encoding: 'utf8',
		env: { ...process.env, DOTNET_NOLOGO: 'true', DOTNET_CLI_TELEMETRY_OPTOUT: 'true' },
	})
	fs.rmSync(temporary, { recursive: true, force: true })
	if (run.error?.code === 'ENOENT') {
		fail('The site runs the transpiler from source with dotnet, which is not on PATH. Install the .NET SDK that global.json names.')
	}
	if (run.error) fail(`dotnet did not run: ${run.error.message}`)
	if (run.status !== 0) {
		fail(
			`swim build of ${path.relative(repo, quickstart)} exited with ${run.status}, so the site has no output of the quickstart.\n` +
				`${run.stdout}${run.stderr}`.trim(),
		)
	}
	for (const name of Object.keys(config.targets ?? {})) {
		const written = path.join(out, name)
		if (!fs.existsSync(written) || fs.readdirSync(written).length === 0) fail(`swim build wrote nothing to ${written}.`)
	}
}

export function prepare() {
	fs.rmSync(generated, { recursive: true, force: true })
	fs.mkdirSync(generated, { recursive: true })
	copyPages()
	copyDocs()
	writeImages()
	transpileQuickstart()
	console.log(`prepare.mjs: wrote ${path.relative(repo, generated)}`)
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) prepare()
