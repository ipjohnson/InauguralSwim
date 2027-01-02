// Bundles a fixed set of pages from the JavaScript that tsc writes from app's TypeScript, and holds each page to its
// ceiling in tests/stm/app-sizes.txt, the bytes of the minified bundle.
//
//   node sizes.mjs <package folder> <ceilings file> <table to write> hold|report|write
//
// hold fails on a page over its ceiling and on a page without one. report fails on neither. write writes the ceilings.
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { gzipSync } from 'node:zlib';

const [folder, ceilingsFile, tableFile, mode] = process.argv.slice(2);
const { build } = createRequire(path.resolve('package.json'))('esbuild');
const dist = path.resolve(folder, 'dist');

// A page of one module shows what a page pays for a diagram type when nothing names the others.
const pages = {
	everything: `export * from '${dist}/layout.js'; export * from '${dist}/app.js';`,
	render: `import { Mermaid } from '${dist}/app.js'; globalThis.render = source => Mermaid.default_.renderSvg(source);`,
	...Object.fromEntries(
		['InfoModule', 'PieModule', 'SequenceModule', 'FlowchartModule'].map(module => [
			module,
			`import { ${module} } from '${dist}/app.js'; globalThis.module = new ${module}();`,
		]),
	),
};

/** What a page may grow by over the size that write read, in parts of 1. */
const room = 0.01;

const header = existsSync(ceilingsFile) ? readFileSync(ceilingsFile, 'utf8').split('\n').filter(line => line.startsWith('#')) : [];
const ceilings = new Map(
	(existsSync(ceilingsFile) ? readFileSync(ceilingsFile, 'utf8') : '')
		.split('\n')
		.filter(line => line !== '' && !line.startsWith('#'))
		.map(line => line.split(' '))
		.map(([page, bytes]) => [page, Number(bytes)]),
);

const kilobytes = bytes => `${(bytes / 1024).toFixed(1)} KB`;
const rows = [];
const written = [];
let failed = false;
for (const [page, contents] of Object.entries(pages)) {
	const result = await build({
		stdin: { contents, resolveDir: dist },
		bundle: true,
		minify: true,
		format: 'esm',
		target: 'es2022',
		write: false,
		logLevel: 'error',
	});
	const bundle = result.outputFiles[0].contents;
	const ceiling = ceilings.get(page);
	written.push(`${page} ${Math.ceil(bundle.length * (1 + room))}`);
	let state = 'Passed';
	if (mode === 'hold' && !(bundle.length <= ceiling)) {
		failed = true;
		state = 'Failed';
		console.error(
			ceiling === undefined
				? `The page ${page} has no ceiling in tests/stm/app-sizes.txt. Its bundle is ${bundle.length} bytes.`
				: `The page ${page} is ${bundle.length} bytes, over its ceiling of ${ceiling} in tests/stm/app-sizes.txt.`,
		);
	}

	rows.push(`| ${page} | ${kilobytes(bundle.length)} | ${kilobytes(gzipSync(bundle, { level: 9 }).length)} | ${ceiling === undefined ? 'none' : kilobytes(ceiling)} | ${mode === 'hold' ? state : 'Not held'} |`);
	console.log(`${page}: ${bundle.length} bytes`);
}

for (const page of ceilings.keys()) {
	if (mode === 'hold' && !(page in pages)) {
		failed = true;
		console.error(`tests/stm/app-sizes.txt has a ceiling for ${page}, which is not a page.`);
	}
}

writeFileSync(tableFile, ['| Page | Minified | Gzipped | Ceiling | |', '|---|---:|---:|---:|---|', ...rows, ''].join('\n'));
if (mode === 'write') {
	writeFileSync(ceilingsFile, [...header, ...written, ''].join('\n'));
}

process.exitCode = failed ? 1 : 0;
