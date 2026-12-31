// Chooses the cases of STM's corpus/benchmarks/cases.txt that every target renders.
//
//   node cases.mjs <run folder> <STM's folder>
//
// It writes cases.tsv, a case's name, its path in the corpus and its file, left-out.tsv, a case's name, its path and why
// it is left out, and chromium.txt, the browser's version, to the run folder.
import { readFileSync, writeFileSync } from 'node:fs';
import path from 'node:path';
import { openPage } from './chromium.mjs';

const leastCases = 60;

// The rules by which ipjohnson/InauguralSwim#190 chose its 95 cases.
const rules = [
  { leavesOut: c => c.type === 'venn', why: '#190 left the type venn out' },
  { leavesOut: c => c.path.includes('handdrawn'), why: 'its title says it is hand-drawn, which is random' },
  { leavesOut: c => c.path.includes('randomize'), why: 'its title says its layout is random' },
];

const [, , run, root] = process.argv;
const corpus = path.join(root, 'corpus');
const cases = readFileSync(path.join(corpus, 'benchmarks', 'cases.txt'), 'utf8')
  .split('\n')
  .filter(line => line && !line.startsWith('#'))
  .map(line => line.split('\t'))
  .map(([type, size, name]) => ({ type, name: `${type}-${size}`, path: name, file: path.join(corpus, `${name}.mmd`) }));

const kept = [];
const leftOut = [];
let page = await openPage(run, 'mermaid');
writeFileSync(path.join(run, 'chromium.txt'), page.version);
for (const c of cases) {
  let why = rules.find(rule => rule.leavesOut(c))?.why;
  if (!why) {
    try {
      why = await page.call('refusal', readFileSync(c.file, 'utf8'));
    } catch (error) {
      if (!error.timedOut) throw error;
      why = `mermaid fails: ${error.message}`;
      await page.close();
      page = await openPage(run, 'mermaid');
    }
  }
  if (why) leftOut.push([c.name, c.path, why]);
  else kept.push([c.name, c.path, c.file]);
}
await page.close();

const write = (file, rows) => writeFileSync(path.join(run, file), rows.map(row => `${row.join('\t')}\n`).join(''));
write('cases.tsv', kept);
write('left-out.tsv', leftOut);
if (kept.length < leastCases) {
  for (const [name, , why] of leftOut) console.error(`${name} is left out: ${why}.`);
  console.error(`Only ${kept.length} of ${cases.length} cases are left, and a run needs ${leastCases}.`);
  process.exit(1);
}
