// Prints the job summary of a run: its table beside the run of main before it, and what differs between the two.
//
//   node summary.mjs <result.json> <folder of previous.sh>
import { existsSync, readFileSync } from 'node:fs';
import path from 'node:path';
import { highest, leftOut, ran, ratios } from './table.mjs';

const [, , file, folder] = process.argv;
const result = JSON.parse(readFileSync(file, 'utf8'));

function differences(before) {
  const lines = [];
  for (const [name, version] of Object.entries(result.versions)) {
    if (before.versions[name] !== version) lines.push(`- ${name} was ${before.versions[name]} and is ${version}.`);
  }
  if (before.commits.stm !== result.commits.stm) lines.push(`- STM's pin was ${before.commits.stm} and is ${result.commits.stm}.`);
  if (before.rounds !== result.rounds) lines.push(`- The rounds were ${before.rounds} and are ${result.rounds}.`);
  const paths = cases => cases.map(c => c.path);
  const added = paths(result.cases).filter(c => !paths(before.cases).includes(c));
  const gone = paths(before.cases).filter(c => !paths(result.cases).includes(c));
  if (added.length > 0) lines.push(`- Diagrams that run did not time: ${added.join(', ')}.`);
  if (gone.length > 0) lines.push(`- Diagrams only that run timed: ${gone.join(', ')}.`);
  return lines.length > 0 ? ['That run differs from this one, so part of a change may come from this:', '', ...lines].join('\n') : '';
}

function comparison() {
  const note = readFileSync(path.join(folder, 'note.txt'), 'utf8').trim();
  const previous = path.join(folder, 'result.json');
  if (!existsSync(previous)) return [ratios(result), note];
  // An artifact of another form than this version writes must not fail the run.
  try {
    const before = JSON.parse(readFileSync(previous, 'utf8'));
    return [ratios(result, before), note, differences(before)];
  } catch (error) {
    return [ratios(result), `${note} Its artifact could not be compared: ${error.message}`];
  }
}

const details = (title, text) => `<details><summary>${title}</summary>\n\n${text}\n\n</details>`;
console.log(
  [
    '## STM against mermaid',
    ...comparison(),
    highest(result),
    details(`The ${result.leftOut.length} diagrams left out`, leftOut(result)),
    ran(result),
  ]
    .filter(Boolean)
    .join('\n\n'),
);
