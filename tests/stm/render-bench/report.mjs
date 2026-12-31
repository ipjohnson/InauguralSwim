// Reads the rounds of a run, writes its result.json and prints its table.
//
//   node report.mjs <run folder>
//
// It fails when a case's SVG in TypeScript or Dart is not .NET's, and when a round misses a case.
import { readFileSync, writeFileSync } from 'node:fs';
import { cpus } from 'node:os';
import path from 'node:path';
import { geometricMean, highest, leftOut, ran, ratios, targets } from './table.mjs';

const [, , run] = process.argv;
const read = file => readFileSync(path.join(run, file), 'utf8');
const rows = file => read(file).split('\n').filter(Boolean).map(line => line.split('\t'));
const facts = Object.fromEntries(rows('facts.tsv'));
const rounds = Number(facts.rounds);
const names = [...Object.keys(targets), 'mermaid'];

const problems = [];
const times = new Map();
const hashes = new Map();
for (const [round, target, name, microseconds, hash] of rows('rounds.tsv')) {
  const key = `${target} ${name}`;
  times.set(key, [...(times.get(key) ?? []), Number(microseconds)]);
  hashes.set(`${round} ${key}`, hash);
}

function pick(target, name) {
  const sorted = (times.get(`${target} ${name}`) ?? []).sort((a, b) => a - b);
  if (sorted.length !== rounds || !sorted.every(t => t > 0)) problems.push(`${name} has no time of ${target} in some round.`);
  const middle = sorted.length >> 1;
  return { median: sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2, fastest: sorted[0] };
}

const cases = rows('cases.tsv').map(([name, file]) => {
  const expected = hashes.get(`1 dotnet ${name}`);
  for (let round = 1; round <= rounds; round++) {
    for (const target of Object.keys(targets)) {
      const hash = hashes.get(`${round} ${target} ${name}`);
      if (hash !== expected) problems.push(`${name}: the SVG of ${target} is ${hash} in round ${round}, and .NET's is ${expected}.`);
    }
  }
  return { name, path: file, times: Object.fromEntries(names.map(target => [target, pick(target, name)])) };
});
if (problems.length > 0) {
  for (const problem of problems) console.error(problem);
  process.exit(1);
}

const mean = (target, which) => geometricMean(cases.map(c => c.times[target][which] / c.times.mermaid[which]));
const result = {
  commits: { swim: facts.swim, stm: facts.stm },
  versions: {
    mermaid: JSON.parse(read('web/node_modules/mermaid/package.json')).version,
    chromium: read('chromium.txt'),
    node: process.versions.node,
    dart: facts.dart,
    dotnet: facts.dotnet,
  },
  machine: { cpu: cpus()[0]?.model.trim() ?? 'an unknown processor', cores: cpus().length, loadBefore: facts.loadBefore, loadAfter: facts.loadAfter },
  rounds,
  ratios: Object.fromEntries(
    Object.keys(targets).map(target => [target, { median: mean(target, 'median'), fastest: mean(target, 'fastest') }]),
  ),
  // The times are in microseconds.
  cases,
  leftOut: rows('left-out.tsv').map(([name, file, why]) => ({ name, path: file, why })),
};
writeFileSync(path.join(run, 'result.json'), `${JSON.stringify(result, null, 2)}\n`);
console.log([ran(result), ratios(result), highest(result), leftOut(result)].join('\n\n'));
