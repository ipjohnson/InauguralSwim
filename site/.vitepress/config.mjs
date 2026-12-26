import fs from 'node:fs'
import path from 'node:path'
import { defineConfig } from 'vitepress'
import { copyDocs, copyPages, docs, github, pages } from '../scripts/prepare.mjs'

const base = process.env.SITE_BASE ?? '/InauguralSwim/'
const description = "InauguralSwim writes a TypeScript, a Dart and a Java package from a C# library, and each package gives .NET's results."

const title = (file) => {
	const heading = fs.readFileSync(path.join(docs, file), 'utf8').match(/^# (.+)$/m)
	if (!heading) throw new Error(`docs/${file} has no title.`)
	return heading[1].replaceAll('`', '')
}
const reference = (file) => ({ text: title(file), link: '/reference/' + file.replace(/\.md$/, '') })

// The areas of the subset in the order of the list under "The documents" of docs/subset.md.
const documents = fs.readFileSync(path.join(docs, 'subset.md'), 'utf8').split(/^## The documents$/m)[1]
if (!documents) throw new Error('docs/subset.md has no section "The documents".')
const areas = [...documents.matchAll(/^- \[([^\]]+)\]\((subset\/[^)#]+\.md)\)$/gm)].map(([, text, file]) => ({
	text,
	link: '/reference/' + file.replace(/\.md$/, ''),
}))

const sidebar = [
	{
		text: 'Guide',
		items: [
			{ text: 'Getting started', link: '/guide/getting-started' },
			{ text: 'The subset', link: '/guide/the-subset' },
			{ text: 'TypeScript', link: '/guide/typescript' },
			{ text: 'Dart', link: '/guide/dart' },
			{ text: 'Java', link: '/guide/java' },
			{ text: 'Escape hatches', link: '/guide/escape-hatches' },
		],
	},
	{
		text: 'Reference',
		items: [
			{ ...reference('subset.md'), collapsed: true, items: areas },
			reference('config.md'),
			reference('escape-hatches.md'),
			reference('runtime.md'),
		],
	},
	{
		text: 'Contributing',
		items: [reference('adding-a-target.md'), { text: 'The test runs', link: '/contributing/test-runs' }],
	},
]

// Every document of docs/ has a link in the sidebar, and every link of the sidebar to the reference has its document.
const linked = new Set()
const collect = (items) => items.forEach((item) => (item.link && linked.add(item.link), collect(item.items ?? [])))
collect(sidebar)
const walk = (folder) =>
	fs.readdirSync(folder, { withFileTypes: true }).flatMap((entry) =>
		entry.isDirectory() ? walk(path.join(folder, entry.name)) : entry.name.endsWith('.md') ? [path.join(folder, entry.name)] : [],
	)
const documented = walk(docs).map((file) => '/reference/' + path.relative(docs, file).split(path.sep).join('/').replace(/\.md$/, ''))
const unlinked = documented.filter((link) => !linked.has(link))
if (unlinked.length) throw new Error(`The sidebar of .vitepress/config.mjs has no link to ${unlinked.join(', ')}.`)
const missing = [...linked].filter((link) => link.startsWith('/reference/') && !documented.includes(link))
if (missing.length) throw new Error(`The sidebar of .vitepress/config.mjs links ${missing.join(', ')}, which docs/ does not have.`)

// In dev, an edit of site/pages or docs/ is copied into .generated again, where VitePress sees it.
const copyOnEdit = {
	name: 'inauguralswim-copy-on-edit',
	apply: 'serve',
	configureServer() {
		for (const [folder, copy] of [
			[pages, copyPages],
			[docs, copyDocs],
		]) {
			let timer
			fs.watch(folder, { recursive: true }, () => {
				clearTimeout(timer)
				timer = setTimeout(copy, 50)
			})
		}
	},
}

export default defineConfig({
	title: 'InauguralSwim',
	description,
	base,
	srcDir: '.generated',
	srcExclude: ['examples/**'],
	cleanUrls: true,
	lastUpdated: false,
	head: [
		['link', { rel: 'icon', type: 'image/png', href: `${base}favicon.png` }],
		['link', { rel: 'apple-touch-icon', href: `${base}apple-touch-icon.png` }],
		['meta', { name: 'theme-color', content: '#0b2545' }],
		['meta', { property: 'og:type', content: 'website' }],
		['meta', { property: 'og:title', content: 'InauguralSwim' }],
		['meta', { property: 'og:description', content: description }],
	],
	markdown: {
		// VitePress compiles each page as a Vue template, so {{ in inline code would be read as an interpolation.
		config(md) {
			const inline = md.renderer.rules.code_inline
			md.renderer.rules.code_inline = (...args) => inline(...args).replace(/^<code/, '<code v-pre')
		},
	},
	vite: { plugins: [copyOnEdit] },
	themeConfig: {
		logo: { src: '/mark.png', alt: '' },
		nav: [
			{ text: 'Guide', link: '/guide/getting-started', activeMatch: '^/guide/' },
			{ text: 'Reference', link: '/reference/subset', activeMatch: '^/reference/(?!adding-a-target)' },
			{ text: 'Contributing', link: '/reference/adding-a-target', activeMatch: '^/(contributing/|reference/adding-a-target)' },
		],
		sidebar,
		outline: { level: [2, 3], label: 'On this page' },
		editLink: {
			// VitePress sends this function to the browser as its source, so it names no variable of this file.
			pattern: ({ filePath }) =>
				filePath.startsWith('reference/')
					? 'https://github.com/ipjohnson/InauguralSwim/edit/main/docs/' + filePath.slice('reference/'.length)
					: 'https://github.com/ipjohnson/InauguralSwim/edit/main/site/pages/' + filePath,
			text: 'Edit this page on GitHub',
		},
		socialLinks: [{ icon: 'github', link: github }],
		search: { provider: 'local' },
		footer: {
			message: `Released under the <a href="${github}/blob/main/LICENSE">MIT License</a>. The source is on <a href="${github}">GitHub</a>.`,
		},
	},
})
