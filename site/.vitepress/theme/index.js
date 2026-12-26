import { inBrowser, onContentUpdated } from 'vitepress'
import DefaultTheme from 'vitepress/theme'
import { watchCodeGroups } from './code-groups.js'
import './style.css'
import './code-groups.css'

export default {
	extends: DefaultTheme,
	// VitePress resets each code group in dev from its own setup, which runs before the theme's, so this applies after it.
	setup() {
		if (inBrowser) watchCodeGroups(window, onContentUpdated)
	},
}
