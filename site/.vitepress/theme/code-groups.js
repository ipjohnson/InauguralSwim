// Holds every ::: code-group of the site on the language the reader picked last. A tab titled with one of `languages`
// sets the choice, which localStorage keeps across pages and reloads. Each page applies it when its content mounts, on
// the first load and after each client-side route change. A group without that language shows its first tab, and a
// group of other titles behaves as VitePress's own.

export const languages = ['C#', 'TypeScript', 'Dart', 'Java']

export const storageKey = 'inauguralswim-code-language'

/** The stored language, or null when there is none, it is not one of `languages`, or the storage refuses the read. */
export function storedLanguage(storage) {
	try {
		const language = storage.getItem(storageKey)
		return languages.includes(language) ? language : null
	} catch {
		return null
	}
}

export function storeLanguage(storage, language) {
	try {
		storage.setItem(storageKey, language)
	} catch {
		// A browser that refuses storage keeps the pick until the page reloads, in watchCodeGroups.
	}
}

/** The title of a tab's input, from its label's data-title, which VitePress writes escaped. */
export function titleOf(input) {
	const label = input.parentElement?.querySelector(`label[for="${input.id}"]`)
	return label?.dataset.title ?? label?.textContent ?? ''
}

/**
 * Checks the tab titled `language` in each group under `root`, or the group's first tab when it has none or `language`
 * is null, and marks its block active, as VitePress's click handler does.
 */
export function applyLanguage(root, language) {
	for (const group of root.querySelectorAll('.vp-code-group')) {
		const inputs = [...group.querySelectorAll(':scope > .tabs > input')]
		const blocks = group.querySelector(':scope > .blocks')
		if (inputs.length === 0 || !blocks) continue
		const index = Math.max(0, inputs.findIndex((input) => titleOf(input) === language))
		inputs.forEach((input, i) => (input.checked = i === index))
		Array.from(blocks.children).forEach((block, i) => block.classList.toggle('active', i === index))
	}
}

/** Stores a pick of a language tab and applies it to every group, and applies the stored one on each content update. */
export function watchCodeGroups(window, onContentUpdated) {
	// The pick of this page load, which holds where the storage refuses it.
	let picked = null
	const apply = () => applyLanguage(window.document, picked ?? storedLanguage(window.localStorage))
	window.addEventListener('change', (event) => {
		const input = event.target
		if (!input.matches?.('.vp-code-group input')) return
		const language = titleOf(input)
		if (!languages.includes(language)) return
		picked = language
		storeLanguage(window.localStorage, language)
		apply()
	})
	onContentUpdated(apply)
}
