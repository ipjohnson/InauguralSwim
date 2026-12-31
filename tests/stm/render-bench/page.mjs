// Runs in the page of chromium.mjs. It times STM's TypeScript and mermaid with the same loop.

// A sample is the mean of the renders that fill this time. performance.now steps by 5 microseconds in this page, which
// is much of one short render and little of a sample. WholeRender.cs takes the same samples.
const sampleMilliseconds = 1;
const leastSamples = 5;

const targets = {
  async ts() {
    const { WholeRender } = await import('/stm/render.js');
    return {
      render: source => WholeRender.svg(source),
      reset() {},
      hash: svg => WholeRender.hash(svg),
    };
  },

  // mermaid 13 keeps the parse of the last 32 sources and the width of each text it measured, so a second render of a
  // source would do neither. A source's parse is kept for one config at a time, so two equal configs in turn make each
  // render parse. The widths go when the number of the page's fonts changes. Both are how mermaid 13.0.0 works, so a move
  // to another version checks them again.
  async mermaid() {
    const { default: mermaid } = await import('/mermaid/mermaid.esm.min.mjs');
    const font = new FontFace('stm-render-bench', 'local("stm-render-bench")');
    const equalConfig = { config: {} };
    let plain = false;
    mermaid.initialize({ startOnLoad: false });
    await mermaid.render('reset', 'info');
    return {
      async render(source) {
        plain = !plain;
        return (await (plain ? mermaid.render('diagram', source) : mermaid.render('diagram', source, equalConfig))).svg;
      },
      reset() {
        document.fonts.add(font);
        mermaid.renderSync('info', { id: 'reset' });
        document.fonts.delete(font);
        document.body.replaceChildren();
      },
      hash: svg => String(svg.length),
      draws: source => mermaid.supportsFormat(mermaid.detectType(source), 'svg'),
      type: source => mermaid.detectType(source),
    };
  },
};

let target;

export async function open(name) {
  if (!crossOriginIsolated) throw new Error('The page is not cross-origin isolated, so its clock is coarse.');
  target = await targets[name]();
}

/** Why mermaid does not draw the source, or null when it does. */
export async function refusal(source) {
  try {
    if (!target.draws(source)) return `mermaid does not draw the type ${target.type(source)}`;
    await target.render(source);
    return null;
  } catch (error) {
    return `mermaid fails: ${error.message.split('\n')[0].replace(/\.$/, '')}`;
  }
}

/** The median of the samples in microseconds, and the hash of the SVG. */
export async function timeCase(source, warmUp, timed) {
  const { render, reset, hash } = target;
  // STM renders at once and mermaid answers a promise, so only mermaid's time holds an await.
  const once = async () => {
    reset();
    const from = performance.now();
    const svg = render(source);
    if (svg instanceof Promise) await svg;
    return performance.now() - from;
  };

  const first = hash(await render(source));
  let end = performance.now() + warmUp;
  while (performance.now() < end) await once();

  const samples = [];
  end = performance.now() + timed;
  while (samples.length < leastSamples || performance.now() < end) {
    let spent = 0;
    let renders = 0;
    while (spent < sampleMilliseconds) {
      spent += await once();
      renders++;
    }
    samples.push(spent / renders);
  }

  if (hash(await render(source)) !== first) throw new Error('A later render gave another SVG.');
  samples.sort((a, b) => a - b);
  return { microseconds: samples[samples.length >> 1] * 1000, hash: first };
}
