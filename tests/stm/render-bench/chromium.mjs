// Opens page.mjs in a headless Chromium of its own, from the folders of a run: ts, STM's TypeScript, and web, the npm
// packages of package.json.
import { createServer } from 'node:http';
import { existsSync, readFileSync } from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';

const caseSeconds = 120;

export async function openPage(run, target) {
  const { chromium } = createRequire(path.join(run, 'web', 'package.json'))('playwright-core');
  const folders = {
    bench: import.meta.dirname,
    stm: path.join(run, 'ts', 'dist'),
    mermaid: path.join(run, 'web', 'node_modules', 'mermaid', 'dist'),
  };
  const server = createServer((request, response) => {
    const [, folder, ...rest] = new URL(request.url, 'http://localhost').pathname.split('/');
    const file = folders[folder] && path.join(folders[folder], ...rest);
    const found = folder === '' || (file && existsSync(file));
    response.writeHead(found ? 200 : 404, {
      'Content-Type': folder === '' ? 'text/html' : 'text/javascript',
      // These two make the page cross-origin isolated, for which Chromium's clock steps by 5 microseconds and not 100.
      'Cross-Origin-Opener-Policy': 'same-origin',
      'Cross-Origin-Embedder-Policy': 'require-corp',
    });
    response.end(found && file ? readFileSync(file) : '<!doctype html><html><body></body></html>');
  });
  await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));

  const origin = `http://127.0.0.1:${server.address().port}`;
  const browser = await chromium.launch();
  const close = async () => {
    await browser.close();
    server.close();
  };
  try {
    const page = await browser.newPage();
    // A diagram that names an image of another site gets none, so no render waits for the network.
    await page.route(url => url.origin !== origin, route => route.abort());
    await page.goto(origin);
    await page.evaluate(async target => {
      globalThis.bench = await import('/bench/page.mjs');
      await globalThis.bench.open(target);
    }, target);

    /** Calls a function of page.mjs. A render that never ends fails with `timedOut`, and only close() stops it. */
    const call = (name, ...args) => {
      let timer;
      const limit = new Promise((_, reject) => {
        timer = setTimeout(
          () => reject(Object.assign(new Error(`no answer in ${caseSeconds} s`), { timedOut: true })),
          caseSeconds * 1000,
        );
      });
      const answer = page.evaluate(([name, args]) => globalThis.bench[name](...args), [name, args]);
      return Promise.race([answer, limit]).finally(() => clearTimeout(timer));
    };
    return { version: browser.version(), call, close };
  } catch (error) {
    await close();
    throw error;
  }
}
