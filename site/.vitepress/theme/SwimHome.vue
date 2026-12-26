<script setup>
import { onBeforeUnmount, onMounted, ref } from 'vue'
import { useData, withBase } from 'vitepress'
// Written by scripts/prepare.mjs from samples/quickstart, the transpiler's output and a run of swim check.
import home from '../../.generated/home.json'
import './home.css'

const { site } = useData()
const github = 'https://github.com/ipjohnson/InauguralSwim'

// Below 960px the C# is a tab beside the outputs, and above it the C# has its own pane.
const panels = [home.sample, ...home.outputs]
const slug = (name) => name.toLowerCase().replace('#', 'sharp')
const active = ref(home.outputs[0].name)
let wide
const resized = () => {
	if (wide.matches && active.value === home.sample.name) active.value = home.outputs[0].name
}
onMounted(() => {
	wide = matchMedia('(min-width: 960px)')
	if (!wide.matches) active.value = home.sample.name
	wide.addEventListener('change', resized)
})
onBeforeUnmount(() => wide?.removeEventListener('change', resized))

const hatches = [
	{ name: 'Bind', anchor: 'bind', text: "A member is written as each target's own expression." },
	{ name: 'Native', anchor: 'native', text: 'A class is written by hand in each target.' },
	{ name: 'DotNetOnly', anchor: 'dotnetonly', text: 'A type or a member is left out of every target.' },
	{ name: 'TargetName', anchor: 'targetname', text: 'A type or a member gets another name in the output.' },
]
</script>

<template>
	<div class="swim-home">
		<section class="home-hero">
			<div class="lanes" aria-hidden="true"><i></i><i></i><i></i></div>
			<div class="home-inner hero-grid">
				<div class="hero-copy">
					<p class="eyebrow">C# to TypeScript, Dart and Java</p>
					<h1>Inaugural<span>Swim</span></h1>
					<p class="lead">{{ site.description }}</p>
					<div class="actions">
						<a class="button brand" :href="withBase('/guide/getting-started')">Get started</a>
						<a class="button alt" :href="withBase('/reference/subset')">Read the reference</a>
					</div>
					<p class="meta">Version {{ home.version }}. MIT licensed.</p>
				</div>
				<img class="hero-logo" :src="withBase('/logo.png')" alt="The InauguralSwim logo, a swimmer over water with an eye" />
			</div>
		</section>

		<section class="home-section compare">
			<div class="home-inner">
				<div class="section-heading">
					<p class="eyebrow">One source</p>
					<h2>The C# beside what it writes.</h2>
					<p>
						<code>swim build</code> wrote these files from
						<a :href="`${github}/tree/main/samples/quickstart`">samples/quickstart</a> when this site was built. A span
						parameter is three in every target: the array, the offset into it and the length.
						<a :href="withBase('/reference/subset/spans')">Spans</a> gives the lowering.
					</p>
				</div>
				<div class="panes">
					<figure class="window source-pane">
						<figcaption class="window-bar">
							<span class="window-tab only">{{ home.sample.name }}</span>
							<span class="window-path">{{ home.sample.path }}</span>
						</figcaption>
						<div class="window-code" v-html="home.sample.html"></div>
					</figure>
					<figure class="window output-pane">
						<figcaption class="window-bar">
							<div class="window-tabs" role="tablist" aria-label="Language">
								<button
									v-for="panel in panels"
									:key="panel.name"
									:id="`tab-${slug(panel.name)}`"
									role="tab"
									type="button"
									:class="['window-tab', { narrow: panel === home.sample }]"
									:aria-selected="active === panel.name"
									:aria-controls="`panel-${slug(panel.name)}`"
									@click="active = panel.name"
								>
									{{ panel.name }}
								</button>
							</div>
						</figcaption>
						<div
							v-for="panel in panels"
							v-show="active === panel.name"
							:key="panel.name"
							:id="`panel-${slug(panel.name)}`"
							:class="['window-panel', { narrow: panel === home.sample }]"
							role="tabpanel"
							:aria-labelledby="`tab-${slug(panel.name)}`"
						>
							<p class="window-path">{{ panel.path }}</p>
							<div class="window-code" v-html="panel.html"></div>
						</div>
					</figure>
				</div>
			</div>
		</section>

		<section class="home-section purpose">
			<div class="home-inner purpose-grid">
				<div>
					<p class="eyebrow">What it is for</p>
					<h2>Logic that must behave the same in every language.</h2>
					<ul class="points">
						<li>
							<h3>Libraries of logic and algorithms</h3>
							<p>Parsers, layout code, checksums and numeric routines. The C# stays the one source.</p>
						</li>
						<li>
							<h3>The speed kept</h3>
							<p>Spans and <code>stackalloc</code> are in the subset. The TypeScript it writes allocates nothing per call.</p>
						</li>
						<li>
							<h3>Packages each language builds</h3>
							<p>
								<code>dotnet build -t:SwimBuild</code> writes each target as a package that npm and <code>tsc</code>,
								<code>dart pub</code>, or Maven builds.
								<a :href="withBase('/reference/config')">swim.json</a> lists them.
							</p>
						</li>
					</ul>
				</div>
				<div>
					<p class="eyebrow refused">What it refuses</p>
					<p class="refusal-intro">
						It accepts a documented subset of C# and refuses every other construct with its file, its line and a rule,
						and then writes nothing. <a :href="withBase('/reference/subset')">The subset</a> lists what it takes.
					</p>
					<figure class="window refusal">
						<figcaption class="window-bar">
							<span class="window-tab only">C#</span>
							<span class="window-path">{{ home.refusal.path }}</span>
						</figcaption>
						<div class="window-code" v-html="home.refusal.html"></div>
						<div class="terminal">
							<p class="prompt"><span aria-hidden="true">$ </span>swim check</p>
							<p v-for="problem in home.refusal.problems" :key="problem.at" class="problem">
								<span class="at">{{ problem.at }}:</span> <span class="rule">{{ problem.rule }}:</span> {{ problem.text }}
							</p>
						</div>
					</figure>
					<p class="caption">swim check printed these lines for this file when the site was built.</p>
				</div>
			</div>
		</section>

		<section class="home-section hatches">
			<div class="home-inner">
				<div class="section-heading">
					<p class="eyebrow">Escape hatches</p>
					<h2>What does not port stays in C#.</h2>
					<p>Four attributes of InauguralSwim.Annotations mark it.</p>
				</div>
				<ol class="lane-list">
					<li v-for="(hatch, i) in hatches" :key="hatch.name">
						<a :href="withBase(`/reference/escape-hatches#${hatch.anchor}`)">
							<span class="lane-number" aria-hidden="true">{{ i + 1 }}</span>
							<code class="lane-name">[{{ hatch.name }}]</code>
							<span class="lane-text">{{ hatch.text }}</span>
							<span class="lane-arrow" aria-hidden="true">→</span>
						</a>
					</li>
				</ol>
			</div>
		</section>

		<section class="home-section evidence">
			<div class="home-inner">
				<div class="section-heading">
					<p class="eyebrow">Evidence</p>
					<h2>Two real projects, held to .NET's results.</h2>
					<p>
						CI fetches each from its own repository at its own pinned commit, transpiles it, and runs its probe on every
						target against .NET.
					</p>
				</div>
				<div class="cards">
					<article class="card">
						<h3><a href="https://github.com/ipjohnson/ReindeerRenderingKernal">ReindeerRenderingKernel</a></h3>
						<p>
							Its layout engine, samples and probe. <code>tsc</code> type-checks the TypeScript, and the probe runs on every
							target against .NET.
						</p>
					</article>
					<article class="card">
						<h3><a href="https://github.com/ipjohnson/SplashTheMusical">SplashTheMusical</a></h3>
						<p>
							Its layout project and its probe, checked with <code>tsc</code>, <code>dart analyze</code> and
							<code>javac</code>. Its main project and a probe that renders a diagram of each type, whose SVG in
							TypeScript and Dart is held to .NET's.
						</p>
					</article>
				</div>
				<a class="text-link" :href="withBase('/contributing/test-runs')">The test runs →</a>
			</div>
		</section>

		<section class="home-section install">
			<div class="home-inner install-grid">
				<div>
					<p class="eyebrow">Install</p>
					<h2>One package reference, or two with the escape hatches.</h2>
					<p>
						The packages need the .NET 10 SDK. They are development dependencies, and
						<code>PrivateAssets="all"</code> keeps them out of the library's package.
					</p>
				</div>
				<div class="vp-doc install-code" v-html="home.install"></div>
				<div>
					<a class="button brand" :href="withBase('/guide/getting-started')">Get started</a>
				</div>
			</div>
		</section>
	</div>
</template>
