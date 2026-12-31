// Times each case in a page of its own Chromium, and prints a line of each as WholeRender.Line does.
//
//   node time.mjs <run folder> <ts or mermaid> <file of cases> <warm-up in ms> <timed in ms>
import { readFileSync } from 'node:fs';
import { openPage } from './chromium.mjs';

const [, , run, target, file, warmUp, timed] = process.argv;
const page = await openPage(run, target);
try {
  for (const line of readFileSync(file, 'utf8').split('\n').filter(Boolean)) {
    const [name, , source] = line.split('\t');
    try {
      const { microseconds, hash } = await page.call('timeCase', readFileSync(source, 'utf8'), Number(warmUp), Number(timed));
      console.log(`${name}\t${microseconds}\t${hash}`);
    } catch (error) {
      console.error(`${target} did not render ${name}: ${error.message}`);
      process.exitCode = 1;
      break;
    }
  }
} finally {
  await page.close();
}
