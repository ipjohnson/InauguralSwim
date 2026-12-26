import assert from 'node:assert/strict'
import { test } from 'node:test'
import { applyLanguage, languages, storageKey, storedLanguage, watchCodeGroups } from '../.vitepress/theme/code-groups.js'

// A stub of the markup VitePress writes for a ::: code-group, of the parts the script reads:
// .vp-code-group > .tabs > input + label[data-title], and .vp-code-group > .blocks > div, the first one active.
let ids = 0
function codeGroup(...titles) {
	const tabs = { querySelector: (selector) => labels.find((label) => selector === `label[for="${label.for}"]`) ?? null }
	const inputs = titles.map((_, i) => ({
		id: `tab-${++ids}`,
		checked: i === 0,
		parentElement: tabs,
		matches: (selector) => selector === '.vp-code-group input',
	}))
	const labels = titles.map((title, i) => ({ for: inputs[i].id, dataset: { title }, textContent: title }))
	const blocks = titles.map((_, i) => {
		const classes = new Set(i === 0 ? ['active'] : [])
		return { classList: { toggle: (name, on) => (on ? classes.add(name) : classes.delete(name)), has: (name) => classes.has(name) } }
	})
	return {
		inputs,
		querySelectorAll: (selector) => (selector === ':scope > .tabs > input' ? inputs : []),
		querySelector: (selector) => (selector === ':scope > .blocks' ? { children: blocks } : null),
		/** The index of the checked tab and of the active block, which agree when the group shows one language. */
		shown: () => [inputs.findIndex((input) => input.checked), blocks.findIndex((block) => block.classList.has('active'))],
	}
}

const page = (...groups) => ({ querySelectorAll: (selector) => (selector === '.vp-code-group' ? groups : []) })

function memoryStorage(entries = {}) {
	const map = new Map(Object.entries(entries))
	return { getItem: (key) => map.get(key) ?? null, setItem: (key, value) => map.set(key, value) }
}

/** A window of the page's groups, whose change listener and content update the test calls. */
function browser(storage, ...groups) {
	const window = { document: page(...groups), localStorage: storage, listeners: {} }
	window.addEventListener = (name, listener) => (window.listeners[name] = listener)
	watchCodeGroups(window, (apply) => (window.contentUpdated = apply))
	return window
}

const all = ['C#', 'TypeScript', 'Dart', 'Java']

test('the languages are the four of the site, in the order of its code groups', () => {
	assert.deepEqual(languages, all)
})

test('a language shows its tab in every group, and a group without it shows its first tab', () => {
	const four = codeGroup(...all)
	const targets = codeGroup('TypeScript', 'Dart', 'Java')
	const csharp = codeGroup('C#')

	applyLanguage(page(four, targets, csharp), 'Dart')

	assert.deepEqual(four.shown(), [2, 2])
	assert.deepEqual(targets.shown(), [1, 1])
	assert.deepEqual(csharp.shown(), [0, 0])
})

test('no language shows the first tab of every group', () => {
	const four = codeGroup(...all)
	four.inputs[0].checked = false
	four.inputs[3].checked = true

	applyLanguage(page(four), null)

	assert.deepEqual(four.shown(), [0, 0])
})

test('a stored value that is not a language, and a storage that throws, are no language', () => {
	assert.equal(storedLanguage(memoryStorage({ [storageKey]: 'Java' })), 'Java')
	assert.equal(storedLanguage(memoryStorage({ [storageKey]: 'npm' })), null)
	assert.equal(storedLanguage(memoryStorage()), null)
	assert.equal(
		storedLanguage({
			getItem: () => {
				throw new Error('denied')
			},
		}),
		null,
	)
})

test('picking Dart stores it and switches every group of the page', () => {
	const first = codeGroup(...all)
	const second = codeGroup(...all)
	const window = browser(memoryStorage(), first, second)

	first.inputs[2].checked = true
	window.listeners.change({ target: first.inputs[2] })

	assert.equal(window.localStorage.getItem(storageKey), 'Dart')
	assert.deepEqual(first.shown(), [2, 2])
	assert.deepEqual(second.shown(), [2, 2])
})

test('the stored pick holds on the next page and after a reload', () => {
	const storage = memoryStorage()
	const picked = codeGroup(...all)
	const window = browser(storage, picked)
	window.listeners.change({ target: picked.inputs[2] })

	const nextPage = codeGroup(...all)
	window.document = page(nextPage)
	window.contentUpdated()
	assert.deepEqual(nextPage.shown(), [2, 2])

	const reloaded = codeGroup(...all)
	browser(storage, reloaded).contentUpdated()
	assert.deepEqual(reloaded.shown(), [2, 2])
})

test('a tab that is not a language changes no choice and no other group', () => {
	const tools = codeGroup('npm', 'pnpm')
	const four = codeGroup(...all)
	const window = browser(memoryStorage({ [storageKey]: 'Java' }), tools, four)
	window.contentUpdated()

	window.listeners.change({ target: tools.inputs[1] })

	assert.equal(window.localStorage.getItem(storageKey), 'Java')
	assert.deepEqual(four.shown(), [3, 3])
})

test('a storage that refuses the write still switches every group, on this page and the next', () => {
	const four = codeGroup(...all)
	const other = codeGroup(...all)
	const refusing = {
		getItem: () => null,
		setItem: () => {
			throw new Error('quota')
		},
	}
	const window = browser(refusing, four, other)

	window.listeners.change({ target: four.inputs[1] })

	assert.deepEqual(four.shown(), [1, 1])
	assert.deepEqual(other.shown(), [1, 1])

	const nextPage = codeGroup(...all)
	window.document = page(nextPage)
	window.contentUpdated()
	assert.deepEqual(nextPage.shown(), [1, 1])
})
